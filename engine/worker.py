"""Local CPU translation worker. One model in memory, no files written."""
import json
import os
import re
import sys
import ctranslate2 as ct
import sentencepiece as sp

engine = tokenizer = None
current = None


def translate(root, text):
    global current, engine, tokenizer
    if current != root:
        current = None
        engine = None
        tokenizer = sp.SentencePieceProcessor(model_file=os.path.join(root, 'sentencepiece.model'))
        engine = ct.Translator(os.path.join(root, 'model'), device='cpu', compute_type='int8',
                               intra_threads=min(2 if os.environ.get("TYPELINGO_CPU_THREADS") == "2" else 4, os.cpu_count() or 1), inter_threads=1)
        current = root
    def line(value):
        if not value.strip():
            return value
        chunks = []
        for sentence in re.split(r'(?<=[.!?؟])\s+', value.strip()):
            pieces = tokenizer.encode(sentence, out_type=str)
            while pieces:
                end = min(170, len(pieces))
                if end < len(pieces):
                    end = next((i for i in range(end, 125, -1) if pieces[i].startswith('▁')), end)
                chunks.append(pieces[:end])
                pieces = pieces[end:]
        if not chunks:
            return value
        results = engine.translate_batch(chunks, beam_size=4, max_decoding_length=360,
                                         max_input_length=0, no_repeat_ngram_size=5)
        return ' '.join(tokenizer.decode(result.hypotheses[0]) for result in results)
    return '\n'.join(line(v) for v in text.replace('\r\n', '\n').split('\n'))


def main():
    for data in sys.stdin.buffer:
        try:
            req = json.loads(data)
            answer = translate(req['path'], req['text'])
            print('TL1 '+json.dumps(answer, ensure_ascii=True), flush=True)
        except Exception:
            print('TL1 null', flush=True)
        finally:
            data = req = answer = None


if __name__ == '__main__':
    main()
