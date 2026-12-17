"""Synthesize original looping ambience beds for the Nilgiris test region.

Pure standard-library DSP (no numpy) so it runs under Unreal's bundled Python.
Every sound is generated from filtered noise and simple oscillators, which makes
them original assets - no sampling of third-party recordings. They are TEMP
placeholders for audio design and must be replaced by recorded/licensed beds.
"""

from __future__ import annotations

import math
import os
import random
import struct
import wave

RATE = 22050
OUT_DIR = os.path.join(
    os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
    "Generated",
    "Audio",
)


def circular_noise(n: int, seed: int) -> list[float]:
    rng = random.Random(seed)
    return [rng.uniform(-1.0, 1.0) for _ in range(n)]


def smooth_circular(data: list[float], passes: int) -> list[float]:
    n = len(data)
    out = list(data)
    for _ in range(passes):
        prev = out[-1]
        new = [0.0] * n
        for i in range(n):
            nxt = out[(i + 1) % n]
            new[i] = 0.25 * prev + 0.5 * out[i] + 0.25 * nxt
            prev = out[i]
        out = new
    return out


def normalize(data: list[float], peak: float = 0.85) -> list[float]:
    top = max(abs(v) for v in data) or 1.0
    scale = peak / top
    return [v * scale for v in data]


def add_sweep(data, start, dur, f0, f1, amp, rate=RATE):
    """Sine chirp with a cosine envelope, wrapped circularly for seamless loops."""
    n = len(data)
    count = int(dur * rate)
    phase = 0.0
    for k in range(count):
        t = k / count
        f = f0 + (f1 - f0) * t
        phase += 2.0 * math.pi * f / rate
        env = math.sin(math.pi * t) ** 2
        idx = (start + k) % n
        data[idx] += amp * env * math.sin(phase)


def wind_bed(n, seed, rumble=0.55, hiss=0.22, gust=5, base=0.55):
    low = smooth_circular(circular_noise(n, seed), 180)
    mid = smooth_circular(circular_noise(n, seed + 1), 40)
    hi = circular_noise(n, seed + 2)
    hi = [h - m for h, m in zip(hi, smooth_circular(hi, 3))]
    out = []
    for i in range(n):
        mod = base + (1.0 - base) * 0.5 * (1.0 + math.sin(2.0 * math.pi * gust * i / n))
        mod2 = base + (1.0 - base) * 0.5 * (1.0 + math.sin(2.0 * math.pi * (gust * 2 + 1) * i / n + 1.3))
        out.append(rumble * low[i] * mod + hiss * mid[i] * mod2 + 0.05 * hi[i] * mod)
    return out


def forest_bed(duration=15.0):
    n = int(duration * RATE)
    data = wind_bed(n, 21, rumble=0.6, hiss=0.2, gust=7, base=0.45)
    rng = random.Random(99)
    # distant warbler phrases
    for _ in range(9):
        start = rng.randrange(0, n)
        f0 = rng.uniform(2300, 3400)
        for k in range(rng.randint(3, 5)):
            add_sweep(data, start + int(k * 0.11 * RATE), rng.uniform(0.05, 0.09),
                      f0, f0 * rng.uniform(1.05, 1.35), rng.uniform(0.05, 0.09))
    # far-off barbet "kutroo" pairs
    for _ in range(3):
        start = rng.randrange(0, n)
        add_sweep(data, start, 0.16, 760, 690, 0.10)
        add_sweep(data, start + int(0.24 * RATE), 0.20, 780, 660, 0.08)
    return normalize(data, 0.75)


def grassland_bed(duration=12.0):
    n = int(duration * RATE)
    data = wind_bed(n, 31, rumble=0.35, hiss=0.4, gust=9, base=0.35)
    rng = random.Random(7)
    # grass rustle: short bursts of band-shaped noise
    for _ in range(26):
        start = rng.randrange(0, n)
        length = int(rng.uniform(0.25, 0.7) * RATE)
        burst = circular_noise(length, rng.randrange(10_000))
        burst = [b - s for b, s in zip(burst, smooth_circular(burst, 6))]
        for k, v in enumerate(burst):
            env = math.sin(math.pi * k / length) ** 2
            data[(start + k) % n] += 0.10 * env * v
    # lark song high above
    for _ in range(4):
        start = rng.randrange(0, n)
        add_sweep(data, start, 0.55, 3900, 5200, 0.05)
        add_sweep(data, start + int(0.6 * RATE), 0.35, 4800, 3600, 0.04)
    return normalize(data, 0.72)


def stream_bed(duration=10.0):
    n = int(duration * RATE)
    water = smooth_circular(circular_noise(n, 51), 6)
    bubbles = circular_noise(n, 52)
    data = []
    for i in range(n):
        swirl = 0.55 + 0.45 * math.sin(2.0 * math.pi * 3 * i / n)
        bub = 0.5 + 0.5 * math.sin(2.0 * math.pi * 23 * i / n + 0.7)
        data.append(0.7 * water[i] * swirl + 0.18 * bubbles[i] * bub * swirl)
    rng = random.Random(13)
    for _ in range(40):
        start = rng.randrange(0, n)
        add_sweep(data, start, rng.uniform(0.03, 0.09), rng.uniform(500, 900),
                  rng.uniform(1200, 2200), rng.uniform(0.05, 0.12))
    return normalize(data, 0.7)


def write_wav(path: str, data: list[float]) -> None:
    frames = bytearray()
    for v in data:
        s = max(-32767, min(32767, int(round(v * 32767.0))))
        frames += struct.pack("<h", s)
    with wave.open(path, "wb") as handle:
        handle.setnchannels(1)
        handle.setsampwidth(2)
        handle.setframerate(RATE)
        handle.writeframes(bytes(frames))


def main() -> None:
    os.makedirs(OUT_DIR, exist_ok=True)
    items = {
        "Amb_ForestLoop_TEMP": forest_bed(),
        "Amb_GrasslandWindLoop_TEMP": grassland_bed(),
        "Amb_StreamLoop_TEMP": stream_bed(),
    }
    for name, data in items.items():
        path = os.path.join(OUT_DIR, name + ".wav")
        write_wav(path, data)
        rms = math.sqrt(sum(v * v for v in data) / len(data))
        print("%-30s %6.2fs  rms=%.3f  %s" % (name, len(data) / RATE, rms, path))


if __name__ == "__main__":
    main()
