# Звуковые эффекты: шаги по разным поверхностям, интерфейс, бумага, штамп, ветер, дождь, птицы,
# паровоз, трамвай, клаксон, пишущая машинка, телефон, двери, рудник, аплодисменты, сердцебиение…
# У многих звуков несколько вариантов (name_1..N) — игра берёт каждый раз другой.
# Запуск: python Tools/make_sfx.py  → Assets/Resources/Audio/*.ogg
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from audiolib import *  # noqa

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Audio')
ROOM = ir(0.6, 0.35, 6000, 0.004, 5, 0.8, seed=11)
HALL = ir(2.6, 2.2, 4000, 0.02, 8, 1.0, seed=12)
OUTDOOR = ir(1.2, 0.6, 3000, 0.03, 2, 1.0, seed=13)


def S(name, x, peak_db=-3.0):
    save(os.path.join(OUT, name), x, peak_db)
    print(name, flush=True)


def grains(dur, rate, lo, hi, tau=0.002, amp_jit=0.7, seed=None):
    r = np.random.default_rng(seed)
    n = secs(dur)
    y = np.zeros(n)
    t = 0.0
    while t < dur:
        t += r.exponential(1.0 / rate)
        i = secs(t)
        if i >= n:
            break
        m = secs(tau * 6)
        g = r.standard_normal(m) * decay(m, tau) * (1 - amp_jit + amp_jit * r.random())
        k = min(m, n - i)
        y[i:i + k] += g[:k]
    return bp(y, lo, hi)


# ---------------- шаги ----------------
def footsteps():
    for v in range(1, 9):  # сухая степная земля, гравий
        r = np.random.default_rng(100 + v)
        n = secs(0.26)
        heel = lp(noise(n), 700) * decay(n, 0.025) * 0.8
        crunch = grains(0.26, 900, 900, 5000, 0.0015, seed=200 + v) * np.clip(1 - np.arange(n) / n * 1.6, 0, 1) * 0.55
        roll = np.zeros(n)
        d = secs(r.uniform(0.05, 0.09))
        roll[d:] = (grains(0.26, 500, 700, 3500, 0.002, seed=300 + v) * decay(n, 0.05))[:n - d] * 0.4
        x = heel + crunch + roll
        S('step_dirt_%d' % v, reverb(fade(x, 0.001, 0.03), OUTDOOR, 0.12))
    for v in range(1, 7):  # трава, ковыль
        n = secs(0.32)
        sw = bp(noise(n), 1800, 8000) * adsr(n, 0.03, 0.08, 0.4, 0.15) * 0.5
        heel = lp(noise(n), 400) * decay(n, 0.03) * 0.6
        x = sw + heel + grains(0.32, 300, 1500, 6000, 0.001, seed=400 + v) * 0.2
        S('step_grass_%d' % v, fade(x, 0.002, 0.04))
    for v in range(1, 7):  # снег (Москва)
        n = secs(0.34)
        c = grains(0.34, 2600, 700, 4200, 0.0008, seed=500 + v)
        env = adsr(n, 0.02, 0.06, 0.6, 0.18)
        x = c * env + lp(noise(n), 300) * decay(n, 0.04) * 0.5
        S('step_snow_%d' % v, fade(x, 0.002, 0.04))
    for v in range(1, 9):  # деревянный пол / паркет
        r = np.random.default_rng(600 + v)
        n = secs(0.35)
        f0 = r.uniform(95, 150)
        body = thump(f0, 0.35, 60, 0.05) * 0.7 + thump(f0 * 2.7, 0.35, 0, 0.02) * 0.25
        click = bp(noise(n), 2000, 6000) * decay(n, 0.003) * 0.4
        x = body + click
        if r.random() < 0.35:  # скрип половицы
            m = secs(0.18)
            tt_ = np.arange(m) / SR
            fr = r.uniform(500, 900) * (1 + 0.2 * np.sin(2 * np.pi * 7 * tt_))
            cr = np.sign(np.sin(2 * np.pi * np.cumsum(fr) / SR)) * adsr(m, 0.03, 0.05, 0.6, 0.06) * 0.05
            cr = bp(cr, 400, 3000)
            st = secs(0.05)
            x[st:st + m] += cr[:len(x) - st]
        S('step_wood_%d' % v, reverb(fade(x, 0.001, 0.03), ROOM, 0.25))
    for v in range(1, 7):  # камень/кафель коридора
        n = secs(0.3)
        x = bp(noise(n), 1200, 7000) * decay(n, 0.008) * 0.8 + thump(180, 0.3, 80, 0.02) * 0.4
        S('step_stone_%d' % v, reverb(fade(x, 0.001, 0.03), HALL, 0.22))


# ---------------- интерфейс ----------------
def ui():
    # мягкий деревянный щелчок
    n = secs(0.12)
    x = thump(900, 0.12, 300, 0.008) * 0.5 + bp(noise(n), 2500, 8000) * decay(n, 0.002) * 0.3
    S('click', reverb(x, ROOM, 0.15), -6)
    n = secs(0.08)
    S('ui_hover', bp(noise(n), 3000, 9000) * decay(n, 0.004) * 0.3 + thump(1800, 0.08, 200, 0.004) * 0.2, -14)
    # «плюс» — две ноты домбры вверх, «минус» — вниз
    imp = ir(1.4, 1.0, 5000, 0.01, 4, 1.0, seed=21)
    for name, ns in (('ui_up', (62, 69)), ('ui_down', (62, 56))):
        y = np.zeros(secs(1.3))
        for k, m in enumerate(ns):
            p = dombra_body(ks(mtof(m), 1.1, 0.994, 0.7))
            mix_into(y, p * (0.8 if k == 0 else 1.0), secs(k * 0.11))
        S(name, reverb(fade(y), imp, 0.3), -8)
    # открытие окна решения — короткий тёплый аккорд
    y = np.zeros(secs(1.8))
    for k, m in enumerate((50, 57, 62, 65)):
        mix_into(y, dombra_body(ks(mtof(m), 1.6, 0.995, 0.5)) * 0.6, secs(k * 0.03))
    S('bell', reverb(fade(y), imp, 0.35), -6)
    # штамп: тяжёлая резиновая печать по бумаге на столе
    n = secs(0.9)
    x = thump(70, 0.9, 50, 0.12) * 1.0 + thump(160, 0.9, 30, 0.05) * 0.5
    x += lp(noise(n), 2500) * decay(n, 0.01) * 0.6
    x += bp(noise(n), 300, 1200) * decay(n, 0.04) * 0.3
    S('thud', reverb(fade(x, 0.0005, 0.1), ROOM, 0.35), -1)
    # бумага: шелест, переворот, бросок
    for v in range(1, 7):
        r = np.random.default_rng(700 + v)
        d = r.uniform(0.25, 0.55)
        n = secs(d)
        env = smooth_rand(n, 30, 0, 1, seed=800 + v) ** 2 * adsr(n, 0.03, 0.1, 0.8, 0.1)
        x = bp(noise(n), 1500, 9000) * env * 0.6 + grains(d, 400, 2000, 8000, 0.001, seed=900 + v) * env * 0.4
        S('paper_%d' % v, reverb(fade(x), ROOM, 0.2), -6)
    n = secs(0.6)
    sweep = np.linspace(0, 1, n)
    x = bp(noise(n), 800, 7000) * np.sin(np.pi * sweep) ** 2 * 0.6 + thump(200, 0.6, 0, 0.03) * 0.1
    S('page_turn', reverb(x, ROOM, 0.2), -6)
    # открытие дневника — кожа и бумага
    n = secs(0.8)
    x = lp(noise(n), 1200) * adsr(n, 0.05, 0.2, 0.3, 0.3) * 0.5 + bp(noise(n), 2000, 7000) * decay(n, 0.2) * 0.3 + thump(110, 0.8, 30, 0.06) * 0.4
    S('book', reverb(x, ROOM, 0.25), -6)
    # «вжух» титра
    n = secs(1.4)
    tt_ = np.linspace(0, 1, n)
    x = tvlp(noise(n, 'pink'), 300 + 5000 * np.sin(np.pi * tt_) ** 2) * np.sin(np.pi * tt_) ** 1.5
    S('whoosh', reverb(x, HALL, 0.3), -8)


# ---------------- атмосферы (петли) ----------------
def ambience():
    # степной ветер: шум + порывы + свист в траве, стерео
    d = 24.0
    n = secs(d)
    base = noise(n + secs(2), 'pink')
    gust = smooth_rand(n + secs(2), 0.35, 0.25, 1.0, seed=31)
    cut = 250 + 1400 * gust
    w = tvlp(base, cut, 400) * (0.4 + 0.6 * gust)
    whistle = np.zeros_like(w)
    for fc, s in ((620, 32), (930, 33), (1480, 34)):
        g = smooth_rand(len(w), 0.5, 0, 1, seed=s) ** 3
        b, a = signal.iirpeak(fc, 30, fs=SR)
        whistle += signal.lfilter(b, a, base) * g * 0.25
    grass = bp(noise(len(w)), 3000, 9000) * smooth_rand(len(w), 0.8, 0, 1, seed=35) ** 2 * 0.12
    L = w + whistle + grass
    R = np.roll(w, secs(0.37)) + np.roll(whistle, secs(0.6)) + np.roll(grass, secs(0.2))
    S('wind', loopify(np.stack([L, R], 1), d), -6)
    # дождь: шорох + капли + стук по жести/стеклу
    d = 16.0
    n = secs(d + 1)
    bed = bp(noise(n, 'pink'), 600, 9000) * 0.5
    drops = grains(d + 1, 140, 1500, 7000, 0.0015, seed=41) * 0.7
    heavy = np.zeros(n)
    r = np.random.default_rng(42)
    for _ in range(int(d * 5)):
        i = secs(r.uniform(0, d))
        m = secs(0.12)
        f = r.uniform(1800, 4200)
        tt_ = np.arange(m) / SR
        drip = np.sin(2 * np.pi * f * (1 + 0.6 * np.exp(-tt_ * 60)) * tt_) * np.exp(-tt_ * 45) * r.uniform(0.05, 0.2)
        heavy[i:i + m] += drip[:n - i]
    x = np.stack([bed + drops + heavy, np.roll(bed, 3000) + np.roll(drops, 7000) + np.roll(heavy, 11000)], 1)
    S('rain', loopify(reverb(x, ROOM, 0.25), d), -6)
    # комната: тихий воздух + далёкий город
    d = 12.0
    n = secs(d + 1)
    air = lp(noise(n, 'brown'), 300) * 0.4 + lp(noise(n, 'pink'), 2000) * 0.05
    hum = np.sin(2 * np.pi * 50 * np.arange(n) / SR) * 0.015 + np.sin(2 * np.pi * 100 * np.arange(n) / SR) * 0.008
    x = np.stack([air + hum, np.roll(air, 5000) + hum], 1)
    S('room', loopify(x, d), -14)
    # часы с маятником
    d = 8.0
    y = np.zeros(secs(d + 1))
    for k in range(int(d * 2)):
        n = secs(0.06)
        f = 2500 if k % 2 == 0 else 2150
        tick = bp(noise(n), f * 0.7, f * 1.3) * decay(n, 0.004) + thump(f, 0.06, 0, 0.003) * 0.4
        mix_into(y, tick * 0.5, k * 0.5)
    S('clock', loopify(reverb(y, ROOM, 0.4), d), -12)
    # костёр
    d = 10.0
    n = secs(d + 1)
    roar = lp(noise(n, 'brown'), 500) * 0.4 * (0.7 + 0.3 * smooth_rand(n, 2, 0, 1, seed=51))
    crackle = grains(d + 1, 25, 1200, 9000, 0.0007, 0.9, seed=52) * 1.4
    pops = grains(d + 1, 3, 300, 4000, 0.004, 0.9, seed=53) * 1.0
    x = roar + crackle + pops
    S('fire', loopify(np.stack([x, np.roll(x, 900)], 1), d), -6)
    # сверчки (вечерняя степь)
    d = 10.0
    n = secs(d + 1)
    tt_ = np.arange(n) / SR
    y = np.zeros((n, 2))
    for c in range(5):
        r = np.random.default_rng(60 + c)
        f = r.uniform(4200, 5200)
        rate = r.uniform(14, 22)
        chirp = (np.sin(2 * np.pi * rate * tt_ + c) > 0.6).astype(float)
        burst = (np.sin(2 * np.pi * r.uniform(0.4, 0.8) * tt_ + c * 2) > -0.2).astype(float)
        s = np.sin(2 * np.pi * f * tt_) * lp(chirp * burst, 400) * 0.2
        y += pan(s, r.uniform(-0.8, 0.8))
    S('crickets', loopify(reverb(y, OUTDOOR, 0.3), d), -12)
    # гул голосов в зале
    d = 14.0
    n = secs(d + 1)
    babble = np.zeros(n)
    for v in range(24):
        r = np.random.default_rng(70 + v)
        tt_ = np.arange(n) / SR
        f0 = r.uniform(95, 230)
        f = f0 * (1 + 0.15 * smooth_rand(n, 3, -1, 1, seed=170 + v))
        src = saw(f)
        syl = smooth_rand(n, r.uniform(4, 7), 0, 1, seed=270 + v) ** 2
        talk = (smooth_rand(n, 0.3, 0, 1, seed=370 + v) > 0.45).astype(float)
        talk = lp(talk, 3)
        out = np.zeros(n)
        for fc in (r.uniform(400, 800), r.uniform(1000, 1800)):
            b, a = signal.iirpeak(fc, 4, fs=SR)
            out += signal.lfilter(b, a, src)
        babble += out * syl * talk
    babble = lp(babble, 3000)
    x = np.stack([babble, np.roll(babble, 4100)], 1)
    S('crowd', loopify(reverb(x, HALL, 0.6), d), -10)
    # шум улицы Москвы: далёкие голоса, колёса, ветер
    d = 16.0
    n = secs(d + 1)
    traffic = lp(noise(n, 'brown'), 400) * (0.5 + 0.5 * smooth_rand(n, 0.3, 0, 1, seed=81))
    x = np.stack([traffic, np.roll(traffic, 7000)], 1)
    S('city', loopify(reverb(x, OUTDOOR, 0.4), d), -12)
    # радиопомехи репродуктора
    d = 6.0
    n = secs(d + 1)
    st = bp(noise(n), 800, 4000) * (0.4 + 0.6 * smooth_rand(n, 8, 0, 1, seed=91)) * 0.3
    st += np.sin(2 * np.pi * 50 * np.arange(n) / SR) * 0.05
    S('radio', loopify(st, d), -14)


# ---------------- степь ----------------
def steppe():
    # жаворонок: быстрые трели и свисты
    for v in range(1, 7):
        r = np.random.default_rng(1000 + v)
        d = r.uniform(1.6, 3.2)
        y = np.zeros(secs(d + 0.5))
        t = 0.0
        while t < d:
            m = secs(r.uniform(0.03, 0.11))
            tt_ = np.arange(m) / SR
            f0 = r.uniform(2600, 5200)
            sweep = r.uniform(-1800, 2200)
            fm = r.uniform(30, 90)
            f = f0 + sweep * tt_ / tt_[-1] + 300 * np.sin(2 * np.pi * fm * tt_)
            note = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.sin(np.pi * tt_ / tt_[-1]) ** 2
            mix_into(y, note * r.uniform(0.4, 1.0), secs(t))
            t += m / SR + r.uniform(0.005, 0.06)
        S('lark_%d' % v, reverb(fade(y), OUTDOOR, 0.35), -10)
    # хищная птица (беркут/коршун) — протяжный крик
    for v in range(1, 3):
        r = np.random.default_rng(1100 + v)
        d = 1.3
        n = secs(d)
        tt_ = np.arange(n) / SR
        f = 2200 + 700 * np.sin(np.pi * tt_ / d) - 900 * tt_ / d
        y = np.sin(2 * np.pi * np.cumsum(f) / SR) + 0.3 * np.sin(4 * np.pi * np.cumsum(f) / SR)
        y = y * adsr(n, 0.05, 0.3, 0.6, 0.5) * (1 + 0.3 * np.sin(2 * np.pi * 28 * tt_))
        S('hawk_%d' % v, reverb(y * 0.5, OUTDOOR, 0.6), -14)
    # овцы вдалеке
    for v in range(1, 4):
        r = np.random.default_rng(1200 + v)
        d = r.uniform(0.7, 1.1)
        n = secs(d)
        tt_ = np.arange(n) / SR
        f0 = r.uniform(280, 420)
        f = f0 * (1 + 0.04 * np.sin(2 * np.pi * r.uniform(18, 26) * tt_)) * (1 - 0.08 * tt_ / d)
        src = saw(f)
        out = np.zeros(n)
        for fc, g in ((700, 1.0), (1300, 0.6), (2500, 0.3)):
            b, a = signal.iirpeak(fc, 5, fs=SR)
            out += g * signal.lfilter(b, a, src)
        out *= adsr(n, 0.04, 0.1, 0.8, 0.25)
        S('sheep_%d' % v, reverb(lp(out, 3000) * 0.5, OUTDOOR, 0.5), -16)
    # лошадь: фырканье
    for v in range(1, 3):
        n = secs(0.7)
        tt_ = np.arange(n) / SR
        trill = (1 + np.sin(2 * np.pi * 34 * tt_)) * 0.5
        y = bp(noise(n), 300, 2500) * trill * adsr(n, 0.02, 0.2, 0.5, 0.3)
        S('horse_%d' % v, reverb(y, OUTDOOR, 0.3), -12)
    # перекати-поле / сухая трава шуршит
    n = secs(2.5)
    y = grains(2.5, 180, 1500, 7000, 0.001, seed=1301) * smooth_rand(n, 3, 0.2, 1, seed=1302)
    S('tumble', fade(y, 0.2, 0.4), -12)


# ---------------- Москва ----------------
def moscow():
    # трамвайный звонок «дзинь-дзинь»
    y = np.zeros(secs(1.6))
    for k in range(2):
        n = secs(1.2)
        tt_ = np.arange(n) / SR
        b = sum(a * np.sin(2 * np.pi * f * tt_) * np.exp(-tt_ * dcy) for f, a, dcy in ((1870, 1, 3), (2950, 0.5, 4), (4620, 0.3, 6), (5300, 0.2, 8)))
        mix_into(y, b * 0.6, k * 0.22)
    S('tram_bell', reverb(y, OUTDOOR, 0.4), -6)
    # трамвай: гул мотора + стук колёс
    d = 6.0
    n = secs(d)
    tt_ = np.arange(n) / SR
    motor = np.sin(2 * np.pi * 110 * tt_) * 0.2 + saw(np.full(n, 55.0)) * 0.05
    clack = np.zeros(n)
    for k in range(8):
        mix_into(clack, thump(300, 0.15, 100, 0.02) * 0.5, 0.3 + k * 0.7)
        mix_into(clack, thump(280, 0.15, 100, 0.02) * 0.4, 0.42 + k * 0.7)
    y = lp(motor, 1200) + clack + bp(noise(n), 200, 1500) * 0.08
    S('tram', reverb(fade(y * adsr(n, 1.5, 0.5, 1.0, 2.0)), OUTDOOR, 0.3), -6)
    # клаксон автомобиля 1930-х
    n = secs(1.1)
    tt_ = np.arange(n) / SR
    f = 180 + 260 * np.clip(tt_ * 3, 0, 1) - 80 * np.clip((tt_ - 0.6) * 3, 0, 1)
    y = soft_clip(saw(f) * 1.5, 2.0)
    y = peak(lp(y, 2500), 900, 3, 1.0) * adsr(n, 0.02, 0.1, 0.9, 0.2)
    S('klaxon', reverb(y * 0.4, OUTDOOR, 0.4), -8)
    # ворона
    for v in range(1, 4):
        r = np.random.default_rng(1400 + v)
        y = np.zeros(secs(1.6))
        for k in range(r.integers(2, 4)):
            n = secs(0.3)
            tt_ = np.arange(n) / SR
            f = r.uniform(900, 1200) * (1 - 0.25 * tt_ / 0.3)
            src = soft_clip(saw(f) + 0.5 * noise(n), 2)
            b, a = signal.iirpeak(1400, 3, fs=SR)
            caw = signal.lfilter(b, a, src) * adsr(n, 0.02, 0.05, 0.8, 0.12)
            mix_into(y, caw * 0.5, k * 0.38)
        S('crow_%d' % v, reverb(y, OUTDOOR, 0.5), -12)
    # пишущая машинка: петля
    d = 8.0
    r = np.random.default_rng(1500)
    y = np.zeros(secs(d + 1))
    t = 0.1
    while t < d - 0.5:
        n = secs(0.05)
        f = r.uniform(1800, 3200)
        key = bp(noise(n), f * 0.6, f * 1.4) * decay(n, 0.006) + thump(r.uniform(140, 220), 0.05, 50, 0.01) * 0.6
        mix_into(y, key * r.uniform(0.5, 1.0), t)
        t += r.choice([0.09, 0.12, 0.14, 0.2, 0.35, 0.6], p=[0.25, 0.25, 0.2, 0.15, 0.1, 0.05])
        if r.random() < 0.015:  # звонок каретки
            n = secs(0.8)
            tt_ = np.arange(n) / SR
            mix_into(y, np.sin(2 * np.pi * 3100 * tt_) * np.exp(-tt_ * 6) * 0.3, t)
            t += 0.6
    S('typewriter', loopify(reverb(y, ROOM, 0.3), d), -8)
    # телефонный звонок (электромеханический)
    d = 2.2
    n = secs(d)
    tt_ = np.arange(n) / SR
    hammer = (np.sin(2 * np.pi * 22 * tt_) > 0).astype(float)
    hits = np.diff(np.r_[0, hammer]) > 0
    y = np.zeros(n)
    for i in np.nonzero(hits)[0]:
        m = secs(0.25)
        t2 = np.arange(m) / SR
        bell = np.sin(2 * np.pi * 1300 * t2) + 0.6 * np.sin(2 * np.pi * 3400 * t2) + 0.3 * np.sin(2 * np.pi * 5200 * t2)
        y[i:i + m] += (bell * np.exp(-t2 * 25))[:n - i]
    y *= np.r_[np.ones(secs(1.6)), np.linspace(1, 0, n - secs(1.6))]
    S('phone', reverb(y * 0.2, ROOM, 0.3), -6)
    # дверь: скрип, щеколда, хлопок
    for v in range(1, 3):
        r = np.random.default_rng(1600 + v)
        n = secs(1.2)
        tt_ = np.arange(n) / SR
        f = r.uniform(350, 600) * (1 + 0.5 * smooth_rand(n, 3, 0, 1, seed=1700 + v))
        stick = (smooth_rand(n, 40, 0, 1, seed=1800 + v) > 0.5).astype(float)
        cr = saw(f) * lp(stick, 200) * adsr(n, 0.1, 0.2, 0.5, 0.3)
        cr = peak(bp(cr, 300, 3000), 900, 6, 2) * 0.15
        latch = np.zeros(n)
        mix_into(latch, bp(noise(secs(0.04)), 2000, 6000) * decay(secs(0.04), 0.004), 0.02)
        S('door_open_%d' % v, reverb(cr + latch, ROOM, 0.3), -6)
    n = secs(0.8)
    y = thump(80, 0.8, 30, 0.1) + lp(noise(n), 1500) * decay(n, 0.02) * 0.5
    mix_into(y, bp(noise(secs(0.05)), 2000, 6000) * decay(secs(0.05), 0.005) * 0.5, 0.03)
    S('door_close', reverb(y, ROOM, 0.35), -3)


# ---------------- рудник, транспорт ----------------
def industry():
    # паровозный гудок: три тона, пар, подъём высоты
    d = 2.6
    n = secs(d)
    tt_ = np.arange(n) / SR
    env = adsr(n, 0.15, 0.2, 0.9, 0.5)
    bend = 1 - 0.05 * np.exp(-tt_ * 6)
    y = np.zeros(n)
    for f in (466, 587, 698):
        ph = 2 * np.pi * np.cumsum(f * bend * (1 + 0.002 * np.sin(2 * np.pi * 6 * tt_))) / SR
        y += np.sin(ph) + 0.4 * np.sin(2 * ph) + 0.2 * np.sin(3 * ph)
    y += bp(noise(n), 1500, 6000) * 0.5
    S('whistle', reverb(y * env * 0.3, HALL, 0.5), -4)
    # паровоз: пыхтение + стук колёс (петля)
    d = 8.0
    n = secs(d + 1)
    y = np.zeros(n)
    beat = 60 / 160
    k = 0
    t = 0.0
    while t < d:
        m = secs(0.35)
        chuff = bp(noise(m), 200, 3000) * decay(m, 0.08) * (1.0 if k % 2 == 0 else 0.7)
        mix_into(y, chuff, t)
        if k % 4 == 0:
            mix_into(y, thump(220, 0.2, 80, 0.02) * 0.5, t + 0.05)
            mix_into(y, thump(240, 0.2, 80, 0.02) * 0.4, t + 0.17)
        t += beat
        k += 1
    y += lp(noise(n, 'brown'), 200) * 0.3
    S('train', loopify(reverb(y, OUTDOOR, 0.3), d), -6)
    # мотор полуторки (ГАЗ-АА): петля на холостых, скорость меняется pitch'ем
    d = 4.0
    n = secs(d + 1)
    tt_ = np.arange(n) / SR
    fire = 34.0 * (1 + 0.02 * np.sin(2 * np.pi * 0.7 * tt_))
    ph = np.cumsum(fire) / SR
    pulses = np.maximum(0, np.sin(2 * np.pi * ph)) ** 6
    pulses *= 1 + 0.2 * np.sin(2 * np.pi * ph / 4)
    y = lp(pulses, 900) * 1.0 + lp(noise(n, 'brown'), 300) * 0.2
    y += bp(noise(n), 1500, 4000) * pulses * 0.12  # клапаны
    rattle = grains(d + 1, 40, 800, 3000, 0.002, seed=1900) * 0.2
    y = soft_clip(y + rattle, 1.5)
    S('engine', loopify(y, d), -4)
    # дрель/бур (мотор + скрежет), петля
    d = 4.0
    n = secs(d + 1)
    tt_ = np.arange(n) / SR
    mot = saw(np.full(n, 74.0)) * 0.3 + np.sin(2 * np.pi * 148 * tt_) * 0.2
    grind = bp(noise(n), 600, 3500) * (0.5 + 0.5 * smooth_rand(n, 6, 0, 1, seed=2001)) * 0.4
    gear = np.sign(np.sin(2 * np.pi * 37 * tt_)) * 0.05
    S('hum', loopify(lp(mot, 1500) + grind + gear, d), -6)
    # кирка о камень
    for v in range(1, 6):
        r = np.random.default_rng(2100 + v)
        n = secs(0.7)
        tt_ = np.arange(n) / SR
        ring = sum(np.sin(2 * np.pi * f * tt_) * np.exp(-tt_ * r.uniform(10, 20)) * a for f, a in ((r.uniform(1800, 2600), 0.5), (r.uniform(3500, 4800), 0.3)))
        x = bp(noise(n), 500, 6000) * decay(n, 0.01) + ring * 0.4 + grains(0.7, 200, 1000, 5000, 0.002, seed=2200 + v) * decay(n, 0.1) * 0.5
        S('pick_%d' % v, reverb(x, HALL, 0.35), -6)
    # металлический лязг
    for v in range(1, 5):
        r = np.random.default_rng(2300 + v)
        n = secs(1.4)
        tt_ = np.arange(n) / SR
        x = sum(np.sin(2 * np.pi * f * tt_) * np.exp(-tt_ * r.uniform(3, 8)) * r.uniform(0.2, 0.6) for f in r.uniform(300, 3500, 7))
        x += bp(noise(n), 1000, 6000) * decay(n, 0.008)
        S('clank_%d' % v, reverb(x * 0.4, HALL, 0.3), -6)
    # руда сыплется в кузов
    n = secs(2.5)
    env = adsr(n, 0.2, 0.3, 0.8, 0.8)
    x = grains(2.5, 600, 300, 4000, 0.003, seed=2400) * env + lp(noise(n, 'brown'), 300) * env * 0.4
    S('ore_pour', reverb(x, OUTDOOR, 0.2), -4)
    # керн: скрежет породы, прорыв
    n = secs(1.2)
    x = grains(1.2, 300, 200, 3000, 0.004, seed=2500) * decay(n, 0.4) + thump(60, 1.2, 40, 0.2) * 0.8
    S('rock_break', reverb(x, OUTDOOR, 0.3), -3)
    # треск сломанного бура
    n = secs(0.6)
    x = bp(noise(n), 1500, 8000) * decay(n, 0.01) + sum(np.sin(2 * np.pi * f * np.arange(n) / SR) * np.exp(-np.arange(n) / SR * 12) * 0.3 for f in (1250, 2780, 4400))
    S('snap', reverb(x, OUTDOOR, 0.3), -2)


# ---------------- люди ----------------
def people():
    # аплодисменты: много людей, каждая пара ладоней — свой тембр
    d = 10.0
    n = secs(d + 1)
    y = np.zeros((n, 2))
    for p in range(40):
        r = np.random.default_rng(3000 + p)
        rate = r.uniform(3.5, 6)
        fc = r.uniform(900, 2600)
        t = r.uniform(0, 0.3)
        pn = r.uniform(-0.9, 0.9)
        dist = r.uniform(0.3, 1.0)
        mono = np.zeros(n)
        while t < d + 0.5:
            m = secs(0.04)
            c = bp(noise(m), fc * 0.6, fc * 1.6) * decay(m, 0.005)
            mix_into(mono, c * dist * r.uniform(0.7, 1.0), t)
            t += 1 / rate * r.uniform(0.9, 1.1)
        y += pan(mono, pn)
    S('applause', loopify(reverb(y, HALL, 0.5), d), -3)
    # шёпот: шум, похожий на речь
    d = 3.0
    n = secs(d)
    tt_ = np.arange(n) / SR
    syl = np.maximum(0, smooth_rand(n, 7, -0.4, 1, seed=3100)) ** 1.5
    f1 = 500 + 700 * smooth_rand(n, 5, 0, 1, seed=3101)
    src = noise(n)
    out = tvlp(src, 1500 + 3000 * smooth_rand(n, 6, 0, 1, seed=3102)) - lp(src, 400)
    sss = bp(noise(n), 4000, 9000) * (smooth_rand(n, 3, 0, 1, seed=3103) > 0.75) * 0.5
    y = (out * syl + sss * syl) * adsr(n, 0.1, 0.2, 1, 0.4)
    S('whisper', reverb(y, ROOM, 0.3), -8)
    # сердцебиение (одно «тук-тук»)
    y = np.zeros(secs(1.0))
    mix_into(y, thump(48, 0.4, 25, 0.08), 0.0)
    mix_into(y, thump(44, 0.4, 20, 0.07) * 0.7, 0.24)
    S('heart', lp(y, 300), -2)
    # кашель в зале
    for v in range(1, 3):
        r = np.random.default_rng(3200 + v)
        y = np.zeros(secs(1.0))
        for k in range(r.integers(1, 3)):
            n = secs(0.22)
            c = bp(noise(n), 300, 3000) * adsr(n, 0.01, 0.05, 0.4, 0.12)
            mix_into(y, c, k * 0.3)
        S('cough_%d' % v, reverb(y, HALL, 0.5), -14)
    # стул скрипнул
    n = secs(0.5)
    tt_ = np.arange(n) / SR
    y = bp(saw(300 + 200 * tt_ / 0.5), 300, 2500) * adsr(n, 0.05, 0.1, 0.5, 0.2) * 0.3 + thump(120, 0.5, 30, 0.04) * 0.3
    S('chair', reverb(y, ROOM, 0.3), -10)


def sleigh():
    # Извозчик: рысь по укатанному снегу + бубенцы под дугой + шипение полозьев. Петля 4 с.
    d = 4.0
    r = np.random.default_rng(2100)
    y = np.zeros(secs(d + 1.5))
    t = 0.05
    bells = (2350.0, 2780.0, 3150.0, 3620.0)
    while t < d:
        for off, amp in ((0.0, 1.0), (0.1, 0.75)):  # рысь — двухтактный аллюр
            m = secs(0.12)
            hoof = lp(noise(m), 700) * decay(m, 0.014) * 0.7 + thump(r.uniform(95, 135), 0.12, 70, 0.02)[:m] * 0.8
            crunch = bp(noise(m), 1200, 5200) * decay(m, 0.03) * 0.35
            mix_into(y, (hoof + crunch) * amp * r.uniform(0.75, 1.0), t + off)
            # бубенцы встряхиваются на каждом шаге
            for k in range(r.integers(2, 4)):
                f = bells[r.integers(len(bells))] * r.uniform(0.985, 1.015)
                bn = secs(0.6)
                tb = np.arange(bn) / SR
                b = (np.sin(2 * np.pi * f * tb) + 0.45 * np.sin(2 * np.pi * f * 2.41 * tb) + 0.25 * np.sin(2 * np.pi * f * 3.9 * tb)) * np.exp(-tb * r.uniform(7, 11))
                rattle = bp(noise(bn), 3000, 9000) * np.exp(-tb * 40) * 0.3
                mix_into(y, (b + rattle) * 0.09 * r.uniform(0.5, 1.0), t + off + r.uniform(0.0, 0.05))
        t += 0.4 + r.uniform(-0.02, 0.02)
    n = len(y)
    runners = bp(noise(n), 1800, 7000) * 0.05 * (0.6 + 0.4 * smooth_rand(n, 2, 0, 1, seed=2101))
    creak = bp(saw(np.full(n, 190.0) * (1 + 0.04 * smooth_rand(n, 1.5, -1, 1, seed=2102))), 400, 2200) * 0.012 * smooth_rand(n, 0.7, 0, 1, seed=2103)
    S('sleigh', loopify(reverb(y + runners + creak, OUTDOOR, 0.35), d), -9)
    # фырканье лошади (2 варианта)
    for v in range(1, 3):
        r = np.random.default_rng(2200 + v)
        n = secs(0.9)
        tt_ = np.arange(n) / SR
        flutter = 0.5 + 0.5 * np.sin(2 * np.pi * r.uniform(28, 40) * tt_)
        y = bp(noise(n), 300, 2600) * flutter * adsr(n, 0.02, 0.2, 0.5, 0.4) * 0.6
        y = peak(y, r.uniform(700, 900), 3, 1.5)
        S('snort_%d' % v, reverb(y, OUTDOOR, 0.3), -10)


def spring():
    # Арык: журчание — множество «пузырьковых» резонансов + шелест воды. Петля 6 с.
    d = 6.0
    r = np.random.default_rng(2300)
    n = secs(d + 1)
    y = np.zeros(n)
    t = 0.0
    while t < d:
        t += r.exponential(1 / 55.0)
        m = secs(r.uniform(0.02, 0.07))
        tb = np.arange(m) / SR
        f0 = r.uniform(380, 1500)
        f = f0 * (1 + r.uniform(0.3, 1.2) * tb / tb[-1])
        b = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-tb * r.uniform(60, 140))
        mix_into(y, b * r.uniform(0.05, 0.22), t)
    rush = bp(noise(n), 250, 3500) * 0.06 * (0.6 + 0.4 * smooth_rand(n, 1.2, 0, 1, seed=2301))
    S('aryk', loopify(reverb(y + rush, OUTDOOR, 0.25), d), -10)
    # кукушка — издалека, из предгорий
    for v in range(1, 3):
        r = np.random.default_rng(2400 + v)
        y = np.zeros(secs(4.5))
        base = r.uniform(640, 720)
        at = 0.1
        for k in range(r.integers(2, 4)):
            for f, dur in ((base, 0.22), (base * 0.8, 0.3)):
                m = secs(dur)
                tb = np.arange(m) / SR
                note = (np.sin(2 * np.pi * f * tb) + 0.18 * np.sin(4 * np.pi * f * tb)) * adsr(m, 0.03, 0.05, 0.85, 0.12)
                mix_into(y, note * 0.5, at)
                at += dur + 0.08
            at += r.uniform(0.55, 0.8)
        S('cuckoo_%d' % v, reverb(lp(y, 2200), OUTDOOR, 0.6), -14)
    # воробьи
    for v in range(1, 5):
        r = np.random.default_rng(2500 + v)
        y = np.zeros(secs(1.8))
        at = 0.02
        for k in range(r.integers(4, 9)):
            m = secs(r.uniform(0.035, 0.08))
            tb = np.arange(m) / SR
            f0, f1 = r.uniform(3200, 5200), r.uniform(2600, 6000)
            f = f0 + (f1 - f0) * tb / tb[-1]
            ch = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.sin(np.pi * tb / tb[-1]) ** 2
            mix_into(y, ch * r.uniform(0.3, 0.6), at)
            at += r.uniform(0.07, 0.2)
        S('sparrow_%d' % v, reverb(y, OUTDOOR, 0.35), -14)
    # ручная пила (стройка Академии)
    for v in range(1, 3):
        r = np.random.default_rng(2600 + v)
        d = 2.2
        n = secs(d)
        tt_ = np.arange(n) / SR
        stroke = np.abs(np.sin(np.pi * tt_ * r.uniform(2.2, 2.8)))
        teeth = 0.5 + 0.5 * np.sin(2 * np.pi * (180 + 120 * stroke) * tt_)
        y = bp(noise(n), 1200, 6500) * stroke * (0.5 + 0.5 * teeth) * 0.35
        y = peak(y, r.uniform(2400, 3000), 3, 1.0) * adsr(n, 0.05, 0.1, 1, 0.2)
        S('saw_%d' % v, reverb(y, OUTDOOR, 0.35), -12)
    # молоток: гвозди в опалубку
    for v in range(1, 4):
        r = np.random.default_rng(2700 + v)
        y = np.zeros(secs(2.6))
        at = 0.05
        for k in range(r.integers(3, 6)):
            m = secs(0.3)
            tb = np.arange(m) / SR
            ping = np.sin(2 * np.pi * r.uniform(2400, 3400) * tb) * np.exp(-tb * 35) * 0.25
            knock = thump(r.uniform(160, 240), 0.3, 120, 0.02) * 0.7 + bp(noise(m), 800, 5000) * decay(m, 0.006) * 0.4
            mix_into(y, (knock + ping) * r.uniform(0.7, 1.0), at)
            at += r.uniform(0.38, 0.55)
        S('hammer_%d' % v, reverb(y, OUTDOOR, 0.45), -10)


def weather():
    # далёкий гром
    for v in range(1, 3):
        r = np.random.default_rng(2800 + v)
        d = 7.0
        n = secs(d)
        rum = lp(noise(n, 'brown'), 160, 3) * adsr(n, r.uniform(0.2, 0.6), 1.5, 0.45, 4.0)
        rum *= 0.6 + 0.4 * smooth_rand(n, 3, 0, 1, seed=2810 + v)
        crack = np.zeros(n)
        for k in range(r.integers(2, 5)):
            m = secs(0.4)
            mix_into(crack, lp(noise(m), 900) * decay(m, 0.08) * 0.35, r.uniform(0.1, 0.9))
        S('thunder_%d' % v, reverb(rum + crack, HALL, 0.4), -6)
    # капель в архиве
    for v in range(1, 5):
        r = np.random.default_rng(2900 + v)
        m = secs(0.25)
        tb = np.arange(m) / SR
        f0 = r.uniform(700, 1100)
        f = f0 * (1 + 1.2 * np.clip(tb / 0.03, 0, 1))
        y = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-tb * 45) * 0.6
        y[:secs(0.004)] += bp(noise(secs(0.004)), 2000, 8000) * 0.3
        S('drip_%d' % v, reverb(y, HALL, 0.5), -16)


def main():
    which = sys.argv[1:] or ['footsteps', 'ui', 'ambience', 'steppe', 'moscow', 'industry', 'people', 'sleigh', 'spring', 'weather']
    for w in which:
        globals()[w]()


if __name__ == '__main__':
    main()
