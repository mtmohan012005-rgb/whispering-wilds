"""Generate Stage 5F Javadi Hills vegetation, bark & blue-grey granite textures.

Outputs lean, reusable PNG texture pairs under WorldData/Generated/JavadiHills/Textures/
for Sandalwood (Santalum album), Dry-Hill Bamboo (Dendrocalamus strictus), Tamarind
(Tamarindus indica), Eastern Ghats dry scrub, and bluish-grey granite outcrops.
"""
import math
import os
import random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT_DIR = r"D:\TheWhisperingWilds\WorldData\Generated\JavadiHills\Textures"
os.makedirs(OUT_DIR, exist_ok=True)


def tileable_fbm(
    size: int,
    octaves: int = 5,
    base_freq: int = 4,
    seed: int = 1,
    stretch_x: float = 1.0,
    stretch_y: float = 1.0,
    persistence: float = 0.52,
) -> np.ndarray:
    rng = np.random.default_rng(seed)
    fy = np.fft.fftfreq(size)[:, None] * size
    fx = np.fft.rfftfreq(size)[None, :] * size
    rad = np.hypot(fx / max(0.05, stretch_x), fy / max(0.05, stretch_y))
    spec = np.zeros_like(rad, dtype=np.complex128)
    f_low = max(1.0, float(base_freq) * 0.65)
    f_high = max(f_low + 1.0, float(base_freq) * (2.0 ** octaves))
    mask = (rad >= f_low) & (rad <= f_high)
    phase = rng.uniform(0.0, 2.0 * math.pi, size=rad.shape)
    mag = rng.normal(1.0, 0.34, size=rad.shape)
    falloff = np.power(np.maximum(rad, 1.0), -0.85 - (1.0 - persistence) * 1.1)
    spec[mask] = mag[mask] * falloff[mask] * (np.cos(phase[mask]) + 1j * np.sin(phase[mask]))
    spec[0, 0] = 0.0
    field = np.fft.irfft2(spec, s=(size, size))
    lo, hi = np.percentile(field, [1.5, 98.5])
    return np.clip((field - lo) / max(1e-6, hi - lo), 0.0, 1.0)


def tileable_voronoi_edges(size: int, cells: int = 9, seed: int = 55) -> np.ndarray:
    rng = np.random.default_rng(seed)
    pts_y = ((np.arange(cells)[:, None] + rng.random((cells, cells))) / cells).ravel()
    pts_x = ((np.arange(cells)[None, :] + rng.random((cells, cells))) / cells).ravel()
    gy, gx = np.meshgrid(
        np.linspace(0.0, 1.0, size, endpoint=False),
        np.linspace(0.0, 1.0, size, endpoint=False),
        indexing="ij",
    )
    dx = np.minimum(np.abs(gx[..., None] - pts_x[None, None, :]), 1.0 - np.abs(gx[..., None] - pts_x[None, None, :]))
    dy = np.minimum(np.abs(gy[..., None] - pts_y[None, None, :]), 1.0 - np.abs(gy[..., None] - pts_y[None, None, :]))
    part = np.partition(np.hypot(dx, dy), 1, axis=-1)
    return np.clip((part[..., 1] - part[..., 0]) * cells * 1.45, 0.0, 1.0)


def height_to_normal(h: np.ndarray, strength: float = 8.0) -> Image.Image:
    dx = 0.5 * (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) * strength
    dy = 0.5 * (np.roll(h, -1, axis=0) - np.roll(h, 1, axis=0)) * strength
    nz = np.ones_like(h)
    inv_len = 1.0 / np.sqrt(dx * dx + dy * dy + nz * nz)
    rgb = np.stack([0.5 - 0.5 * dx * inv_len, 0.5 + 0.5 * dy * inv_len, 0.5 + 0.5 * nz * inv_len], axis=-1)
    return Image.fromarray(np.clip(rgb * 255.0, 0, 255).astype(np.uint8), mode="RGB")


def save_rgb_pair(name: str, rgb: np.ndarray, h: np.ndarray, strength: float = 10.0) -> None:
    Image.fromarray(np.clip(rgb * 255.0, 0, 255).astype(np.uint8), mode="RGB").save(
        os.path.join(OUT_DIR, f"{name}_Albedo.png")
    )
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
        img_rgb = Image.fromarray(np.clip(np.where(mask[..., None], rgb, blurred), 0, 255).astype(np.uint8), mode="RGB")
    final_arr = np.dstack([np.where(mask[..., None], arr[..., :3], np.array(img_rgb)), alpha])
    Image.fromarray(final_arr.astype(np.uint8), mode="RGBA").save(os.path.join(OUT_DIR, f"{name}_RGBA.png"))
    lum = (arr[..., :3].mean(axis=-1) / 255.0) * (alpha / 255.0)
    height_to_normal(lum, strength=normal_strength).save(os.path.join(OUT_DIR, f"{name}_Normal.png"))


# 1. Bark & Geology Pairs (512x512, Blue Granite Albedo 512x512 for lean Intel UHD memory)
s = 512

# Sandalwood bark (smooth dark grey-brown with shallow vertical fissures)
f_sw = tileable_fbm(s, octaves=5, base_freq=6, seed=901, stretch_x=0.35, stretch_y=2.6)
c_sw = np.stack([0.28 + 0.12 * f_sw, 0.24 + 0.10 * f_sw, 0.20 + 0.08 * f_sw], axis=-1)
save_rgb_pair("T_JVD_SandalwoodBark", c_sw, f_sw, strength=9.5)

# Tamarind bark (rugged deep greyish-brown cracked bark + subtle pale lichen)
f_tm = tileable_fbm(s, octaves=5, base_freq=7, seed=906, stretch_x=0.45, stretch_y=2.2)
f_tl = tileable_fbm(s, octaves=4, base_freq=11, seed=907)
c_tm = np.stack([0.26 + 0.11 * f_tm, 0.23 + 0.10 * f_tm, 0.20 + 0.09 * f_tm], axis=-1)
lichen = np.clip((f_tl - 0.66) * 3.0, 0.0, 1.0)[..., None]
c_tm = c_tm * (1.0 - 0.35 * lichen) + np.array([0.42, 0.45, 0.33]) * (0.35 * lichen)
save_rgb_pair("T_JVD_TamarindBark", c_tm, 0.72 * f_tm + 0.28 * f_tl, strength=13.5)

# Dry-hill Bamboo culm (warm olive-yellow segmented joints with darker ring nodes)
gy, gx = np.meshgrid(np.linspace(0, 1, s, endpoint=False), np.linspace(0, 1, s, endpoint=False), indexing="ij")
f_bc = tileable_fbm(s, octaves=4, base_freq=6, seed=911, stretch_x=0.30, stretch_y=3.2)
node_band = np.exp(-((np.mod(gy * 5.0, 1.0) - 0.5) / 0.032) ** 2)
c_bc = np.stack([0.42 + 0.14 * f_bc, 0.48 + 0.13 * f_bc, 0.20 + 0.07 * f_bc], axis=-1)
c_bc = c_bc * (1.0 - 0.50 * node_band[..., None]) + np.array([0.20, 0.18, 0.11]) * (0.50 * node_band[..., None])
save_rgb_pair("T_JVD_BambooCulm", c_bc, np.clip(0.6 * f_bc + 0.4 * node_band, 0.0, 1.0), strength=10.5)

# Javadi Bluish-Grey Granite Outcrop (characteristic Javadhu Hills geology — natural fractured stone, not Voronoi cobbles)
f_bg = tileable_fbm(s, octaves=6, base_freq=4, seed=921, stretch_x=2.2, stretch_y=0.65)
f_bg2 = tileable_fbm(s, octaves=5, base_freq=14, seed=924, stretch_x=1.4, stretch_y=0.85)
f_crk = tileable_voronoi_edges(s, cells=5, seed=922)
fracture = np.clip((0.35 - f_crk) / 0.35, 0.0, 1.0) ** 1.6
c_bg = np.stack([
    0.34 + 0.16 * f_bg + 0.06 * f_bg2,
    0.37 + 0.16 * f_bg + 0.06 * f_bg2,
    0.42 + 0.17 * f_bg + 0.07 * f_bg2,
], axis=-1)
c_bg *= 1.0 - 0.38 * fracture[..., None]
moss = np.clip((tileable_fbm(s, octaves=4, base_freq=7, seed=923) - 0.62) * 2.2, 0.0, 1.0)[..., None]
c_bg = c_bg * (1.0 - 0.25 * moss) + np.array([0.28, 0.35, 0.21]) * (0.25 * moss)
save_rgb_pair("T_JVD_BlueGranite", c_bg, 0.55 * f_bg + 0.30 * f_bg2 - 0.25 * fracture, strength=12.5)

# Weathered dry-forest Fallen Log bark (greyish umber peeling streaks)
f_fl = tileable_fbm(s, octaves=5, base_freq=7, seed=931, stretch_x=2.6, stretch_y=0.35)
c_fl = np.stack([0.31 + 0.12 * f_fl, 0.25 + 0.10 * f_fl, 0.19 + 0.07 * f_fl], axis=-1)
save_rgb_pair("T_JVD_LogBark", c_fl, f_fl, strength=13.0)


# 2. 512x512 RGBA Foliage Cards
def draw_leaf_cluster(seed, n_leaves, col_lo, col_hi, l_len, l_wid, stem_col=(82, 66, 46, 255), accent_col=None, n_accents=0, acc_rad=(5, 8)):
    rng = random.Random(seed)
    im = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    dr.line([(256, 504), (252, 260), (260, 52)], fill=stem_col, width=7)
    for _ in range(n_leaves):
        bx = rng.randint(135, 377)
        by = rng.randint(60, 445)
        ang = rng.uniform(-1.45, 1.45)
        ca, sa = math.cos(ang), math.sin(ang)
        tip = (bx + sa * l_len, by - ca * l_len)
        dr.line([(256, max(by, min(480, by + 34))), (bx, by)], fill=stem_col, width=3)
        poly = []
        for ti in range(12):
            t = ti / 11.0
            rad = (math.sin(math.pi * t) ** 0.85) * l_wid
            poly.append((bx + sa * (t * l_len) + ca * rad, by - ca * (t * l_len) + sa * rad))
        for ti in range(11, -1, -1):
            t = ti / 11.0
            rad = (math.sin(math.pi * t) ** 0.85) * l_wid
            poly.append((bx + sa * (t * l_len) - ca * rad, by - ca * (t * l_len) - sa * rad))
        u = rng.random()
        col = tuple(int(col_lo[k] * (1.0 - u) + col_hi[k] * u) for k in range(3)) + (255,)
        dr.polygon(poly, fill=col)
        dr.line([(bx, by), tip], fill=(min(255, col[0] + 24), min(255, col[1] + 28), min(255, col[2] + 10), 255), width=2)
    if accent_col and n_accents > 0:
        for _ in range(n_accents):
            ax, ay = rng.randint(175, 337), rng.randint(120, 400)
            rx, ry = rng.randint(*acc_rad), rng.randint(*acc_rad)
            dr.ellipse([ax - rx, ay - ry, ax + rx, ay + ry], fill=accent_col)
    return im


# Sandalwood (Santalum album): glossy opposite olive-emerald elliptic leaves + subtle purple-cream blossoms
finalize_foliage(
    "T_JVD_SandalwoodLeaf",
    draw_leaf_cluster(
        951, 34, (42, 102, 46), (86, 138, 62), 92, 26,
        stem_col=(74, 62, 44, 255), accent_col=(148, 86, 104, 255), n_accents=10, acc_rad=(4, 6)
    ),
)

# Tamarind (Tamarindus indica): lush connected bipinnate fronds originating from central branch + subtle russet pods
im_tam = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
dr_t = ImageDraw.Draw(im_tam)
rng_t = random.Random(952)
dr_t.line([(256, 504), (253, 250), (257, 62)], fill=(78, 60, 42, 255), width=8)
for _ in range(30):
    sy = rng_t.randint(120, 435)
    bx, by = 255 + rng_t.randint(-4, 4), sy
    ang = rng_t.uniform(-1.28, 1.28)
    ca, sa = math.cos(ang), math.sin(ang)
    rachis_len = rng_t.randint(125, 195)
    end = (bx + sa * rachis_len, by - ca * rachis_len)
    dr_t.line([(bx, by), end], fill=(76, 68, 38, 255), width=3)
    for k in range(1, 12):
        t = k / 12.0
        px = bx + sa * (t * rachis_len)
        py = by - ca * (t * rachis_len)
        scale_t = 0.65 + 0.45 * math.sin(math.pi * t)
        for side in (-1, 1):
            col = (rng_t.randint(44, 76), rng_t.randint(94, 134), rng_t.randint(34, 52), 255)
            lx = px + side * ca * (14 * scale_t)
            ly = py + side * sa * (14 * scale_t)
            poly = []
            for ti in range(8):
                a2 = 2.0 * math.pi * (ti / 8.0)
                ex = math.cos(a2) * (15 * scale_t)
                ey = math.sin(a2) * (6.5 * scale_t)
                poly.append((lx + ex * ca - ey * sa, ly + ex * sa + ey * ca))
            dr_t.polygon(poly, fill=col)
# Subtle curved russet tamarind seed pods
for _ in range(5):
    px, py = rng_t.randint(205, 310), rng_t.randint(180, 380)
    dr_t.line([(px, py), (px + 8, py + 20), (px + 2, py + 38)], fill=(122, 74, 38, 255), width=6)
finalize_foliage("T_JVD_TamarindLeaf", im_tam)

# Dry-hill Bamboo (Dendrocalamus strictus): long narrow feathery olive-gold lance leaves
finalize_foliage(
    "T_JVD_BambooLeaf",
    draw_leaf_cluster(
        953, 46, (64, 108, 40), (124, 146, 58), 124, 10,
        stem_col=(104, 108, 52, 255)
    ),
)

# Dry Scrub Bush (Carissa / Dodonaea / Ziziphus): compact sun-hardened olive-ochre twig foliage
finalize_foliage(
    "T_JVD_ScrubFoliage",
    draw_leaf_cluster(
        954, 52, (70, 96, 38), (132, 134, 58), 64, 16,
        stem_col=(88, 72, 50, 255), accent_col=(168, 128, 66, 255), n_accents=6, acc_rad=(4, 5)
    ),
)

print("Generated Javadi textures in", OUT_DIR, "count=", len(os.listdir(OUT_DIR)))
