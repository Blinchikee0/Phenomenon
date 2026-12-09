# Озвучка игры: находит в C#-коде все реплики (с говорящим), берёт казахский перевод из
# Assets/Resources/Loc/kk.txt и синтезирует mp3 через Microsoft Edge TTS (пакет edge-tts).
# Файлы: Assets/Resources/Voice/{MD5("язык|русский исходник")[:16]}.mp3 — так их ищет Voice.cs.
#
# Запуск:  python Tools/make_voice.py            (оба языка)
#          python Tools/make_voice.py kk         (только казахский)
#          python Tools/make_voice.py --list     (показать реплики и голоса, ничего не синтезировать)
import asyncio, hashlib, io, json, os, re, sys

import edge_tts

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, 'Assets', 'Scripts', 'Game')
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Voice')
BS = chr(92)
CYR = re.compile('[А-Яа-яЁёӘәҒғҚқҢңӨөҰұҮүҺһІі]')

# ---------- голоса ----------
KK_M, KK_F = 'kk-KZ-DauletNeural', 'kk-KZ-AigulNeural'
RU_M, RU_F = 'ru-RU-DmitryNeural', 'ru-RU-SvetlanaNeural'

# (голос, темп, высота). Русскоязычные чиновники говорят по-русски и в казахской версии —
# это эпоха СССР; субтитры при этом на казахском.
KK = {
    '': (KK_F, '-4%', '-2Hz'),
    'Полевой дневник': (KK_M, '-8%', '-6Hz'),
    'Сатпаев': (KK_M, '-3%', '-3Hz'),
    'Страница': (KK_M, '-10%', '-9Hz'),
    'Ермек': (KK_M, '-10%', '-16Hz'),
    'Айгуль': (KK_F, '+2%', '+8Hz'),
    'Рабочий': (KK_M, '+4%', '+6Hz'),
    'Горняк': (KK_M, '+2%', '-6Hz'),
    'Табунщик': (KK_M, '-4%', '-12Hz'),
    'Строитель': (KK_M, '+3%', '+3Hz'),
    'Работница': (KK_F, '-2%', '-5Hz'),
    'Повар': (KK_F, '-4%', '-8Hz'),
    'Историк': (KK_M, '-14%', '-22Hz'),
    'Коллега': (KK_M, '+2%', '+4Hz'),
    'Коллега-геолог': (KK_M, '+0%', '+10Hz'),
    'Шёпот': (KK_F, '-14%', '-6Hz'),
    'Председатель собрания': (KK_M, '-6%', '-10Hz'),
    'Участник собрания': (KK_M, '+2%', '+6Hz'),
    # русская речь
    'Инспектор': (RU_M, '-2%', '+4Hz', 'ru'),
    'Эксперт': (RU_M, '-4%', '+10Hz', 'ru'),
    'Секретарь': (RU_F, '+4%', '+10Hz', 'ru'),
    'Член комиссии': (RU_M, '-6%', '-12Hz', 'ru'),
    'Представитель комиссии': (RU_M, '-10%', '-20Hz', 'ru'),
    'Репродуктор (художественный текст)': (RU_M, '+2%', '-4Hz', 'ru'),
    'Председатель': (RU_M, '-8%', '-14Hz', 'ru'),
    'Прохожий': (RU_M, '+6%', '+8Hz', 'ru'),
    'Посетитель': (RU_M, '+0%', '+2Hz', 'ru'),
    'Геолог': (RU_M, '-3%', '-4Hz', 'ru'),
    'Химик': (RU_F, '-4%', '-3Hz', 'ru'),
}
RU = {
    '': (RU_F, '-4%', '-2Hz'),
    'Полевой дневник': (RU_M, '-8%', '-6Hz'),
    'Сатпаев': (RU_M, '-3%', '-2Hz'),
    'Страница': (RU_M, '-10%', '-8Hz'),
    'Ермек': (RU_M, '-8%', '-18Hz'),
    'Айгуль': (RU_F, '+2%', '+6Hz'),
    'Рабочий': (RU_M, '+4%', '+8Hz'),
    'Горняк': (RU_M, '+2%', '-8Hz'),
    'Табунщик': (RU_M, '-4%', '-12Hz'),
    'Строитель': (RU_M, '+3%', '+4Hz'),
    'Работница': (RU_F, '-2%', '-6Hz'),
    'Повар': (RU_F, '-4%', '-9Hz'),
    'Историк': (RU_M, '-14%', '-24Hz'),
    'Коллега': (RU_M, '+2%', '+5Hz'),
    'Коллега-геолог': (RU_M, '+0%', '+12Hz'),
    'Шёпот': (RU_F, '-14%', '-6Hz'),
    'Председатель собрания': (RU_M, '-6%', '-10Hz'),
    'Участник собрания': (RU_M, '+2%', '+6Hz'),
    'Инспектор': (RU_M, '+2%', '+7Hz'),
    'Эксперт': (RU_M, '-4%', '+12Hz'),
    'Секретарь': (RU_F, '+4%', '+12Hz'),
    'Член комиссии': (RU_M, '-6%', '-14Hz'),
    'Представитель комиссии': (RU_M, '-10%', '-22Hz'),
    'Репродуктор (художественный текст)': (RU_M, '+2%', '-4Hz'),
    'Председатель': (RU_M, '-8%', '-16Hz'),
    'Прохожий': (RU_M, '+6%', '+9Hz'),
    'Посетитель': (RU_M, '+0%', '+3Hz'),
    'Геолог': (RU_M, '-3%', '-5Hz'),
    'Химик': (RU_F, '-4%', '-3Hz'),
}
# Коллеги в финале поздравляют по очереди — чередуем мужские и женские голоса.
COLLEAGUE_VARIANTS = {
    'kk': [(KK_M, '+2%', '+4Hz'), (KK_F, '+0%', '-3Hz'), (KK_M, '-4%', '-10Hz'), (KK_F, '+3%', '+6Hz')],
    'ru': [(RU_M, '+2%', '+5Hz'), (RU_F, '+0%', '-3Hz'), (RU_M, '-4%', '-12Hz'), (RU_F, '+3%', '+7Hz')],
}

VOICE_ASSIGN = {'AltText', 'Body'}
VOICE_CALLS = {'Lines', 'Talk', 'Say', 'Caption', 'Decide', 'AskText', 'Play'}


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
    toks, i, n = [], 0, len(src)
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
        if c == '"' or (c in '@$' and i + 1 < n and src[i + 1] == '"'):
            interp = c == '$'
            j = i + (2 if c in '@$' else 1)
            start = j
            while j < n:
                if src[j] == BS:
                    j += 2
                    continue
                if src[j] == '"':
                    break
                j += 1
            toks.append(('interp' if interp else 'str', unescape(src[start:j]), i))
            i = j + 1
            continue
        if c == "'":
            j = i + 1
            while j < n and src[j] != "'":
                j += 2 if src[j] == BS else 1
            toks.append(('op', 'char', i))
            i = j + 1
            continue
        if c.isalpha() or c == '_':
            j = i
            while j < n and (src[j].isalnum() or src[j] == '_'):
                j += 1
            toks.append(('id', src[i:j], i))
            i = j
            continue
        if c.isspace():
            i += 1
            continue
        if src.startswith('==', i) or src.startswith('=>', i) or src.startswith('!=', i) or src.startswith('<=', i) or src.startswith('>=', i):
            toks.append(('op', src[i:i + 2], i))
            i += 2
            continue
        toks.append(('op', c, i))
        i += 1
    return toks


def regions(src, start_pat, end_pat):
    res = []
    for m in re.finditer(start_pat, src):
        e = src.find(end_pat, m.end())
        res.append((m.start(), e if e > 0 else len(src)))
    return res


def collect():
    items = {}  # ru -> speaker

    def add(text, who):
        text = text.strip()
        if not text or not CYR.search(text):
            return
        if text not in items or (items[text] == '' and who):
            items[text] = who

    for dirpath, _, files in os.walk(SRC):
        for fn in files:
            if not fn.endswith('.cs'):
                continue
            src = io.open(os.path.join(dirpath, fn), encoding='utf-8').read()
            toks = tokenize(src)
            special = []
            if fn == 'Ep5Blow.cs':
                special += [(a, b, 'Шёпот') for a, b in regions(src, r'Whispers\s*=', '};')]
                special += [(a, b, 'Страница') for a, b in regions(src, r'Pages\s*=', '};')]
            if fn == 'Ep2Moscow.cs':
                special += [(a, b, 'Эксперт') for a, b in regions(src, r'string\[\] Objections\s*=', '};')]
                special += [(a, b, 'Сатпаев') for a, b in regions(src, r'string\[\] Answers\s*=', '};')]
            if fn == 'Finale.cs':
                special += [(a, b, 'Коллега*') for a, b in regions(src, r'List<string> Greetings\(\)', 'string[] TeamLines()')]
            stack = []  # (имя вызова, номер аргумента)
            for k, (kind, val, pos) in enumerate(toks):
                if kind == 'op':
                    if val in '({[':
                        name = toks[k - 1][1] if val == '(' and k > 0 and toks[k - 1][0] == 'id' else ''
                        stack.append([name, 0])
                    elif val in ')}]':
                        if stack:
                            stack.pop()
                    elif val == ',' and stack:
                        stack[-1][1] += 1
                    continue
                if kind != 'str':
                    continue
                # склейка "a" + "b"
                if k > 0 and toks[k - 1][1] == '+' and k > 1 and toks[k - 2][0] == 'str':
                    continue
                text = val
                j = k
                while j + 2 < len(toks) and toks[j + 1][1] == '+' and toks[j + 2][0] == 'str':
                    text += toks[j + 2][1]
                    j += 2
                dynamic = (j + 1 < len(toks) and toks[j + 1][1] == '+') or (k > 0 and toks[k - 1][1] == '+')
                if dynamic or '{0}' in text:
                    continue
                sp = next((w for a, b, w in special if a <= pos < b), None)
                if sp:
                    add(text, sp)
                    continue
                # «Кто|Текст»
                if '|' in text and text.index('|') < 40 and '\n' not in text[:text.index('|')]:
                    who, body = text.split('|', 1)
                    add(body, who.strip())
                    continue
                # Поле = "..."
                if k >= 2 and toks[k - 1][1] == '=' and toks[k - 2][0] == 'id':
                    if toks[k - 2][1] in VOICE_ASSIGN:
                        add(text, '')
                    continue
                call, argi = (stack[-1] if stack else ('', 0))
                if call == 'Curio':
                    if argi == 3:
                        add(text, '')
                    continue
                if fn == 'Ep1Zhezkazgan.cs' and call == 'Add' and argi == 2:
                    add(text, 'Полевой дневник')
                    continue
                # тернарник внутри вызова: ищем ближайший вызов вверх по стеку
                if call == '' and len(stack) > 1:
                    call, argi = stack[-2]
                if call == 'Say':
                    # первый литерал — говорящий
                    if argi == 0:
                        continue
                    who = ''
                    # найти литерал-говорящего: первый str после '(' этого вызова
                    depth = 0
                    for q in range(k - 1, -1, -1):
                        tv = toks[q][1]
                        if toks[q][0] == 'op' and tv in ')}]':
                            depth += 1
                        elif toks[q][0] == 'op' and tv in '({[':
                            if depth == 0:
                                if q + 1 < len(toks) and toks[q + 1][0] == 'str':
                                    who = toks[q + 1][1]
                                break
                            depth -= 1
                    add(text, who)
                elif call in ('Caption', 'Decide', 'AskText', 'Play', 'Lines', 'Talk'):
                    if call in ('Decide', 'AskText', 'Caption') and argi != 0:
                        continue
                    if text.isupper() or not re.search('[а-яё]', text):
                        continue
                    add(text, '')
    return items


def load_kk():
    d = {}
    p = os.path.join(ROOT, 'Assets', 'Resources', 'Loc', 'kk.txt')
    for line in io.open(p, encoding='utf-8'):
        line = line.rstrip('\n')
        if not line or line[0] == '#' or '\t' not in line:
            continue
        ru, kk = line.split('\t', 1)
        d[ru.replace('\\n', '\n').strip()] = kk.replace('\\n', '\n').strip()
    return d


def key(lang, ru):
    return hashlib.md5((lang + '|' + ru).encode('utf-8')).hexdigest()[:16]


def speakable(t):
    t = t.replace('…', '... ').replace('«', '').replace('»', '').replace('\n', ' ')
    t = t.replace(' — ', ', ').replace('—', ', ').replace('→', ',').replace(' / ', ' ')
    t = re.sub(r'\s+', ' ', t).strip(' ,')
    return t


def jobs(langs):
    items = collect()
    kk = load_kk()
    res = []
    colleague_i = 0
    for ru, who in items.items():
        for lang in langs:
            table = KK if lang == 'kk' else RU
            if who == 'Коллега*':
                v = COLLEAGUE_VARIANTS[lang][colleague_i % 4]
                spoken_lang = lang
            else:
                v = table.get(who) or table.get('Коллега' if who else '')
                spoken_lang = v[3] if len(v) > 3 else lang
            if spoken_lang == 'kk':
                text = kk.get(ru)
                if not text:
                    continue
            else:
                text = ru
            res.append({'lang': lang, 'who': who, 'ru': ru, 'text': speakable(text), 'voice': v[0], 'rate': v[1], 'pitch': v[2],
                        'file': os.path.join(OUT, key(lang, ru) + '.mp3')})
        if who == 'Коллега*':
            colleague_i += 1
    return res


async def synth(job, sem, done):
    async with sem:
        if os.path.exists(job['file']) and os.path.getsize(job['file']) > 1000:
            done[0] += 1
            return
        # Сервис иногда стабильно отказывает на конкретном сочетании текста, темпа и высоты —
        # тогда со второй попытки чуть сдвигаем темп/высоту (на слух незаметно).
        r0 = int(job['rate'].rstrip('%'))
        p0 = int(job['pitch'].rstrip('Hz'))
        shifts = [(0, 0), (1, 0), (0, 1), (-1, -1), (2, 1), (1, -2)]
        for attempt in range(len(shifts)):
            try:
                tmp = job['file'] + '.part'
                dr, dp = shifts[attempt]
                c = edge_tts.Communicate(job['text'], job['voice'], rate='%+d%%' % (r0 + dr), pitch='%+dHz' % (p0 + dp))
                await c.save(tmp)
                os.replace(tmp, job['file'])
                break
            except Exception as e:  # сеть — повторяем
                if attempt == len(shifts) - 1:
                    print('FAIL', job['lang'], job['who'], job['ru'][:50], e, flush=True)
                await asyncio.sleep(2 + attempt * 3)
        done[0] += 1
        if done[0] % 20 == 0:
            print('done', done[0], flush=True)


async def main():
    args = [a for a in sys.argv[1:] if not a.startswith('--')]
    langs = args or ['kk', 'ru']
    js = jobs(langs)
    if '--list' in sys.argv:
        for j in js:
            print(j['lang'], '|', j['who'] or '(рассказчик)', '|', j['voice'], j['rate'], j['pitch'], '|', j['text'][:90])
        print(len(js), 'clips')
        return
    os.makedirs(OUT, exist_ok=True)
    sem = asyncio.Semaphore(6)
    done = [0]
    print('clips:', len(js), flush=True)
    await asyncio.gather(*(synth(j, sem, done) for j in js))
    # манифест для отладки
    json.dump([{k: j[k] for k in ('lang', 'who', 'ru', 'voice')} | {'file': os.path.basename(j['file'])} for j in js],
              io.open(os.path.join(ROOT, 'Temp', 'voice_manifest.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
    print('finished', done[0], flush=True)


if __name__ == '__main__':
    asyncio.run(main())
