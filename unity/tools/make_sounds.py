#!/usr/bin/env python3
"""Synthesize the game's sound effects as small WAV files.

Stdlib only (wave, struct, math, random). Every clip is 22050 Hz mono
16-bit, under 1.5 s, peak-normalized to 0.9 so nothing clips.
Files are written to Assets/Resources/Audio/ (so Unity's Resources.Load
finds them) and mirrored to Assets/Audio/.

Run:  python3 tools/make_sounds.py
"""
import math
import os
import random
import struct
import wave

SR = 22050
random.seed(20261215)

HERE = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.dirname(HERE)
OUT_DIRS = [
    os.path.join(PROJECT, "Assets", "Resources", "Audio"),
    os.path.join(PROJECT, "Assets", "Audio"),
]


# ---------- tiny DSP helpers ----------

def buf(seconds):
    return [0.0] * int(seconds * SR)


def add(dst, src, at=0.0, gain=1.0):
    off = int(at * SR)
    for i, v in enumerate(src):
        j = off + i
        if 0 <= j < len(dst):
            dst[j] += v * gain


def env_exp(n, tau):
    """Exponential decay envelope, tau in seconds."""
    return [math.exp(-(i / SR) / tau) for i in range(n)]


def env_adsr(n, attack, release):
    a = max(1, int(attack * SR))
    r = max(1, int(release * SR))
    out = []
    for i in range(n):
        v = 1.0
        if i < a:
            v = i / a
        if i > n - r:
            v = min(v, (n - i) / r)
        out.append(v)
    return out


def tone(dur, f0, f1=None, harmonics=(1.0,), tau=None, attack=0.004):
    """Sine sweep f0 -> f1 (exponential), optional harmonic weights."""
    n = int(dur * SR)
    if f1 is None:
        f1 = f0
    out = [0.0] * n
    phase = 0.0
    for i in range(n):
        t = i / n
        f = f0 * (f1 / f0) ** t if f0 > 0 and f1 > 0 else f0
        phase += 2.0 * math.pi * f / SR
        v = 0.0
        for k, w in enumerate(harmonics, start=1):
            v += w * math.sin(phase * k)
        out[i] = v
    env = env_exp(n, tau) if tau else env_adsr(n, attack, 0.03)
    return [o * e for o, e in zip(out, env)]


def noise(dur, seed=None):
    rng = random.Random(seed if seed is not None else random.random())
    return [rng.uniform(-1.0, 1.0) for _ in range(int(dur * SR))]


def lowpass(src, alpha):
    out = []
    y = 0.0
    for x in src:
        y += alpha * (x - y)
        out.append(y)
    return out


def highpass(src, alpha):
    lp = lowpass(src, alpha)
    return [x - y for x, y in zip(src, lp)]


def shaped(src, envelope):
    return [x * e for x, e in zip(src, envelope)]


def knock(dur=0.14, f0=200.0, f1=80.0, noise_amt=0.5, seed=1):
    """Woody knock: low sine drop + short filtered noise tick."""
    t = tone(dur, f0, f1, harmonics=(1.0, 0.35), tau=dur * 0.38)
    n = shaped(lowpass(noise(dur, seed), 0.55), env_exp(int(dur * SR), 0.012))
    return [a + noise_amt * b for a, b in zip(t, n)]


# ---------- the sounds ----------

def s_chop():
    b = buf(0.30)
    add(b, knock(0.16, 190, 70, 0.8, seed=11))
    add(b, shaped(lowpass(noise(0.10, 12), 0.35), env_exp(int(0.10 * SR), 0.03)), gain=0.35)
    return b


def s_build():
    b = buf(0.50)
    add(b, knock(0.13, 230, 95, 0.6, seed=21), at=0.0)
    add(b, knock(0.15, 210, 85, 0.6, seed=22), at=0.17, gain=1.1)
    return b


def s_place():
    b = buf(0.35)
    add(b, knock(0.20, 140, 55, 0.45, seed=31))
    add(b, tone(0.22, 70, 45, tau=0.09), gain=0.7)
    return b


def s_hit():
    b = buf(0.28)
    add(b, tone(0.18, 115, 48, harmonics=(1.0, 0.25), tau=0.06))
    add(b, shaped(lowpass(noise(0.12, 41), 0.22), env_exp(int(0.12 * SR), 0.035)), gain=0.55)
    return b


def s_wolf_hit():
    # Yelp: bright pitch drop with a little vibrato, slightly rough.
    n = int(0.32 * SR)
    out = [0.0] * n
    phase = 0.0
    for i in range(n):
        t = i / n
        f = 760.0 * (300.0 / 760.0) ** t
        f *= 1.0 + 0.05 * math.sin(2 * math.pi * 28 * i / SR)
        phase += 2 * math.pi * f / SR
        out[i] = math.sin(phase) + 0.45 * math.sin(2 * phase) + 0.15 * math.sin(3 * phase)
    env = [min(1.0, i / (0.012 * SR)) * math.exp(-(i / SR) / 0.13) for i in range(n)]
    return [o * e for o, e in zip(out, env)]


def s_catapult():
    b = buf(0.85)
    # Whoosh: noise through a lowpass whose cutoff sweeps up then down.
    nsrc = noise(0.55, 51)
    whoosh = []
    y = 0.0
    for i, x in enumerate(nsrc):
        t = i / len(nsrc)
        alpha = 0.03 + 0.5 * math.sin(math.pi * min(1.0, t * 1.15)) ** 2
        y += alpha * (x - y)
        whoosh.append(y * math.sin(math.pi * min(1.0, t * 1.1)))
    add(b, whoosh, gain=1.5)
    add(b, knock(0.12, 260, 120, 0.7, seed=52), at=0.48)          # release snap
    add(b, tone(0.25, 300, 90, tau=0.08), at=0.48, gain=0.5)       # arm thump tail
    return b


def s_splash():
    b = buf(0.70)
    nsrc = lowpass(noise(0.65, 61), 0.18)
    n = len(nsrc)
    env = [math.sin(math.pi * (i / n)) ** 1.5 for i in range(n)]
    add(b, shaped(nsrc, env), gain=1.4)
    for k, at in enumerate((0.30, 0.44, 0.55)):                    # droplets
        add(b, tone(0.07, 950 - 120 * k, 420, tau=0.025), at=at, gain=0.35)
    return b


def s_catch():
    b = buf(0.40)
    add(b, tone(0.08, 480, 940, tau=0.05), gain=0.8)               # plip up
    add(b, tone(0.10, 880, 880, harmonics=(1.0, 0.3), tau=0.05), at=0.10)
    add(b, tone(0.14, 1318, 1318, harmonics=(1.0, 0.3), tau=0.07), at=0.19)
    return b


def s_craft():
    b = buf(0.45)
    add(b, knock(0.10, 320, 150, 0.4, seed=71), at=0.0, gain=0.8)
    add(b, knock(0.10, 300, 140, 0.4, seed=72), at=0.12, gain=0.8)
    add(b, tone(0.12, 990, 990, harmonics=(1.0, 0.25), tau=0.06), at=0.24, gain=0.7)
    return b


def s_click():
    return tone(0.05, 1250, 900, harmonics=(1.0, 0.2), tau=0.012)


def s_levelup():
    b = buf(0.75)
    for i, f in enumerate((523.25, 659.25, 783.99, 1046.5)):
        add(b, tone(0.30, f, f, harmonics=(1.0, 0.35, 0.12), tau=0.13), at=i * 0.09, gain=0.8)
    return b


def s_eat():
    b = buf(0.45)
    for at in (0.0, 0.19):
        add(b, shaped(lowpass(noise(0.13, 81), 0.30), env_exp(int(0.13 * SR), 0.045)), at=at, gain=0.9)
        add(b, tone(0.13, 290, 140, tau=0.05), at=at, gain=0.55)
    return b


def s_hurt():
    b = buf(0.30)
    add(b, tone(0.22, 165, 75, harmonics=(1.0, 0.5, 0.2), tau=0.08))
    add(b, shaped(highpass(noise(0.15, 91), 0.25), env_exp(int(0.15 * SR), 0.05)), gain=0.25)
    return b


def s_day_chime():
    b = buf(1.40)
    for at, f in ((0.0, 880.0), (0.35, 659.25)):
        add(b, tone(0.95, f, f, harmonics=(1.0, 0.42, 0.18, 0.06), tau=0.42), at=at, gain=0.8)
    return b


SOUNDS = {
    "chop": s_chop,
    "build": s_build,
    "place": s_place,
    "hit": s_hit,
    "wolf_hit": s_wolf_hit,
    "catapult": s_catapult,
    "splash": s_splash,
    "catch": s_catch,
    "craft": s_craft,
    "click": s_click,
    "levelup": s_levelup,
    "eat": s_eat,
    "hurt": s_hurt,
    "day_chime": s_day_chime,
}


def write_wav(path, samples):
    peak = max(1e-6, max(abs(s) for s in samples))
    scale = 0.9 / peak
    frames = b"".join(
        struct.pack("<h", int(max(-1.0, min(1.0, s * scale)) * 32767)) for s in samples
    )
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(frames)


def main():
    for d in OUT_DIRS:
        os.makedirs(d, exist_ok=True)
    for name, fn in SOUNDS.items():
        samples = fn()
        assert len(samples) / SR <= 1.5, (name, len(samples) / SR)
        for d in OUT_DIRS:
            write_wav(os.path.join(d, name + ".wav"), samples)
        print(f"{name}.wav  {len(samples) / SR:.2f}s")


if __name__ == "__main__":
    main()
