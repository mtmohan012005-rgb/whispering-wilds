"""Generate original seamless & alpha-masked PBR textures for Stage 5A (Western Ghats).

Pure numpy + Pillow procedural synthesis (deterministic seeds, 0 third-party scans).
Outputs under WorldData/Generated/EnvironmentArt/Textures/:
  - Bark (Shola & Conifer): Albedo + Normal
  - Foliage Sprigs (SholaLeaf, PineNeedle, TeaLeaf, FernFrond, GrassBlade): RGBA + Normal
  - Rock/Cliff (GraniteCliff, MossyRock): Albedo + Normal
  - Terrain/Architecture (SoilTrail, MeadowGrass, HamletPlaster, TerracottaTile, AgedTimber): Albedo + Normal
"""

from __future__ import annotations

import math
import os
import random

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT_DIR = r"D:\TheWhisperingWilds\WorldData\Generated\EnvironmentArt\Textures"


def tileable_fbm(size: int, octaves: int = 7, base_freq: int = 4, seed: int = 1, stretch_x: float = 1.0, stretch_y: float = 1.0) -> np.ndarray:
    rng = np.random.default_rng(seed)
    acc = np.zeros((size, size), dtype=np.float64)
    amp = 1.0
    norm = 0.0
    for o in range(octaves):
        freq_x = min(size // 2, max(2, int(round(base_freq * (2**o) * stretch_x))))
        freq_y = min(size // 2, max(2, int(round(base_freq * (2**o) * stretch_y))))
        grid = rng.random((freq_y, freq_x))
        # Periodic bilinear interpolation
        y_idx = np.linspace(0, freq_y, size, endpoint=False)
        x_idx = np.linspace(0, freq_x, size, endpoint=False)
        y0 = np.floor(y_idx).astype(int) % freq_y
        x0 = np.floor(x_idx).astype(int) % freq_x
        y1 = (y0 + 1) % freq_y
        x1 = (x0 + 1) % freq_x
        fy = (y_idx - np.floor(y_idx))[:, None]
        fx = (x_idx - np.floor(x_idx))[None, :]
        # Smoothstep
        fy = fy * fy * (3.0 - 2.0 * fy)
        fx = fx * fx * (3.0 - 2.0 * fx)
        v00 = grid[y0[:, None], x0[None, :]]
        v10 = grid[y0[:, None], x1[None, :]]
        v01 = grid[y1[:, None], x0[None, :]]
        v11 = grid[y1[:, None], x1[None, :]]
        interp = (v00 * (1 - fx) + v10 * fx) * (1 - fy) + (v01 * (1 - fx) + v11 * fx) * fy
        acc += amp * interp
        norm += amp
        amp *= 0.5
    out = acc / max(norm, 1e-6)
    return np.clip((out - out.min()) / max(out.max() - out.min(), 1e-6), 0.0, 1.0)


def height_to_normal(height: np.ndarray, strength: float = 4.0) -> Image.Image:
    # Wrap gradient for seamless normals
    gx = (np.roll(height, -1, axis=1) - np.roll(height, 1, axis=1)) * 0.5 * strength
    gy = (np.roll(height, -1, axis=0) - np.roll(height, 1, axis=0)) * 0.5 * strength
    nz = np.ones_like(height)
    nx = -gx
    ny = -gy
    mag = np.sqrt(nx * nx + ny * ny + nz * nz) + 1e-8
    rgb = np.stack([
        np.clip((nx / mag) * 0.5 + 0.5, 0, 1),
        np.clip((ny / mag) * 0.5 + 0.5, 0, 1),
        np.clip((nz / mag) * 0.5 + 0.5, 0, 1),
    ], axis=-1)
    return Image.fromarray((rgb * 255).astype(np.uint8), mode="RGB")


def save_rgb_pair(name: str, rgb_arr: np.ndarray, height: np.ndarray, strength: float = 5.0) -> None:
    albedo = Image.fromarray(np.clip(rgb_arr * 255.0, 0, 255).astype(np.uint8), mode="RGB")
    albedo.save(os.path.join(OUT_DIR, f"{name}_Albedo.png"))
    height_to_normal(height, strength=strength).save(os.path.join(OUT_DIR, f"{name}_Normal.png"))


def gen_bark_textures() -> None:
    sz = 512
    # 1. Shola gnarled mossy bark (crisp vertical ridges + high-freq grain + moss)
    h1 = tileable_fbm(sz, octaves=7, base_freq=6, seed=11, stretch_x=4.5, stretch_y=0.65)
    cracks = np.power(np.abs(tileable_fbm(sz, octaves=6, base_freq=10, seed=12, stretch_x=6.0, stretch_y=0.8) - 0.5) * 2.0, 0.7)
    fine = tileable_fbm(sz, octaves=5, base_freq=28, seed=14, stretch_x=2.0, stretch_y=1.0)
    moss = np.clip((tileable_fbm(sz, octaves=6, base_freq=4, seed=13) - 0.58) * 3.4, 0.0, 1.0)
    h = np.clip(0.45 * h1 + 0.35 * cracks + 0.20 * fine, 0.0, 1.0)
    bark_col = np.stack([
        0.16 + 0.16 * h - 0.06 * moss,
        0.12 + 0.12 * h + 0.14 * moss,
        0.09 + 0.08 * h - 0.02 * moss,
    ], axis=-1)
    save_rgb_pair("T_WG_SholaBark", bark_col, h, strength=9.0)

    # 2. Conifer warm scaled bark
    h2 = tileable_fbm(sz, octaves=7, base_freq=6, seed=21, stretch_x=3.2, stretch_y=1.1)
    scales = np.abs(np.sin(np.linspace(0, 18 * math.pi, sz)[:, None] + h2 * 5.0))
    fine2 = tileable_fbm(sz, octaves=5, base_freq=24, seed=22)
    hc = np.clip(0.50 * h2 + 0.32 * scales + 0.18 * fine2, 0.0, 1.0)
    cbark = np.stack([
        0.24 + 0.20 * hc,
        0.14 + 0.12 * hc,
        0.09 + 0.08 * hc,
    ], axis=-1)
    save_rgb_pair("T_WG_ConiferBark", cbark, hc, strength=8.5)


def draw_leaf(draw: ImageDraw.ImageDraw, cx: float, cy: float, ang: float, length: float, width: float, col: tuple[int, int, int], vein_col: tuple[int, int, int], serrated: bool = False) -> None:
    pts = []
    steps = 12
    ca, sa = math.cos(ang), math.sin(ang)
    px, py = -sa, ca
    # Right side base->tip
    for i in range(steps + 1):
        t = i / steps
        w = width * math.sin(math.pi * (t ** 0.72))
        if serrated and 1 < i < steps:
            w *= 1.0 + 0.14 * (1 if i % 2 == 0 else -1)
        x = cx + ca * (t * length) + px * w
        y = cy + sa * (t * length) + py * w
        pts.append((x, y))
    # Left side tip->base
    for i in range(steps, -1, -1):
        t = i / steps
        w = width * math.sin(math.pi * (t ** 0.72))
        if serrated and 1 < i < steps:
            w *= 1.0 + 0.14 * (1 if i % 2 == 0 else -1)
        x = cx + ca * (t * length) - px * w
        y = cy + sa * (t * length) - py * w
        pts.append((x, y))
    draw.polygon(pts, fill=col + (255,))
    # Midrib vein
    draw.line([(cx, cy), (cx + ca * length * 0.92, cy + sa * length * 0.92)], fill=vein_col + (255,), width=max(1, int(width * 0.12)))


def finalize_foliage(name: str, rgba_img: Image.Image, normal_strength: float = 3.5) -> None:
    # Dilate RGB colors into alpha=0 background so bilinear mipmaps never show black/white halos!
    arr = np.array(rgba_img, dtype=np.uint8)
    alpha = arr[..., 3]
    rgb = arr[..., :3].astype(np.float32)
    mask = alpha > 20
    # Compute smooth RGB average per neighborhood for edge dilation
    img_rgb = Image.fromarray(arr[..., :3], mode="RGB")
    for _ in range(5):
        blurred = np.array(img_rgb.filter(ImageFilter.BoxBlur(4)), dtype=np.float32)
        fill = np.where(mask[..., None], rgb, blurred)
        img_rgb = Image.fromarray(np.clip(fill, 0, 255).astype(np.uint8), mode="RGB")
    final_arr = np.dstack([np.where(mask[..., None], arr[..., :3], np.array(img_rgb)), alpha])
    out = Image.fromarray(final_arr.astype(np.uint8), mode="RGBA")
    out.save(os.path.join(OUT_DIR, f"{name}_RGBA.png"))

    # Normal map from luminance/alpha relief
    lum = (arr[..., :3].mean(axis=-1) / 255.0) * (alpha / 255.0)
    height_to_normal(lum, strength=normal_strength).save(os.path.join(OUT_DIR, f"{name}_Normal.png"))


def gen_foliage_cards() -> None:
    # 1. Shola broadleaf cluster card (twig + radiating glossy ovate leaves)
    sz = 1024
    img = Image.new("RGBA", (sz, sz), (42, 68, 28, 0))
    d = ImageDraw.Draw(img)
    rng = random.Random(101)
    # Central woody stem from bottom-center upwards
    d.line([(sz * 0.50, sz * 0.98), (sz * 0.49, sz * 0.58), (sz * 0.52, sz * 0.24)], fill=(72, 52, 36, 255), width=16)
    d.line([(sz * 0.49, sz * 0.68), (sz * 0.25, sz * 0.42)], fill=(72, 52, 36, 255), width=10)
    d.line([(sz * 0.50, sz * 0.56), (sz * 0.77, sz * 0.36)], fill=(72, 52, 36, 255), width=10)
    leaves = [
        (0.50, 0.76, -2.4, 230, 88), (0.50, 0.74, -0.75, 235, 90),
        (0.36, 0.53, -2.7, 220, 84), (0.31, 0.48, -1.9, 210, 80), (0.24, 0.42, -2.3, 200, 76),
        (0.64, 0.46, -0.45, 225, 86), (0.71, 0.40, -1.05, 205, 78), (0.77, 0.36, -0.6, 195, 74),
        (0.50, 0.52, -2.15, 230, 86), (0.51, 0.48, -1.0, 225, 86),
        (0.51, 0.34, -2.0, 205, 80), (0.52, 0.32, -1.15, 205, 78),
        (0.52, 0.24, -1.55, 215, 82),
        # Upper sun-kissed shoots
        (0.41, 0.36, -2.4, 175, 68), (0.62, 0.29, -0.7, 180, 70),
        (0.47, 0.62, -2.85, 195, 76), (0.55, 0.60, -0.30, 195, 76),
    ]
    for lx, ly, ang, length, width in leaves:
        shade = rng.uniform(0.75, 1.18)
        col = (int(min(255, 42 * shade)), int(min(255, 88 * shade)), int(min(255, 32 * shade)))
        vein = (int(min(255, col[0] + 24)), int(min(255, col[1] + 28)), int(min(255, col[2] + 14)))
        draw_leaf(d, lx * sz, ly * sz, ang, length, width, col, vein, serrated=False)
    finalize_foliage("T_WG_SholaLeaf", img, normal_strength=3.0)

    # 2. Highland Pine / Podocarp Needle Sprig
    pimg = Image.new("RGBA", (sz, sz), (28, 54, 24, 0))
    pd = ImageDraw.Draw(pimg)
    pd.line([(sz * 0.50, sz * 0.98), (sz * 0.50, sz * 0.14)], fill=(78, 50, 32, 255), width=14)
    for b_y in [0.82, 0.64, 0.46, 0.30]:
        for side in (-1, 1):
            bx, by = sz * 0.50, sz * b_y
            ex, ey = sz * (0.50 + side * rng.uniform(0.24, 0.36)), sz * (b_y - rng.uniform(0.14, 0.22))
            pd.line([(bx, by), (ex, ey)], fill=(78, 50, 32, 255), width=8)
            for k in range(28):
                t = k / 27.0
                sx = bx + (ex - bx) * t
                sy = by + (ey - by) * t
                ang_b = math.atan2(ey - by, ex - bx)
                for nside in (-1, 1):
                    na = ang_b + nside * rng.uniform(0.45, 1.05)
                    nl = rng.uniform(65, 130)
                    col = (rng.randint(24, 44), rng.randint(68, 102), rng.randint(24, 40), 255)
                    pd.line([(sx, sy), (sx + math.cos(na) * nl, sy + math.sin(na) * nl)], fill=col, width=5)
    # Crown tip tuft
    for k in range(26):
        na = -math.pi * 0.5 + rng.uniform(-0.85, 0.85)
        nl = rng.uniform(80, 150)
        col = (rng.randint(28, 48), rng.randint(76, 112), rng.randint(28, 44), 255)
        pd.line([(sz * 0.50, sz * 0.18), (sz * 0.50 + math.cos(na) * nl, sz * 0.18 + math.sin(na) * nl)], fill=col, width=5)
    finalize_foliage("T_WG_PineNeedles", pimg, normal_strength=2.5)

    # 3. Serrated Nilgiri Tea Leaf Cluster (rich bright emerald + pale green flush tips)
    timg = Image.new("RGBA", (sz, sz), (50, 96, 30, 0))
    td = ImageDraw.Draw(timg)
    td.line([(sz * 0.50, sz * 0.98), (sz * 0.50, sz * 0.30)], fill=(70, 56, 36, 255), width=12)
    for k in range(18):
        y = 0.86 - k * 0.036
        side = -1 if k % 2 == 0 else 1
        ang = -math.pi * 0.5 + side * rng.uniform(0.35, 1.15)
        length = rng.uniform(155, 225)
        width = rng.uniform(56, 78)
        bright = 1.25 if k > 12 else rng.uniform(0.82, 1.05)
        col = (int(min(255, 56 * bright)), int(min(255, 118 * bright)), int(min(255, 34 * bright)))
        vein = (int(min(255, col[0] + 28)), int(min(255, col[1] + 32)), int(min(255, col[2] + 14)))
        draw_leaf(td, sz * 0.50, sz * y, ang, length, width, col, vein, serrated=True)
    finalize_foliage("T_WG_TeaLeaves", timg, normal_strength=3.2)

    # 4. Pinnate Western Ghats Fern Frond
    fimg = Image.new("RGBA", (512, 1024), (44, 86, 30, 0))
    fd = ImageDraw.Draw(fimg)
    fd.line([(256, 1010), (256, 40)], fill=(64, 92, 36, 255), width=9)
    for k in range(26):
        t = k / 25.0
        y = 950 - t * 870
        span = 220 * math.sin(math.pi * (0.12 + 0.85 * t)) * (1.0 - 0.55 * t)
        for side in (-1, 1):
            ang = (-0.18 if side == 1 else math.pi + 0.18) - 0.25 * side * t
            shade = rng.uniform(0.85, 1.15)
            col = (int(min(255, 48 * shade)), int(min(255, 106 * shade)), int(min(255, 34 * shade)))
            vein = (col[0] + 16, col[1] + 18, col[2] + 10)
            draw_leaf(fd, 256, y, ang, span, max(12, span * 0.19), col, vein, serrated=True)
    finalize_foliage("T_WG_FernFrond", fimg, normal_strength=2.8)

    # 5. Tall Highland Grass Clump Card
    gimg = Image.new("RGBA", (512, 512), (56, 90, 34, 0))
    gd = ImageDraw.Draw(gimg)
    for i in range(44):
        bx = rng.uniform(60, 452)
        h = rng.uniform(220, 470)
        lean = rng.uniform(-95, 95)
        w0 = rng.uniform(6, 11)
        pts = [
            (bx - w0, 510),
            (bx + w0, 510),
            (bx + lean * 0.45 + w0 * 0.5, 510 - h * 0.55),
            (bx + lean, 510 - h),
            (bx + lean * 0.45 - w0 * 0.5, 510 - h * 0.55),
        ]
        # golden dry tips on some blades
        if rng.random() < 0.35:
            col = (rng.randint(105, 145), rng.randint(120, 142), rng.randint(46, 68), 255)
        else:
            col = (rng.randint(44, 72), rng.randint(86, 122), rng.randint(28, 48), 255)
        gd.polygon(pts, fill=col)
    finalize_foliage("T_WG_GrassCard", gimg, normal_strength=2.0)


def tileable_voronoi_edges(size: int, cells: int = 10, seed: int = 99) -> np.ndarray:
    rng = np.random.default_rng(seed)
    pts_y = (np.arange(cells)[:, None] + rng.random((cells, cells))) / cells
    pts_x = (np.arange(cells)[None, :] + rng.random((cells, cells))) / cells
    gy, gx = np.meshgrid(np.linspace(0, 1, size, endpoint=False), np.linspace(0, 1, size, endpoint=False), indexing="ij")
    d1 = np.full((size, size), 1e9, dtype=np.float64)
    d2 = np.full((size, size), 1e9, dtype=np.float64)
    for dy_off in (-1, 0, 1):
        for dx_off in (-1, 0, 1):
            for cy in range(cells):
                for cx in range(cells):
                    py = pts_y[cy, cx] + dy_off
                    px = pts_x[cy, cx] + dx_off
                    dist = np.hypot(gx - px, gy - py)
                    mask1 = dist < d1
                    d2 = np.where(mask1, d1, np.minimum(d2, dist))
                    d1 = np.where(mask1, dist, d1)
    edge = np.clip((d2 - d1) * cells * 1.4, 0.0, 1.0)
    return edge


def gen_rock_and_ground() -> None:
    sz = 512
    # 1. Stratified Western Ghats Charnockite / Granite Cliff (sharp Voronoi fractures + bedding strata + lichen)
    base = tileable_fbm(sz, octaves=7, base_freq=4, seed=41, stretch_x=0.8, stretch_y=2.8)
    strata = tileable_voronoi_edges(sz, cells=7, seed=44)
    cracks = np.power(np.abs(tileable_fbm(sz, octaves=7, base_freq=8, seed=42, stretch_x=1.2, stretch_y=3.5) - 0.5) * 2.0, 0.65)
    grit = tileable_fbm(sz, octaves=5, base_freq=32, seed=45)
    lichen = np.clip((tileable_fbm(sz, octaves=6, base_freq=6, seed=43) - 0.64) * 3.2, 0.0, 1.0)
    h = np.clip(0.35 * base + 0.35 * strata + 0.18 * cracks + 0.12 * grit, 0.0, 1.0)
    col = np.stack([
        0.19 + 0.28 * h - 0.04 * lichen,
        0.18 + 0.27 * h + 0.07 * lichen,
        0.17 + 0.25 * h - 0.04 * lichen,
    ], axis=-1)
    save_rgb_pair("T_WG_GraniteCliff", col, h, strength=10.5)

    # 2. Mossy Stream Boulder Stone
    b1 = tileable_fbm(sz, octaves=7, base_freq=5, seed=51)
    bed = tileable_voronoi_edges(sz, cells=6, seed=53)
    moss = np.clip((tileable_fbm(sz, octaves=6, base_freq=4, seed=52) - 0.50) * 3.0, 0.0, 1.0)
    hb = np.clip(0.58 * b1 + 0.42 * bed, 0.0, 1.0)
    col2 = np.stack([
        0.18 + 0.22 * hb - 0.10 * moss,
        0.18 + 0.21 * hb + 0.13 * moss,
        0.16 + 0.19 * hb - 0.08 * moss,
    ], axis=-1)
    save_rgb_pair("T_WG_MossyRock", col2, hb, strength=9.0)

    # 3. Rich Nilgiri Shola Laterite Soil & Forest Floor Litter
    s1 = tileable_fbm(sz, octaves=7, base_freq=6, seed=61)
    specks = tileable_fbm(sz, octaves=6, base_freq=22, seed=62)
    hs = np.clip(0.55 * s1 + 0.45 * specks, 0.0, 1.0)
    scol = np.stack([
        0.19 + 0.17 * hs,
        0.13 + 0.11 * hs,
        0.08 + 0.06 * hs,
    ], axis=-1)
    save_rgb_pair("T_WG_SoilTrail", scol, hs, strength=7.5)

    # 4. Montane Meadow Grass Turf
    g1 = tileable_fbm(sz, octaves=7, base_freq=6, seed=71)
    blades = tileable_fbm(sz, octaves=6, base_freq=28, seed=72)
    hg = np.clip(0.45 * g1 + 0.55 * blades, 0.0, 1.0)
    gcol = np.stack([
        0.13 + 0.17 * hg,
        0.22 + 0.25 * hg,
        0.07 + 0.09 * hg,
    ], axis=-1)
    save_rgb_pair("T_WG_MeadowTurf", gcol, hg, strength=6.5)

    # 5. Hamlet Architecture: Aged Timber, Terracotta Roof, Lime Plaster
    t1 = tileable_fbm(sz, octaves=5, base_freq=4, seed=81, stretch_x=5.0, stretch_y=0.6)
    planks = np.abs(np.sin(np.linspace(0, 8 * math.pi, sz)[None, :] + t1 * 0.6))
    ht = np.clip(0.6 * t1 + 0.4 * planks, 0.0, 1.0)
    tcol = np.stack([0.24 + 0.16 * ht, 0.16 + 0.11 * ht, 0.10 + 0.06 * ht], axis=-1)
    save_rgb_pair("T_WG_AgedTimber", tcol, ht, strength=5.5)

    ry = np.linspace(0, 12 * math.pi, sz)[:, None]
    rx = np.linspace(0, 16 * math.pi, sz)[None, :]
    tiles = 0.5 + 0.5 * np.sin(rx) * np.cos(ry * 0.5)
    rn = tileable_fbm(sz, octaves=4, base_freq=6, seed=82)
    hr = np.clip(0.65 * tiles + 0.35 * rn, 0.0, 1.0)
    rcol = np.stack([0.46 + 0.18 * hr, 0.21 + 0.09 * hr, 0.12 + 0.05 * hr], axis=-1)
    save_rgb_pair("T_WG_TerracottaTile", rcol, hr, strength=6.5)

    p1 = tileable_fbm(sz, octaves=5, base_freq=4, seed=83)
    pcol = np.stack([0.62 + 0.16 * p1, 0.58 + 0.14 * p1, 0.50 + 0.12 * p1], axis=-1)
    save_rgb_pair("T_WG_HamletPlaster", pcol, p1, strength=3.0)


def main() -> None:
    os.makedirs(OUT_DIR, exist_ok=True)
    gen_bark_textures()
    gen_foliage_cards()
    gen_rock_and_ground()
    files = sorted(os.listdir(OUT_DIR))
    print(f"Generated {len(files)} textures in {OUT_DIR}")


if __name__ == "__main__":
    main()
