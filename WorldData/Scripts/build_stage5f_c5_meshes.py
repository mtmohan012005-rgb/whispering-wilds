"""Generate Stage 5F Checkpoint 5 Javadi-specific modular Tamil Nadu hill architecture OBJs.

7 distinct assets (Y-negated + reversed winding (0,2,1) for UE 5.8 Interchange OBJ):
  1. SM_JVD_HillHouse_A       - Tiled-roof Tamil Nadu hill house w/ raised plinth, thinnai veranda, recessed doorway
  2. SM_JVD_MarketShelter_A   - Open-bay village santhai canopy w/ timber posts, benches, produce baskets
  3. SM_JVD_GrainStore_A      - Agricultural granary / storage shed w/ stone base, ventilated timber loft, porch
  4. SM_JVD_PublicHall_A      - Small panchayat / forest-range hall w/ arcade veranda, steps, signboard frame
  5. SM_JVD_FenceCourtyard_A  - Modular 8 m rural stone-and-timber fence / courtyard wall segment
  6. SM_JVD_ViewpointShelter_A- Hilltop viewpoint pavilion w/ stone plinth, 4 corner pillars, hipped tile roof, benches
  7. SM_JVD_Signboard_A       - Rural wooden signboard / milestone board w/ roof cap and stone base

Material slots use multi-usemtl names mapped directly to existing shared read-only M_TN_* materials
(wall -> M_TN_OutpostWall, stone -> M_TN_ModularStone, timber -> M_TN_ModularTimber,
 roof -> M_TN_TerracottaRoof, lantern -> M_TN_LanternGlow). Zero shared materials modified!
"""
import math
import pathlib

OUT_DIR = pathlib.Path(r"D:\TheWhisperingWilds\WorldData\Generated\JavadiHills\SettlementMeshes")
OUT_DIR.mkdir(parents=True, exist_ok=True)


class ObjWriter:
    def __init__(self):
        self.v = []
        self.vt = []
        self.f = []

    def add_quad(self, mat, p0, p1, p2, p3, uv0=(0, 0), uv1=(1, 0), uv2=(1, 1), uv3=(0, 1)):
        base = len(self.v) + 1
        tbase = len(self.vt) + 1
        self.v.extend([p0, p1, p2, p3])
        self.vt.extend([uv0, uv1, uv2, uv3])
        self.f.append((mat, [(base, tbase), (base + 1, tbase + 1), (base + 2, tbase + 2)]))
        self.f.append((mat, [(base, tbase), (base + 2, tbase + 2), (base + 3, tbase + 3)]))

    def add_tri(self, mat, p0, p1, p2, uv0=(0, 0), uv1=(1, 0), uv2=(0.5, 1)):
        base = len(self.v) + 1
        tbase = len(self.vt) + 1
        self.v.extend([p0, p1, p2])
        self.vt.extend([uv0, uv1, uv2])
        self.f.append((mat, [(base, tbase), (base + 1, tbase + 1), (base + 2, tbase + 2)]))

    def add_box(self, mat, x0, x1, y0, y1, z0, z1, u_scale=0.005):
        su = max(0.25, (x1 - x0) * u_scale)
        sv = max(0.25, (y1 - y0) * u_scale)
        sz = max(0.25, (z1 - z0) * u_scale)
        self.add_quad(mat, (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1), (0, 0), (su, 0), (su, sv), (0, sv))
        self.add_quad(mat, (x0, y1, z0), (x1, y1, z0), (x1, y0, z0), (x0, y0, z0), (0, 0), (su, 0), (su, sv), (0, sv))
        self.add_quad(mat, (x0, y1, z0), (x0, y1, z1), (x1, y1, z1), (x1, y1, z0), (0, 0), (0, sz), (su, sz), (su, 0))
        self.add_quad(mat, (x1, y0, z0), (x1, y0, z1), (x0, y0, z1), (x0, y0, z0), (0, 0), (0, sz), (su, sz), (su, 0))
        self.add_quad(mat, (x1, y0, z0), (x1, y1, z0), (x1, y1, z1), (x1, y0, z1), (0, 0), (sv, 0), (sv, sz), (0, sz))
        self.add_quad(mat, (x0, y1, z0), (x0, y0, z0), (x0, y0, z1), (x0, y1, z1), (0, 0), (sv, 0), (sv, sz), (0, sz))

    def add_hipped_roof(self, mat, x0, x1, y0, y1, z_eave, z_ridge, ridge_inset=120.0):
        rx0 = min(0.0, x0 + ridge_inset)
        rx1 = max(0.0, x1 - ridge_inset)
        ry = 0.5 * (y0 + y1)
        # Front slope (+Y, +Z outward)
        self.add_quad(mat, (rx0, ry, z_ridge), (rx1, ry, z_ridge), (x1, y1, z_eave), (x0, y1, z_eave), (0.6, 1.5), (2.4, 1.5), (3, 0), (0, 0))
        # Back slope (-Y, +Z outward)
        self.add_quad(mat, (rx1, ry, z_ridge), (rx0, ry, z_ridge), (x0, y0, z_eave), (x1, y0, z_eave), (0.6, 1.5), (2.4, 1.5), (3, 0), (0, 0))
        # Right hip (+X, +Z outward)
        self.add_tri(mat, (x1, y0, z_eave), (x1, y1, z_eave), (rx1, ry, z_ridge), (0, 0), (2, 0), (1, 1.5))
        # Left hip (-X, +Z outward)
        self.add_tri(mat, (x0, y1, z_eave), (x0, y0, z_eave), (rx0, ry, z_ridge), (0, 0), (2, 0), (1, 1.5))
        # Soffit underside (-Z outward)
        self.add_quad(mat, (x0, y1, z_eave), (x1, y1, z_eave), (x1, y0, z_eave), (x0, y0, z_eave), (0, 0), (2, 0), (2, 2), (0, 2))

    def add_gable_roof(self, mat_roof, mat_gable, x0, x1, y0, y1, z_eave, z_ridge):
        ym = 0.5 * (y0 + y1)
        # Front slope (+Y, +Z outward)
        self.add_quad(mat_roof, (x0, ym, z_ridge), (x1, ym, z_ridge), (x1, y1, z_eave), (x0, y1, z_eave), (0, 1.6), (3, 1.6), (3, 0), (0, 0))
        # Back slope (-Y, +Z outward)
        self.add_quad(mat_roof, (x1, ym, z_ridge), (x0, ym, z_ridge), (x0, y0, z_eave), (x1, y0, z_eave), (0, 1.6), (3, 1.6), (3, 0), (0, 0))
        # Right gable (+X outward)
        self.add_tri(mat_gable, (x1, y0, z_eave), (x1, y1, z_eave), (x1, ym, z_ridge), (0, 0), (2, 0), (1, 1))
        # Left gable (-X outward)
        self.add_tri(mat_gable, (x0, y1, z_eave), (x0, y0, z_eave), (x0, ym, z_ridge), (0, 0), (2, 0), (1, 1))
        # Soffit underside (-Z outward)
        self.add_quad(mat_roof, (x0, y1, z_eave), (x1, y1, z_eave), (x1, y0, z_eave), (x0, y0, z_eave))

    def save(self, path: pathlib.Path):
        # UE 5.8 Interchange OBJ converts RH OBJ (x,y,z) -> LH UE (x,-y,z);
        # negate Y and reverse tri winding (0,2,1) so normals remain outward/+Z.
        lines = ["# Stage 5F C5 Javadi modular architecture (Y-negated, outward winding)"]
        for x, y, z in self.v:
            lines.append(f"v {x:.2f} {-y:.2f} {z:.2f}")
        for u, v in self.vt:
            lines.append(f"vt {u:.4f} {v:.4f}")
        # Group faces by material so each usemtl block appears once in deterministic order
        by_mat = {}
        for mat, verts in self.f:
            by_mat.setdefault(mat, []).append(verts)
        for mat in sorted(by_mat.keys()):
            lines.append(f"usemtl {mat}")
            for verts in by_mat[mat]:
                v_rev = (verts[0], verts[2], verts[1])
                lines.append("f " + " ".join(f"{vi}/{ti}" for vi, ti in v_rev))
        path.write_text("\n".join(lines) + "\n", encoding="utf-8", newline="\n")
        return len(self.f)


def make_hill_house(lod: int) -> ObjWriter:
    """8.4m x 6.4m Tamil Nadu tiled hill house with stone plinth, thinnai veranda, pillars, doorway."""
    o = ObjWriter()
    # Raised stone foundation plinth (dips -55 cm underground so zero floating on mild slopes!)
    o.add_box("stone", -430, 430, -310, 350, -55, 45)
    # Entrance step
    o.add_box("stone", -110, 110, 350, 415, -50, 22)
    # Main lime-washed body (set back for front thinnai veranda)
    o.add_box("wall", -380, 380, -265, 195, 45, 325)
    # Front veranda side benches (thinnai)
    o.add_box("stone", -380, -135, 195, 325, 45, 92)
    o.add_box("stone", 135, 380, 195, 325, 45, 92)
    # Recessed dark timber door & flanking window shutters
    o.add_box("timber", -68, 68, 192, 212, 45, 238)
    o.add_box("timber", -270, -175, 192, 208, 145, 225)
    o.add_box("timber", 175, 270, 192, 208, 145, 225)
    # 4 carved veranda timber pillars + porch beam
    for px in (-360, -135, 135, 360):
        o.add_box("timber", px - 13, px + 13, 305, 331, 45, 295)
    o.add_box("timber", -395, 395, 295, 340, 295, 320)
    # Terracotta Mangalore-tile gable roof overhanging the thinnai
    o.add_gable_roof("roof", "wall", -455, 455, -345, 405, 315, 495)
    # Ridge beam + subtle porch lantern kept in LOD1 so LOD0/LOD1 share identical material slots
    o.add_box("lantern", -16, 16, 302, 334, 248, 282)
    if lod == 0:
        o.add_box("timber", -465, 465, 15, 45, 488, 512)
        # Side & rear windows
        o.add_box("timber", 378, 392, -65, 35, 145, 225)
        o.add_box("timber", -392, -378, -65, 35, 145, 225)
    return o


def make_market_shelter(lod: int) -> ObjWriter:
    """7.6m x 4.4m open-bay village santhai canopy with timber posts, low benches, produce crates."""
    o = ObjWriter()
    o.add_box("stone", -395, 395, -235, 235, -50, 26)
    for px in (-350, 0, 350):
        for py in (-195, 195):
            o.add_box("timber", px - 14, px + 14, py - 14, py + 14, 26, 265)
    # Eave beams
    o.add_box("timber", -375, 375, -210, -182, 260, 285)
    o.add_box("timber", -375, 375, 182, 210, 260, 285)
    o.add_hipped_roof("roof", -435, 435, -275, 275, 280, 415, ridge_inset=145.0)
    o.add_box("lantern", -14, 14, -14, 14, 232, 264)
    if lod == 0:
        # Market display benches & warm produce crates
        o.add_box("timber", -300, -45, -140, -65, 26, 98)
        o.add_box("timber", 45, 300, -140, -65, 26, 98)
        o.add_box("timber", -265, -205, -130, -75, 98, 134)
        o.add_box("roof", -185, -125, -128, -78, 98, 128)
        o.add_box("timber", 115, 185, -132, -72, 98, 138)
    return o


def make_grain_store(lod: int) -> ObjWriter:
    """6.6m x 4.8m agricultural storage / granary shed on raised stone piers."""
    o = ObjWriter()
    # Raised stone piers & deck (-55 cm embedded)
    o.add_box("stone", -340, 340, -250, 250, -55, 68)
    # Ventilation step wall & wide timber-plank storehouse
    o.add_box("timber", -300, 300, -210, 170, 68, 300)
    # Double loading doors
    o.add_box("stone", -125, 125, 250, 305, -50, 36)
    o.add_box("wall", -95, 95, 168, 186, 68, 250)
    # Awning posts
    for px in (-285, 285):
        o.add_box("timber", px - 12, px + 12, 215, 240, 68, 268)
    o.add_hipped_roof("roof", -375, 375, -285, 305, 268, 435, ridge_inset=130.0)
    if lod == 0:
        # Timber eaves louvers & grain sacks on porch
        o.add_box("wall", -225, -165, 175, 225, 68, 118)
        o.add_box("wall", 160, 225, 175, 225, 68, 112)
        o.add_box("stone", -280, -145, -214, -206, 200, 250)
    return o


def make_public_hall(lod: int) -> ObjWriter:
    """11.2m x 7.4m small village panchayat / forest range building with veranda arcade & signboard."""
    o = ObjWriter()
    o.add_box("stone", -580, 580, -370, 400, -55, 55)
    # Stepped civic entrance
    o.add_box("stone", -165, 165, 400, 470, -50, 28)
    # Main lime-washed hall
    o.add_box("wall", -520, 520, -320, 220, 55, 415)
    # Raised roof parapet band
    o.add_box("stone", -535, 535, -335, 235, 410, 455)
    # Front veranda arcade columns + lower terracotta porch roof
    for px in (-480, -240, -110, 110, 240, 480):
        o.add_box("stone", px - 18, px + 18, 345, 381, 55, 315)
    o.add_box("stone", -550, 550, 338, 388, 315, 345)
    # Front lower porch roof: top (+Y,+Z outward) + soffit (-Y,-Z outward)
    o.add_quad("roof", (-565, 215, 385), (565, 215, 385), (565, 435, 305), (-565, 435, 305), (0, 1.5), (4, 1.5), (4, 0), (0, 0))
    o.add_quad("roof", (-565, 435, 305), (565, 435, 305), (565, 215, 385), (-565, 215, 385))
    # Main pitched central tile roof behind parapet
    o.add_hipped_roof("roof", -510, 510, -310, 210, 450, 585, ridge_inset=160.0)
    # Entrance double doors + windows
    o.add_box("timber", -88, 88, 218, 236, 55, 275)
    for wx in (-380, -230, 230, 380):
        o.add_box("timber", wx - 48, wx + 48, 218, 232, 165, 270)
    o.add_box("lantern", -195, -165, 348, 378, 275, 308)
    o.add_box("lantern", 165, 195, 348, 378, 275, 308)
    if lod == 0:
        # Civic signboard frame over porch center
        o.add_box("timber", -165, 165, 378, 396, 332, 396)
    return o


def make_fence_courtyard(lod: int) -> ObjWriter:
    """8.0m modular rural stone-and-timber fence / courtyard boundary segment (centered X=-400..400)."""
    o = ObjWriter()
    # Low stone footing running full length (-45 cm buried)
    o.add_box("stone", -400, 400, -18, 18, -45, 58)
    # Stone end & center piers
    for px in (-382, 0, 382):
        o.add_box("stone", px - 24, px + 24, -26, 26, -45, 132)
    # Twin horizontal timber rails
    o.add_box("timber", -360, 360, -8, 8, 80, 96)
    o.add_box("timber", -360, 360, -8, 8, 112, 126)
    if lod == 0:
        # Sparse vertical pickets
        for px in range(-320, 340, 80):
            if abs(px) < 35:
                continue
            o.add_box("timber", px - 6, px + 6, -11, 11, 56, 134)
    return o


def make_viewpoint_shelter(lod: int) -> ObjWriter:
    """5.2m x 5.2m hilltop viewpoint pavilion with stone plinth, corner pillars, benches, hipped tile roof."""
    o = ObjWriter()
    o.add_box("stone", -275, 275, -275, 275, -65, 42)
    # Low perimeter corner benches leaving open entry gaps
    o.add_box("stone", -255, 255, -255, -205, 42, 92)
    o.add_box("stone", -255, -205, -205, 145, 42, 92)
    o.add_box("stone", 205, 255, -205, 145, 42, 92)
    for px in (-220, 220):
        for py in (-220, 220):
            o.add_box("timber", px - 16, px + 16, py - 16, py + 16, 42, 295)
    o.add_box("timber", -245, 245, -245, -212, 288, 315)
    o.add_box("timber", -245, 245, 212, 245, 288, 315)
    o.add_hipped_roof("roof", -320, 320, -320, 320, 305, 475, ridge_inset=220.0)
    o.add_box("lantern", -16, 16, -16, 16, 258, 292)
    if lod == 0:
        # Decorative peak finial
        o.add_box("timber", -16, 16, -16, 16, 475, 520)
    return o


def make_signboard(lod: int) -> ObjWriter:
    """2.2m wide rural bilingual village / viewpoint signboard with tiled rain cap."""
    o = ObjWriter()
    o.add_box("stone", -115, 115, -28, 28, -45, 24)
    for px in (-92, 92):
        o.add_box("timber", px - 9, px + 9, -9, 9, 24, 218)
    o.add_box("wall", -92, 92, -6, 6, 108, 202)
    o.add_gable_roof("roof", "timber", -124, 124, -36, 36, 215, 252)
    return o


def main():
    specs = [
        ("SM_JVD_HillHouse_A", make_hill_house),
        ("SM_JVD_MarketShelter_A", make_market_shelter),
        ("SM_JVD_GrainStore_A", make_grain_store),
        ("SM_JVD_PublicHall_A", make_public_hall),
        ("SM_JVD_FenceCourtyard_A", make_fence_courtyard),
        ("SM_JVD_ViewpointShelter_A", make_viewpoint_shelter),
        ("SM_JVD_Signboard_A", make_signboard),
    ]
    manifest = {}
    for name, fn in specs:
        tris = []
        mat_sets = []
        for lod in (0, 1):
            w = fn(lod)
            p = OUT_DIR / f"{name}_LOD{lod}.obj"
            tris.append(w.save(p))
            # Check exact ordered unique material list matches between LOD0 and LOD1
            mat_sets.append(sorted({m for m, _ in w.f}))
        assert mat_sets[0] == mat_sets[1], f"Material slot order mismatch on {name}: {mat_sets}"
        manifest[name] = {"lods": 2, "tris": tris, "materials": mat_sets[0]}
    (OUT_DIR / "javadi_c5_meshes_manifest.json").write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8", newline="\n")
    print("C5 SETTLEMENT MESHES:", json.dumps(manifest, indent=2))


import json
if __name__ == "__main__":
    main()
