"""Generate seamless looping Stage 5C Kolli Hills & Eastern Ghats ambient audio beds (22050 Hz mono PCM WAV)."""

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
    sig = amp * env * (np.sin(ph) + 0.25 * np.sin(2.0 * ph))
    idx = (start_idx + np.arange(m)) % len(buf)
    np.add.at(buf, idx, sig)


def add_bell_chime(buf: np.ndarray, start_idx: int, base_hz: float, dur_sec: float, amp: float) -> None:
    """Gentle distant bronze temple/shrine bell partial decay (respectful atmospheric harmonic)."""
    m = max(1, int(dur_sec * RATE))
    t = np.linspace(0.0, dur_sec, m, endpoint=False)
    attack = np.clip(t / 0.015, 0.0, 1.0)
    sig = attack * amp * (
        0.58 * np.exp(-1.1 * t) * np.sin(2.0 * math.pi * base_hz * t)
        + 0.28 * np.exp(-1.8 * t) * np.sin(2.0 * math.pi * (base_hz * 2.0) * t)
        + 0.14 * np.exp(-2.9 * t) * np.sin(2.0 * math.pi * (base_hz * 3.01) * t)
    )
    idx = (start_idx + np.arange(m)) % len(buf)
    np.add.at(buf, idx, sig)


def normalize(buf: np.ndarray, target_peak: float = 0.68) -> np.ndarray:
    mx = max(1e-6, float(np.max(np.abs(buf))))
    return buf * (target_peak / mx)


def eastern_ghats_forest() -> np.ndarray:
    warm_air = circular_band_noise(N, 24.0, 260.0, slope=0.58, seed=801)
    decid_rustle = circular_band_noise(N, 360.0, 2800.0, slope=0.46, seed=802)
    cicada = circular_band_noise(N, 3800.0, 5800.0, slope=0.22, seed=803)
    t_cyc = 2.0 * math.pi * np.arange(N) / N
    env = 0.58 + 0.42 * np.sin(2.0 * t_cyc + 0.7)
    cic_env = 0.30 + 0.70 * (0.5 + 0.5 * np.sin(4.0 * t_cyc))
    buf = 0.44 * warm_air + 0.34 * decid_rustle * env + 0.14 * cicada * cic_env
    rng = np.random.default_rng(811)
    # Barbet / Drongo / Koel-inspired melodic two- and three-note calls
    for _ in range(11):
        base = int(rng.integers(0, N))
        f_s = float(rng.uniform(1080.0, 2450.0))
        for k in range(int(rng.integers(2, 4))):
            add_sweep(buf, base + k * int(0.16 * RATE), 0.11, f_s * (1.0 + 0.15 * k), f_s * 1.18, 0.085)
    return normalize(buf, 0.66)


def ghat_wind_village() -> np.ndarray:
    low_ridge = circular_band_noise(N, 20.0, 290.0, slope=0.64, seed=901)
    crag_gust = circular_band_noise(N, 310.0, 1450.0, slope=0.52, seed=902)
    leaf_dry = circular_band_noise(N, 1500.0, 3400.0, slope=0.54, seed=903)
    t_cyc = 2.0 * math.pi * np.arange(N) / N
    gust = 0.50 + 0.50 * np.sin(2.0 * t_cyc + 0.2) * (0.7 + 0.3 * np.sin(3.0 * t_cyc + 1.4))
    buf = (0.56 * low_ridge + 0.28 * crag_gust) * gust + 0.14 * leaf_dry
    # Subtle distant shrine bell harmonics twice per loop
    add_bell_chime(buf, int(2.4 * RATE), 528.0, 2.2, 0.055)
    add_bell_chime(buf, int(7.6 * RATE), 528.0, 2.1, 0.042)
    return normalize(buf, 0.64)


def gorge_cascade() -> np.ndarray:
    rumble = circular_band_noise(N, 26.0, 440.0, slope=0.66, seed=1001)
    fall_spray = circular_band_noise(N, 480.0, 2800.0, slope=0.40, seed=1002)
    mist_hiss = circular_band_noise(N, 2900.0, 6500.0, slope=0.32, seed=1003)
    t_cyc = 2.0 * math.pi * np.arange(N) / N
    surge = 0.76 + 0.24 * np.sin(2.0 * t_cyc + 1.1) + 0.10 * np.sin(5.0 * t_cyc)
    buf = (0.58 * rumble + 0.38 * fall_spray) * surge + 0.20 * mist_hiss
    rng = np.random.default_rng(1011)
    for _ in range(38):
        add_sweep(buf, int(rng.integers(0, N)), float(rng.uniform(0.03, 0.08)), float(rng.uniform(550.0, 1050.0)), float(rng.uniform(1350.0, 2400.0)), float(rng.uniform(0.035, 0.08)))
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
    rms = float(np.sqrt(np.mean(samples ** 2)))
    return {"file": path, "bytes": os.path.getsize(path), "rms": round(rms, 4), "sec": SECONDS}


if __name__ == "__main__":
    rep = {
        "Amb_KHL_EasternGhatsForest": write_wav("Amb_KHL_EasternGhatsForest.wav", eastern_ghats_forest()),
        "Amb_KHL_GhatWindVillage": write_wav("Amb_KHL_GhatWindVillage.wav", ghat_wind_village()),
        "Amb_KHL_GorgeCascade": write_wav("Amb_KHL_GorgeCascade.wav", gorge_cascade()),
    }
    print(rep)
