"""Compute terrain-hugging A* hill roads, Ghat approach, rivers, NE cascade waterfall, foothill check-dam, and bridges for Pachaimalai Hills (8.064 km)."""

import heapq
import json
import math
import numpy as np
from PIL import Image

H16_PATH = r"D:\TheWhisperingWilds\WorldData\Derived\Pachaimalai_EasternGhats_8km_2017x2017_height16.png"
META_PATH = r"D:\TheWhisperingWilds\WorldData\Derived\Pachaimalai_EasternGhats_8km_2017x2017_metadata.json"
OUT_JSON = r"D:\TheWhisperingWilds\WorldData\Derived\pachaimalai_routes.json"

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


# 6x grid (24 m spacing -> 336x336) for terrain-conforming A* routing
step = 6
z_ds = z_m_grid[::step, ::step]
sl_ds = slope_deg_grid[::step, ::step]
Hd, Wd = z_ds.shape


def astar_route(start_xy, goal_xy, mode="road", subsample_step=2):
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
    while pq and it < 280000:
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
                in_dam = math.hypot(ux - 324000.0, uy + 166000.0) < 22000.0
                in_pool = math.hypot(ux - 214000.0, uy + 178000.0) < 20000.0
                water_pen = 750.0 if (in_dam or in_pool) else 0.0
                sl_pen = 0.0 if sl < 20.0 else ((sl - 20.0) * 0.85) ** 2
                step_cost = dist_m * (1.0 + 3.8 * (grade / 0.14) ** 2 + sl_pen) + water_pen
            elif mode == "ghat":
                sl_pen = 0.0 if sl < 21.0 else ((sl - 21.0) * 1.40) ** 2
                grade_pen = 6.8 * (grade / 0.14) ** 2 + (900.0 if grade > 0.30 else 0.0)
                step_cost = dist_m * (1.0 + grade_pen + sl_pen)
            elif mode == "trail":
                in_dam = math.hypot(ux - 324000.0, uy + 166000.0) < 18000.0
                in_pool = math.hypot(ux - 214000.0, uy + 178000.0) < 17000.0
                water_pen = 650.0 if (in_dam or in_pool) else 0.0
                sl_pen = 0.0 if sl < 26.0 else ((sl - 26.0) * 0.60) ** 2
                step_cost = dist_m * (1.0 + 2.8 * (grade / 0.22) ** 2 + sl_pen) + water_pen
            else:
                uphill_pen = max(0.0, zn - z0) * 90.0
                step_cost = dist_m * (1.0 + (0.0 if sl < 38.0 else (sl - 38.0) * 0.28)) + uphill_pen
            nc = cost_so_far[cur] + step_cost
            nxt = (rn, cn)
            if nxt not in cost_so_far or nc < cost_so_far[nxt]:
                cost_so_far[nxt] = nc
                came[nxt] = cur
                h_est = math.hypot(rn - g[0], cn - g[1]) * 24.0 * 2.2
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


def multi_leg_route(anchors_xy, mode="ghat", subsample_step=2):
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
    out = [list(p) for p in pts]
    cur_z = out[0][2]
    for p in out:
        if p[2] > cur_z:
            p[2] = round(cur_z - 6.0, 1)
        cur_z = p[2]
    return out


# Key verified geographic waypoints from Pachaimalai_EasternGhats_8km_2017x2017 (11.320 N, 78.600 E)
waypoints = {
    "Turaiyur_GhatGate": snap_point("Turaiyur_GhatGate", -336000.0, 260000.0),
    "TopSengattupatti_Ref": snap_point("TopSengattupatti_Ref", -137760.0, 143320.0),
    "Pachaiyoor_VillageHub": snap_point("Pachaiyoor_VillageHub", -115200.0, 76800.0),
    "Kombaiyoor_TapiocaHamlet": snap_point("Kombaiyoor_TapiocaHamlet", -83200.0, 236800.0),
    "Pachaimalai_EcoOutpost": snap_point("Pachaimalai_EcoOutpost", 108800.0, -83200.0),
    "NorthPlateau_Clearing": snap_point("NorthPlateau_Clearing", -51200.0, -115200.0),
    "Koraiyar_WaterfallCrest": snap_point("Koraiyar_WaterfallCrest", 118000.0, -138000.0),
    "Koraiyar_PlungePool": snap_point("Koraiyar_PlungePool", 214000.0, -178000.0),
    "VeeraRamar_CheckDam": snap_point("VeeraRamar_CheckDam", 324000.0, -166000.0),
    "SwethaNadi_Outflow": snap_point("SwethaNadi_Outflow", 390000.0, -166000.0),
    "PachaiPeak_SholaCrest": snap_point("PachaiPeak_SholaCrest", -251200.0, -371200.0),
    "SouthCrest_Viewpoint": snap_point("SouthCrest_Viewpoint", 68800.0, 268800.0),
}

# SW Ghat ascent along gentler southern-western terrain benches toward Kombaiyoor & Pachaiyoor Plateau
ghat_anchors = [
    (-336000.0, 260000.0),  # SW Foothill Gate (~367m, 7.0 deg)
    (-304000.0, 252000.0),  # Lower Ghat switchback shelf
    (-268000.0, 270000.0),  # Switchback spur curve
    (-204000.0, 224000.0),  # Upper ridge rim
    (-137760.0, 143320.0),  # Passing near Top Sengattupatti real reference (~780m)
    (-115200.0, 76800.0),   # Pachaiyoor Village Hub (~748m, 2.7 deg)
]

routes = {
    "Road_TuraiyurGhat_to_Pachaiyoor": multi_leg_route(ghat_anchors, mode="ghat", subsample_step=2),
    "Road_Pachaiyoor_to_KombaiyoorAgri": astar_route((-115200.0, 76800.0), (-83200.0, 236800.0), mode="road", subsample_step=2),
    "Road_Pachaiyoor_to_EcoOutpost": astar_route((-115200.0, 76800.0), (108800.0, -83200.0), mode="road", subsample_step=2),
    "Road_NorthClearing_to_PachaiPeak": astar_route((-115200.0, 76800.0), (-251200.0, -371200.0), mode="road", subsample_step=2),
    "Trail_Pachaiyoor_to_NorthClearing": astar_route((-115200.0, 76800.0), (-51200.0, -115200.0), mode="trail", subsample_step=2),
    "Trail_EcoOutpost_to_FallsCrest": astar_route((108800.0, -83200.0), (118000.0, -138000.0), mode="trail", subsample_step=2),
    "Trail_Kombaiyoor_to_SouthViewpoint": astar_route((-83200.0, 236800.0), (68800.0, 268800.0), mode="trail", subsample_step=2),
    "Trail_PlungePool_to_CheckDam": astar_route((228000.0, -172000.0), (308000.0, -162000.0), mode="trail", subsample_step=2),
    # Real DEM-following monsoon headwaters (Swetha Nadi & Kallar drainage archetypes):
    "River_Plateau_to_KoraiyarCrest": make_monotonic_river(astar_route((-85000.0, -75000.0), (118000.0, -138000.0), mode="river", subsample_step=2)),
    "River_PlungePool_to_CheckDam": make_monotonic_river(astar_route((226000.0, -178000.0), (312000.0, -166000.0), mode="river", subsample_step=2)),
    "River_CheckDam_to_SwethaExit": make_monotonic_river(astar_route((338000.0, -166000.0), (392000.0, -166000.0), mode="river", subsample_step=1)),
    "River_WestBasin_to_CentralValley": make_monotonic_river(astar_route((-185000.0, 28000.0), (-118000.0, 48000.0), mode="river", subsample_step=1)),
    "River_SouthBasin_to_EastValley": make_monotonic_river(astar_route((-42000.0, 145000.0), (42000.0, -25000.0), mode="river", subsample_step=2)),
}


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
    "Bridge_NorthPlateauTrailStream": find_crossing("Trail_Pachaiyoor_to_NorthClearing", "River_Plateau_to_KoraiyarCrest"),
    "Bridge_WestPlateauStream": find_crossing("Road_NorthClearing_to_PachaiPeak", "River_WestBasin_to_CentralValley"),
    "Bridge_OutpostMidStream": find_crossing("Road_Pachaiyoor_to_EcoOutpost", "River_SouthBasin_to_EastValley"),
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
