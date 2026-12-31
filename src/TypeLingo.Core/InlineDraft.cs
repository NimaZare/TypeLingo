using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace TypeLingo;

// A plan holds only this field's transient data. Literal pieces are never sent
// to a provider: once a person edits the result, their edits are authoritative.
internal sealed record DraftPiece(string Text,bool Translate);
internal sealed record DraftPlan(string UndoText,bool Rebuildable,DraftPiece[] Pieces)
{
    public async Task<Result> Run(Translator translator,bool reverse,Mode mode,Route route,CancellationToken token,Func<bool>? stillCurrent=null)
    {
        var output=new StringBuilder();
        var providers=new List<string>();
        foreach(var piece in Pieces){
            token.ThrowIfCancellationRequested();
            if(stillCurrent?.Invoke()==false)throw new OperationCanceledException();
            if(!piece.Translate){output.Append(piece.Text);continue;}
            var result=await translator.Translate(piece.Text,reverse,mode,route,token,stillCurrent).ConfigureAwait(false);
            output.Append(Rebuildable?result.Text:result.Text.Trim());if(!providers.Contains(result.Provider))providers.Add(result.Provider);
        }
        token.ThrowIfCancellationRequested();
        if(stillCurrent?.Invoke()==false)throw new OperationCanceledException();
        return new(output.ToString(),string.Join(" + ",providers));
    }
}

// Owned only by the UI Automation worker; no persistent draft history.
internal sealed class InlineDraft(bool reverse)
{
    string? original,translated;
    bool rebuildable;
    public string? Undo(string current)=>current==translated?original:null;
    public void Clear(){original=translated=null;rebuildable=false;}
    public void Restored(){
        // Undo of a protected mixed draft must NOT revive whole-draft
        // rewriting on the next edit (its literal target text is still manual).
        translated=rebuildable?null:"";
        original=null;rebuildable=false;
    }
    public void Commit(DraftPlan plan,string result){
        original=plan.UndoText;translated=result;rebuildable=plan.Rebuildable;
    }
    bool SourceLetter(char c)=>char.IsLetter(c)&&(reverse?(c is >= 'A' and <= 'Z' or >= 'a' and <= 'z'):c is >= '\u0600' and <= '\u06ff');
    bool TargetLetter(char c)=>char.IsLetter(c)&&!SourceLetter(c);
    bool HasSource(string text){foreach(char c in text)if(SourceLetter(c))return true;return false;}
    bool HasTarget(string text){foreach(char c in text)if(TargetLetter(c))return true;return false;}
    static bool Sensitive(string text)=>ContentGuard.IsProtected(text);
    // Mark insertions/replacements relative to the last output, so previously
    // retained foreign words in that output are not silently translated again.
    static bool[] Changed(string old,string current){
        int a=old.Length,b=current.Length;
        var changed=new bool[b];Array.Fill(changed,true);
        int prefix=0;while(prefix<a&&prefix<b&&old[prefix]==current[prefix])changed[prefix++]=false;
        int tail=0;while(a-tail>prefix&&b-tail>prefix&&old[a-tail-1]==current[b-tail-1]){
            changed[b-tail-1]=false;tail++;
        }
        int n=a-tail-prefix,m=b-tail-prefix;
        if(n==0||m==0)return changed;
        var cols=m+1;var dp=new ushort[(n+1)*cols];
        for(int i=n-1;i>=0;i--)for(int j=m-1;j>=0;j--)
            dp[i*cols+j]=old[prefix+i]==current[prefix+j]?(ushort)(dp[(i+1)*cols+j+1]+1):
                Math.Max(dp[(i+1)*cols+j],dp[i*cols+j+1]);
        int x=0,y=0;
        while(x<n&&y<m){
            if(old[prefix+x]==current[prefix+y]){changed[prefix+y]=false;x++;y++;}
            else if(dp[(x+1)*cols+y]>=dp[x*cols+y+1])x++;else y++;
        }
        return changed;
    }
    public DraftPlan? Plan(string current){
        if(string.IsNullOrWhiteSpace(current)){original=translated=null;rebuildable=false;return null;}
        if(current==translated)return null;
        if(current.Length>Translator.MaxLength||Sensitive(current)){
            // If the edit changes an already translated field, never revive
            // its previous source on a later edit.
            original=null;rebuildable=false; // retain only last safe output for edit preservation
            return null;
        }
        if(translated==null){
            if(!HasSource(current))return null;
            return new(current,true,[new(current,true)]);
        }
        if(rebuildable&&current.StartsWith(translated,StringComparison.Ordinal)){
            var suffix=current[translated.Length..];
            // A destination-language addition is a manual edit, not another
            // request to rewrite the preceding translation.
            if(HasSource(suffix)&&!HasTarget(suffix)){
                var whole=original+suffix;
                if(whole.Length<=Translator.MaxLength&&!Sensitive(whole))
                    return new(whole,true,[new(whole,true)]);
            }
        }
        // A changed prefix, inserted destination text or too-long reconstructed
        // draft makes full retranslations unsafe. Keep every destination span.
        rebuildable=false;
        if(!HasSource(current))return null;
        var parts=new List<DraftPiece>();
        var changed=Changed(translated,current);
        int start=-1,end=-1,cursor=0;
        void Flush(){
            if(start<0)return;
            if(start>cursor)parts.Add(new(current[cursor..start],false));
            parts.Add(new(current[start..(end+1)],true));
            cursor=end+1;start=end=-1;
        }
        for(int i=0;i<current.Length;i++){
            if(SourceLetter(current[i])){
                int begin=i;bool edited=changed[i];
                while(i+1<current.Length&&(SourceLetter(current[i+1])||current[i+1]=='\u200c'||
                    System.Globalization.CharUnicodeInfo.GetUnicodeCategory(current[i+1]) is
                    System.Globalization.UnicodeCategory.NonSpacingMark or System.Globalization.UnicodeCategory.SpacingCombiningMark)){
                    i++;edited|=changed[i];
                }
                if(!edited){Flush();continue;} // Existing untranslated words stay literal.
                if(start<0)start=begin;
                // Newly typed sentence punctuation is part of the source.
                // Existing punctuation and all surrounding whitespace stay literal.
                while(i+1<current.Length&&changed[i+1]&&current[i+1] is '.' or '!' or '?' or '؟' or '،' or ',' or ';' or '؛' or ':')i++;
                end=i;
            }else if(TargetLetter(current[i]))Flush();
        }
        Flush();
        if(cursor<current.Length)parts.Add(new(current[cursor..],false));
        // Avoid an unbounded number of requests for alternating scripts.
        if(parts.Count>32||!parts.Exists(p=>p.Translate))return null;
        return new(current,false,parts.ToArray());
    }
}
