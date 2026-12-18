"""Generate seamless looping tropical Anamalai ambient audio beds (22050 Hz mono PCM WAV) using FFT synthesis."""

import math
import os
import struct
import wave
import numpy as np

OUT_DIR = r"D:\TheWhisperingWilds\WorldData\Generated\Audio"
RATE = 22050
SECONDS = 10.0
N = int(RATE * SECONDS)


def circular_band_noise(n: int, freq_lo_hz: float, freq_hi_hz: float, slope: float, seed: int) -> np.ndarray:
    """Strictly periodic seamless 1D noise bed via exact inverse FFT."""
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


def normalize(buf: np.ndarray, target_peak: float = 0.70) -> np.ndarray:
    mx = max(1e-6, float(np.max(np.abs(buf))))
    return buf * (target_peak / mx)


def rainforest_chorus() -> np.ndarray:
    low_air = circular_band_noise(N, 20.0, 220.0, slope=0.55, seed=501)
    canopy_rustle = circular_band_noise(N, 380.0, 3200.0, slope=0.45, seed=502)
    cicada = circular_band_noise(N, 3500.0, 5600.0, slope=0.20, seed=503)

    t_cyc = 2.0 * math.pi * np.arange(N) / N
    rustle_env = 0.55 + 0.45 * np.sin(2.0 * t_cyc + 0.4)
    cicada_env = 0.35 + 0.65 * (0.5 + 0.5 * np.sin(3.0 * t_cyc)) * (0.5 + 0.5 * np.sin(7.0 * t_cyc + 1.1))
    buf = 0.45 * low_air + 0.32 * canopy_rustle * rustle_env + 0.16 * cicada * cicada_env

    rng = np.random.default_rng(511)
    for _ in range(9):
        base = int(rng.integers(0, N))
        f_start = float(rng.uniform(1150.0, 2650.0))
        for note in range(int(rng.integers(2, 5))):
            add_sweep(
                buf,
                base + note * int(0.14 * RATE),
                float(rng.uniform(0.08, 0.15)),
                f_start * (1.0 + 0.12 * note),
                f_start * float(rng.uniform(0.86, 1.24)),
                float(rng.uniform(0.06, 0.12)),
            )
    add_sweep(buf, int(2.2 * RATE), 0.24, 340.0, 260.0, 0.10)
    add_sweep(buf, int(6.8 * RATE), 0.26, 360.0, 275.0, 0.10)
    return normalize(buf, 0.68)


def monsoon_river() -> np.ndarray:
    rumble = circular_band_noise(N, 28.0, 420.0, slope=0.65, seed=601)
    rush = circular_band_noise(N, 450.0, 2400.0, slope=0.42, seed=602)
    spray = circular_band_noise(N, 2500.0, 6200.0, slope=0.35, seed=603)

    t_cyc = 2.0 * math.pi * np.arange(N) / N
    surge = 0.72 + 0.28 * np.sin(2.0 * t_cyc + 0.8) + 0.12 * np.sin(5.0 * t_cyc)
    foam = 0.60 + 0.40 * np.sin(3.0 * t_cyc + 1.9)
    buf = (0.55 * rumble + 0.36 * rush) * surge + 0.18 * spray * foam

    rng = np.random.default_rng(612)
    for _ in range(46):
        add_sweep(
            buf,
            int(rng.integers(0, N)),
            float(rng.uniform(0.03, 0.08)),
            float(rng.uniform(520.0, 1100.0)),
            float(rng.uniform(1300.0, 2500.0)),
            float(rng.uniform(0.04, 0.09)),
        )
    return normalize(buf, 0.72)


def forest_wind() -> np.ndarray:
    low_swell = circular_band_noise(N, 22.0, 320.0, slope=0.62, seed=701)
    mid_whistle = circular_band_noise(N, 320.0, 1350.0, slope=0.50, seed=702)
    bamboo_dry = circular_band_noise(N, 1500.0, 3600.0, slope=0.55, seed=703)

    t_cyc = 2.0 * math.pi * np.arange(N) / N
    gust = 0.38 + 0.62 * (0.5 + 0.5 * np.sin(2.0 * t_cyc + 0.3)) * (0.7 + 0.3 * np.sin(3.0 * t_cyc))
    buf = (0.55 * low_swell + 0.32 * mid_whistle + 0.12 * bamboo_dry) * gust

    rng = np.random.default_rng(713)
    for _ in range(7):
        add_sweep(buf, int(rng.integers(0, N)), 0.06, 260.0, 210.0, 0.07)
    return normalize(buf, 0.66)


def write_wav(path: str, data: np.ndarray) -> None:
    pcm = np.clip(np.round(data * 32767.0), -32767, 32767).astype("<i2")
    with wave.open(path, "wb") as handle:
        handle.setnchannels(1)
        handle.setsampwidth(2)
        handle.setframerate(RATE)
        handle.writeframes(pcm.tobytes())


def main() -> None:
    os.makedirs(OUT_DIR, exist_ok=True)
    items = {
        "Amb_ANM_RainforestChorus": rainforest_chorus(),
        "Amb_ANM_MonsoonRiver": monsoon_river(),
        "Amb_ANM_ForestWind": forest_wind(),
    }
    for name, data in items.items():
        path = os.path.join(OUT_DIR, f"{name}.wav")
        write_wav(path, data)
        rms = float(np.sqrt(np.mean(data * data)))
        loop_err = float(abs(data[0] - data[-1]))
        print(f"{name:28s} {len(data)/RATE:5.1f}s  rms={rms:.3f}  loop_delta={loop_err:.5f}  {path}")


if __name__ == "__main__":
    main()
