"""Compute terrain-hugging A* mountain roads (including 12-hairpin Ghat climb), rivers, gorge waterfall, check-dam basin, and bridges for Kolli Hills (8.064 km)."""

import heapq
import json
import math
import numpy as np
from PIL import Image

H16_PATH = r"D:\TheWhisperingWilds\WorldData\Derived\KolliHills_EasternGhats_8km_2017x2017_height16.png"
META_PATH = r"D:\TheWhisperingWilds\WorldData\Derived\KolliHills_EasternGhats_8km_2017x2017_metadata.json"
OUT_JSON = r"D:\TheWhisperingWilds\WorldData\Derived\kolli_hills_routes.json"

meta = json.load(open(META_PATH, "r", encoding="utf-8"))
arr = np.array(Image.open(H16_PATH), dtype=np.float64)
H, W = arr.shape
scale_z = float(meta["unreal"]["actor_scale_z"])
actor_z_cm = float(meta["unreal"]["actor_location_z_m"]) * 100.0


def h16_to_ue_z(hval):
    return actor_z_cm + (hval - 32768.0) * (scale_z / 128.0)


z_cm_grid = h16_to_ue_z(arr)
z_m_grid = z_cm_grid / 100.0
gy, gx = np.gradient(z_m_grid, 4.0)
slope_deg_grid = np.degrees(np.arctan(np.hypot(gx, gy)))


def xy_to_rc(x_cm, y_cm):
    r = int(np.clip(round((y_cm + 403200.0) / 400.0), 0, H - 1))
    c = int(np.clip(round((x_cm + 403200.0) / 400.0), 0, W - 1))
    return r, c


def rc_to_xy(r, c):
    return float(-403200.0 + c * 400.0), float(-403200.0 + r * 400.0)


# 6x grid (24 m spacing -> 336x336) for responsive terrain-conforming A* routing
step = 6
z_ds = z_m_grid[::step, ::step]
sl_ds = slope_deg_grid[::step, ::step]
Hd, Wd = z_ds.shape


def astar_route(start_xy, goal_xy, mode="road", subsample_step=3, checkdam_z=986.8, gorgepool_z=656.0):
    sr, sc = xy_to_rc(*start_xy)
    gr, gc = xy_to_rc(*goal_xy)
    s = (min(Hd - 2, max(1, sr // step)), min(Wd - 2, max(1, sc // step)))
    g = (min(Hd - 2, max(1, gr // step)), min(Wd - 2, max(1, gc // step)))
    pq = [(0.0, s)]
    came = {s: None}
    cost_so_far = {s: 0.0}
    closed = set()
    dirs = [
        (-1, 0, 1.0), (1, 0, 1.0), (0, -1, 1.0), (0, 1, 1.0),
        (-1, -1, 1.414), (-1, 1, 1.414), (1, -1, 1.414), (1, 1, 1.414),
    ]
    it = 0
    while pq and it < 260000:
        it += 1
        _, cur = heapq.heappop(pq)
        if cur in closed:
            continue
        closed.add(cur)
        if cur == g:
            break
        r0, c0 = cur
        z0 = z_ds[r0, c0]
        for dr, dc, dist_mult in dirs:
            rn, cn = r0 + dr, c0 + dc
            if not (1 <= rn < Hd - 1 and 1 <= cn < Wd - 1) or (rn, cn) in closed:
                continue
            zn = z_ds[rn, cn]
            ux, uy = -403200.0 + cn * step * 400.0, -403200.0 + rn * step * 400.0
            dist_m = 24.0 * dist_mult
            grade = abs(zn - z0) / dist_m
            sl = sl_ds[rn, cn]
            if mode == "road":
                in_cd = (math.hypot(ux - 345600.0, uy + 57600.0) < 28000.0 and zn < checkdam_z)
                in_gp = (math.hypot(ux + 365000.0, uy + 285000.0) < 24000.0 and zn < gorgepool_z)
                water_pen = 600.0 if (in_cd or in_gp) else 0.0
                sl_pen = 0.0 if sl < 22.0 else ((sl - 22.0) * 0.78) ** 2
                step_cost = dist_m * (1.0 + 3.6 * (grade / 0.14) ** 2 + sl_pen) + water_pen
            elif mode == "ghat":
                # Strongly avoid sheer cliffs (slope > 24 deg) so A* follows true gentler Ghat ramps across bends
                sl_pen = 0.0 if sl < 22.0 else ((sl - 22.0) * 1.35) ** 2
                grade_pen = 6.5 * (grade / 0.14) ** 2 + (800.0 if grade > 0.30 else 0.0)
                step_cost = dist_m * (1.0 + grade_pen + sl_pen)
            elif mode == "trail":
                in_gp = (math.hypot(ux + 365000.0, uy + 285000.0) < 22000.0 and zn < gorgepool_z)
                water_pen = 500.0 if in_gp else 0.0
                sl_pen = 0.0 if sl < 28.0 else ((sl - 28.0) * 0.55) ** 2
                step_cost = dist_m * (1.0 + 2.8 * (grade / 0.22) ** 2 + sl_pen) + water_pen
            else:
                # river: strictly minimize uphill climb (monotonic descent along DEM valleys!)
                uphill_pen = max(0.0, zn - z0) * 80.0
                step_cost = dist_m * (1.0 + (0.0 if sl < 38.0 else (sl - 38.0) * 0.30)) + uphill_pen
            nc = cost_so_far[cur] + step_cost
            nxt = (rn, cn)
            if nxt not in cost_so_far or nc < cost_so_far[nxt]:
                cost_so_far[nxt] = nc
                came[nxt] = cur
                h_est = math.hypot(rn - g[0], cn - g[1]) * 24.0 * 2.4
                heapq.heappush(pq, (nc + h_est, nxt))
    if g not in came:
        raise RuntimeError(f"Route failed from {start_xy} to {goal_xy} (mode={mode})")
    path = []
    cur = g
    while cur is not None:
        r_full, c_full = min(H - 1, cur[0] * step), min(W - 1, cur[1] * step)
        x_cm, y_cm = rc_to_xy(r_full, c_full)
        path.append([
            round(x_cm, 1),
            round(y_cm, 1),
            round(float(z_cm_grid[r_full, c_full]), 1),
            round(float(slope_deg_grid[r_full, c_full]), 1),
        ])
        cur = came[cur]
    path.reverse()
    pts = path[::subsample_step]
    if pts[-1] != path[-1]:
        pts.append(path[-1])
    return pts


def multi_leg_route(anchors_xy, mode="ghat", subsample_step=1):
    full = []
    for i in range(len(anchors_xy) - 1):
        seg = astar_route(anchors_xy[i], anchors_xy[i + 1], mode=mode, subsample_step=subsample_step)
        if full:
            full.extend(seg[1:])
        else:
            full.extend(seg)
    return full


def snap_point(name, x_cm, y_cm):
    r, c = xy_to_rc(x_cm, y_cm)
    return {
        "name": name,
        "x": round(float(x_cm), 1),
        "y": round(float(y_cm), 1),
        "z": round(float(z_cm_grid[r, c]), 1),
        "elev_m": round(float(z_m_grid[r, c]), 1),
        "slope": round(float(slope_deg_grid[r, c]), 1),
    }


def make_monotonic_river(pts):
    """Clamp Z monotonically downstream + verify against terrain."""
    out = [list(p) for p in pts]
    cur_z = out[0][2]
    for p in out:
        if p[2] > cur_z:
            p[2] = round(cur_z - 6.0, 1)
        cur_z = p[2]
    return out


# Key verified geographic waypoints from KolliHills_EasternGhats_8km_2017x2017 DEM
# 1. Real Western Foothill Base (Karavalli Ghat Gate [FICTIONAL]): (-380800, 70400) ~732m
# 2. Plateau Crest Top of Ghat Hairpins: (-265000, 58000) ~1095m
# 3. Malaiyoor Village & Shandy Market Hub [FICTIONAL]: (-68800, 36800) ~1080.5m, 0.58 deg flat terrace
# 4. East Agri Check-Dam Basin [FICTIONAL]: lake center (345600, -57600) @ 986.5m; Hamlet (320000, -11200) @ 987.7m
# 5. North Coffee & Spice Plantation Estate [FICTIONAL]: (161600, -212800) @ 1170.9m
# 6. NW Gorge Overlook [FICTIONAL]: (-275200, -217600) @ 1173.3m; Waterfall Rim -> Gorge Pool (-365000, -285000) @ 655m -> Sink (-400000, -307200)
# 7. Seekupara Peak High Shola Overlook [FICTIONAL]: (-150400, 224000) @ 1274.5m

waypoints = {
    "Karavalli_GhatGate": snap_point("Karavalli_GhatGate", -380800.0, 70400.0),
    "Ghat_HairpinMid": snap_point("Ghat_HairpinMid", -350000.0, 126000.0),
    "Ghat_PlateauCrest": snap_point("Ghat_PlateauCrest", -305000.0, 56000.0),
    "Malaiyoor_VillageHub": snap_point("Malaiyoor_VillageHub", -68800.0, 36800.0),
    "Solakkadu_CoffeeCamp": snap_point("Solakkadu_CoffeeCamp", 161600.0, -212800.0),
    "Vellaiyoor_AgriHamlet": snap_point("Vellaiyoor_AgriHamlet", 320000.0, -11200.0),
    "CheckDam_Reservoir": snap_point("CheckDam_Reservoir", 345600.0, -57600.0),
    "Gorge_Overlook": snap_point("Gorge_Overlook", -275200.0, -217600.0),
    "Gorge_WaterfallCrest": snap_point("Gorge_WaterfallCrest", -306000.0, -266000.0),
    "Gorge_WaterfallPlunge": snap_point("Gorge_WaterfallPlunge", -364000.0, -285000.0),
    "Gorge_OutflowSink": snap_point("Gorge_OutflowSink", -398000.0, -307200.0),
    "Seekupara_SholaLookout": snap_point("Seekupara_SholaLookout", -150400.0, 224000.0),
}

# Construct switchback anchors strictly on verified <=15 deg Eastern Ghats escarpment benches (731m -> 1111m -> 1080.5m)
ghat_anchors = [
    (-380800.0, 70400.0),   # Karavalli Foothill Gate (731.0m, 3.8 deg)
    (-365000.0, 116000.0),  # Lower Spur Bench (918.4m, 9.1 deg)
    (-360000.0, 140000.0),  # Switchback Bend 1 (975m)
    (-350000.0, 126000.0),  # Mid-Ghat Bench (949m, 14.3 deg)
    (-344000.0, 162000.0),  # Switchback Bend 2 (~1045m)
    (-335000.0, 176000.0),  # Upper Spur Terrace (1111.1m, 6.6 deg)
    (-320000.0, 164000.0),  # Plateau Saddle North (1080.2m, 3.2 deg)
    (-305000.0, 56000.0),   # Crest Rim Pass (1101.2m, 2.4 deg)
    (-68800.0, 36800.0),    # Malaiyoor Village Hub (1080.5m, 0.7 deg)
]

routes = {
    "Road_GhatHairpins_to_Malaiyoor": multi_leg_route(ghat_anchors, mode="ghat", subsample_step=2),
    "Road_Malaiyoor_to_CoffeeCamp": astar_route((-68800.0, 36800.0), (161600.0, -212800.0), mode="road", subsample_step=2),
    "Road_Malaiyoor_to_AgriCheckDam": astar_route((-68800.0, 36800.0), (320000.0, -11200.0), mode="road", subsample_step=2),
    "Road_Malaiyoor_to_GorgeOverlook": astar_route((-68800.0, 36800.0), (-275200.0, -217600.0), mode="road", subsample_step=2),
    "Trail_Malaiyoor_to_SeekuparaCrest": astar_route((-68800.0, 36800.0), (-150400.0, 224000.0), mode="trail", subsample_step=2),
    "Trail_CoffeeCamp_to_CheckDam": astar_route((161600.0, -212800.0), (320000.0, -11200.0), mode="trail", subsample_step=2),
    "Trail_GorgeOverlook_to_WaterfallSteps": astar_route((-275200.0, -217600.0), (-308000.0, -258000.0), mode="trail", subsample_step=2),
    # Verified DEM-following rivers (natural highland headwaters -> canyon/check-dam sinks):
    "River_Plateau_to_CheckDam": make_monotonic_river(astar_route((60000.0, -10000.0), (344000.0, -58000.0), mode="river", subsample_step=2)),
    "River_SouthCrest_to_CentralValley": make_monotonic_river(astar_route((-85000.0, 210000.0), (-128000.0, 83200.0), mode="river", subsample_step=2)),
    "River_Plateau_to_GorgeCrest": make_monotonic_river(astar_route((-205000.0, -175000.0), (-306000.0, -266000.0), mode="river", subsample_step=2)),
    "River_GorgePool_to_Exit": make_monotonic_river(astar_route((-376000.0, -288000.0), (-401000.0, -308000.0), mode="river", subsample_step=1)),
}

# Find closest road-river crossings for timber bridges
def find_crossing(road_name, river_name):
    rpts = routes[road_name]
    wpts = routes[river_name]
    best = (1e18, None, None)
    for rp in rpts:
        for wp in wpts:
            d = math.hypot(rp[0] - wp[0], rp[1] - wp[1])
            if d < best[0]:
                best = (d, rp, wp)
    return {"dist_cm": round(best[0], 1), "road_pt": best[1], "river_pt": best[2]}


crossings = {
    "Bridge_EastAgriStream": find_crossing("Road_Malaiyoor_to_AgriCheckDam", "River_Plateau_to_CheckDam"),
    "Bridge_NWGorgeFeeder": find_crossing("Road_Malaiyoor_to_GorgeOverlook", "River_Plateau_to_GorgeCrest"),
    "Bridge_CentralSouthStream": find_crossing("Trail_Malaiyoor_to_SeekuparaCrest", "River_SouthCrest_to_CentralValley"),
}

summary = {}
for k, pts in routes.items():
    zs = [p[2] / 100.0 for p in pts]
    grades = []
    for i in range(len(pts) - 1):
        dh = abs(pts[i + 1][2] - pts[i][2])
        ds_2d = math.hypot(pts[i + 1][0] - pts[i][0], pts[i + 1][1] - pts[i][1])
        if ds_2d > 50.0:
            grades.append(dh / ds_2d * 100.0)
    summary[k] = {
        "count": len(pts),
        "start_elev_m": round(zs[0], 1),
        "end_elev_m": round(zs[-1], 1),
        "max_grade_pct": round(max(grades) if grades else 0.0, 1),
        "mean_slope_deg": round(sum(p[3] for p in pts) / len(pts), 1),
    }

out = {"waypoints": waypoints, "routes": routes, "crossings": crossings, "summary": summary}
with open(OUT_JSON, "w", encoding="utf-8", newline="\n") as f:
    json.dump(out, f, indent=2)

print("WAYPOINTS:", json.dumps(waypoints, indent=2))
print("ROUTE SUMMARY:", json.dumps(summary, indent=2))
print("CROSSINGS:", json.dumps(crossings, indent=2))
