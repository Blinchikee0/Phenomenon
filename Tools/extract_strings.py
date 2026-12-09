# Извлекает все строковые литералы с кириллицей из C#-кода игры (для перевода и озвучки).
# Запуск: python Tools/extract_strings.py Assets/Scripts/Game Temp/strings.json
import re, sys, io, os, json, glob

CYR = re.compile(r'[А-Яа-яЁё]')
BS = chr(92)  # обратная косая черта


def unescape(s):
    out, i = [], 0
    table = {'n': '\n', 't': '\t', '"': '"', BS: BS, "'": "'", 'r': ''}
    while i < len(s):
        c = s[i]
        if c == BS and i + 1 < len(s):
            out.append(table.get(s[i + 1], s[i + 1]))
            i += 2
        else:
            out.append(c)
            i += 1
    return ''.join(out)


def tokenize(src):
    tokens, i, n = [], 0, len(src)
    while i < n:
        c = src[i]
        if src.startswith('//', i):
            j = src.find('\n', i)
            i = n if j < 0 else j
            continue
        if src.startswith('/*', i):
            j = src.find('*/', i)
            i = n if j < 0 else j + 2
            continue
        if c == '@' and i + 1 < n and src[i + 1] == '"':
            j = i + 2
            buf = []
            while j < n:
                if src[j] == '"' and j + 1 < n and src[j + 1] == '"':
                    buf.append('"')
                    j += 2
                    continue
                if src[j] == '"':
                    break
                buf.append(src[j])
                j += 1
            tokens.append(['str', ''.join(buf), i])
            i = j + 1
            continue
        if c == '$' and i + 1 < n and src[i + 1] == '"':
            j = i + 2
            while j < n:
                if src[j] == BS:
                    j += 2
                    continue
                if src[j] == '"':
                    break
                j += 1
            tokens.append(['interp', src[i + 2:j], i])
            i = j + 1
            continue
        if c == '"':
            j = i + 1
            while j < n:
                if src[j] == BS:
                    j += 2
                    continue
                if src[j] == '"':
                    break
                j += 1
            tokens.append(['str', unescape(src[i + 1:j]), i])
            i = j + 1
            continue
        if c == "'":
            j = i + 1
            while j < n and src[j] != "'":
                j += 2 if src[j] == BS else 1
            tokens.append(['other', 'char', i])
            i = j + 1
            continue
        if c == '+':
            tokens.append(['plus', '+', i])
            i += 1
            continue
        if c.isspace():
            i += 1
            continue
        tokens.append(['other', c, i])
        i += 1
    return tokens


def scan(path):
    src = io.open(path, encoding='utf-8').read()
    toks = tokenize(src)
    res, k = [], 0
    while k < len(toks):
        t = toks[k]
        if t[0] in ('str', 'interp'):
            start = k
            val = t[1]
            kind = t[0]
            while k + 2 < len(toks) and toks[k + 1][0] == 'plus' and toks[k + 2][0] == 'str':
                val += toks[k + 2][1]
                k += 2
            dyn = kind == 'interp'
            if k + 1 < len(toks) and toks[k + 1][0] == 'plus':
                dyn = True
            if start > 0 and toks[start - 1][0] == 'plus':
                dyn = True
            line = src.count('\n', 0, t[2]) + 1
            res.append((val, line, dyn))
        k += 1
    return res


def main():
    root, out = sys.argv[1], sys.argv[2]
    items, seen = [], {}
    for path in sorted(glob.glob(os.path.join(root, '**', '*.cs'), recursive=True)):
        rel = os.path.relpath(path, root).replace(BS, '/')
        for val, line, dyn in scan(path):
            if not CYR.search(val):
                continue
            parts = [val]
            if '|' in val:
                p = val.index('|')
                if p < 40 and '\n' not in val[:p]:
                    who, text = val[:p], val[p + 1:]
                    parts = [who, text] if who else [text]
            for p in parts:
                if not CYR.search(p):
                    continue
                ref = '%s:%d' % (rel, line)
                if p in seen:
                    seen[p]['refs'].append(ref)
                    seen[p]['dynamic'] = seen[p]['dynamic'] or dyn
                    continue
                e = {'ru': p, 'refs': [ref], 'dynamic': dyn}
                seen[p] = e
                items.append(e)
    json.dump(items, io.open(out, 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
    print(len(items), 'strings;', sum(1 for e in items if e['dynamic']), 'dynamic;', sum(len(e['ru']) for e in items), 'chars')


main()
