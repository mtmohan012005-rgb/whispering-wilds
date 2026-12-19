"""Generate seamless looping Stage 5D Pachaimalai Hills & Northeast Monsoon ambient audio beds (22050 Hz mono PCM WAV)."""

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


def add_coo(buf: np.ndarray, start_idx: int, base_hz: float, pulses: int = 3, amp: float = 0.048) -> None:
    """Gentle Emerald-Dove-inspired warm woodwind coo pulses."""
    for p_i in range(pulses):
        m = int(0.18 * RATE)
        t = np.linspace(0.0, 1.0, m, endpoint=False)
        env = np.sin(math.pi * t) ** 1.5
        sig = amp * env * np.sin(2.0 * math.pi * (base_hz + 15.0 * p_i) * np.linspace(0.0, 0.18, m))
        idx = (start_idx + p_i * int(0.24 * RATE) + np.arange(m)) % len(buf)
        np.add.at(buf, idx, sig)


def normalize(buf: np.ndarray, target_peak: float = 0.68) -> np.ndarray:
    mx = max(1e-6, float(np.max(np.abs(buf))))
    return buf * (target_peak / mx)


def pachai_forest_chorus() -> np.ndarray:
    canopy_air = circular_band_noise(N, 26.0, 290.0, slope=0.56, seed=1101)
    sal_rustle = circular_band_noise(N, 380.0, 2600.0, slope=0.45, seed=1102)
    humid_cicada = circular_band_noise(N, 3500.0, 5600.0, slope=0.25, seed=1103)
    t_cyc = 2.0 * math.pi * np.arange(N) / N
    env = 0.56 + 0.44 * np.sin(2.0 * t_cyc + 0.5)
    cic_env = 0.28 + 0.72 * (0.5 + 0.5 * np.sin(3.0 * t_cyc + 0.9))
    buf = 0.42 * canopy_air + 0.36 * sal_rustle * env + 0.14 * humid_cicada * cic_env
    rng = np.random.default_rng(1111)
    for _ in range(10):
        base = int(rng.integers(0, N))
        f_s = float(rng.uniform(1180.0, 2600.0))
        for k in range(int(rng.integers(2, 4))):
            add_sweep(buf, base + k * int(0.15 * RATE), 0.10, f_s * (1.0 + 0.12 * k), f_s * 1.16, 0.080)
    add_coo(buf, int(1.6 * RATE), 440.0, pulses=3, amp=0.05)
    add_coo(buf, int(6.8 * RATE), 428.0, pulses=3, amp=0.045)
    return normalize(buf, 0.66)


def monsoon_ridge_wind() -> np.ndarray:
    low_ridge = circular_band_noise(N, 18.0, 280.0, slope=0.65, seed=1201)
    grass_sweep = circular_band_noise(N, 320.0, 1550.0, slope=0.50, seed=1202)
    mist_shimmer = circular_band_noise(N, 1600.0, 3500.0, slope=0.52, seed=1203)
    t_cyc = 2.0 * math.pi * np.arange(N) / N
    gust = 0.48 + 0.52 * np.sin(2.0 * t_cyc + 0.4) * (0.72 + 0.28 * np.sin(3.0 * t_cyc + 1.1))
    buf = (0.58 * low_ridge + 0.30 * grass_sweep) * gust + 0.12 * mist_shimmer
    return normalize(buf, 0.64)


def koraiyar_cascade() -> np.ndarray:
    rumble = circular_band_noise(N, 24.0, 460.0, slope=0.64, seed=1301)
    fall_spray = circular_band_noise(N, 500.0, 2900.0, slope=0.38, seed=1302)
    mist_hiss = circular_band_noise(N, 3000.0, 6600.0, slope=0.30, seed=1303)
    t_cyc = 2.0 * math.pi * np.arange(N) / N
    surge = 0.78 + 0.22 * np.sin(2.0 * t_cyc + 0.8) + 0.08 * np.sin(5.0 * t_cyc)
    buf = (0.56 * rumble + 0.38 * fall_spray) * surge + 0.22 * mist_hiss
    rng = np.random.default_rng(1311)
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
    rms = float(np.sqrt(np.mean(samples ** 2)))
    return {"file": path, "bytes": os.path.getsize(path), "rms": round(rms, 4), "sec": SECONDS}


if __name__ == "__main__":
    rep = {
        "Amb_PCM_PachaiForestChorus": write_wav("Amb_PCM_PachaiForestChorus.wav", pachai_forest_chorus()),
        "Amb_PCM_MonsoonRidgeWind": write_wav("Amb_PCM_MonsoonRidgeWind.wav", monsoon_ridge_wind()),
        "Amb_PCM_KoraiyarCascade": write_wav("Amb_PCM_KoraiyarCascade.wav", koraiyar_cascade()),
    }
    print(rep)
