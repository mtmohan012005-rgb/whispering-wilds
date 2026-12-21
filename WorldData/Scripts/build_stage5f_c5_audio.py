"""Generate 4 seamless looping Stage 5F Javadi Hills ambient audio WAVs (22050 Hz mono PCM, 10s).

Follows the exact Stage 5E FFT circular band noise method so loops click-free across boundaries:
  - Amb_JVD_VillageAmbience.wav  (warm morning breeze, distant birds, rural hum)
  - Amb_JVD_DryForestBirds.wav   (dry deciduous canopy rustle, Eastern Ghats bird whistles/calls)
  - Amb_JVD_AgriMeadow.wav       (plateau millet breeze, warm insects, sparse distant doves)
  - Amb_JVD_NightHillAmbience.wav(cool plateau night breeze, layered crickets, distant owl hoot)
"""
import math
import os
import wave
import numpy as np

OUT_DIR = r"D:\TheWhisperingWilds\WorldData\Generated\Audio"
RATE = 22050
SECONDS = 10.0
N = int(RATE * SECONDS)


def circular_band_noise(n: int, lo_hz: float, hi_hz: float, slope: float, seed: int) -> np.ndarray:
    rng = np.random.default_rng(seed)
    freqs = np.fft.rfftfreq(n, d=1.0 / RATE)
    spec = np.zeros_like(freqs, dtype=np.complex128)
    mask = (freqs >= lo_hz) & (freqs <= hi_hz)
    ph = rng.uniform(0.0, 2.0 * math.pi, size=freqs.shape)
    mag = rng.normal(1.0, 0.3, size=freqs.shape)
    spec[mask] = mag[mask] * np.power(np.maximum(freqs[mask], 10.0), -slope) * (np.cos(ph[mask]) + 1j * np.sin(ph[mask]))
    arr = np.fft.irfft(spec, n=n)
    return arr / max(1e-6, float(np.std(arr))) * 0.25


def add_sweep(buf: np.ndarray, start_idx: int, dur_sec: float, f0: float, f1: float, amp: float) -> None:
    m = max(1, int(dur_sec * RATE))
    t = np.linspace(0.0, 1.0, m, endpoint=False)
    env = np.sin(math.pi * t) ** 1.35
    freqs = f0 + (f1 - f0) * (t ** 0.88)
    ph = np.cumsum(2.0 * math.pi * freqs / RATE)
    sig = amp * env * (np.sin(ph) + 0.18 * np.sin(2.0 * ph))
    np.add.at(buf, (start_idx + np.arange(m)) % len(buf), sig)


def add_pulse_train(buf: np.ndarray, start_idx: int, freq: float, count: int, dur: float, gap: float, amp: float) -> None:
    for i in range(count):
        m = max(1, int(dur * RATE))
        t = np.linspace(0.0, 1.0, m, endpoint=False)
        env = np.sin(math.pi * t) ** 1.4
        sig = amp * env * np.sin(2.0 * math.pi * freq * np.linspace(0.0, dur, m))
        np.add.at(buf, (start_idx + int(i * (dur + gap) * RATE) + np.arange(m)) % len(buf), sig)


def normalize(buf: np.ndarray, peak: float = 0.66) -> np.ndarray:
    return buf * (peak / max(1e-6, float(np.max(np.abs(buf)))))


def village_ambience() -> np.ndarray:
    warm_air = circular_band_noise(N, 28.0, 320.0, 0.58, 2101)
    leaf_rustle = circular_band_noise(N, 380.0, 2100.0, 0.48, 2102)
    t_cyc = 2.0 * math.pi * np.arange(N) / N
    breeze = 0.55 + 0.45 * np.sin(2.0 * t_cyc + 0.3)
    buf = 0.46 * warm_air + 0.34 * leaf_rustle * breeze
    # Distant rural songbirds & gentle dove coo
    rng = np.random.default_rng(2111)
    for _ in range(9):
        add_sweep(buf, int(rng.integers(0, N)), 0.11, float(rng.uniform(1350, 2400)), float(rng.uniform(1650, 2850)), 0.068)
    add_pulse_train(buf, int(2.4 * RATE), 520.0, 3, 0.17, 0.08, 0.055)
    add_pulse_train(buf, int(7.6 * RATE), 495.0, 2, 0.19, 0.09, 0.048)
    return normalize(buf, 0.62)


def dry_forest_birds() -> np.ndarray:
    canopy = circular_band_noise(N, 25.0, 280.0, 0.56, 2201)
    leaves = circular_band_noise(N, 420.0, 2600.0, 0.45, 2202)
    cicada = circular_band_noise(N, 3500.0, 5800.0, 0.25, 2203)
    t_cyc = 2.0 * math.pi * np.arange(N) / N
    env = 0.52 + 0.48 * np.sin(2.0 * t_cyc + 0.6)
    c_env = 0.30 + 0.70 * (0.5 + 0.5 * np.sin(3.0 * t_cyc + 0.2))
    buf = 0.38 * canopy + 0.34 * leaves * env + 0.14 * cicada * c_env
    rng = np.random.default_rng(2211)
    # Layered Eastern Ghats bird chorus (flycatcher/drongo-style + rising koel phrase)
    for _ in range(16):
        b = int(rng.integers(0, N))
        f0 = float(rng.uniform(1200.0, 2900.0))
        for k in range(int(rng.integers(2, 4))):
            add_sweep(buf, b + k * int(0.13 * RATE), 0.09, f0 * (1.0 + 0.09 * k), f0 * 1.18, 0.08)
    add_sweep(buf, int(3.1 * RATE), 0.28, 720.0, 1080.0, 0.075)
    add_sweep(buf, int(3.6 * RATE), 0.30, 760.0, 1180.0, 0.085)
    add_sweep(buf, int(8.2 * RATE), 0.26, 700.0, 1040.0, 0.065)
    return normalize(buf, 0.66)


def agri_meadow() -> np.ndarray:
    wind = circular_band_noise(N, 22.0, 340.0, 0.62, 2301)
    grass = circular_band_noise(N, 500.0, 2800.0, 0.48, 2302)
    bees = circular_band_noise(N, 2200.0, 4600.0, 0.32, 2303)
    t_cyc = 2.0 * math.pi * np.arange(N) / N
    gust = 0.48 + 0.52 * np.sin(2.0 * t_cyc + 0.1)
    buf = (0.50 * wind + 0.32 * grass) * gust + 0.14 * bees
    add_pulse_train(buf, int(1.6 * RATE), 610.0, 3, 0.14, 0.10, 0.048)
    add_pulse_train(buf, int(6.4 * RATE), 590.0, 3, 0.14, 0.10, 0.042)
    return normalize(buf, 0.62)


def night_hill_ambience() -> np.ndarray:
    night_air = circular_band_noise(N, 18.0, 240.0, 0.68, 2401)
    t_cyc = 2.0 * math.pi * np.arange(N) / N
    cricket_base = np.sin(2.0 * math.pi * 4150.0 * np.arange(N) / RATE)
    cricket_mod = np.maximum(0.0, np.sin(2.0 * math.pi * 16.0 * np.arange(N) / RATE)) * (0.45 + 0.55 * np.sin(3.0 * t_cyc))
    crick2 = np.sin(2.0 * math.pi * 4620.0 * np.arange(N) / RATE) * np.maximum(0.0, np.sin(2.0 * math.pi * 12.5 * np.arange(N) / RATE + 1.1))
    buf = 0.48 * night_air + 0.065 * cricket_base * cricket_mod + 0.045 * crick2
    # Distant gentle owl hoot
    add_pulse_train(buf, int(4.2 * RATE), 375.0, 2, 0.28, 0.22, 0.062)
    add_pulse_train(buf, int(8.8 * RATE), 360.0, 1, 0.30, 0.10, 0.048)
    return normalize(buf, 0.60)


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
        write_wav("Amb_JVD_VillageAmbience.wav", village_ambience()),
        write_wav("Amb_JVD_DryForestBirds.wav", dry_forest_birds()),
        write_wav("Amb_JVD_AgriMeadow.wav", agri_meadow()),
        write_wav("Amb_JVD_NightHillAmbience.wav", night_hill_ambience()),
    ])
