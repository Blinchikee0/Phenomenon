# Небольшая библиотека синтеза звука для игры «Феномен Сатпаева».
# Всё строится из шума и синусоид: домбра (Карплус–Стронг), кобыз, сыбызгы, струнные, фортепиано,
# медь, хор, литавры + реверберация свёрткой. Используется Tools/make_audio.py.
import os
import subprocess

import numpy as np
from scipy import signal
from scipy.io import wavfile

SR = 44100
rng = np.random.default_rng(1951)


def secs(n):
    return int(round(n * SR))


def tt(dur):
    return np.arange(secs(dur)) / SR


def mtof(m):
    return 440.0 * 2 ** ((m - 69) / 12.0)


# ---------------- фильтры ----------------
def _sos(kind, f, order=2):
    nyq = SR / 2
    if isinstance(f, (list, tuple)):
        w = [min(max(x / nyq, 1e-4), 0.995) for x in f]
    else:
        w = min(max(f / nyq, 1e-4), 0.995)
    return signal.butter(order, w, kind, output='sos')


def lp(x, f, order=2):
    return signal.sosfilt(_sos('lowpass', f, order), x, axis=0)


def hp(x, f, order=2):
    return signal.sosfilt(_sos('highpass', f, order), x, axis=0)


def bp(x, lo, hi, order=2):
    return signal.sosfilt(_sos('bandpass', [lo, hi], order), x, axis=0)


def peak(x, f, q=4.0, gain=1.0):
    b, a = signal.iirpeak(min(f, SR / 2 * 0.95), q, fs=SR)
    return x + gain * signal.lfilter(b, a, x, axis=0)


def tvlp(x, cut, steps=64):
    """Фильтр с меняющейся частотой среза (cut — массив той же длины)."""
    out = np.zeros_like(x)
    n = len(x)
    seg = max(1, n // steps)
    zi = None
    for s in range(0, n, seg):
        c = float(np.mean(cut[s:s + seg]))
        sos = _sos('lowpass', c, 2)
        if zi is None:
            zi = np.zeros((sos.shape[0], 2))
        y, zi = signal.sosfilt(sos, x[s:s + seg], zi=zi)
        out[s:s + seg] = y
    return out


# ---------------- огибающие ----------------
def adsr(n, a=0.01, d=0.1, s=0.7, r=0.2, sr=SR):
    a, d, r = int(a * sr), int(d * sr), int(r * sr)
    e = np.full(n, s, dtype=float)
    a = min(a, n)
    e[:a] = np.linspace(0, 1, a, endpoint=False) if a > 0 else e[:a]
    d2 = min(d, n - a)
    if d2 > 0:
        e[a:a + d2] = np.linspace(1, s, d2, endpoint=False)
    r = min(r, n)
    if r > 0:
        e[n - r:] *= np.linspace(1, 0, r)
    return e


def decay(n, tau):
    return np.exp(-np.arange(n) / SR / max(tau, 1e-4))


def fade(x, fin=0.005, fout=0.01):
    x = x.copy()
    a, b = min(secs(fin), len(x)), min(secs(fout), len(x))
    if a > 0:
        x[:a] *= np.linspace(0, 1, a)[:, None] if x.ndim > 1 else np.linspace(0, 1, a)
    if b > 0:
        x[-b:] *= np.linspace(1, 0, b)[:, None] if x.ndim > 1 else np.linspace(1, 0, b)
    return x


# ---------------- стерео и реверберация ----------------
def pan(x, p=0.0):
    a = (p + 1) * np.pi / 4
    return np.stack([x * np.cos(a), x * np.sin(a)], axis=1)


def ir(length=2.4, rt60=2.0, damp=5000, pre=0.018, early=6, width=1.0, seed=3):
    r = np.random.default_rng(seed)
    n = secs(length)
    t = np.arange(n) / SR
    env = np.exp(-t * 6.9 / rt60)
    L = r.standard_normal(n) * env
    R = r.standard_normal(n) * env
    R = width * R + (1 - width) * L
    # чем дальше хвост — тем глуше
    L = lp(L, damp) * 0.6 + lp(L, damp * 0.35) * 0.4
    R = lp(R, damp) * 0.6 + lp(R, damp * 0.35) * 0.4
    pd = secs(pre)
    L = np.concatenate([np.zeros(pd), L])[:n]
    R = np.concatenate([np.zeros(pd), R])[:n]
    for k in range(early):
        d = secs(r.uniform(0.006, 0.07))
        g = r.uniform(0.2, 0.6) * (0.85 ** k)
        if d < n:
            L[d] += g * r.choice([-1, 1])
            R[min(n - 1, d + secs(r.uniform(0, 0.004)))] += g * r.choice([-1, 1])
    out = np.stack([L, R], 1)
    return out / np.sqrt(np.sum(out ** 2) / 2)


def reverb(x, impulse, wet=0.3, dry=1.0):
    if x.ndim == 1:
        x = pan(x)
    yl = signal.fftconvolve(x[:, 0], impulse[:, 0])
    yr = signal.fftconvolve(x[:, 1], impulse[:, 1])
    y = np.stack([yl, yr], 1)
    out = np.zeros_like(y)
    out[:len(x)] += x * dry
    out += y * wet
    return out


def mix_into(buf, x, at):
    i = secs(at) if isinstance(at, float) else int(at)
    if buf.ndim == 2 and x.ndim == 1:
        x = pan(x)
    if i < 0:
        x = x[-i:]
        i = 0
    if i >= len(buf) or len(x) == 0:
        return
    n = min(len(x), len(buf) - i)
    if buf.ndim == 2 and x.ndim == 1:
        x = pan(x)
    buf[i:i + n] += x[:n]


def loopify(x, length):
    """Хвост после length сек накладывается на начало — бесшовная петля."""
    n = secs(length)
    out = x[:n].copy()
    tail = x[n:]
    m = min(len(tail), n)
    out[:m] += tail[:m]
    return out


def normalize(x, peak_db=-1.0):
    p = np.max(np.abs(x)) + 1e-9
    return x / p * (10 ** (peak_db / 20))


def soft_clip(x, drive=1.0):
    return np.tanh(x * drive) / np.tanh(drive)


def save(path_noext, x, peak_db=-1.0, fmt='ogg', quality=6):
    os.makedirs(os.path.dirname(path_noext), exist_ok=True)
    x = normalize(x, peak_db)
    tmp = path_noext + '.tmp.wav'
    data = (np.clip(x, -1, 1) * 32767).astype(np.int16)
    wavfile.write(tmp, SR, data)
    out = path_noext + '.' + fmt
    if fmt == 'wav':
        os.replace(tmp, out)
        return out
    subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-i', tmp, '-c:a', 'libvorbis', '-q:a', str(quality), out], check=True)
    os.remove(tmp)
    return out


# ---------------- инструменты ----------------
def ks(freq, dur, damp=0.996, bright=0.6, pick=0.18, seed=None):
    """Щипковая струна Карплуса–Стронга."""
    r = rng if seed is None else np.random.default_rng(seed)
    period = SR / freq
    N = max(2, int(round(period - 0.5)))
    n = max(secs(dur), N + 2)
    exc = r.uniform(-1, 1, N)
    exc = lp(exc, 900 + bright * 7000)
    k = int(pick * N)
    if k > 0:
        exc = exc - np.roll(exc, k) * 0.7
    exc -= exc.mean()
    x = np.zeros(n)
    x[:N] = exc
    a = np.zeros(N + 2)
    a[0] = 1.0
    a[N] = -damp * 0.5
    a[N + 1] = -damp * 0.5
    return signal.lfilter([1.0], a, x)


def dombra_body(x):
    x = hp(x, 70)
    x = peak(x, 190, 2.5, 0.9)
    x = peak(x, 430, 3.0, 0.6)
    x = peak(x, 1150, 2.0, 0.35)
    x = peak(x, 2900, 1.5, 0.2)
    return lp(x, 6500)


def nail(dur=0.03, amp=0.12):
    n = secs(dur)
    return bp(rng.standard_normal(n), 2200, 7000) * decay(n, 0.006) * amp


def bowed(notes, dur, vib=5.2, depth=0.007, rasp=0.08, harm=28, formants=((1100, 3.0, 1.2), (2600, 3.0, 0.7)), att=0.12, rel=0.3, drive=1.6):
    """Смычковый тон (кобыз / струнные соло). notes — список (время_сек, midi) с портаменто."""
    n = secs(dur)
    t = np.arange(n) / SR
    f = np.zeros(n)
    times = [p[0] for p in notes] + [dur]
    for i, (st, m) in enumerate(notes):
        a, b = secs(st), secs(times[i + 1])
        f[a:b] = mtof(m)
    # портаменто
    f = lp(np.r_[f[:1].repeat(2000), f], 9.0, 1)[2000:]
    f = f * (1 + depth * np.sin(2 * np.pi * vib * t + rng.uniform(0, 6)) * np.clip(t * 1.5, 0, 1))
    ph = 2 * np.pi * np.cumsum(f) / SR
    y = np.zeros(n)
    for k in range(1, harm + 1):
        amp = 1.0 / k ** 1.05
        mask = (f * k < SR * 0.45).astype(float)
        y += amp * np.sin(k * ph) * mask
    noise = bp(rng.standard_normal(n), 700, 3800) * rasp * (0.6 + 0.4 * np.sin(ph * 0.5) ** 2)
    y = y + noise
    for fc, q, g in formants:
        y = peak(y, fc, q, g)
    y = soft_clip(y * 0.5, drive)
    y = lp(y, 5200)
    return y * adsr(n, att, 0.2, 0.85, rel)


def flute(notes, dur, vib=5.0, breath=0.12):
    n = secs(dur)
    t = np.arange(n) / SR
    f = np.zeros(n)
    times = [p[0] for p in notes] + [dur]
    for i, (st, m) in enumerate(notes):
        f[secs(st):secs(times[i + 1])] = mtof(m)
    f = lp(np.r_[f[:1].repeat(1500), f], 14.0, 1)[1500:]
    f *= 1 + 0.006 * np.sin(2 * np.pi * vib * t) * np.clip(t, 0, 1)
    ph = 2 * np.pi * np.cumsum(f) / SR
    y = np.sin(ph) + 0.28 * np.sin(2 * ph) + 0.08 * np.sin(3 * ph)
    b = bp(rng.standard_normal(n), 1200, 6000) * breath
    y = y + b * (0.7 + 0.3 * np.sin(ph))
    return y * adsr(n, 0.06, 0.1, 0.9, 0.25)


def saw(freq_arr):
    ph = np.cumsum(freq_arr) / SR
    return 2 * (ph % 1.0) - 1


def strings(midis, dur, att=1.2, rel=1.5, cutoff=2600, voices=5, detune=9, vib=True):
    n = secs(dur)
    t = np.arange(n) / SR
    y = np.zeros(n)
    for m in midis:
        for v in range(voices):
            cents = (v - (voices - 1) / 2) * detune / max(1, (voices - 1) / 2)
            f = mtof(m) * 2 ** (cents / 1200)
            fa = f * (1 + (0.004 * np.sin(2 * np.pi * (4.8 + v * 0.37) * t + v) if vib else 0))
            y += saw(np.full(n, 1.0) * fa)
    y = lp(y, cutoff, 2)
    y = peak(y, 600, 1.2, 0.3)
    return y / (len(midis) * voices) * adsr(n, att, 0.5, 0.9, rel)


def piano(m, dur, vel=0.8, bright=1.0):
    n = secs(dur)
    t = np.arange(n) / SR
    f0 = mtof(m)
    B = 0.00035
    y = np.zeros(n)
    for s, det in ((0, 0.0), (1, 0.9)):
        for k in range(1, 14):
            fk = f0 * k * np.sqrt(1 + B * k * k) * 2 ** (det / 1200 * (1 if s else -1))
            if fk > SR * 0.45:
                break
            amp = (1.0 / k ** (1.4 - 0.3 * vel * bright)) * (1 if k > 1 else 1.3)
            tau = (2.8 - min(m, 96) / 50.0) / (1 + 0.35 * k)
            y += amp * np.sin(2 * np.pi * fk * t + rng.uniform(0, 6)) * np.exp(-t / max(0.08, tau))
    ham = lp(rng.standard_normal(n), 2000 + 3000 * vel) * decay(n, 0.004) * 0.3
    y = (y + ham) * vel
    y *= adsr(n, 0.002, 0.05, 1.0, 0.08)
    return y


def brass(midis, dur, att=0.18, rel=0.6, bright=0.6):
    n = secs(dur)
    t = np.arange(n) / SR
    y = np.zeros(n)
    for m in midis:
        for v in range(3):
            f = mtof(m) * (1 + (v - 1) * 0.002)
            fa = f * (1 + 0.003 * np.sin(2 * np.pi * 5.5 * t + v))
            y += saw(np.full(n, fa) if np.isscalar(fa) else fa)
    env = adsr(n, att, 0.3, 0.8, rel)
    cut = 500 + 3500 * bright * env
    y = tvlp(y, cut)
    y = peak(y, 1200, 1.5, 0.5)
    return y / (len(midis) * 3) * env


def choir(midis, dur, att=1.5, rel=1.8, vowel='a'):
    form = {'a': [(800, 6, 1.0), (1150, 7, 0.5), (2900, 8, 0.25)], 'o': [(450, 6, 1.0), (800, 7, 0.4), (2830, 8, 0.15)]}[vowel]
    n = secs(dur)
    t = np.arange(n) / SR
    y = np.zeros(n)
    for m in midis:
        for v in range(6):
            f = mtof(m) * 2 ** (rng.uniform(-12, 12) / 1200)
            fa = f * (1 + 0.006 * np.sin(2 * np.pi * rng.uniform(4.5, 6) * t + v))
            y += saw(fa)
    out = np.zeros(n)
    for fc, q, g in form:
        b, a = signal.iirpeak(fc, q, fs=SR)
        out += g * signal.lfilter(b, a, y)
    out += 0.08 * bp(rng.standard_normal(n), 3000, 8000)
    return out / (len(midis) * 6) * adsr(n, att, 0.5, 0.9, rel)


def timpani(m, dur=2.2, vel=1.0):
    n = secs(dur)
    t = np.arange(n) / SR
    f = mtof(m) * (1 + 0.04 * np.exp(-t * 18))
    ph = 2 * np.pi * np.cumsum(f) / SR
    y = np.sin(ph) * np.exp(-t / 0.9) + 0.5 * np.sin(1.5 * ph) * np.exp(-t / 0.5) + 0.3 * np.sin(1.98 * ph) * np.exp(-t / 0.35)
    y += lp(rng.standard_normal(n), 900) * np.exp(-t / 0.03) * 0.6
    return y * vel


def thump(f0=55, dur=0.5, drop=40, tau=0.18):
    n = secs(dur)
    t = np.arange(n) / SR
    f = f0 + drop * np.exp(-t * 30)
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / tau)


def noise(n_or_dur, color='white'):
    n = n_or_dur if isinstance(n_or_dur, int) else secs(n_or_dur)
    w = rng.standard_normal(n)
    if color == 'pink':
        b = [0.049922035, -0.095993537, 0.050612699, -0.004408786]
        a = [1, -2.494956002, 2.017265875, -0.522189400]
        return signal.lfilter(b, a, w) * 8
    if color == 'brown':
        y = np.cumsum(w)
        y = hp(y, 15)
        return y / (np.std(y) + 1e-9)
    return w


def smooth_rand(n, rate, lo=0.0, hi=1.0, seed=None):
    """Плавная случайная кривая (для порывов ветра и т.п.)."""
    r = rng if seed is None else np.random.default_rng(seed)
    k = max(2, int(n / SR * rate) + 2)
    pts = r.uniform(lo, hi, k)
    x = np.linspace(0, k - 1, n)
    i = np.floor(x).astype(int)
    fr = x - i
    fr = fr * fr * (3 - 2 * fr)
    i2 = np.minimum(i + 1, k - 1)
    return pts[i] * (1 - fr) + pts[i2] * fr
