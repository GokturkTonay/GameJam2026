# Oyundaki bütün sesleri sıfırdan üretir. Hiçbir hazır kayıt kullanılmaz.
# Çalıştırma: uv run --with numpy --with scipy --with soundfile Araclar/ses_uret.py [ad ad ...]
# Ad verilmezse hepsi üretilir. Elle kaydedilen bir sesin üstüne yazmamak için yalnız istediğin adları ver.
import sys
import zlib
from pathlib import Path

import numpy as np
import soundfile as sf
from scipy.signal import fftconvolve

SR = 44100
CIKTI = Path(__file__).resolve().parent.parent / "Assets/_Game/Audio/Resources/Ses"
SESLER = {}
R = np.random.default_rng(0)  # her ses kendi adından tohumlanır


def ses(ad, tepe=0.7, rms=None, dongu=False):
    def kaydet(f):
        SESLER[ad] = (f, tepe, rms, dongu)
        return f
    return kaydet


# --- Yapı taşları ---
def N(s): return int(round(s * SR))
def T(s): return np.arange(N(s)) / SR
def sus(s): return np.zeros(N(s))


def gurultu(s, lo, hi, egim=0.0):
    """Bant geçiren gürültü. Başı ile sonu birleşir, döngüde dikiş duyulmaz."""
    n = N(s)
    f = np.fft.rfftfreq(n, 1 / SR)
    g = 1 / (1 + (lo / np.maximum(f, 1e-3)) ** 6) / (1 + (f / hi) ** 6)
    g *= np.maximum(f, 20) ** egim
    g[0] = 0
    x = np.fft.irfft(np.fft.rfft(R.standard_normal(n)) * g, n)
    return x / (np.std(x) + 1e-12)


def yavas(s, hz):
    """0-1 arasında yavaş dalgalanan, döngülü eğri."""
    n = N(s)
    k = max(1, int(hz * s))
    t = np.arange(n) / n
    x = sum(R.normal() * np.sin(2 * np.pi * (i * t + R.random())) for i in range(1, k + 1))
    return (x - x.min()) / (np.ptp(x) + 1e-12)


def dus(s, tau, atak=0.001):
    t = T(s)
    return np.minimum(1, t / atak) * np.exp(-t / tau)


def egri(s, *noktalar):
    a = np.array(noktalar, float)
    return np.interp(T(s), a[:, 0], a[:, 1])


def cal(f):
    """Zamanla değişen frekanstan sinüs."""
    return np.sin(2 * np.pi * np.cumsum(f) / SR)


def koy(b, x, t, g=1.0, sar=False):
    i = N(t)
    if sar:
        np.add.at(b, (i + np.arange(len(x))) % len(b), x * g)
    elif i < len(b):
        x = x[: len(b) - i]
        b[i:i + len(x)] += x * g


def suz(x, lo, hi):
    n = len(x)
    f = np.fft.rfftfreq(n, 1 / SR)
    return np.fft.irfft(np.fft.rfft(x) / (1 + (lo / np.maximum(f, 1e-3)) ** 4) / (1 + (f / hi) ** 4), n)


def yanki(x, s=1.2, oran=0.3, hi=4000, sar=False):
    ir = gurultu(s, 150, hi) * np.exp(-T(s) / (s / 5))
    ir /= np.sqrt(np.sum(ir ** 2))
    y = fftconvolve(x, ir)
    if sar:
        z = np.zeros(len(x))
        np.add.at(z, np.arange(len(y)) % len(x), y)
        return x + oran * z
    kuru = np.zeros(len(y))
    kuru[:len(x)] = x
    return kuru + oran * y


def metal(s, frekans, tau, sayi=9, yayik=0.012):
    """Uyumsuz üst tonları olan metal çınlaması."""
    kat = np.array([1, 1.47, 2.09, 2.56, 3.14, 3.93, 4.71, 5.43, 6.8, 7.9, 9.2, 10.7])[:sayi]
    y = sus(s)
    for i, k in enumerate(kat):
        f = frekans * k * (1 + R.normal() * yayik)
        if f < 16000:
            y += np.sin(2 * np.pi * f * T(s) + R.random() * 6.28) * dus(s, tau / (1 + 0.35 * i), 0.0006) * R.uniform(0.5, 1) / (1 + 0.25 * i)
    return y


def tahta(s, frekans, tau=0.05):
    y = sus(s)
    for k in (1, 1.71, 2.63, 3.4, 4.9):
        y += np.sin(2 * np.pi * frekans * k * (1 + R.normal() * 0.03) * T(s)) * dus(s, tau / k ** 0.5) / k
    return y + 0.35 * gurultu(s, 300, 4000) * dus(s, 0.008)


def gum(s, f0, f1, tau):
    return cal(f1 + (f0 - f1) * np.exp(-T(s) / 0.03)) * dus(s, tau)


def gicirti(s, hizlar, tinlar, sertlik=0.012):
    """Takılıp bırakan sürtünme: menteşe ve tahta gıcırtısı."""
    vur = sus(s)
    t = 0.0
    while t < s - 0.01:
        h = np.interp(t, np.linspace(0, s, len(hizlar)), hizlar)
        vur[N(t)] = R.uniform(0.5, 1)
        t += R.uniform(0.8, 1.2) / h
    ir = sum(np.sin(2 * np.pi * f * T(0.12)) * dus(0.12, sertlik) for f in tinlar)
    return fftconvolve(vur, ir)[: len(vur)] * np.sin(np.pi * np.linspace(0, 1, len(vur))) ** 0.5


# --- İnsan sesi: ses tellerinin harmonikleri, ağız biçimine göre güçlendirilir ---
AGIZ = {
    "a": (730, 1150, 2500, 1.0), "ı": (420, 1350, 2400, 0.75), "o": (500, 850, 2400, 0.9),
    "u": (330, 760, 2300, 0.7), "e": (540, 1800, 2500, 0.9), "i": (290, 2200, 2950, 0.7),
    "y": (290, 2100, 2900, 0.45), "l": (380, 1100, 2600, 0.45), "n": (270, 1250, 2300, 0.3),
    "m": (250, 950, 2200, 0.28), "r": (450, 1300, 1800, 0.5), " ": (500, 1300, 2500, 0.0),
    "k": (500, 1500, 2400, 0.0), "d": (300, 1600, 2600, 0.08), "h": (600, 1300, 2500, 0.05),
}


def insan(heceler, perde, bagir=0.5, boy=1.0):
    """heceler: [(ses, süre)], perde: tonun zaman içindeki değerleri (Hz)."""
    s = sum(d for _, d in heceler)
    t = T(s)
    zaman, deger, basla = [], [], 0.0
    for harf, d in heceler:
        pay = min(0.022, d * 0.3)
        for z in (basla + pay, basla + d - pay):
            zaman.append(z)
            deger.append(AGIZ[harf])
        basla += d
    d = np.array(deger)
    F = [np.interp(t, zaman, d[:, i]) * boy for i in range(3)]
    guc = np.interp(t, zaman, d[:, 3])
    titrek = 1 + 0.012 * (yavas(s, 9) - 0.5) + 0.006 * gurultu(s, 5, 60) * bagir
    f0 = np.interp(t, np.linspace(0, s, len(perde)), perde) * titrek
    faz = 2 * np.pi * np.cumsum(f0) / SR
    bant = (90 + 60 * bagir, 110 + 70 * bagir, 170 + 90 * bagir)

    def agiz(f):
        return sum(g / (1 + ((f - Fi) / b) ** 2) for Fi, b, g in zip(F, bant, (1, 0.65 + 0.3 * bagir, 0.3 + 0.35 * bagir)))

    y = np.zeros(len(t))
    for k in range(1, int(4800 / min(perde)) + 1):
        f = f0 * k
        y += np.sin(faz * k + k * k * 0.35) * agiz(f) * k ** (-1.05 + 0.5 * bagir) * (f < 5200)
    nefes = gurultu(s, 500, 5000) * (0.04 + 0.08 * bagir)
    y = y * guc + nefes * guc
    basla = 0.0
    for harf, dd in heceler:
        if harf == "k":
            koy(y, gurultu(0.045, 1000, 2800) * dus(0.045, 0.012), basla + dd - 0.035, 0.7)
        elif harf == "d":
            koy(y, gurultu(0.02, 1500, 5000) * dus(0.02, 0.005), basla + dd - 0.012, 0.5)
        elif harf == "h":
            koy(y, gurultu(dd, 600, 3000) * np.sin(np.pi * np.linspace(0, 1, N(dd))), basla, 0.2)
        elif harf == "r":
            i = slice(N(basla), N(basla + dd))
            y[i] *= 0.55 + 0.45 * np.cos(2 * np.pi * 27 * t[i])
        basla += dd
    y /= np.max(np.abs(y)) + 1e-9
    return np.tanh(y * (1 + 2.5 * bagir)) / np.tanh(1 + 2.5 * bagir)


# --- Çalgılar ---
def ud(f, s=1.6, g=1.0):
    """Tel: Karplus-Strong. Çift telli olduğu için iki kopya, hafif akortsuz."""
    y = sus(s)
    for kay in (0.9985, 1.0015):
        p = SR / (f * kay)
        k = int(p)
        d = gurultu((k + 2) / SR, 60, 2600)[:k + 1]
        kes = max(1, k // 6)
        d = d - np.roll(d, kes)
        a = np.zeros(len(y) + k + 2)
        a[:len(d)] = d
        fr = p - 0.5 - k
        fr += 1 if fr < 0 else 0
        kk = k if p - 0.5 - k >= 0 else k - 1
        son = 0.996 if f < 200 else 0.993
        # blok blok geri besleme
        i = kk + 2
        while i < len(a):
            j = min(i + kk - 1, len(a))
            x0, x1, x2 = a[i - kk:j - kk], a[i - kk - 1:j - kk - 1], a[i - kk - 2:j - kk - 2]
            a[i:j] += son * 0.5 * ((1 - fr) * x0 + x1 + fr * x2)
            i = j
        y += a[:len(y)]
    govde = np.sin(2 * np.pi * 105 * T(s)) * dus(s, 0.04) * 0.6
    y = suz(y / (np.max(np.abs(y)) + 1e-9) + govde, 60, 4200)
    y *= np.minimum(1, (s - T(s)) / 0.06)
    return g * y


def ney(f, s, onceki=None, g=1.0):
    t = T(s)
    p = np.full(len(t), float(f))
    if onceki:
        p = f + (onceki - f) * np.exp(-t / 0.045)
    p *= 1 + 0.007 * np.sin(2 * np.pi * 4.8 * t) * np.clip((t - 0.35) / 0.5, 0, 1)
    faz = 2 * np.pi * np.cumsum(p) / SR
    y = sum(a * np.sin(k * faz + k) for k, a in ((1, 1), (2, 0.42), (3, 0.3), (4, 0.09), (5, 0.06)))
    uf = gurultu(s, f * 0.9, f * 5) * 0.11 + gurultu(s, 2000, 7000) * 0.035
    a = np.minimum(1, t / 0.09) * np.minimum(1, (s - t) / 0.14)
    return g * (y + uf) * np.clip(a, 0, 1) * (0.88 + 0.12 * np.sin(np.pi * t / s))


def davul(vurus="dum", g=1.0):
    if vurus == "dum":
        y = gum(0.7, 135, 62, 0.17) + 0.3 * gum(0.7, 210, 118, 0.07) + 0.22 * gurultu(0.7, 80, 900) * dus(0.7, 0.02)
    else:  # tek: çubuk vuruşu
        y = 0.5 * gurultu(0.7, 1200, 6500) * dus(0.7, 0.022) + 0.5 * np.sin(2 * np.pi * 330 * T(0.7)) * dus(0.7, 0.03)
    return g * y


# Hüseynî dizisi, karar La. Segâh perdesi (Si) yarım sesten az pestir.
PERDE = {"A": 0, "B": 1.55, "C": 3, "D": 5, "E": 7, "F": 8.8, "G": 10}


def hz(nota):
    """'A3' gibi. A3 = 220 Hz, sayılar La'dan başlar."""
    return 220 * 2 ** (int(nota[1]) - 3 + PERDE[nota[0]] / 12)


def stereo(orta, yan):
    return np.stack([orta + yan, orta - yan], 1)


# --- Müzik ---
@ses("muzik_gizlilik", rms=0.075, dongu=True)
def _():
    vurus = 60 / 66
    olcu = 4 * vurus
    s = 24 * olcu
    kuru, udl, uflu = sus(s), sus(s), sus(s)
    # Dem: kararın sürekli tonu
    t = T(s)
    dem = sum(a * np.sin(2 * np.pi * round(f * s) / s * t) for f, a in ((55, 0.5), (110, 0.35), (110.35, 0.3), (165, 0.1), (220, 0.05)))
    kuru += dem * (0.10 + 0.07 * yavas(s, 0.15))
    # Ud: (ölçü içindeki vuruş, nota)
    A = [[(0, "A2"), (1, "E3"), (1.5, "D3"), (2, "C3"), (3, "B3")],
         [(0, "A2"), (1.5, "A3"), (2, "B3"), (2.5, "C3"), (3, "B3")],
         [(0, "D3"), (1, "C3"), (1.5, "B3"), (2, "A3"), (3.5, "G2")],
         [(0, "A2"), (2, "A3"), (3, "E2")]]
    B = [[(0, "A2"), (0.5, "E3"), (1.5, "E3"), (2, "F3"), (2.5, "E3"), (3, "D3")],
         [(0, "D3"), (1, "E3"), (1.5, "D3"), (2, "C3"), (3, "D3")],
         [(0, "E2"), (1, "D3"), (1.5, "C3"), (2, "B3"), (3, "C3")],
         [(0, "A2"), (1, "B3"), (1.5, "G2"), (2, "A3")]]
    sira = [A, A, B, A, B, A]
    for bol, kalip in enumerate(sira):
        for m, o in enumerate(kalip):
            for v, nota in o:
                z = (bol * 4 + m) * olcu + v * vurus + R.uniform(0, 0.018)
                koy(udl, ud(hz(nota), 2.2), z, R.uniform(0.75, 1) * (1.0 if v == 0 else 0.75), True)
    # Ney yalnız ikinci yarının uzun cümlelerinde
    cumle = [(4, 0, 3, "E3"), (4, 3, 1, "G3"), (5, 0, 2, "F3"), (5, 2, 2.5, "E3"), (6, 1, 1.5, "D3"), (6, 2.5, 1.5, "C3"), (7, 0, 3.5, "B3"),
             (16, 0, 2, "A4"), (16, 2, 1, "G3"), (16, 3, 1, "F3"), (17, 0, 3.5, "E3"), (18, 0, 1.5, "D3"), (18, 1.5, 1, "E3"), (18, 2.5, 1.5, "C3"),
             (19, 0, 1.5, "B3"), (19, 1.5, 2.5, "A3"), (21, 0, 2, "C3"), (21, 2, 2, "D3"), (22, 0, 1.5, "C3"), (22, 1.5, 2, "B3"), (23, 0, 3.5, "A3")]
    onceki = None
    for m, v, d, nota in cumle:
        koy(uflu, ney(hz(nota), d * vurus, onceki), m * olcu + v * vurus, 0.30, True)
        onceki = hz(nota)
    for m in range(24):  # kalp atışı gibi uzak davul
        koy(kuru, davul("dum"), m * olcu, 0.30, True)
        if m % 2:
            koy(kuru, davul("dum"), m * olcu + 2.5 * vurus, 0.17, True)
    y1, y2 = yanki(udl * 0.6 + uflu, 2.6, 0.45, 3500, True), yanki(udl * 0.6 + uflu, 2.6, 0.45, 3500, True)
    orta = (y1 + y2) / 2 + kuru
    return stereo(orta, (y1 - y2) / 2 + 0.12 * udl - 0.08 * uflu)


@ses("muzik_avlu", rms=0.085, dongu=True)
def _():
    """Ordu kampı: dokuz zamanlı (2+2+2+3) ağır davul, alçak ud. Karar Re."""
    sekiz = 0.25
    olcu, kay = 9 * sekiz, 2 ** (-7 / 12)
    s = 28 * olcu
    d, u, n = sus(s), sus(s), sus(s)
    t = T(s)
    d += 0.09 * sum(np.sin(2 * np.pi * round(f * s) / s * t) * a for f, a in ((73.4, 1), (146.8, 0.5), (110, 0.25))) * (0.6 + 0.4 * yavas(s, 0.2))
    a = "A3 - A3 B3 C3 - B3 A3 G2|A3 - C3 D3 E3 - D3 C3 B3|E3 - D3 C3 D3 - C3 B3 C3|B3 - A3 G2 A3 - - A3 -"
    b = "E3 - E3 F3 G3 - F3 E3 D3|E3 - D3 E3 F3 - E3 D3 C3|D3 - C3 B3 C3 - B3 A3 G2|A3 - B3 G2 A3 - - - -"
    for o in range(28):
        z = o * olcu
        for v, g in ((0, 0.75), (4, 0.45), (6, 0.6)):
            koy(d, davul("dum", g), z + v * sekiz, 0.75, True)
        for v, g in ((2, 0.16), (5, 0.1), (7, 0.13), (8, 0.18)):
            koy(d, davul("tek", g), z + v * sekiz, 1, True)
        koy(u, ud(hz("A2") * kay, 1.6), z, 0.6, True)
        koy(u, ud(hz("E2") * kay, 1.0), z + 6 * sekiz, 0.4, True)
        kalip = [None, a, a, b, None, b, a][o // 4]
        if kalip:
            for i, nota in enumerate(kalip.split("|")[o % 4].split()):
                if nota != "-":
                    koy(u, ud(hz(nota) * kay, 0.9), z + i * sekiz + R.uniform(0, 0.01), 0.75 if i in (0, 2, 4, 6) else 0.5, True)
    onceki = None
    for o, v, dd, nota in ((16, 0, 9, "E3"), (17, 0, 6, "G3"), (17, 6, 3, "F3"), (18, 0, 9, "E3"), (19, 0, 4, "D3"), (19, 4, 5, "C3")):
        koy(n, ney(hz(nota) * kay * 2, dd * sekiz, onceki), o * olcu + v * sekiz, 0.13, True)
        onceki = hz(nota) * kay * 2
    x = u * 0.65 + n
    y1, y2 = yanki(x, 1.6, 0.28, 3000, True), yanki(x, 1.6, 0.28, 3000, True)
    return stereo((y1 + y2) / 2 + d, (y1 - y2) / 2)


@ses("muzik_surlar", rms=0.07, dongu=True)
def _():
    """Gece, yükseklik, ay ışığı: yalnız ney ve seyrek tiz teller. Karar Mi."""
    vurus = 60 / 58
    olcu, kay = 4 * vurus, 2 ** (-5 / 12)
    s = 16 * olcu
    t = T(s)
    dem = sum(np.sin(2 * np.pi * round(f * s) / s * t + i) * g for i, (f, g) in enumerate(((82.4, 0.5), (164.8, 0.35), (165.3, 0.3), (247, 0.22), (329.6, 0.1))))
    k, tel, uf = dem * (0.05 + 0.09 * yavas(s, 0.12)), sus(s), sus(s)
    for o in range(16):
        kok = ("A3", "E3", "A4", "B4") if o % 4 < 2 else ("G2", "D3", "G3", "A4") if o % 4 == 2 else ("A3", "E3", "G3", "E3")
        for i, nota in enumerate(kok):
            koy(tel, ud(hz(nota) * kay * 2, 1.8), o * olcu + (i * 0.75 + 0.5) * vurus + R.uniform(0, 0.03), 0.30 - 0.04 * i, True)
    onceki = None
    for o, v, d, nota in ((1, 0, 3, "E3"), (1, 3, 1, "F3"), (2, 0, 1.5, "G3"), (2, 1.5, 2.5, "E3"), (3, 0.5, 3, "D3"), (5, 0, 2, "A4"), (5, 2, 2, "G3"),
                          (6, 0, 1, "F3"), (6, 1, 3, "E3"), (7, 0, 1.5, "D3"), (7, 1.5, 2.5, "C3"), (9, 0, 4, "A4"), (10, 0, 1, "B4"), (10, 1, 3, "A4"),
                          (11, 0, 1.5, "G3"), (11, 1.5, 2.5, "E3"), (13, 0, 2, "C3"), (13, 2, 2, "D3"), (14, 0, 1.5, "C3"), (14, 1.5, 2.5, "B3"), (15, 0, 3.6, "A3")):
        koy(uf, ney(hz(nota) * kay * 2, d * vurus, onceki), o * olcu + v * vurus, 0.24, True)
        onceki = hz(nota) * kay * 2
    x = tel + uf
    y1, y2 = yanki(x, 4.0, 0.8, 3200, True), yanki(x, 4.0, 0.8, 3200, True)
    return stereo((y1 + y2) / 2 + k, (y1 - y2) / 2)


@ses("muzik_kule", rms=0.07, dongu=True)
def _():
    """Sır ve merak: çan gibi tek tek sesler, alçak titreşim, yavaş nabız."""
    s = 48
    t = T(s)
    k = sum(np.sin(2 * np.pi * round(f * s) / s * t) * g for f, g in ((55, 0.6), (58.3, 0.25), (110, 0.25))) * (0.08 + 0.10 * yavas(s, 0.25))
    c = sus(s)
    for i, nota in enumerate("A3 E3 F3 - B3 C3 - E3 A4 - F3 E3 - C3 B3 - G2 B3 C3 - E3 D3 - B3 A3 - F3 E3 - B3 A3 -".split()):
        if nota == "-":
            continue
        f = hz(nota) * 2
        x = sum(np.sin(2 * np.pi * f * m * T(2.6)) * dus(2.6, 0.75 / m, 0.004) * g for m, g in ((1, 1), (2.0, 0.3), (2.98, 0.16)))
        koy(c, x, i * 1.5 + R.uniform(0, 0.04), 0.2, True)
        if i % 4 == 0:
            koy(c, ud(hz(nota) / 2, 2.2), i * 1.5, 0.35, True)
    for i in range(16):
        koy(k, davul("dum"), i * 3.0, 0.26, True)
        koy(k, davul("dum"), i * 3.0 + 0.42, 0.14, True)
    y1, y2 = yanki(c, 3.6, 0.7, 3000, True), yanki(c, 3.6, 0.7, 3000, True)
    return stereo((y1 + y2) / 2 + k, (y1 - y2) / 2)


@ses("muzik_kacis", rms=0.13, dongu=True)
def _():
    vurus = 60 / 152
    olcu = 4 * vurus
    s = 32 * olcu
    d, m, u = sus(s), sus(s), sus(s)
    for o in range(32):
        z = o * olcu
        for v, g in ((0, 1), (1.5, 0.75), (2, 0.55), (3, 0.9)):
            koy(d, davul("dum", g), z + v * vurus, 1, True)
        for v in np.arange(0, 4, 0.5):
            koy(d, davul("tek", 0.42 if v % 1 else 0.24), z + v * vurus + R.uniform(0, 0.004), 1, True)
        if o % 8 == 7:  # geçiş vuruşları
            for i in range(8):
                koy(d, davul("dum", 0.4 + 0.07 * i), z + (2 + i / 4) * vurus, 1, True)
    bas = ["A2", "A2", "G2", "A2", "A2", "D3", "C3", "A2"]
    for o in range(32):
        for i in range(8):
            koy(u, ud(hz(bas[o % 8]) / (1 if i % 4 else 2), 0.45), o * olcu + i * vurus / 2, 0.8 if i % 4 == 0 else 0.5, True)
    ezgi = {1: "A3 A3 C3 B3 A3 B3 C3 D3 | E3 E3 D3 C3 D3 C3 B3 A3 | G2 A3 B3 C3 B3 A3 G2 B3 | A3 - A3 A3 A3 - - -",
            2: "E3 E3 G3 F3 E3 F3 G3 F3 | E3 D3 E3 F3 E3 D3 C3 D3 | E3 D3 C3 B3 D3 C3 B3 G2 | A3 - E3 - A3 - - -"}
    for blok, hangi in enumerate((None, 1, 1, 2, None, 2, 2, 1)):
        if not hangi:
            continue
        for o, satir in enumerate(ezgi[hangi].split("|")):
            for i, nota in enumerate(satir.split()):
                if nota != "-":
                    z = (blok * 4 + o) * olcu + i * vurus / 2
                    koy(m, ud(hz(nota) * 1.0, 0.6), z, 0.95, True)
                    if blok in (3, 6, 7):
                        koy(m, ney(hz(nota) * 2, vurus / 2 * 1.05), z, 0.13, True)
    x = d * 0.85 + u * 0.55 + m * 0.75
    y1, y2 = yanki(x, 1.1, 0.16, 4000, True), yanki(x, 1.1, 0.16, 4000, True)
    return stereo(np.tanh(0.8 * (y1 + y2) / 2), (y1 - y2) / 2 * 0.8)


@ses("muzik_bitis", rms=0.085)
def _():
    vurus = 60 / 76
    s = 25.0
    u, n, k = sus(s), sus(s), sus(s)
    for i, (kok, diger) in enumerate([("A2", "E3"), ("D3", "A3"), ("C3", "G3"), ("D3", "A3"), ("E2", "B3"), ("A2", "E3")]):
        z = i * 4 * vurus
        for j, f in enumerate((hz(kok), hz(diger), hz(kok) * 2, hz(diger))):
            koy(u, ud(f, 2.4), z + j * vurus, 0.7)
        koy(k, davul("dum"), z, 0.22)
    onceki = None
    for v, d, nota in [(2, 2, "E3"), (4, 1, "F3"), (5, 1, "G3"), (6, 2, "A4"), (8, 1.5, "G3"), (9.5, 0.5, "F3"), (10, 2, "E3"), (12, 1, "D3"),
                       (13, 1, "E3"), (14, 2, "F3"), (16, 1.5, "E3"), (17.5, 0.5, "D3"), (18, 1, "C3"), (19, 1, "B3"), (20, 5.5, "A3")]:
        koy(n, ney(hz(nota), d * vurus, onceki), v * vurus, 0.33)
        onceki = hz(nota)
    koy(u, ud(hz("A2"), 4), 22 * vurus, 0.7)
    x = u * 0.6 + n + k
    y1, y2 = yanki(x, 2.8, 0.5, 4000), yanki(x, 2.8, 0.5, 4000)
    son = np.minimum(1, (len(y1) / SR - np.arange(len(y1)) / SR) / 3.0)
    return stereo((y1 + y2) / 2 * son, (y1 - y2) / 2 * son)


# --- Ortam ---
def damla():
    f = R.uniform(900, 1900)
    return cal(egri(0.16, (0, f), (0.02, f * 0.82), (0.16, f * 1.5))) * dus(0.16, 0.03)


def zincir(s=0.9):
    y = sus(s)
    for _ in range(R.integers(7, 13)):
        koy(y, metal(0.22, R.uniform(1500, 3200), 0.035, 6), R.uniform(0, s * 0.7), R.uniform(0.2, 1))
    return y


@ses("ortam_zindan", rms=0.035, dongu=True)
def _():
    s = 40
    y = gurultu(s, 40, 260, -0.5) * (0.12 + 0.12 * yavas(s, 0.2))
    olay = sus(s)
    t = 0.6
    while t < s - 0.5:
        koy(olay, damla(), t, R.uniform(0.25, 0.8), True)
        if R.random() < 0.3:
            koy(olay, damla(), t + R.uniform(0.15, 0.3), 0.25, True)
        t += R.uniform(1.0, 3.6)
    for t in (7.5, 21, 33.2):
        koy(olay, suz(zincir(1.2), 300, 2200), t, 0.22, True)
    a, b = yanki(olay, 3.2, 0.9, 3500, True), yanki(olay, 3.2, 0.9, 3500, True)
    return stereo(y + (a + b) / 2, (a - b) / 2)


def citirti(s, sik=14):
    y = gurultu(s, 60, 420, -0.3) * (0.10 + 0.14 * yavas(s, 2.5)) + gurultu(s, 500, 2500) * 0.02
    for _ in range(int(s * sik)):
        d = R.uniform(0.004, 0.02)
        koy(y, gurultu(0.06, R.uniform(700, 2500), 8000) * dus(0.06, d / 3, 0.0003), R.uniform(0, s), R.exponential(0.16), True)
    return y


def mirilti(s, kisi=4, ton=(95, 150)):
    y = sus(s)
    for _ in range(kisi):
        f = R.uniform(*ton)
        t = R.uniform(0, 1.5)
        while t < s:
            hece = []
            for _ in range(R.integers(4, 11)):
                hece += [(R.choice(list("lnmdyrkh")), R.uniform(0.05, 0.09)), (R.choice(list("aıoueia")), R.uniform(0.08, 0.17))]
            x = insan(hece, f * np.r_[R.uniform(0.95, 1.25, 5), 0.85], 0.12, R.uniform(0.94, 1.06))
            koy(y, x * np.minimum(1, np.minimum(np.arange(len(x)), len(x) - np.arange(len(x))) / 1500), t, R.uniform(0.4, 0.9), True)
            t += len(x) / SR + R.uniform(0.4, 2.6)
    return y


def nal():
    return tahta(0.12, R.uniform(480, 640), 0.018) + 0.6 * gum(0.12, 160, 90, 0.02)


def kisneme():
    s = 1.25
    f = egri(s, (0, 620), (0.15, 1150), (0.5, 950), (1.25, 480)) * (1 + 0.09 * np.sin(2 * np.pi * 11 * T(s)))
    faz = 2 * np.pi * np.cumsum(f) / SR
    y = sum(np.sin(k * faz) / k for k in range(1, 7))
    return (y + 0.3 * gurultu(s, 800, 4000)) * np.sin(np.pi * np.linspace(0, 1, N(s))) ** 0.6 * (0.7 + 0.3 * np.sin(2 * np.pi * 11 * T(s)))


def puflama():
    return gurultu(0.55, 150, 1600) * dus(0.55, 0.2, 0.05) * (0.55 + 0.45 * np.sin(2 * np.pi * 24 * T(0.55)))


@ses("ortam_kamp", rms=0.05, dongu=True)
def _():
    s = 36
    ates = citirti(s, 11)
    uzak = suz(mirilti(s, 6), 180, 1300) * 0.16
    for t, x, g in ((6, kisneme(), 0.13), (9.2, puflama(), 0.10), (24, puflama(), 0.13), (29, kisneme(), 0.07)):
        koy(uzak, suz(x, 200, 2600), t, g, True)
    for bas in (14.0, 25.5):
        for i in range(7):
            koy(uzak, nal(), bas + i * 0.31 + (0.09 if i % 2 else 0), 0.10, True)
    for t in (3.3, 18.7, 31.4):
        koy(uzak, metal(0.5, 900, 0.08), t, 0.03, True)
    a, b = yanki(uzak, 1.6, 0.7, 2500, True), yanki(uzak, 1.6, 0.7, 2500, True)
    return stereo(ates * 0.55 + (a + b) / 2, (a - b) / 2 + gurultu(s, 100, 700, -0.4) * 0.012)


@ses("ortam_ruzgar", rms=0.045, dongu=True)
def _():
    s = 32
    def r():
        e = yavas(s, 0.35)
        return gurultu(s, 60, 380, -0.5) * (0.25 + 0.5 * e) + gurultu(s, 350, 900) * 0.16 * e ** 2 + gurultu(s, 750, 1050) * 0.05 * yavas(s, 0.5) ** 3
    a, b = r(), r()
    return stereo((a + b) / 2, (a - b) / 3)


# --- Zindan ---
def adim(tok, ton):
    s = 0.17
    y = 0.8 * gum(s, ton * 1.6, ton, 0.025) + 0.5 * gurultu(s, 250, 2400) * dus(s, 0.014, 0.0008)
    koy(y, gurultu(0.06, 700, 4500) * dus(0.06, 0.012, 0.003), tok, 0.22)
    return yanki(y, 0.28, 0.12)


@ses("adim_tas_1", 0.6)
def _(): return adim(0.045, 95)
@ses("adim_tas_2", 0.6)
def _(): return adim(0.055, 108)
@ses("adim_tas_3", 0.6)
def _(): return adim(0.038, 86)


@ses("adim_saman", 0.25)
def _():
    y = gurultu(0.24, 1800, 8000) * dus(0.24, 0.06, 0.02) * 0.5
    for _ in range(16):
        koy(y, gurultu(0.02, 2500, 10000) * dus(0.02, 0.003), R.uniform(0, 0.17), R.uniform(0.2, 0.9))
    return y


def kirik(s, adet, lo, hi):
    y = gurultu(s, 900, 9000) * dus(s, 0.018, 0.0004)
    for _ in range(adet):
        z = abs(R.exponential(0.09))
        koy(y, metal(0.12, R.uniform(lo, hi), 0.014, 5, 0.05), z, 0.7 * np.exp(-z / 0.16) * R.uniform(0.4, 1))
    return y


@ses("comlek_kirik", 0.9)
def _(): return yanki(kirik(0.55, 26, 1100, 3600) + 0.8 * tahta(0.55, 420, 0.03), 0.5, 0.18, 6000)


@ses("tangir", 0.9)
def _():
    y = sus(1.7)
    for t, g, f in ((0, 1, 410), (0.27, 0.62, 455), (0.45, 0.4, 430), (0.57, 0.28, 470), (0.65, 0.18, 450), (0.71, 0.12, 460)):
        koy(y, metal(1.0, f, 0.24, 12, 0.03) + gurultu(1.0, 1500, 8000) * dus(1.0, 0.008), t, g)
    return yanki(y, 2.2, 0.55, 3800)


@ses("anahtar_al", 0.6)
def _():
    y = sus(0.75)
    for t, g in ((0, 1), (0.05, 0.6), (0.11, 0.85), (0.19, 0.5), (0.27, 0.65), (0.36, 0.3), (0.43, 0.2)):
        koy(y, metal(0.3, R.uniform(2300, 3900), 0.075, 6), t, g)
    return yanki(y, 0.4, 0.12, 8000)


@ses("kapi_parmaklik", 0.75)
def _():
    y = sus(1.5)
    koy(y, metal(0.3, 1150, 0.03) + 0.5 * tahta(0.3, 300), 0, 0.6)
    koy(y, gicirti(1.05, (45, 85, 130, 95, 60), (680, 1120, 1730, 2650)), 0.12, 0.5)
    koy(y, metal(0.5, 340, 0.13, 12), 1.13, 0.75)
    return yanki(y, 1.2, 0.3)


@ses("kapi_demir", 0.85)
def _():
    y = sus(2.6)
    for t, g in ((0, 0.45), (0.16, 0.55), (0.42, 1)):
        koy(y, metal(0.4, 520 if t < 0.4 else 260, 0.05) + gum(0.4, 180, 85, 0.05), t, g)
    koy(y, gicirti(1.35, (18, 32, 48, 38, 25), (240, 410, 690, 1150), 0.02), 0.68, 0.55)
    koy(y, gurultu(1.4, 50, 260) * np.sin(np.pi * np.linspace(0, 1, N(1.4))), 0.68, 0.16)
    koy(y, gum(0.6, 120, 48, 0.2) + 0.35 * metal(0.6, 190, 0.14), 2.02, 1.1)
    return yanki(y, 1.8, 0.35, 3000)


@ses("kapi_kilitli", 0.6)
def _():
    y = sus(0.42)
    for t, g in ((0, 0.8), (0.07, 0.5), (0.17, 1), (0.23, 0.6)):
        koy(y, metal(0.15, R.uniform(700, 950), 0.02) + 0.6 * tahta(0.15, 230, 0.03), t, g)
    return yanki(y, 0.4, 0.12)


@ses("horlama", 0.45, dongu=True)
def _():
    s = 4.0
    y = sus(s)
    al = gurultu(1.5, 140, 1100, -0.3) * (0.35 + 0.65 * np.maximum(0, cal(egri(1.5, (0, 24), (1.5, 33)))) ** 2)
    koy(y, al * np.sin(np.pi * np.linspace(0, 1, N(1.5))) ** 0.8, 0.1, 0.5)
    koy(y, gurultu(1.3, 500, 2600) * np.sin(np.pi * np.linspace(0, 1, N(1.3)) ** 0.6), 2.0, 0.09)
    return y


@ses("kilic_bileme", 0.4, dongu=True)
def _():
    s = 2.4
    y = sus(s)
    for t, d, f in ((0.05, 0.85, 1.0), (1.2, 0.95, 0.93)):
        zarf = np.sin(np.pi * np.linspace(0, 1, N(d)) ** 0.7) * (0.75 + 0.25 * gurultu(d, 20, 70).clip(-1, 1))
        x = gurultu(d, 2300 * f, 7500) * 0.35
        x += sum(np.sin(2 * np.pi * k * f * T(d) + 2 * np.cumsum(gurultu(d, 5, 40)) / SR * 20) * a for k, a in ((2850, 0.22), (4310, 0.16), (6120, 0.1)))
        koy(y, x * zarf, t, 1, True)
    return yanki(y, 0.6, 0.18, 7000, True)


def baloncuk(lo, hi, s=0.09):
    f = R.uniform(lo, hi)
    return cal(np.linspace(f, f * 1.7, N(s))) * dus(s, s / 4, 0.004)


@ses("ot_katma", 0.4)
def _():
    y = sus(0.75)
    koy(y, gurultu(0.25, 2500, 8000) * dus(0.25, 0.07, 0.03), 0, 0.13)
    for t in (0.16, 0.25, 0.32, 0.45, 0.52):
        koy(y, baloncuk(600, 1300), t, R.uniform(0.4, 1))
        koy(y, gurultu(0.05, 1500, 6000) * dus(0.05, 0.01), t, 0.12)
    return yanki(y, 0.4, 0.15)


@ses("icme", 0.55)
def _():
    y = sus(1.55)
    for t in (0, 0.48, 0.96):
        koy(y, gurultu(0.16, 900, 4500) * np.sin(np.pi * np.linspace(0, 1, N(0.16))), t, 0.10)
        koy(y, cal(egri(0.15, (0, 190), (0.05, 330), (0.15, 160))) * dus(0.15, 0.05, 0.008), t + 0.17, 0.9)
        koy(y, baloncuk(380, 620, 0.07), t + 0.22, 0.5)
    koy(y, insan([("h", 0.08), ("a", 0.3)], (135, 100), 0.05) * np.linspace(1, 0, N(0.38)), 1.17, 0.35)
    return y


@ses("bayilma", 0.85)
def _():
    y = sus(1.35)
    koy(y, insan([("o", 0.18), ("h", 0.16)], (150, 95), 0.1), 0, 0.3)
    koy(y, gurultu(0.3, 300, 2200) * dus(0.3, 0.1, 0.08), 0.18, 0.10)
    koy(y, gum(0.6, 130, 46, 0.12) + 0.3 * gurultu(0.6, 80, 900) * dus(0.6, 0.03), 0.5, 1.2)
    koy(y, gum(0.4, 110, 60, 0.07), 0.68, 0.5)
    for t in (0.52, 0.6, 0.73, 0.85):
        koy(y, metal(0.25, R.uniform(900, 1700), 0.04), t, 0.12)
    return yanki(y, 0.8, 0.2, 2500)


@ses("mesale_sondur", 0.5)
def _():
    y = gurultu(0.8, 2200, 9000) * dus(0.8, 0.17, 0.008) * 0.5 + gurultu(0.8, 150, 700) * dus(0.8, 0.06) * 0.35
    for _ in range(9):
        koy(y, gurultu(0.02, 2000, 9000) * dus(0.02, 0.003), R.uniform(0, 0.5), 0.4)
    return y


@ses("golge_dal", 0.7)
def _():
    """İçeri çekilen nefes, suya batar gibi derin bir "tup", ardından karanlıkta sönen uğultu."""
    y = sus(1.3)
    y[:N(0.17)] += gurultu(0.17, 250, 1500) * np.linspace(0, 1, N(0.17)) ** 2 * 0.35
    y[:N(0.17)] += cal(np.linspace(420, 130, N(0.17))) * np.linspace(0, 1, N(0.17)) * 0.35
    koy(y, gum(0.7, 150, 44, 0.16), 0.15, 1.1)
    koy(y, gurultu(1.0, 80, 420) * dus(1.0, 0.22, 0.02), 0.16, 0.35)
    for f, g in ((110, 0.22), (116.5, 0.16), (164.8, 0.12)):  # gergin, karanlık akor
        koy(y, np.sin(2 * np.pi * f * (1 - 0.03 * T(1.1)) * T(1.1)) * dus(1.1, 0.35, 0.08), 0.18, g)
    return yanki(suz(y, 35, 1600), 1.6, 0.45, 700)


@ses("golge_cik", 0.45)
def _():
    y = gurultu(0.4, 300, 2200) * np.linspace(0, 1, N(0.4)) ** 1.5 * np.clip((0.4 - T(0.4)) / 0.09, 0, 1) * 0.3
    y += cal(np.linspace(95, 330, N(0.4))) * np.sin(np.pi * np.linspace(0, 1, N(0.4))) * 0.45
    return yanki(y, 0.6, 0.2, 2000)


@ses("golge_ici", rms=0.10, dongu=True)
def _():
    """Gölgenin içi: boğuk, derin uğultu."""
    s = 10
    t = T(s)
    y = sum(np.sin(2 * np.pi * round(f * s) / s * t) * g for f, g in ((55, 0.7), (82.4, 0.4), (110.1, 0.35), (116.6, 0.18), (165, 0.12)))
    return y * (0.6 + 0.4 * yavas(s, 0.4)) + gurultu(s, 90, 380, -0.3) * 0.35 * (0.4 + 0.6 * yavas(s, 0.5))


@ses("golge_kalp", 0.6, dongu=True)
def _():
    """Kalp atışı. Nefes azaldıkça kod hızlandırır."""
    y = sus(1.0)
    koy(y, gum(0.3, 105, 52, 0.06) + 0.3 * gum(0.3, 190, 120, 0.03), 0.02, 1)
    koy(y, gum(0.3, 92, 48, 0.055) + 0.3 * gum(0.3, 170, 105, 0.03), 0.27, 0.65)
    return suz(y, 35, 600)


@ses("masa_gir", 0.5)
def _():
    y = sus(0.6)
    koy(y, gurultu(0.4, 700, 4200) * np.sin(np.pi * np.linspace(0, 1, N(0.4))) * (0.4 + 0.6 * yavas(0.4, 12)), 0, 0.24)
    koy(y, tahta(0.25, 190, 0.05), 0.22, 0.6)
    koy(y, gicirti(0.22, (70, 110), (480, 900, 1500)), 0.34, 0.16)
    return yanki(y, 0.3, 0.1)


@ses("gardiyan_farketti", 0.75)
def _():
    """Şüphe (?): meraklı, yükselen "hmm?" ve iki yumuşak tel."""
    y = sus(0.75)
    koy(y, insan([("m", 0.16), ("ı", 0.1), ("m", 0.22)], (112, 118, 132, 200), 0.15), 0, 1)
    koy(y, ud(hz("E3"), 0.5), 0.02, 0.4)
    koy(y, ud(hz("B4"), 0.5), 0.22, 0.45)
    return yanki(suz(y, 80, 3000), 0.5, 0.15)


@ses("gardiyan_kovala", 0.85)
def _():
    """Fark etme (!): sert "HEY!", davul ve gergin tel kümesi."""
    y = sus(0.8)
    koy(y, insan([("h", 0.04), ("e", 0.2), ("y", 0.14)], (230, 300, 285, 200), 0.6), 0.02, 0.9)
    koy(y, davul("dum"), 0, 0.9)
    for f in (hz("A3"), hz("A3") * 1.06, hz("E3")):
        koy(y, ud(f, 0.7), 0, 0.45)
    return yanki(suz(y, 50, 3600), 0.8, 0.2)


@ses("yakalandin", 0.95)
def _(): return yanki(gum(1.3, 150, 50, 0.32) + 0.35 * gum(1.3, 230, 96, 0.12) + 0.3 * gurultu(1.3, 70, 1100) * dus(1.3, 0.025), 1.6, 0.3, 1800)


# --- Avlu, surlar, kule ---
@ses("bulut_geliyor", 0.6)
def _():
    s = 1.9  # 1,5 saniyede doruğa çıkar: "şimdi geç"
    z = egri(s, (0, 0.05), (1.5, 1), (1.9, 0)) ** 1.6
    y = sus(s)
    for i in range(6):
        a, b = i / 6, (i + 1) / 6
        pencere = np.clip(1 - np.abs(np.linspace(0, 6, N(s)) - i - 0.5), 0, 1)
        y += gurultu(s, 180 + 520 * a, 420 + 1000 * b) * pencere
    y = y * z * 0.6 + cal(egri(s, (0, 175), (1.5, 392), (1.9, 370))) * z * 0.38
    return yanki(y, 1.0, 0.25, 2500)


@ses("bulut_gidiyor", 0.5)
def _():
    y = sus(0.9)  # iki tiz, inen çan: ay geri geliyor
    for t, f in ((0, 1760), (0.17, 1319)):
        x = sum(np.sin(2 * np.pi * f * k * T(0.7)) * dus(0.7, 0.16 / k ** 0.6) * a for k, a in ((1, 1), (2.76, 0.35), (5.4, 0.12)))
        koy(y, x, t, 0.8)
    return yanki(y, 0.9, 0.25, 6000)


@ses("ates", 0.4, dongu=True)
def _(): return citirti(8, 15)
@ses("asker_konusma", 0.4, dongu=True)
def _(): return yanki(suz(mirilti(12, 3), 130, 2000), 0.5, 0.2, 2000, True)


@ses("merdiven", 0.20)
def _():
    y = sus(1.9)  # taşa basan taban: tok gövde + net ama yumuşak temas, adımlar uzaklaşır
    for i in range(6):
        x = 0.7 * gum(0.2, 150 + 10 * (i % 2), 85, 0.03)
        x += 0.8 * gurultu(0.2, 350, 1500) * dus(0.2, 0.028, 0.003)  # taşın sesi
        x += 0.35 * gurultu(0.2, 1500, 3200) * dus(0.2, 0.012, 0.003)  # tabanın sürtünmesi
        koy(y, x, i * 0.27 + R.uniform(0, 0.015), 1 - 0.12 * i)
    return suz(yanki(y, 0.5, 0.12, 2200), 60, 3400)


@ses("sandik_ac", 0.7)
def _():
    y = sus(1.75)
    koy(y, metal(0.2, 1250, 0.025), 0, 0.5)
    koy(y, metal(0.3, 620, 0.05) + tahta(0.3, 260), 0.17, 0.8)
    koy(y, gicirti(1.0, (28, 45, 75, 55), (310, 560, 930, 1480), 0.014), 0.42, 0.6)
    koy(y, tahta(0.35, 140, 0.09), 1.4, 1)
    return yanki(y, 0.8, 0.2)


@ses("harita_ac", 0.45)
def _():
    y = gurultu(0.85, 1300, 7500) * (yavas(0.85, 14) ** 2.2) * np.sin(np.pi * np.linspace(0, 1, N(0.85)) ** 0.6) * 0.4
    for _ in range(30):
        koy(y, gurultu(0.02, 2000, 9000) * dus(0.02, 0.003), R.uniform(0.02, 0.75), R.uniform(0.1, 0.7))
    for t in (0, 0.62):  # açılırken ve gerilince çıkan şak
        koy(y, gurultu(0.09, 500, 5000) * dus(0.09, 0.02), t, 0.7)
    return y


@ses("general_bagir", 0.95)
def _():
    h = [("y", 0.07), ("a", 0.12), ("k", 0.07), ("a", 0.12), ("l", 0.06), ("a", 0.17), ("y", 0.07), ("ı", 0.13), ("n", 0.08),
         ("o", 0.17), ("n", 0.07), ("u", 0.36), (" ", 0.05)]
    return yanki(insan(h, (185, 215, 240, 262, 250, 270, 262, 215, 165), 0.8, 0.97), 1.8, 0.3, 3000)


@ses("boru", 0.85)
def _():
    s = 3.4
    t = T(s)
    f = egri(s, (0, 138), (0.12, 146.8), (0.7, 146.8), (0.82, 220), (2.8, 220), (3.4, 208)) * (1 + 0.004 * np.sin(2 * np.pi * 5 * t))
    guc = egri(s, (0, 0), (0.08, 0.75), (0.7, 0.7), (0.85, 0.9), (2.2, 1), (2.9, 0.8), (3.4, 0))
    faz = 2 * np.pi * np.cumsum(f) / SR
    y = sum(np.sin(k * faz + 0.3 * k) * k ** -0.7 * np.exp(-k * (1 - guc) * 0.45) * np.exp(-((k * 190 - 750) / 1300) ** 2) for k in range(1, 20))
    return yanki(np.tanh((y + 0.06 * gurultu(s, 200, 2500)) * guc * 0.6), 2.4, 0.4, 2600)


@ses("hatira", 0.5)
def _():
    y = sus(1.6)  # yükselen dört tel ve bir çan
    for i, nota in enumerate(("A3", "C3", "E3", "A4")):
        koy(y, ud(hz(nota) * 2, 1.2), i * 0.09, 0.6)
    koy(y, np.sin(2 * np.pi * hz("E3") * 4 * T(1.1)) * dus(1.1, 0.3, 0.004), 0.36, 0.22)
    return yanki(y, 1.2, 0.3, 5000)


# --- Konuşma: her harfte çalan kısa sesler ---
def harf(f, kare, tiz, s=0.058, kir=0.0):
    t = T(s)
    y = np.tanh(kare * np.sin(2 * np.pi * f * t)) + 0.35 * np.sin(4 * np.pi * f * t) + kir * gurultu(s, f, tiz)
    return suz(y * np.clip(t / 0.004, 0, 1) * np.clip((s - t) / 0.03, 0, 1), 60, tiz)


@ses("konus_joscelin", 0.32)
def _(): return harf(294, 1.2, 2200)
def hece(harfi, f, s, bagir, boy=1.0, catlak=0.0, cat=33):
    """Tek hecelik mırıltı. boy < 1: iri gövde. catlak: boğaz hırıltısı."""
    y = insan([(harfi, s)], (f * 1.06, f, f * 0.9), bagir, boy)
    y *= 1 - catlak * (0.5 + 0.5 * np.cos(2 * np.pi * cat * T(s)))
    return suz(y * np.clip(T(s) / 0.005, 0, 1) * np.clip((s - T(s)) / 0.03, 0, 1), 60, 2600)


def konusan(ad, tepe, f):
    for i, harfi in enumerate("oau", 1):
        ses(f"konus_{ad}_{i}", tepe)(lambda h=harfi: f(h))


# Gardiyan: kalın, kaba. Devriye: çok kalın, ağır ve sakin. Bileyici: hırıltılı, metalik. General: en iri, yankılı.
konusan("gardiyan", 0.5, lambda h: hece(h, 88, 0.085, 0.45, 0.9, 0.45))
konusan("devriye", 0.5, lambda h: hece(h, 72, 0.1, 0.2, 0.84))
konusan("bileyici", 0.45, lambda h: hece(h, 104, 0.075, 0.75, 0.97, 0.75, 52) + 0.10 * metal(0.075, 640, 0.02, 4))
konusan("general", 0.6, lambda h: yanki(hece(h, 64, 0.11, 0.95, 0.8, 0.3, 27), 0.12, 0.25, 1200))
konusan("tutsak", 0.32, lambda h: hece(h, 205, 0.065, 0.05, 1.08) + 0.12 * gurultu(0.065, 700, 3500) * dus(0.065, 0.03, 0.01))


def golge_sesi(f, harfi):
    """Gölge: karanlıktan gelen kalın fısıltı. İki kaymış ses üst üste, altta derin titreşim, uzun karanlık yankı."""
    d = 0.17
    y = sus(0.5)
    zarf = np.sin(np.pi * np.linspace(0, 1, N(d)) ** 0.8)
    for k, g, z in ((1, 0.8, 0), (1.03, 0.5, 0.012), (0.5, 0.6, 0.004)):
        x = insan([(harfi, d)], (f * k * 1.04, f * k, f * k * 0.92), 0.05, 0.86)
        koy(y, x[:N(d)] * zarf[:len(x)], z, g)
    koy(y, gurultu(0.2, 500, 2600) * np.sin(np.pi * np.linspace(0, 1, N(0.2))) ** 2, 0, 0.16)  # fısıltı
    koy(y, np.sin(2 * np.pi * f * 1.414 * T(0.45)) * dus(0.45, 0.14, 0.05), 0.02, 0.10)  # tekinsiz aralık
    return yanki(suz(y, 50, 2600), 1.3, 0.5, 1300)


for _i, (_f, _h) in enumerate(((123, "u"), (110, "o"), (130, "a")), 1):
    ses(f"konus_golge_{_i}", 0.45)(lambda f=_f, h=_h: golge_sesi(f, h))


@ses("orcik_ye", 0.5, dongu=True)
def _():
    """Ağzı dolu dolu orcik yeme: ceviz çıtırtısı, şapırtı, keyifli "nam nam"."""
    y = sus(3.0)
    for i, z in enumerate((0.05, 0.42, 0.8, 1.18, 1.62, 2.0, 2.38)):
        for _ in range(9 if i % 3 == 0 else 4):  # ceviz
            koy(y, gurultu(0.02, 900, 4200) * dus(0.02, 0.004), z + abs(R.normal(0, 0.035)), R.uniform(0.15, 0.5), True)
        koy(y, gurultu(0.13, 350, 1700) * np.sin(np.pi * np.linspace(0, 1, N(0.13))) ** 2, z + 0.1, 0.4, True)  # şapırtı
        koy(y, cal(np.linspace(260, 520, N(0.05))) * dus(0.05, 0.015, 0.004), z + 0.2, 0.22, True)
    for z, f in ((0.06, 128), (0.44, 118), (1.64, 132), (2.02, 116)):
        koy(y, insan([("m", 0.07), ("a", 0.12), ("m", 0.12)], (f, f * 1.08, f * 0.92), 0.2, 0.92), z, 0.45, True)
    return y


@ses("joscelin_gul", 0.6)
def _():
    """Orciği aşırınca: içinden, muzip "heh heh heh heee"."""
    y = sus(1.25)
    for z, f, d, g in ((0, 205, 0.09, 0.8), (0.17, 228, 0.09, 1), (0.34, 214, 0.09, 0.9), (0.51, 196, 0.09, 0.8), (0.70, 182, 0.24, 0.65)):
        x = insan([("h", 0.04), ("e", d)], (f * 1.08, f, f * 0.88), 0.15, 1.04)
        koy(y, x * np.clip((len(x) - np.arange(len(x))) / N(0.05), 0, 1), z, g)
    return yanki(suz(y, 110, 4200), 0.4, 0.12)


@ses("konusma_gec", 0.3)
def _():
    y = sus(0.16)
    koy(y, harf(523, 0.8, 2600, 0.06), 0, 0.8)
    koy(y, harf(784, 0.8, 2600, 0.09), 0.05, 1)
    return y


# --- Kaçış koşusu ---
@ses("saman_dus", 0.6)
def _():
    y = gurultu(0.9, 900, 5500) * dus(0.9, 0.16, 0.004) * 0.45 + 0.9 * np.pad(gum(0.4, 120, 50, 0.08), (0, N(0.9) - N(0.4)))
    for _ in range(40):
        koy(y, gurultu(0.03, 1800, 7000) * dus(0.03, 0.005), abs(R.exponential(0.2)), R.uniform(0.1, 0.5))
    return y


@ses("esek", 0.6)
def _():
    y = sus(2.1)
    for i, (t, d, a, b) in enumerate(((0, 0.3, 620, 760), (0.34, 0.36, 300, 240), (0.78, 0.3, 640, 780), (1.12, 0.38, 290, 225), (1.56, 0.4, 260, 190))):
        f = np.linspace(a, b, N(d)) * (1 + 0.03 * gurultu(d, 15, 60))
        faz = 2 * np.pi * np.cumsum(f) / SR
        x = sum(np.sin(k * faz + k) / k ** 0.7 * np.exp(-((k * f - 1000) / 900) ** 2) for k in range(1, 9))
        koy(y, (x + 0.25 * gurultu(d, 500, 2500)) * np.sin(np.pi * np.linspace(0, 1, N(d))) ** 0.5, t, 0.9 if i % 2 == 0 else 0.7)
    return yanki(suz(y, 150, 2800), 0.5, 0.12)


@ses("kosu", 0.55, dongu=True)
def _():
    y = sus(1.6)
    for i in range(8):
        koy(y, adim(0.035, 92 if i % 2 else 104), i * 0.2, R.uniform(0.85, 1), True)
    return y


@ses("zipla", 0.5)
def _():
    z = np.sin(np.pi * np.linspace(0, 1, N(0.26)) ** 0.6)
    y = gurultu(0.26, 600, 3000) * z * 0.35 + cal(np.linspace(170, 340, N(0.26))) * z * 0.25
    koy(y, gurultu(0.05, 300, 2500) * dus(0.05, 0.01), 0, 0.4)
    return y


@ses("kutu_carp", 0.95)
def _():
    y = sus(0.95)
    koy(y, tahta(0.4, 150, 0.09) + gum(0.4, 160, 70, 0.06) + 0.8 * gurultu(0.4, 400, 6000) * dus(0.4, 0.02, 0.0004), 0, 1)
    for _ in range(18):
        z = abs(R.exponential(0.14)) + 0.015
        koy(y, tahta(0.18, R.uniform(280, 950), 0.022), z, 0.65 * np.exp(-z / 0.28) * R.uniform(0.4, 1))
    return yanki(y, 0.4, 0.12)


@ses("kalabalik_kovala", 0.7, dongu=True)
def _():
    s = 8
    b = sus(s)
    for _ in range(34):
        h = [("h", 0.05), (R.choice(list("aeo")), R.uniform(0.2, 0.5)), (R.choice(list("yı")), R.uniform(0.08, 0.25))]
        f = R.uniform(150, 260)
        koy(b, insan(h, (f * 0.9, f * 1.15, f, f * 0.8), 0.7, R.uniform(0.92, 1.08)), R.uniform(0, s), R.uniform(0.2, 0.7), True)
    b = suz(b, 200, 2800) * 0.55
    for _ in range(130):
        koy(b, adim(0.04, R.uniform(70, 115)), R.uniform(0, s), R.uniform(0.15, 0.5), True)
    for _ in range(80):
        koy(b, metal(0.15, R.uniform(1300, 3000), 0.025, 6), R.uniform(0, s), R.uniform(0.03, 0.13), True)
    return yanki(b, 0.9, 0.3, 3000, True)


@ses("suya_atlama", 0.95)
def _():
    y = sus(2.5)
    koy(y, gurultu(0.55, 400, 1800) * egri(0.55, (0, 0.05), (0.5, 1), (0.55, 0)) ** 1.5, 0, 0.16)
    d = 1.9
    koy(y, gurultu(d, 250, 7000, -0.35) * dus(d, 0.28, 0.006) + 0.8 * np.pad(gum(0.7, 140, 45, 0.15), (0, N(d) - N(0.7))), 0.55, 0.9)
    for _ in range(45):
        z = abs(R.exponential(0.4)) + 0.1
        koy(y, baloncuk(260, 1100, R.uniform(0.05, 0.13)), 0.55 + z, 0.4 * np.exp(-z / 0.7) * R.uniform(0.3, 1))
    return yanki(y, 0.9, 0.18, 4000)


def bitir(x, tepe, rms, dongu):
    x = np.atleast_2d(x.T).T.astype(float)
    x -= x.mean(0)
    if not dongu:  # baştaki boşluğu ve sondaki sessizliği kes
        g = np.abs(x).max(1)
        v = np.nonzero(g > g.max() * 0.004)[0]
        x = x[v[0]:v[-1] + 1]
        a, b = min(44, len(x)), min(900, len(x))
        x[:a] *= np.linspace(0, 1, a)[:, None]
        x[-b:] *= np.linspace(1, 0, b)[:, None]
    if rms:
        x *= rms / np.sqrt(np.mean(x ** 2))
        x = np.where(np.abs(x) > 0.6, np.sign(x) * (0.6 + 0.35 * np.tanh((np.abs(x) - 0.6) / 0.35)), x)
    else:
        x *= tepe / np.abs(x).max()
    return x


def main():
    global R
    CIKTI.mkdir(parents=True, exist_ok=True)
    for ad in sys.argv[1:] or SESLER:
        f, tepe, rms, dongu = SESLER[ad]
        R = np.random.default_rng(zlib.crc32(ad.encode()))
        x = bitir(f(), tepe, rms, dongu)
        ogg = ad.startswith(("muzik_", "ortam_"))
        yol = CIKTI / (ad + (".ogg" if ogg else ".wav"))
        with sf.SoundFile(yol, "w", SR, x.shape[1], format="OGG" if ogg else "WAV", subtype="VORBIS" if ogg else "PCM_16") as d:
            for i in range(0, len(x), 8192):
                d.write(x[i:i + 8192])
        print(f"{yol.name:26s} {len(x) / SR:6.2f} sn", flush=True)
    satir = "\n".join(f'<p><b>{y.stem}</b><br><audio controls preload="none"{" loop" if y.stem in SESLER and SESLER[y.stem][3] else ""} src="../Assets/_Game/Audio/Resources/Ses/{y.name}"></audio></p>'
                       for y in sorted(CIKTI.iterdir()) if y.suffix in (".wav", ".ogg"))
    (Path(__file__).parent / "sesleri_dinle.html").write_text(
        f'<!doctype html><html lang="tr"><meta charset="utf-8"><title>Oyunun sesleri</title><style>body{{font:16px sans-serif;columns:3 300px;margin:2em}}p{{break-inside:avoid;margin:0 0 1em}}</style>\n{satir}\n</html>\n', encoding="utf8")


main()
