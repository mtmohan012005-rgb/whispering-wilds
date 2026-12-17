"""Generate SM_WG_RoadSegment, SM_WG_TrailSegment, and SM_WG_WaterfallRibbon OBJs with skirts & UVs."""

import json
import os

MESH_DISK = r"D:\TheWhisperingWilds\WorldData\Generated\EnvironmentArt\Meshes"
ROUTES_JSON = r"D:\TheWhisperingWilds\WorldData\Derived\western_ghats_routes.json"

d = json.load(open(ROUTES_JSON, "r", encoding="utf-8"))
print("CROSSINGS:", json.dumps(d.get("crossings", {}), indent=2))

def write_obj(path, verts, uvs, norms, faces_by_slot):
    with open(path, "w", encoding="utf-8") as f:
        f.write("# Stage 5A Road / Trail / Waterfall Ribbon\n")
        for x, y, z in verts:
            f.write(f"v {x:.4f} {y:.4f} {z:.4f}\n")
        for u, v in uvs:
            f.write(f"vt {u:.4f} {v:.4f}\n")
        for nx, ny, nz in norms:
            f.write(f"vn {nx:.4f} {ny:.4f} {nz:.4f}\n")
        for slot, faces in faces_by_slot.items():
            f.write(f"usemtl {slot}\n")
            for a, b, c in faces:
                f.write(f"f {a[0]}/{a[1]}/{a[2]} {b[0]}/{b[1]}/{b[2]} {c[0]}/{c[1]}/{c[2]}\n")

# 1. SM_WG_RoadSegment: extruded along +X from -100 to +100 cm (200 cm span, UE SplineMesh Forward=X!)
# Cross-section profile Y across width 840cm (-420..+420), with beveled -180cm terrain skirts so never floating!
def make_strip(name, width_cm, crown_cm, skirt_cm, segs_x=4):
    verts, uvs, norms = [], [], [(0.0, 0.0, 1.0), (0.0, -0.7, 0.7), (0.0, 0.7, 0.7)]
    hw = width_cm * 0.5
    profile = [
        (-hw - 70.0, -skirt_cm, 2),
        (-hw, 0.0, 1),
        (-hw * 0.4, crown_cm, 1),
        (hw * 0.4, crown_cm, 1),
        (hw, 0.0, 1),
        (hw + 70.0, -skirt_cm, 3),
    ]
    n_p = len(profile)
    for ix in range(segs_x + 1):
        u_x = ix / float(segs_x)
        x = -100.0 + u_x * 200.0
        for iy, (y, z, ni) in enumerate(profile):
            verts.append((x, y, z))
            uvs.append((u_x * 1.0, iy / float(n_p - 1)))
    faces = []
    for ix in range(segs_x):
        for iy in range(n_p - 1):
            i0 = ix * n_p + iy + 1
            i1 = i0 + 1
            i2 = (ix + 1) * n_p + iy + 1
            i3 = i2 + 1
            ni = profile[iy][2]
            faces.append(((i0, i0, ni), (i2, i2, ni), (i3, i3, ni)))
            faces.append(((i0, i0, ni), (i3, i3, ni), (i1, i1, ni)))
    write_obj(os.path.join(MESH_DISK, f"{name}_LOD0.obj"), verts, uvs, norms, {"road": faces})

make_strip("SM_WG_RoadSegment", width_cm=760.0, crown_cm=24.0, skirt_cm=260.0, segs_x=4)
make_strip("SM_WG_TrailSegment", width_cm=280.0, crown_cm=14.0, skirt_cm=160.0, segs_x=4)

# 2. SM_WG_WaterfallRibbon: 42m wide frothy cliff cascade curtain along X [-50..+50] bent along spline
make_strip("SM_WG_WaterfallRibbon", width_cm=3800.0, crown_cm=120.0, skirt_cm=600.0, segs_x=6)
print("Generated SM_WG_RoadSegment, SM_WG_TrailSegment, SM_WG_WaterfallRibbon OBJs!")
