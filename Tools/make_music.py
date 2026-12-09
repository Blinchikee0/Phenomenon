# Музыка игры. Одна тема («тема Сатпаева», дорийский лад от ре) проходит через всю игру:
# в меню её играет домбра, в степи — домбра и сыбызгы, в Москве — фортепиано в вальсе,
# в войну — медь над остинато струнных, в 1951-м — разбитые обрывки на кобызе,
# в финале — оркестр, хор и литавры в мажоре.
# Запуск: python Tools/make_music.py [menu steppe ...] → Assets/Resources/Music/*.ogg
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from audiolib import *  # noqa

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Music')

STEPPE_IR = ir(3.8, 3.2, 3500, 0.04, 6, 1.0, seed=101)
HALL_IR = ir(3.2, 2.6, 5000, 0.025, 8, 1.0, seed=102)
ROOM_IR = ir(1.6, 1.1, 4500, 0.012, 6, 0.9, seed=103)

# ---------- тема ----------
# (доля, длительность в долях, midi)
A = [(0, 1, 57), (1, .5, 62), (1.5, .5, 64), (2, 1, 65), (3, .5, 64), (3.5, .5, 62), (4, 1, 60), (5, 3, 62)]
B = [(0, 1, 65), (1, .5, 67), (1.5, .5, 69), (2, 1, 72), (3, .5, 71), (3.5, .5, 69), (4, 1, 67), (5, 3, 69)]
C = [(0, .5, 69), (.5, .5, 67), (1, 1, 65), (2, 1, 64), (3, 1, 65), (4, .5, 64), (4.5, .5, 62), (5, 1, 60), (6, 2, 62)]
A2 = [(0, 1, 57), (1, .5, 62), (1.5, .5, 64), (2, 1, 65), (3, .5, 67), (3.5, .5, 65), (4, 1, 64), (5, 3, 62)]


def shift(ph, beats, semis=0, mode=None):
    out = []
    for b, d, m in ph:
        m2 = m + semis
        if mode:
            m2 = mode(m2)
        out.append((b + beats, d, m2))
    return out


def major(m):  # дорийский → мажорный (ре-мажор): фа → фа-диез, до → до-диез
    pc = m % 12
    if pc == 5:
        return m + 1
    if pc == 0:
        return m + 1
    return m


def mixo(m):  # миксолидийский: только фа → фа-диез
    return m + 1 if m % 12 == 5 else m


def seq(*phrases, start=0):
    out, at = [], start
    for ph in phrases:
        out += shift(ph, at)
        at += 8
    return out


class Track:
    def __init__(self, beats, bpm, tail=5.0):
        self.bpm = bpm
        self.spb = 60.0 / bpm
        self.len = beats * self.spb
        self.buf = np.zeros((secs(self.len + tail), 2))

    def t(self, beat):
        return beat * self.spb

    def add(self, x, beat, p=0.0, gain=1.0):
        if x.ndim == 1:
            x = pan(x, p)
        mix_into(self.buf, x * gain, secs(self.t(beat)))

    def render(self, name, ir_=None, wet=0.3, peak_db=-2.0):
        y = self.buf
        if ir_ is not None:
            y = reverb(y, ir_, wet)
        y = loopify(y, self.len)
        y = hp(y, 30)
        save(os.path.join(OUT, name), y, peak_db, quality=6)
        print(name, '%.1fs' % self.len, flush=True)


# ---------- исполнители ----------
def dombra(tr, melody, drone_fn, beats, pattern='Dud', start=0, gain=1.0, rest_every=0, p=-0.15, bright=0.6):
    """Домбра: верхняя струна — мелодия, нижняя — бурдон; бой по шаблону в каждой доле.
    D — удар вниз по обеим струнам, u — вверх (мелодия), d — тихо вниз, . — пауза."""
    strokes_hi, strokes_lo = [], []
    sub = len(pattern)
    r = np.random.default_rng(int(start * 7 + beats))

    def mel_at(b):
        cur = None
        for mb, md, mm in melody:
            if mb <= b + 1e-6:
                cur = mm
        return cur

    for bi in range(beats):
        beat = start + bi
        for k, ch in enumerate(pattern):
            if ch == '.':
                continue
            b = beat + k / sub
            hum = r.normal(0, 0.006)
            m = mel_at(b)
            vel = {'D': 1.0, 'u': 0.55, 'd': 0.6}[ch] * (1.08 if k == 0 and bi % 2 == 0 else 1.0)
            vel *= r.uniform(0.88, 1.0)
            if m is not None:
                strokes_hi.append((tr.t(b) + hum + (0.008 if ch != 'u' else 0), m, vel))
            if ch in 'Dd':
                strokes_lo.append((tr.t(b) + hum, drone_fn(b), vel * 0.8))
    # отдельный удар на каждую новую ноту мелодии, если она не совпала с боем
    for st, ln, (pos, mm) in ():
        pass
    for strokes, pn in ((strokes_hi, p + 0.08), (strokes_lo, p - 0.08)):
        strokes.sort()
        for i, (t0, m, vel) in enumerate(strokes):
            t1 = strokes[i + 1][0] if i + 1 < len(strokes) else t0 + 2.5
            dur = min(2.5, max(0.05, t1 - t0 + 0.02))
            s = ks(mtof(m), dur + 0.02, 0.9965, bright * (0.7 + 0.3 * vel), 0.15 + 0.1 * r.random())
            s = s[:secs(dur)]
            s = fade(s, 0.0005, min(0.02, dur * 0.3)) * vel
            s = s + np.r_[nail(0.03, 0.06 * vel), np.zeros(max(0, len(s) - secs(0.03)))][:len(s)]
            mix_into(tr.buf, pan(dombra_body(s) * gain, pn), secs(t0))


def melody_notes(melody, spb, start_beat=0, octave=0, legato=1.0):
    """Ноты мелодии → список (время, midi) для смычковых/духовых."""
    return [((b - start_beat) * spb, m + 12 * octave) for b, d, m in melody]


def bowed_line(tr, melody, start, end, octave=0, p=0.1, gain=1.0, **kw):
    notes = [((b - start) * tr.spb, m + 12 * octave) for b, d, m in melody if start <= b < end]
    if not notes:
        return
    dur = (end - start) * tr.spb + 0.5
    y = bowed(notes, dur, **kw)
    tr.add(y, start, p, gain)


def flute_line(tr, melody, start, end, octave=0, p=0.2, gain=1.0):
    notes = [((b - start) * tr.spb, m + 12 * octave) for b, d, m in melody if start <= b < end]
    if not notes:
        return
    # паузы между фразами: тихие отрезки, где нот нет, сыбызгы не играет
    dur = (end - start) * tr.spb + 0.3
    y = flute(notes, dur)
    tr.add(y, start, p, gain)


def pad(tr, chords, start, beats_each, gain=1.0, octave=0, p=0.0, **kw):
    for i, ch in enumerate(chords):
        if ch is None:
            continue
        y = strings([m + 12 * octave for m in ch], beats_each * tr.spb + 1.5, **kw)
        tr.add(y, start + i * beats_each, p, gain)


# ---------- треки ----------
def menu():
    tr = Track(72, 84)
    mel = seq(A, B, C, A2, start=4) + seq(A, B, C, A2, start=36)
    drone = lambda b: 55 if (12 <= b < 20 or 44 <= b < 52) else 50
    dombra(tr, [(0, 4, 57)] + mel + [(68, 4, 57)], drone, 72, 'Dud', 0, 0.9)
    bowed_line(tr, mel, 36, 68, octave=-1, p=0.25, gain=0.35, rasp=0.12)
    pad(tr, [[38], [38], [43], [38]], 36, 8, gain=0.25, cutoff=900)
    tr.render('menu', STEPPE_IR, 0.32)


def steppe():
    tr = Track(96, 112)
    mel1 = [(b, d, mixo(m)) for b, d, m in seq(A, B, C, A2, start=8)]
    mel2 = [(b, d, mixo(m)) for b, d, m in seq(A, B, C, A2, start=56)]
    gallop = []
    for i in range(16):
        b = 40 + i
        gallop += [(b, .5, 62 if i % 4 < 2 else 64), (b + .5, .25, 66), (b + .75, .25, 69 if i % 2 else 67)]
    drone = lambda b: 55 if (16 <= b < 24 or 64 <= b < 72) else 50
    dombra(tr, [(0, 8, 57)] + mel1 + gallop + mel2 + [(88, 8, 57)], drone, 96, 'Duud', 0, 1.0, bright=0.75)
    flute_line(tr, mel2, 56, 88, octave=1, p=0.3, gain=0.42)
    bowed_line(tr, [(0, 96, 38)], 0, 96, octave=0, p=-0.3, gain=0.18, rasp=0.15, vib=3.0)
    tr.render('steppe', STEPPE_IR, 0.35)


def prologue():
    tr = Track(48, 62)
    mel = seq(A, B, C, A2, start=8)
    # левая рука: октавы баса по долям
    bass = {0: 38, 8: 38, 16: 41, 24: 45, 32: 43, 40: 38}
    for b in range(0, 48, 2):
        root = max(v for k, v in bass.items() if k <= b) if True else 38
        root = [v for k, v in sorted(bass.items()) if k <= b][-1]
        tr.add(piano(root, 3.5, 0.45), b, -0.2, 0.7)
        tr.add(piano(root + 7, 2.5, 0.3), b + 1, -0.1, 0.5)
    for b, d, m in mel:
        if b < 40:
            tr.add(piano(m + 12, max(1.5, d * tr.spb * 1.5), 0.55), b, 0.15, 0.9)
    pad(tr, [[50, 57, 62], [53, 57, 60], [50, 55, 58], [50, 57, 62]], 16, 8, gain=0.22, cutoff=1600)
    tr.render('prologue', HALL_IR, 0.38)


def moscow():
    tr = Track(96, 92)
    prog = ['Am', 'Am', 'Dm', 'E', 'Am', 'F', 'E', 'Am', 'Dm', 'Am', 'E', 'Am', 'F', 'Dm', 'E', 'Am'] * 2
    chords = {'Am': (45, [60, 64]), 'Dm': (38, [57, 62]), 'E': (40, [56, 62]), 'F': (41, [57, 60])}
    for bar, name in enumerate(prog):
        root, ch = chords[name]
        b = bar * 3
        tr.add(piano(root, 2.0, 0.55), b, -0.25, 0.8)
        for k in (1, 2):
            for m in ch:
                tr.add(piano(m, 0.6, 0.32), b + k, -0.1, 0.55)
    # мелодия: тема в ля-миноре, растянутая в вальс
    theme = [(0, 2, 64), (2, 1, 69), (3, 2, 71), (5, 1, 72), (6, 2, 71), (8, 1, 69), (9, 2, 67), (11, 1, 69), (12, 3, 69), (15, 3, 64),
             (18, 2, 72), (20, 1, 74), (21, 2, 76), (23, 1, 79), (24, 2, 77), (26, 1, 76), (27, 2, 74), (29, 1, 76), (30, 3, 76), (33, 3, 69),
             (36, 2, 76), (38, 1, 74), (39, 2, 72), (41, 1, 71), (42, 2, 72), (44, 1, 71), (45, 2, 69), (47, 1, 68), (48, 6, 69)]
    for b, d, m in theme:
        tr.add(piano(m, max(1.0, d * tr.spb * 1.4), 0.62), b, 0.15, 0.9)
    for b, d, m in theme:
        tr.add(piano(m + 12, max(1.0, d * tr.spb * 1.4), 0.5), b + 48, 0.2, 0.7)
    pad(tr, [[45, 52], [38, 45], [40, 47], [45, 52]] * 2, 48, 6, gain=0.25, cutoff=1200)
    # «часовой механизм»: высокие тихие ноты
    for bar in range(16, 32):
        tr.add(piano(88 if bar % 2 else 84, 0.4, 0.18), bar * 3 + 2, 0.5, 0.35)
    tr.render('moscow', ROOM_IR, 0.3)


def war():
    tr = Track(96, 108)
    ost = [38, 38, 38, 41, 38, 38, 36, 38]
    for bar in range(24):
        for k, m in enumerate(ost):
            if bar >= 20 and k > 3:
                continue
            m2 = m + (3 if 8 <= bar < 12 and m == 38 else 0)
            y = strings([m2, m2 + 12], 0.3, att=0.006, rel=0.12, cutoff=1800, voices=3)
            tr.add(y, bar * 4 + k * 0.5, -0.2, 1.1 if k == 0 else 0.8)
    for bar in range(4, 20):
        tr.add(timpani(38, 1.8, 1.0), bar * 4, 0.0, 0.8)
        tr.add(timpani(33, 1.6, 0.7), bar * 4 + 2, 0.0, 0.6)
    # медь: тема в миноре, медленно
    theme = [(b * 2, d * 2, m) for b, d, m in A] + [(16 + b * 2, d * 2, m) for b, d, m in A2]
    for b, d, m in theme:
        tr.add(brass([m, m - 12], d * tr.spb + 0.4, bright=0.55), 32 + b, 0.15, 0.55)
    pad(tr, [[50, 57, 62], [48, 55, 60], [46, 53, 58], [45, 52, 57]], 64, 4, gain=0.0)
    tr.add(choir([50, 57, 62], 8 * tr.spb + 2, vowel='o'), 64, 0.0, 0.5)
    tr.add(choir([46, 53, 58], 8 * tr.spb + 2, vowel='o'), 72, 0.0, 0.5)
    for bar in range(0, 24, 4):  # удар молота о металл
        n = secs(1.2)
        tt_ = np.arange(n) / SR
        hit = sum(np.sin(2 * np.pi * f * tt_) * np.exp(-tt_ * 5) * 0.2 for f in (523, 1243, 2170, 3020))
        tr.add(hit, bar * 4 + 3.5, 0.5, 0.3)
    tr.render('war', HALL_IR, 0.3)


def spring():
    tr = Track(72, 100)
    mel1 = [(b, d, major(m)) for b, d, m in seq(A, B, start=4)]
    mel2 = [(b, d, major(m)) for b, d, m in seq(A, B, C, A2, start=20)]
    drone = lambda b: 57 if (12 <= b < 20 or 28 <= b < 36 or 44 <= b < 52) else 50
    dombra(tr, [(0, 4, 57)] + mel1 + mel2 + [(52, 20, 57)], drone, 72, 'Dud', 0, 0.85, bright=0.8)
    flute_line(tr, mel2, 20, 52, octave=1, p=0.3, gain=0.4)
    pad(tr, [[50, 54, 57], [55, 59, 62], [57, 61, 64], [50, 54, 57]] * 2, 20, 4, gain=0.22, cutoff=2400)
    # пиццикато баса
    for b in range(20, 68, 1):
        root = 38 if (b // 4) % 4 in (0, 3) else (43 if (b // 4) % 4 == 1 else 45)
        tr.add(ks(mtof(root), 0.5, 0.99, 0.3) * 0.5, b, -0.3, 0.5)
    tr.render('spring', STEPPE_IR, 0.3)


def blow():
    tr = Track(48, 60)
    tr.add(strings([26, 33], 48 * tr.spb + 2, att=4, rel=4, cutoff=500, voices=4), 0, 0, 0.7)
    for b in (0, 16, 32):
        tr.add(strings([50, 51, 57], 10 * tr.spb, att=3, rel=3, cutoff=1400), b + 4, 0.1, 0.35)
    frag = [(2, 81), (6, 86), (9, 88), (12, 89), (22, 88), (25, 86), (30, 84), (34, 86), (42, 81)]
    for b, m in frag:
        tr.add(piano(m, 3.5, 0.35), b, 0.35, 0.5)
    k = [(0.0, 50), (2.0, 53), (3.5, 52), (6.0, 50), (9.0, 49), (11.0, 50)]
    tr.add(bowed(k, 14 * tr.spb, vib=4.0, depth=0.012, rasp=0.09), 18, -0.25, 0.4)
    for b in (8, 9, 24, 25, 40, 41):
        tr.add(thump(46, 0.5, 20, 0.1), b, 0.0, 0.6)
        tr.add(thump(42, 0.5, 18, 0.09), b + 0.3, 0.0, 0.45)
    tr.render('blow', HALL_IR, 0.4)


def finale():
    tr = Track(80, 80)
    # 1. домбра одна
    mel = seq(A, B, start=0)
    dombra(tr, mel, lambda b: 55 if 8 <= b < 16 else 50, 16, 'Dud', 0, 0.8)
    # 2. кобыз + струнные
    mel2 = seq(C, A2, start=16)
    dombra(tr, mel2, lambda b: 50, 16, 'D.u', 16, 0.55)
    bowed_line(tr, mel2, 16, 32, octave=0, p=0.2, gain=0.45, rasp=0.1)
    pad(tr, [[38, 50, 57], [41, 53, 60], [43, 50, 58], [45, 52, 57]], 16, 4, gain=0.28, cutoff=1500)
    # 3. оркестр в мажоре
    big = [(b, d, major(m)) for b, d, m in seq(A, B, C, A2, start=32)]
    for b, d, m in big:
        tr.add(brass([m, m - 12], d * tr.spb + 0.35, bright=0.75), b, 0.1, 0.5)
    chords = [[50, 54, 57, 62], [55, 59, 62, 67], [57, 61, 64, 69], [50, 54, 57, 62],
              [53, 57, 60, 65], [55, 59, 62, 67], [57, 61, 64, 69], [50, 54, 57, 62]]
    pad(tr, chords, 32, 4, gain=0.42, cutoff=3000)
    tr.add(choir([50, 57, 62, 66], 16 * tr.spb + 2, vowel='a'), 48, 0.0, 0.5)
    dombra(tr, big, lambda b: 50, 32, 'Dud', 32, 0.5, bright=0.8)
    for b in (32, 40, 48, 56, 62, 63):
        tr.add(timpani(38, 2.0, 1.0), b, 0.0, 0.8)
    for b in range(60, 64):
        for s in range(4):
            tr.add(timpani(33, 0.6, 0.5), b + s / 4, 0, 0.4)
    # 4. разрешение
    tr.add(brass([50, 57, 62, 66], 8 * tr.spb, att=0.5, rel=2.5, bright=0.6), 64, 0, 0.5)
    tr.add(choir([50, 57, 62, 66, 69], 12 * tr.spb, att=0.6, rel=4, vowel='a'), 64, 0, 0.5)
    tr.add(timpani(38, 3.0, 1.2), 64, 0, 0.9)
    dombra(tr, [(70, 10, 57)], lambda b: 50, 10, 'D..', 70, 0.6)
    tr.render('finale', HALL_IR, 0.33)


def triumph():
    """Оркестровая кульминация финала: тема в мажоре, хор, литавры (играет в момент избрания)."""
    tr = Track(52, 80)
    for s in range(8):
        tr.add(timpani(38, 0.6, 0.3 + s * 0.08), s / 4, 0, 0.5)
    big = [(b, d, major(m)) for b, d, m in seq(A, B, C, A2, start=4)]
    for b, d, m in big:
        tr.add(brass([m, m - 12], d * tr.spb + 0.35, bright=0.8), b, 0.1, 0.55)
    chords = [[50, 54, 57, 62], [55, 59, 62, 67], [57, 61, 64, 69], [50, 54, 57, 62],
              [53, 57, 60, 65], [55, 59, 62, 67], [57, 61, 64, 69], [50, 54, 57, 62]]
    pad(tr, chords, 4, 4, gain=0.45, cutoff=3200)
    tr.add(choir([50, 57, 62, 66], 16 * tr.spb + 2, vowel='a'), 20, 0.0, 0.5)
    dombra(tr, big, lambda b: 50, 32, 'Dud', 4, 0.45, bright=0.8)
    for b in (4, 12, 20, 28, 34, 35):
        tr.add(timpani(38, 2.0, 1.0), b, 0.0, 0.8)
    for b in range(32, 36):
        for s in range(4):
            tr.add(timpani(33, 0.6, 0.5), b + s / 4, 0, 0.4)
    tr.add(brass([50, 57, 62, 66], 10 * tr.spb, att=0.5, rel=3.0, bright=0.6), 36, 0, 0.5)
    tr.add(choir([50, 57, 62, 66, 69], 14 * tr.spb, att=0.6, rel=4, vowel='a'), 36, 0, 0.5)
    tr.add(timpani(38, 3.0, 1.2), 36, 0, 0.9)
    pad(tr, [[38, 50, 57, 62]], 36, 14, gain=0.35, cutoff=2000, rel=4)
    tr.render('triumph', HALL_IR, 0.33)


def main():
    which = sys.argv[1:] or ['menu', 'steppe', 'prologue', 'moscow', 'war', 'spring', 'blow', 'finale', 'triumph']
    for w in which:
        globals()[w]()


if __name__ == '__main__':
    main()
