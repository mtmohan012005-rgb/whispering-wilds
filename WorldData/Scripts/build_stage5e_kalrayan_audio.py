"""Generate 3 seamless looping Stage 5E Kalrayan Hills ambient audio WAVs (22050 Hz mono PCM)."""

import math
import os
import wave
import numpy as np

OUT_DIR = r"D:\TheWhisperingWilds\WorldData\Generated\Audio"
RATE = 22050
SECONDS = 10.0
N = int(RATE * SECONDS)


def circular_band_noise(n: int, freq_lo_hz: float, freq_hi_hz: float, slope: float, seed: int) -> np.ndarray:
    rng = np.random.default_rng(seed)
    freqs = np.fft.rfftfreq(n, d=1.0 / RATE)
    spec = np.zeros_like(freqs, dtype=np.complex128)
    mask = (freqs >= freq_lo_hz) & (freqs <= freq_hi_hz)
    ph = rng.uniform(0.0, 2.0 * math.pi, size=freqs.shape)
    mag = rng.normal(1.0, 0.3, size=freqs.shape)
    falloff = np.power(np.maximum(freqs, 10.0), -slope)
    spec[mask] = mag[mask] * falloff[mask] * (np.cos(ph[mask]) + 1j * np.sin(ph[mask]))
    arr = np.fft.irfft(spec, n=n)
    std = float(np.std(arr))
    return arr / max(1e-6, std) * 0.25


def add_sweep(buf: np.ndarray, start_idx: int, dur_sec: float, f0: float, f1: float, amp: float) -> None:
    m = max(1, int(dur_sec * RATE))
    t = np.linspace(0.0, 1.0, m, endpoint=False)
    env = np.sin(math.pi * t) ** 1.35
    freqs = f0 + (f1 - f0) * (t ** 0.85)
    ph = np.cumsum(2.0 * math.pi * freqs / RATE)
    sig = amp * env * (np.sin(ph) + 0.22 * np.sin(2.0 * ph))
    idx = (start_idx + np.arange(m)) % len(buf)
    np.add.at(buf, idx, sig)


def add_bird_whistle(buf: np.ndarray, start_idx: int, f_base: float, amp: float = 0.052) -> None:
    for p_i in range(3):
        m = int(0.16 * RATE)
        t = np.linspace(0.0, 1.0, m, endpoint=False)
        env = np.sin(math.pi * t) ** 1.4
        f_cur = f_base * (1.0 + 0.14 * p_i)
        sig = amp * env * np.sin(2.0 * math.pi * f_cur * np.linspace(0.0, 0.16, m))
        idx = (start_idx + p_i * int(0.22 * RATE) + np.arange(m)) % len(buf)
        np.add.at(buf, idx, sig)


def normalize(buf: np.ndarray, target_peak: float = 0.68) -> np.ndarray:
    mx = max(1e-6, float(np.max(np.abs(buf))))
    return buf * (target_peak / mx)


def kalrayan_forest_breeze() -> np.ndarray:
    canopy_air = circular_band_noise(N, 26.0, 290.0, slope=0.56, seed=1401)
    teak_leaves = circular_band_noise(N, 360.0, 2400.0, slope=0.46, seed=1402)
    cicada_bed = circular_band_noise(N, 3400.0, 5600.0, slope=0.26, seed=1403)
    t_cyc = 2.0 * math.pi * np.arange(N) / N
    env = 0.54 + 0.46 * np.sin(2.0 * t_cyc + 0.4)
    cic_env = 0.28 + 0.72 * (0.5 + 0.5 * np.sin(3.0 * t_cyc + 0.8))
    buf = 0.42 * canopy_air + 0.36 * teak_leaves * env + 0.15 * cicada_bed * cic_env
    rng = np.random.default_rng(1411)
    for _ in range(10):
        base = int(rng.integers(0, N))
        f_s = float(rng.uniform(1150.0, 2500.0))
        for k in range(int(rng.integers(2, 4))):
            add_sweep(buf, base + k * int(0.15 * RATE), 0.10, f_s * (1.0 + 0.10 * k), f_s * 1.15, 0.075)
    add_bird_whistle(buf, int(1.9 * RATE), 680.0, amp=0.05)
    add_bird_whistle(buf, int(7.1 * RATE), 640.0, amp=0.045)
    return normalize(buf, 0.66)


def kalrayan_ridge_wind() -> np.ndarray:
    low_ridge = circular_band_noise(N, 18.0, 280.0, slope=0.66, seed=1501)
    scrub_sweep = circular_band_noise(N, 320.0, 1550.0, slope=0.50, seed=1502)
    mist_air = circular_band_noise(N, 1600.0, 3500.0, slope=0.52, seed=1503)
    t_cyc = 2.0 * math.pi * np.arange(N) / N
    gust = 0.46 + 0.54 * np.sin(2.0 * t_cyc + 0.3) * (0.70 + 0.30 * np.sin(3.0 * t_cyc + 1.0))
    buf = (0.58 * low_ridge + 0.30 * scrub_sweep) * gust + 0.12 * mist_air
    return normalize(buf, 0.64)


def periyar_cascade() -> np.ndarray:
    rumble = circular_band_noise(N, 24.0, 460.0, slope=0.64, seed=1601)
    fall_spray = circular_band_noise(N, 500.0, 2900.0, slope=0.38, seed=1602)
    mist_hiss = circular_band_noise(N, 3000.0, 6600.0, slope=0.30, seed=1603)
    t_cyc = 2.0 * math.pi * np.arange(N) / N
    surge = 0.78 + 0.22 * np.sin(2.0 * t_cyc + 0.7) + 0.08 * np.sin(5.0 * t_cyc)
    buf = (0.56 * rumble + 0.38 * fall_spray) * surge + 0.22 * mist_hiss
    rng = np.random.default_rng(1611)
    for _ in range(42):
        add_sweep(buf, int(rng.integers(0, N)), float(rng.uniform(0.03, 0.08)), float(rng.uniform(520.0, 1020.0)), float(rng.uniform(1350.0, 2450.0)), float(rng.uniform(0.035, 0.08)))
    return normalize(buf, 0.70)


def write_wav(fname: str, samples: np.ndarray) -> dict:
    os.makedirs(OUT_DIR, exist_ok=True)
    path = os.path.join(OUT_DIR, fname)
    pcm = np.clip(samples * 32767.0, -32767.0, 32767.0).astype("<i2")
    with wave.open(path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(RATE)
        wf.writeframes(pcm.tobytes())
    return {"file": fname, "bytes": os.path.getsize(path)}


if __name__ == "__main__":
    print([
        write_wav("Amb_KAL_ForestBreeze.wav", kalrayan_forest_breeze()),
        write_wav("Amb_KAL_RidgeMonsoonWind.wav", kalrayan_ridge_wind()),
        write_wav("Amb_KAL_PeriyarCascade.wav", periyar_cascade()),
    ])
