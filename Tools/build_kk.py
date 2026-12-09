# Собирает Assets/Resources/Loc/kk.txt из переводов (Tools/kk_*.txt по номерам строк + kk_extra.txt «ru<TAB>kk»)
# и показывает, какие строки из кода ещё без перевода.
import io, json, os, re, subprocess, sys
root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
v1 = json.load(io.open(os.path.join(root, 'Temp', 'strings_v1.json'), encoding='utf-8'))
pairs = {}
for name in ('kk_1.txt', 'kk_2.txt', 'kk_3.txt'):
    for line in io.open(os.path.join(root, 'Tools', name), encoding='utf-8'):
        line = line.rstrip('\n')
        if not line.strip():
            continue
        idx, kk = line.split('\t', 1)
        ru = v1[int(idx)]['ru']
        pairs[ru.strip()] = kk.strip()
for name in sorted(os.listdir(os.path.join(root, 'Tools'))):
    if name.startswith('kk_extra') and name.endswith('.txt'):
        for line in io.open(os.path.join(root, 'Tools', name), encoding='utf-8'):
            line = line.rstrip('\n')
            if '\t' not in line:
                continue
            ru, kk = line.split('\t', 1)
            pairs[ru.replace('\\n', '\n').strip()] = kk.strip()
out = os.path.join(root, 'Assets', 'Resources', 'Loc')
os.makedirs(out, exist_ok=True)
with io.open(os.path.join(out, 'kk.txt'), 'w', encoding='utf-8', newline='\n') as f:
    f.write('# Қазақша аударма. Формат: орысша мәтін<TAB>қазақша мәтін. \\n — жаңа жол.\n')
    for ru, kk in pairs.items():
        f.write(ru.replace('\n', '\\n') + '\t' + kk.replace('\n', '\\n') + '\n')
print('pairs:', len(pairs))
# проверка покрытия по текущему коду
subprocess.run([sys.executable, os.path.join(root, 'Tools', 'extract_strings.py'), os.path.join(root, 'Assets', 'Scripts', 'Game'), os.path.join(root, 'Temp', 'strings.json')], check=True)
cur = json.load(io.open(os.path.join(root, 'Temp', 'strings.json'), encoding='utf-8'))
miss = [e for e in cur if e['ru'].strip() not in pairs and not e['dynamic']]
for e in miss:
    print('MISSING:', repr(e['ru'])[:120], e['refs'][0])
