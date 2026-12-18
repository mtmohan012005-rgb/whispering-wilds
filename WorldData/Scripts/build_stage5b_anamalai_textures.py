"""Generate 22 Stage 5B Anamalai biome textures (PBR Albedo/RGBA + seamless Normal pairs)."""

import math
import os
import random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT_DIR = r"D:\TheWhisperingWilds\WorldData\Generated\Anamalai\Textures"


def tileable_fbm(
    size: int,
    octaves: int = 6,
    base_freq: int = 4,
    seed: int = 1,
    stretch_x: float = 1.0,
    stretch_y: float = 1.0,
    persistence: float = 0.52,
) -> np.ndarray:
    """Strictly periodic seamless 2D fBm via FFT bandpass spectral synthesis."""
    rng = np.random.default_rng(seed)
    fy = np.fft.fftfreq(size)[:, None] * size
    fx = np.fft.rfftfreq(size)[None, :] * size
    rad = np.hypot(fx / max(0.05, stretch_x), fy / max(0.05, stretch_y))

    spec = np.zeros_like(rad, dtype=np.complex128)
    f_low = max(1.0, float(base_freq) * 0.65)
    f_high = max(f_low + 1.0, float(base_freq) * (2.0 ** octaves))
    mask = (rad >= f_low) & (rad <= f_high)
    phase = rng.uniform(0.0, 2.0 * math.pi, size=rad.shape)
    mag = rng.normal(1.0, 0.35, size=rad.shape)
    falloff = np.power(np.maximum(rad, 1.0), -0.85 - (1.0 - persistence) * 1.1)
    spec[mask] = mag[mask] * falloff[mask] * (np.cos(phase[mask]) + 1j * np.sin(phase[mask]))
    spec[0, 0] = 0.0

    field = np.fft.irfft2(spec, s=(size, size))
    lo, hi = np.percentile(field, [1.5, 98.5])
    return np.clip((field - lo) / max(1e-6, hi - lo), 0.0, 1.0)


def tileable_voronoi_edges(size: int, cells: int = 8, seed: int = 44) -> np.ndarray:
    """Fast vectorized toroidal Voronoi edge ridge field."""
    rng = np.random.default_rng(seed)
    pts_y = ((np.arange(cells)[:, None] + rng.random((cells, cells))) / cells).ravel()
    pts_x = ((np.arange(cells)[None, :] + rng.random((cells, cells))) / cells).ravel()
    gy, gx = np.meshgrid(
        np.linspace(0.0, 1.0, size, endpoint=False),
        np.linspace(0.0, 1.0, size, endpoint=False),
        indexing="ij",
    )
    dx = np.abs(gx[..., None] - pts_x[None, None, :])
    dx = np.minimum(dx, 1.0 - dx)
    dy = np.abs(gy[..., None] - pts_y[None, None, :])
    dy = np.minimum(dy, 1.0 - dy)
    d = np.hypot(dx, dy)
    part = np.partition(d, 1, axis=-1)
    edge = np.clip((part[..., 1] - part[..., 0]) * cells * 1.45, 0.0, 1.0)
    return edge


def height_to_normal(h: np.ndarray, strength: float = 8.0) -> Image.Image:
    """Seamless central-difference tangent-space normal map."""
    dx = 0.5 * (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) * strength
    dy = 0.5 * (np.roll(h, -1, axis=0) - np.roll(h, 1, axis=0)) * strength
    nz = np.ones_like(h)
    inv_len = 1.0 / np.sqrt(dx * dx + dy * dy + nz * nz)
    rgb = np.stack([
        0.5 - 0.5 * dx * inv_len,
        0.5 + 0.5 * dy * inv_len,
        0.5 + 0.5 * nz * inv_len,
    ], axis=-1)
    return Image.fromarray(np.clip(rgb * 255.0, 0, 255).astype(np.uint8), mode="RGB")


def save_rgb_pair(name: str, rgb: np.ndarray, h: np.ndarray, strength: float = 8.0) -> None:
    albedo = Image.fromarray(np.clip(rgb * 255.0, 0, 255).astype(np.uint8), mode="RGB")
    albedo.save(os.path.join(OUT_DIR, f"{name}_Albedo.png"))
    norm = height_to_normal(h, strength=strength)
    if norm.size[0] != 512:
        norm = norm.resize((512, 512), Image.Resampling.BILINEAR)
    norm.save(os.path.join(OUT_DIR, f"{name}_Normal.png"))


def finalize_foliage(name: str, rgba_img: Image.Image, normal_strength: float = 3.0) -> None:
    arr = np.array(rgba_img, dtype=np.uint8)
    alpha = arr[..., 3]
    rgb = arr[..., :3].astype(np.float32)
    mask = alpha > 20
    img_rgb = Image.fromarray(arr[..., :3], mode="RGB")
    for _ in range(5):
        blurred = np.array(img_rgb.filter(ImageFilter.BoxBlur(4)), dtype=np.float32)
        fill = np.where(mask[..., None], rgb, blurred)
        img_rgb = Image.fromarray(np.clip(fill, 0, 255).astype(np.uint8), mode="RGB")
    final_arr = np.dstack([np.where(mask[..., None], arr[..., :3], np.array(img_rgb)), alpha])
    Image.fromarray(final_arr.astype(np.uint8), mode="RGBA").save(os.path.join(OUT_DIR, f"{name}_RGBA.png"))

    lum = (arr[..., :3].mean(axis=-1) / 255.0) * (alpha / 255.0)
    height_to_normal(lum, strength=normal_strength).save(os.path.join(OUT_DIR, f"{name}_Normal.png"))


def draw_leaf(
    d: ImageDraw.ImageDraw,
    cx: float,
    cy: float,
    ang: float,
    length: float,
    width: float,
    col: tuple[int, int, int],
    vein: tuple[int, int, int],
    drip_tip: bool = False,
    serrated: bool = False,
) -> None:
    pts = []
    steps = 14
    ca, sa = math.cos(ang), math.sin(ang)
    px, py = -sa, ca
    for i in range(steps + 1):
        t = i / steps
        shape = math.sin(math.pi * (t ** 0.65))
        if drip_tip and t > 0.78:
            shape *= max(0.06, 1.0 - (t - 0.78) * 3.8)
        w = width * shape
        if serrated and 1 < i < steps - 1:
            w *= 1.0 + 0.13 * (1 if i % 2 == 0 else -1)
        pts.append((cx + ca * (t * length) + px * w, cy + sa * (t * length) + py * w))
    for i in range(steps, -1, -1):
        t = i / steps
        shape = math.sin(math.pi * (t ** 0.65))
        if drip_tip and t > 0.78:
            shape *= max(0.06, 1.0 - (t - 0.78) * 3.8)
        w = width * shape
        if serrated and 1 < i < steps - 1:
            w *= 1.0 + 0.13 * (1 if i % 2 == 0 else -1)
        pts.append((cx + ca * (t * length) - px * w, cy + sa * (t * length) - py * w))
    d.polygon(pts, fill=col + (255,))
    d.line([(cx, cy), (cx + ca * length * 0.90, cy + sa * length * 0.90)], fill=vein + (255,), width=max(1, int(width * 0.10)))


def gen_bark_and_culms() -> None:
    sz = 512
    # 1. Rainforest Giant Bark (damp grey-ochre with emerald moss streaks & crustose lichen)
    f1 = tileable_fbm(sz, octaves=6, base_freq=5, seed=101, stretch_x=2.4, stretch_y=0.9)
    fine = tileable_fbm(sz, octaves=5, base_freq=22, seed=102)
    lichen = np.clip((tileable_fbm(sz, octaves=5, base_freq=8, seed=103) - 0.62) * 3.0, 0.0, 1.0)
    moss = np.clip((tileable_fbm(sz, octaves=5, base_freq=5, seed=104) - 0.56) * 2.8, 0.0, 1.0)
    h1 = np.clip(0.55 * f1 + 0.30 * fine + 0.15 * moss, 0.0, 1.0)
    c1 = np.stack([
        0.22 + 0.18 * h1 + 0.14 * lichen - 0.10 * moss,
        0.20 + 0.17 * h1 + 0.16 * lichen + 0.12 * moss,
        0.16 + 0.13 * h1 + 0.10 * lichen - 0.08 * moss,
    ], axis=-1)
    save_rgb_pair("T_ANM_RainforestBark", c1, h1, strength=8.5)

    # 2. Teak / Terminalia Moist-Deciduous Bark (deep longitudinal pale-grey furrows)
    furrow = np.abs(np.sin(np.linspace(0, 16 * math.pi, sz)[None, :] + tileable_fbm(sz, octaves=5, base_freq=6, seed=111) * 4.5))
    coarse = tileable_fbm(sz, octaves=6, base_freq=8, seed=112, stretch_x=3.0, stretch_y=0.8)
    h2 = np.clip(0.45 * furrow + 0.55 * coarse, 0.0, 1.0)
    c2 = np.stack([
        0.28 + 0.24 * h2,
        0.24 + 0.21 * h2,
        0.18 + 0.16 * h2,
    ], axis=-1)
    save_rgb_pair("T_ANM_TeakBark", c2, h2, strength=9.5)

    # 3. Bamboo Culm (olive-gold vertical silica grain + transverse nodal rings)
    vy = np.linspace(0.0, 1.0, sz)[:, None]
    nodes = np.exp(-(((vy * 4.0) % 1.0 - 0.5) * 26.0) ** 2)
    striations = tileable_fbm(sz, octaves=5, base_freq=10, seed=121, stretch_x=5.0, stretch_y=0.35)
    h3 = np.clip(0.65 * striations + 0.35 * (1.0 - nodes), 0.0, 1.0)
    c3 = np.stack([
        0.34 + 0.18 * h3 - 0.16 * nodes,
        0.40 + 0.20 * h3 - 0.18 * nodes,
        0.14 + 0.08 * h3 - 0.06 * nodes,
    ], axis=-1)
    save_rgb_pair("T_ANM_BambooCulm", c3, h3, strength=6.0)

    # 4. Station Oiled Monsoon Teak Timber (512)
    planks = np.abs(np.sin(np.linspace(0, 10 * math.pi, sz)[None, :] + tileable_fbm(sz, octaves=4, base_freq=4, seed=131) * 0.45))
    grain = tileable_fbm(sz, octaves=5, base_freq=8, seed=132, stretch_x=4.5, stretch_y=0.5)
    h4 = np.clip(0.55 * grain + 0.45 * planks, 0.0, 1.0)
    c4 = np.stack([0.21 + 0.17 * h4, 0.14 + 0.11 * h4, 0.08 + 0.06 * h4], axis=-1)
    save_rgb_pair("T_ANM_StationTimber", c4, h4, strength=6.0)


def gen_foliage_cards() -> None:
    sz = 512
    rng = random.Random(520)

    # 5. Tropical Evergreen Leaf Cluster (broad glossy deep emerald drip-tip foliage)
    img1 = Image.new("RGBA", (sz, sz), (24, 62, 22, 0))
    d1 = ImageDraw.Draw(img1)
    d1.line([(sz * 0.50, sz * 0.98), (sz * 0.49, sz * 0.54), (sz * 0.51, sz * 0.20)], fill=(66, 48, 32, 255), width=8)
    d1.line([(sz * 0.49, sz * 0.68), (sz * 0.24, sz * 0.40)], fill=(66, 48, 32, 255), width=5)
    d1.line([(sz * 0.50, sz * 0.56), (sz * 0.78, sz * 0.34)], fill=(66, 48, 32, 255), width=5)
    specs1 = [
        (0.50, 0.76, -2.35, 130, 50), (0.50, 0.74, -0.78, 132, 50),
        (0.37, 0.53, -2.65, 122, 46), (0.31, 0.48, -1.95, 118, 44), (0.24, 0.40, -2.30, 110, 42),
        (0.64, 0.46, -0.46, 124, 48), (0.71, 0.40, -1.05, 114, 44), (0.78, 0.34, -0.62, 108, 40),
        (0.50, 0.50, -2.10, 125, 48), (0.51, 0.46, -1.02, 125, 48),
        (0.51, 0.32, -2.02, 112, 42), (0.51, 0.30, -1.12, 112, 42),
        (0.51, 0.20, -1.55, 116, 44),
    ]
    for lx, ly, ang, ln, wd in specs1:
        sh = rng.uniform(0.72, 1.15)
        col = (int(min(255, 28 * sh)), int(min(255, 78 * sh)), int(min(255, 24 * sh)))
        vein = (min(255, col[0] + 18), min(255, col[1] + 26), min(255, col[2] + 12))
        draw_leaf(d1, lx * sz, ly * sz, ang, ln, wd, col, vein, drip_tip=True)
    finalize_foliage("T_ANM_EvergreenLeaf", img1, normal_strength=3.2)

    # 6. Moist Deciduous Teak/Terminalia Leaf Cluster (warmer olive & bronze-green flush)
    img2 = Image.new("RGBA", (sz, sz), (56, 84, 24, 0))
    d2 = ImageDraw.Draw(img2)
    d2.line([(sz * 0.50, sz * 0.98), (sz * 0.50, sz * 0.26)], fill=(78, 60, 38, 255), width=7)
    for k in range(14):
        y = 0.85 - k * 0.044
        side = -1 if k % 2 == 0 else 1
        ang = -math.pi * 0.5 + side * rng.uniform(0.38, 1.12)
        ln = rng.uniform(95, 136)
        wd = rng.uniform(38, 52)
        warm = rng.uniform(0.80, 1.22)
        col = (int(min(255, 68 * warm)), int(min(255, 102 * warm)), int(min(255, 28 * warm)))
        vein = (min(255, col[0] + 26), min(255, col[1] + 28), min(255, col[2] + 12))
        draw_leaf(d2, sz * 0.50, sz * y, ang, ln, wd, col, vein, serrated=True)
    finalize_foliage("T_ANM_DeciduousLeaf", img2, normal_strength=3.0)

    # 7. Feathery Bamboo & Reed Leaf Spray (slender radiating lance leaves)
    img3 = Image.new("RGBA", (sz, sz), (52, 92, 28, 0))
    d3 = ImageDraw.Draw(img3)
    d3.line([(sz * 0.50, sz * 0.98), (sz * 0.50, sz * 0.16)], fill=(86, 94, 42, 255), width=5)
    for node_y in (0.78, 0.58, 0.38, 0.22):
        for k in range(12):
            ang = -math.pi * 0.5 + rng.uniform(-1.25, 1.25)
            ln = rng.uniform(110, 190)
            wd = rng.uniform(9, 15)
            sh = rng.uniform(0.82, 1.20)
            col = (int(min(255, 64 * sh)), int(min(255, 112 * sh)), int(min(255, 32 * sh)))
            vein = (min(255, col[0] + 18), min(255, col[1] + 22), min(255, col[2] + 10))
            draw_leaf(d3, sz * 0.50, sz * node_y, ang, ln, wd, col, vein, drip_tip=True)
    finalize_foliage("T_ANM_BambooLeaf", img3, normal_strength=2.4)

    # 8. Tropical Palm / Cardamom / Wild Banana Undergrowth Frond
    img4 = Image.new("RGBA", (sz, sz), (40, 88, 28, 0))
    d4 = ImageDraw.Draw(img4)
    d4.line([(sz * 0.50, sz * 0.98), (sz * 0.50, sz * 0.12)], fill=(74, 108, 40, 255), width=9)
    for k in range(16):
        t = k / 15.0
        y = 0.88 - t * 0.72
        span = 165 * math.sin(math.pi * (0.16 + 0.80 * t)) * (1.0 - 0.35 * t)
        for side in (-1, 1):
            ang = (-0.24 if side == 1 else math.pi + 0.24) - 0.28 * side * t
            sh = rng.uniform(0.85, 1.15)
            col = (int(min(255, 44 * sh)), int(min(255, 102 * sh)), int(min(255, 30 * sh)))
            vein = (min(255, col[0] + 22), min(255, col[1] + 26), min(255, col[2] + 12))
            draw_leaf(d4, sz * 0.50, sz * y, ang, span, max(18, span * 0.22), col, vein)
    finalize_foliage("T_ANM_PalmUndergrowth", img4, normal_strength=3.0)


def gen_terrain_and_rock() -> None:
    sz = 1024
    # 9. Anamalai Grass Hills Montane Turf (1024 albedo, 512 normal)
    g_macro = tileable_fbm(sz, octaves=7, base_freq=5, seed=201)
    g_blade = tileable_fbm(sz, octaves=6, base_freq=34, seed=202)
    dry_gold = np.clip((tileable_fbm(sz, octaves=5, base_freq=9, seed=203) - 0.58) * 2.5, 0.0, 1.0)
    hg = np.clip(0.45 * g_macro + 0.55 * g_blade, 0.0, 1.0)
    cg = np.stack([
        0.14 + 0.16 * hg + 0.12 * dry_gold,
        0.24 + 0.23 * hg + 0.04 * dry_gold,
        0.07 + 0.07 * hg,
    ], axis=-1)
    save_rgb_pair("T_ANM_GrassHillsTurf", cg, hg, strength=6.5)

    # 10. Rainforest Humus Loam & Fallen Leaf Litter (1024 albedo, 512 normal)
    l_base = tileable_fbm(sz, octaves=7, base_freq=6, seed=211)
    l_litter = tileable_fbm(sz, octaves=6, base_freq=28, seed=212)
    moss_pat = np.clip((tileable_fbm(sz, octaves=5, base_freq=7, seed=213) - 0.60) * 2.6, 0.0, 1.0)
    hl = np.clip(0.52 * l_base + 0.48 * l_litter, 0.0, 1.0)
    cl = np.stack([
        0.15 + 0.15 * hl - 0.05 * moss_pat,
        0.11 + 0.11 * hl + 0.08 * moss_pat,
        0.07 + 0.06 * hl - 0.03 * moss_pat,
    ], axis=-1)
    save_rgb_pair("T_ANM_HumusLoam", cl, hl, strength=7.5)

    # 11. Wet Hornblende-Gneiss Cliff & Gorge Rock (1024 albedo, 512 normal)
    r_strata = tileable_fbm(sz, octaves=7, base_freq=4, seed=221, stretch_x=0.75, stretch_y=2.8)
    r_vor = tileable_voronoi_edges(sz, cells=9, seed=222)
    r_grit = tileable_fbm(sz, octaves=5, base_freq=36, seed=223)
    r_moss = np.clip((tileable_fbm(sz, octaves=6, base_freq=6, seed=224) - 0.56) * 3.0, 0.0, 1.0)
    hr = np.clip(0.36 * r_strata + 0.38 * r_vor + 0.26 * r_grit, 0.0, 1.0)
    cr = np.stack([
        0.14 + 0.22 * hr - 0.06 * r_moss,
        0.14 + 0.21 * hr + 0.11 * r_moss,
        0.13 + 0.19 * hr - 0.05 * r_moss,
    ], axis=-1)
    save_rgb_pair("T_ANM_WetGneiss", cr, hr, strength=10.5)


def main() -> None:
    os.makedirs(OUT_DIR, exist_ok=True)
    gen_bark_and_culms()
    gen_foliage_cards()
    gen_terrain_and_rock()
    files = sorted(f for f in os.listdir(OUT_DIR) if f.lower().endswith(".png"))
    print(f"Generated {len(files)} Anamalai textures in {OUT_DIR}")


if __name__ == "__main__":
    main()
