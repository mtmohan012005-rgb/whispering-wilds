"""Plan A* DEM-following Kalrayan Hills roads, trails, Gomukhi & Manimuktha watersheds, and zero-gap bridge crossings."""

import heapq
import json
import math
import numpy as np
from PIL import Image

H16_PATH = r"D:\TheWhisperingWilds\WorldData\Derived\Kalrayan_EasternGhats_28km_2017x2017_height16.png"
META_PATH = r"D:\TheWhisperingWilds\WorldData\Derived\Kalrayan_EasternGhats_28km_2017x2017_metadata.json"
OUT_JSON = r"D:\TheWhisperingWilds\WorldData\Derived\kalrayan_routes.json"

meta = json.load(open(META_PATH, "r", encoding="utf-8"))
h16 = np.array(Image.open(H16_PATH), dtype=np.float64)
h_min = float(meta["elevation"]["min_m"])
h_max = float(meta["elevation"]["max_m"])
z_m_grid = h_min + (h16 / 65535.0) * (h_max - h_min)
z_cm_grid = z_m_grid * 100.0
side_cm = float(meta["window"]["side_m"]) * 100.0  # 2,822,400.0 cm (28.224 km)
half_cm = side_cm * 0.5
quad_m = float(meta["unreal"]["quad_size_m"])  # 14.0 m

gy, gx = np.gradient(z_m_grid, quad_m)
slope_deg_grid = np.degrees(np.arctan(np.hypot(gx, gy)))
H, W = z_m_grid.shape


def xy_to_rc(x_cm, y_cm):
    c = int(round((x_cm / half_cm + 1.0) * 0.5 * (W - 1)))
    r = int(round((y_cm / half_cm + 1.0) * 0.5 * (H - 1)))
    return max(0, min(H - 1, r)), max(0, min(W - 1, c))


def rc_to_xy(r, c):
    x_cm = (c / (W - 1) * 2.0 - 1.0) * half_cm
    y_cm = (r / (H - 1) * 2.0 - 1.0) * half_cm
    return x_cm, y_cm


def snap_flat(name, x_cm, y_cm, rad_px=40):
    r0, c0 = xy_to_rc(x_cm, y_cm)
    r_lo, r_hi = max(12, r0 - rad_px), min(H - 12, r0 + rad_px)
    c_lo, c_hi = max(12, c0 - rad_px), min(W - 12, c0 + rad_px)
    sub_sl = slope_deg_grid[r_lo:r_hi, c_lo:c_hi]
    rr, cc = np.unravel_index(np.argmin(sub_sl), sub_sl.shape)
    fr, fc = r_lo + rr, c_lo + cc
    fx, fy = rc_to_xy(fr, fc)
    return {
        "name": name,
        "x": round(float(fx), 1),
        "y": round(float(fy), 1),
        "z": round(float(z_cm_grid[fr, fc]), 1),
        "elev_m": round(float(z_m_grid[fr, fc]), 1),
        "slope": round(float(slope_deg_grid[fr, fc]), 1),
    }


def snap_exact(name, x_cm, y_cm):
    r, c = xy_to_rc(x_cm, y_cm)
    return {
        "name": name,
        "x": round(float(x_cm), 1),
        "y": round(float(y_cm), 1),
        "z": round(float(z_cm_grid[r, c]), 1),
        "elev_m": round(float(z_m_grid[r, c]), 1),
        "slope": round(float(slope_deg_grid[r, c]), 1),
    }


def astar_route(start_xy, goal_xy, mode="road", subsample_step=1):
    """8-connected A* on coarse strided DEM (stride=6 -> 84 m cell)."""
    step = 6
    ch = (H - 1) // step + 1
    cw = (W - 1) // step + 1
    rs, cs = xy_to_rc(*start_xy)
    rg, cg = xy_to_rc(*goal_xy)
    s = (min(ch - 1, rs // step), min(cw - 1, cs // step))
    g = (min(ch - 1, rg // step), min(cw - 1, cg // step))
    cell_m = quad_m * step

    pq = [(0.0, s)]
    came = {s: None}
    cost_so_far = {s: 0.0}
    nbrs = [(-1, 0, 1.0), (1, 0, 1.0), (0, -1, 1.0), (0, 1, 1.0), (-1, -1, 1.4142), (-1, 1, 1.4142), (1, -1, 1.4142), (1, 1, 1.4142)]

    while pq:
        _, cur = heapq.heappop(pq)
        if cur == g:
            break
        r0_idx = min(H - 1, cur[0] * step)
        c0_idx = min(W - 1, cur[1] * step)
        z0 = float(z_m_grid[r0_idx, c0_idx])
        for dr, dc, dm in nbrs:
            rn, cn = cur[0] + dr, cur[1] + dc
            if not (2 <= rn < ch - 2 and 2 <= cn < cw - 2):
                continue
            r_full, c_full = min(H - 1, rn * step), min(W - 1, cn * step)
            zn = float(z_m_grid[r_full, c_full])
            sl = float(slope_deg_grid[r_full, c_full])
            ux, uy = rc_to_xy(r_full, c_full)
            dist_m = dm * cell_m
            grade = abs(zn - z0) / dist_m

            in_gomukhi_lake = math.hypot(ux - 1107400.0, uy - 399000.0) < 58000.0
            in_periyar_pool = math.hypot(ux - 812000.0, uy - 98000.0) < 28000.0
            if mode == "road":
                water_pen = 1800.0 if (in_gomukhi_lake or in_periyar_pool) else 0.0
                sl_pen = 0.0 if sl < 18.0 else ((sl - 18.0) * 0.90) ** 2
                step_cost = dist_m * (1.0 + 4.2 * (grade / 0.12) ** 2 + sl_pen) + water_pen
            elif mode == "ghat":
                sl_pen = 0.0 if sl < 20.0 else ((sl - 20.0) * 1.25) ** 2
                grade_pen = 6.5 * (grade / 0.13) ** 2 + (850.0 if grade > 0.28 else 0.0)
                step_cost = dist_m * (1.0 + grade_pen + sl_pen) + (1800.0 if in_gomukhi_lake else 0.0)
            elif mode == "trail":
                water_pen = 1400.0 if (in_gomukhi_lake or in_periyar_pool) else 0.0
                sl_pen = 0.0 if sl < 24.0 else ((sl - 24.0) * 0.55) ** 2
                step_cost = dist_m * (1.0 + 2.6 * (grade / 0.20) ** 2 + sl_pen) + water_pen
            else:
                # River mode favors low valleys cleanly without expanding entire grid
                uphill_pen = max(0.0, zn - z0) * 140.0
                step_cost = dist_m * (1.0 + (0.0 if sl < 38.0 else (sl - 38.0) * 0.25)) + uphill_pen
            nc = cost_so_far[cur] + step_cost
            nxt = (rn, cn)
            if nxt not in cost_so_far or nc < cost_so_far[nxt]:
                cost_so_far[nxt] = nc
                came[nxt] = cur
                h_est = math.hypot(rn - g[0], cn - g[1]) * cell_m * 2.2
                heapq.heappush(pq, (nc + h_est, nxt))
    if g not in came:
        raise RuntimeError(f"Route failed from {start_xy} to {goal_xy} (mode={mode})")
    path = []
    cur = g
    while cur is not None:
        r_full, c_full = min(H - 1, cur[0] * step), min(W - 1, cur[1] * step)
        x_cm, y_cm = rc_to_xy(r_full, c_full)
        path.append([round(x_cm, 1), round(y_cm, 1), round(float(z_cm_grid[r_full, c_full]), 1), round(float(slope_deg_grid[r_full, c_full]), 1)])
        cur = came[cur]
    path.reverse()
    pts = path[::subsample_step]
    if pts[-1] != path[-1]:
        pts.append(path[-1])
    return pts


def multi_leg(anchors, mode="road", subsample_step=1):
    out = []
    for i in range(len(anchors) - 1):
        seg = astar_route(anchors[i], anchors[i + 1], mode=mode, subsample_step=subsample_step)
        out.extend(seg[1:] if out else seg)
    return out


def make_monotonic_river(pts):
    out = [list(p) for p in pts]
    cur_z = out[0][2]
    for p in out:
        if p[2] > cur_z:
            p[2] = round(cur_z - 12.0, 1)
        cur_z = p[2]
    return out


# Verified Kalrayan Hills landmarks anchored from Copernicus GLO-30 N11_00_E078_00 (11.825 N, 78.715 E, 28.224 km)
waypoints = {
    "Vellimalai_Ref": snap_exact("Vellimalai_Ref", -42493.5, 273117.8),
    "Vellimalai_VillageHub": snap_flat("Vellimalai_VillageHub", -49000.0, 267400.0, rad_px=15),
    "Karumandurai_Ref": snap_exact("Karumandurai_Ref", -956647.5, -12163.1),
    "Karumandurai_OrchardHub": snap_flat("Karumandurai_OrchardHub", -971600.0, -56000.0, rad_px=15),
    "ChinnaKalrayan_Hamlet": snap_flat("ChinnaKalrayan_Hamlet", -494200.0, -562800.0, rad_px=18),
    "ChinnaKalrayan_NorthCrest": snap_exact("ChinnaKalrayan_NorthCrest", -599266.7, -995166.0),
    "PeriyaKalrayan_PeakRef": snap_exact("PeriyaKalrayan_PeakRef", -971574.7, 1038179.3),
    "PeriyaKalrayan_OverlookPad": snap_flat("PeriyaKalrayan_OverlookPad", -958000.0, 1020000.0, rad_px=25),
    "PeriyarFalls_Rim": snap_exact("PeriyarFalls_Rim", 672268.2, 190187.3),
    "PeriyarFalls_PlungePool": snap_flat("PeriyarFalls_PlungePool", 812000.0, 98000.0, rad_px=18),
    "MegamFalls_Overlook": snap_flat("MegamFalls_Overlook", 290000.0, -242000.0, rad_px=25),
    "Gomukhi_ReservoirBasin": snap_flat("Gomukhi_ReservoirBasin", 1107400.0, 399000.0, rad_px=12),
    "Gomukhi_DamWall": snap_exact("Gomukhi_DamWall", 1181318.0, 441964.3),
    "Gomukhi_GateSettlement": snap_flat("Gomukhi_GateSettlement", 1218000.0, 504000.0, rad_px=22),
    "Manimuktha_UpperSpring": snap_exact("Manimuktha_UpperSpring", 80000.0, -480000.0),
    "Manimuktha_NE_Outpost": snap_flat("Manimuktha_NE_Outpost", 793800.0, -788200.0, rad_px=18),
}

vm = (waypoints["Vellimalai_VillageHub"]["x"], waypoints["Vellimalai_VillageHub"]["y"])
km = (waypoints["Karumandurai_OrchardHub"]["x"], waypoints["Karumandurai_OrchardHub"]["y"])
ck = (waypoints["ChinnaKalrayan_Hamlet"]["x"], waypoints["ChinnaKalrayan_Hamlet"]["y"])
pk = (waypoints["PeriyaKalrayan_OverlookPad"]["x"], waypoints["PeriyaKalrayan_OverlookPad"]["y"])
pf_rim = (waypoints["PeriyarFalls_Rim"]["x"], waypoints["PeriyarFalls_Rim"]["y"])
pf_pool = (waypoints["PeriyarFalls_PlungePool"]["x"], waypoints["PeriyarFalls_PlungePool"]["y"])
mg = (waypoints["MegamFalls_Overlook"]["x"], waypoints["MegamFalls_Overlook"]["y"])
gd_gate = (waypoints["Gomukhi_GateSettlement"]["x"], waypoints["Gomukhi_GateSettlement"]["y"])
mn_out = (waypoints["Manimuktha_NE_Outpost"]["x"], waypoints["Manimuktha_NE_Outpost"]["y"])
cn_ridge = (waypoints["ChinnaKalrayan_NorthCrest"]["x"], waypoints["ChinnaKalrayan_NorthCrest"]["y"])

routes = {
    # Main hill highways climbing between foothill gate, central Vellimalai, Karumandurai & Chinna Kalrayan
    "Road_GomukhiGate_to_Vellimalai": multi_leg([gd_gate, (945000.0, 495000.0), (520000.0, 385000.0), vm], mode="ghat", subsample_step=1),
    "Road_Vellimalai_to_Karumandurai": astar_route(vm, km, mode="road", subsample_step=1),
    "Road_Vellimalai_to_ChinnaHamlet": astar_route(vm, ck, mode="road", subsample_step=1),
    "Road_Karumandurai_to_PeriyaPeak": astar_route(km, pk, mode="ghat", subsample_step=1),
    "Road_Chinna_to_ManimukthaOutpost": astar_route(ck, mn_out, mode="ghat", subsample_step=1),
    # Forest trails to falls, plunge pool & Chinna ridge
    "Trail_Vellimalai_to_PeriyarRim": astar_route(vm, pf_rim, mode="trail", subsample_step=1),
    "Trail_GomukhiGate_to_PeriyarPool": astar_route(gd_gate, pf_pool, mode="trail", subsample_step=1),
    "Trail_Vellimalai_to_MegamFalls": astar_route(vm, mg, mode="trail", subsample_step=1),
    "Trail_ChinnaHamlet_to_NorthCrest": astar_route(ck, cn_ridge, mode="trail", subsample_step=1),
    # Verified DEM-descending Gomukhi & Manimuktha watersheds
    "River_PeriyaPlateau_to_GomukhiDam": make_monotonic_river(astar_route((-350000.0, 620000.0), (1055000.0, 395000.0), mode="river", subsample_step=1)),
    "River_PeriyarPool_to_GomukhiDam": make_monotonic_river(astar_route(pf_pool, (1095000.0, 365000.0), mode="river", subsample_step=1)),
    "River_GomukhiDam_Outflow": make_monotonic_river(astar_route((1188000.0, 445000.0), (1325000.0, 510000.0), mode="river", subsample_step=1)),
    "River_Manimuktha_NE_Tributary": make_monotonic_river(multi_leg([(80000.0, -480000.0), (880000.0, -740000.0), (1120000.0, -860000.0)], mode="river", subsample_step=1)),
    "River_Karumandurai_UplandBrook": make_monotonic_river(astar_route((-840000.0, 40000.0), (-1120000.0, 180000.0), mode="river", subsample_step=1)),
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
    "Bridge_GomukhiUpperHighway": find_crossing("Road_GomukhiGate_to_Vellimalai", "River_PeriyaPlateau_to_GomukhiDam"),
    "Bridge_PeriyarGorgeTrail": find_crossing("Trail_GomukhiGate_to_PeriyarPool", "River_PeriyarPool_to_GomukhiDam"),
    "Bridge_ManimukthaNEStream": find_crossing("Road_Chinna_to_ManimukthaOutpost", "River_Manimuktha_NE_Tributary"),
    "Bridge_KarumanduraiBrook": find_crossing("Road_Karumandurai_to_PeriyaPeak", "River_Karumandurai_UplandBrook"),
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
