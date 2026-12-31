param(
    [Parameter(Mandatory=$true)][string]$Directory,
    [Parameter(Mandatory=$true)][string]$Version,
    [ValidateSet('All','Windows','Linux')][string]$Scope='All'
)
$ErrorActionPreference='Stop'
if($Version -notmatch '^\d+\.\d+\.\d+$'){throw 'Invalid version'}
$windows=@("TypeLingo-$Version-Setup-x64.exe","TypeLingo-$Version-Portable-x64.zip","TypeLingo-$Version-Source.zip")
$linux=@("TypeLingo-$Version-Linux-amd64.deb","TypeLingo-$Version-Linux-x86_64.rpm","TypeLingo-$Version-Linux-x64.tar.gz")
$expected=switch($Scope){Windows{$windows} Linux{$linux} All{$windows+$linux}}
$manifest=Join-Path $Directory 'SHA256SUMS.txt'
if(-not(Test-Path $manifest -PathType Leaf)){throw 'Missing SHA256SUMS.txt'}
$seen=@{}
foreach($line in Get-Content $manifest){
    if($line -notmatch '^([0-9a-fA-F]{64})  (TypeLingo-[A-Za-z0-9._-]+)$'){throw "Invalid checksum entry: $line"}
    $sha=$Matches[1].ToLowerInvariant();$name=$Matches[2]
    if($name -cnotin $expected -or $seen.ContainsKey($name)){throw "Unexpected or duplicate artifact: $name"}
    $file=Join-Path $Directory $name
    if(-not(Test-Path $file -PathType Leaf) -or (Get-Item $file).Length -le 0){throw "Missing or empty file: $name"}
    if((Get-FileHash $file -Algorithm SHA256).Hash.ToLowerInvariant() -ne $sha){throw "Checksum mismatch: $name"}
    $seen[$name]=$true
}
if($seen.Count -ne $expected.Count){throw 'Release does not contain the exact required checksum entries.'}
if(@(Get-ChildItem -LiteralPath $Directory -Force).Count -ne ($expected.Count+1)){throw 'Unexpected release files or directories.'}
foreach($entry in Get-ChildItem -LiteralPath $Directory -Force){
    if($entry.PSIsContainer -or $entry.Name -cnotin ($expected+@('SHA256SUMS.txt'))){throw "Unexpected release entry: $($entry.Name)"}
}
Write-Host "Verified all $Scope release hashes for $Version"
