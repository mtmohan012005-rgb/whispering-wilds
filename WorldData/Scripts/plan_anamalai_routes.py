"""Compute terrain-hugging A* mountain roads, rivers, gorge waterfall, and bridge crossings for Anamalai (8.064 km)."""

import heapq
import json
import math
import numpy as np
from PIL import Image

H16_PATH = r"D:\TheWhisperingWilds\WorldData\Derived\Anamalai_Valparai_8km_2017x2017_height16.png"
OUT_JSON = r"D:\TheWhisperingWilds\WorldData\Derived\anamalai_routes.json"

arr = np.array(Image.open(H16_PATH), dtype=np.float64)
H, W = arr.shape
min_m = 733.33
scale_z = 179.1002
actor_z_cm = 119182.5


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


# Downsample 6x (24 m grid -> 336x336) with closed-set weighted A* (<0.2s per route)
step = 6
z_ds = z_m_grid[::step, ::step]
sl_ds = slope_deg_grid[::step, ::step]
Hd, Wd = z_ds.shape


def astar_route(start_xy, goal_xy, mode="road", subsample_step=3, avoid_pts=None):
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
    while pq and it < 200000:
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
            dist_m = 24.0 * dist_mult
            grade = abs(zn - z0) / dist_m
            sl = sl_ds[rn, cn]
            if mode == "road":
                water_pen = 450.0 if zn < 996.5 else 0.0
                step_cost = dist_m * (1.0 + 3.5 * (grade / 0.14) ** 2 + (0.0 if sl < 22 else ((sl - 22) * 0.75) ** 2)) + water_pen
            else:
                uphill_pen = max(0.0, zn - z0) * 65.0
                step_cost = dist_m * (1.0 + (0.0 if sl < 38 else (sl - 38) * 0.35)) + uphill_pen
            nc = cost_so_far[cur] + step_cost
            nxt = (rn, cn)
            if nxt not in cost_so_far or nc < cost_so_far[nxt]:
                cost_so_far[nxt] = nc
                came[nxt] = cur
                h_est = math.hypot(rn - g[0], cn - g[1]) * 24.0 * 2.8
                heapq.heappush(pq, (nc + h_est, nxt))
    if g not in came:
        raise RuntimeError(f"Route failed from {start_xy} to {goal_xy}")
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


def find_local_flat(target_xy, half_box_px=60, min_elev_m=1000.0):
    r0, c0 = xy_to_rc(*target_xy)
    r_lo, r_hi = max(5, r0 - half_box_px), min(H - 5, r0 + half_box_px)
    c_lo, c_hi = max(5, c0 - half_box_px), min(W - 5, c0 + half_box_px)
    sub_sl = slope_deg_grid[r_lo:r_hi, c_lo:c_hi]
    sub_z = z_m_grid[r_lo:r_hi, c_lo:c_hi]
    valid = np.where(sub_z >= min_elev_m, sub_sl, 999.0)
    idx = np.unravel_index(np.argmin(valid), valid.shape)
    return rc_to_xy(r_lo + int(idx[0]), c_lo + int(idx[1]))


def find_local_high(target_xy, half_box_px=90):
    r0, c0 = xy_to_rc(*target_xy)
    r_lo, r_hi = max(5, r0 - half_box_px), min(H - 5, r0 + half_box_px)
    c_lo, c_hi = max(5, c0 - half_box_px), min(W - 5, c0 + half_box_px)
    sub_z = z_m_grid[r_lo:r_hi, c_lo:c_hi]
    idx = np.unravel_index(np.argmax(sub_z), sub_z.shape)
    return rc_to_xy(r_lo + int(idx[0]), c_lo + int(idx[1]))


# 1. Headwater spring in SE Grass Hills ridge above the verified East Valley DEM sink (246800, 186800, 1110.7m)
spring_xy = find_local_high((330000, 185000), half_box_px=65)
conf_xy = (246800.0, 186800.0)

# 2. NW Gorge Cascade Crest (northern lip of Upper Sholayar basin dropping steeply toward NW Gorge Sink)
r_g0, c_g0 = xy_to_rc(-360000, -240000)
sub_zg = z_m_grid[max(0, r_g0 - 70):min(H, r_g0 + 70), max(0, c_g0 - 70):min(W, c_g0 + 70)]
sub_slg = slope_deg_grid[max(0, r_g0 - 70):min(H, r_g0 + 70), max(0, c_g0 - 70):min(W, c_g0 + 70)]
crest_score = np.where((sub_zg >= 960.0) & (sub_zg <= 1015.0) & (sub_slg >= 18.0), sub_slg, -1.0)
if np.max(crest_score) > 0:
    ci = np.unravel_index(np.argmax(crest_score), crest_score.shape)
    gorge_crest_xy = rc_to_xy(max(0, r_g0 - 70) + int(ci[0]), max(0, c_g0 - 70) + int(ci[1]))
else:
    gorge_crest_xy = (-358000.0, -245000.0)

plunge_xy = (-362000.0, -355000.0)
gorge_out_xy = (-363200.0, -391000.0)

peak_shoulder_xy = find_local_flat((368000, 275000), half_box_px=35, min_elev_m=1400.0)
gorge_overlook_xy = find_local_flat((-295000, -295000), half_box_px=45, min_elev_m=920.0)

waypoints = {
    "Valparai_Timber_Station": snap_point("Valparai_Timber_Station", 26800, 6800),
    "Kadamparai_Ridge_Hamlet": snap_point("Kadamparai_Ridge_Hamlet", -223200, 216800),
    "Sholayar_Reservoir_Watch": snap_point("Sholayar_Reservoir_Watch", -253200, -103200),
    "Sholayar_Reservoir_Center": snap_point("Sholayar_Reservoir_Center", -359665, -106256),
    "Topslip_Range_Camp": snap_point("Topslip_Range_Camp", 206800, -183200),
    "GrassHills_Spring": snap_point("GrassHills_Spring", *spring_xy),
    "East_Valley_Confluence": snap_point("East_Valley_Confluence", *conf_xy),
    "Sholayar_Gorge_Crest": snap_point("Sholayar_Gorge_Crest", *gorge_crest_xy),
    "Sholayar_Gorge_Plunge": snap_point("Sholayar_Gorge_Plunge", *plunge_xy),
    "Sholayar_Gorge_Sink": snap_point("Sholayar_Gorge_Sink", *gorge_out_xy),
    "GrassHills_Peak_Lookout": snap_point("GrassHills_Peak_Lookout", *peak_shoulder_xy),
    "Sholayar_Gorge_Overlook": snap_point("Sholayar_Gorge_Overlook", *gorge_overlook_xy),
}

routes = {
    "Road_SW_to_Valparai": astar_route((-223200, 216800), (26800, 6800), mode="road", subsample_step=3),
    "Road_Valparai_to_Sholayar": astar_route((26800, 6800), (-253200, -103200), mode="road", subsample_step=3),
    "Road_Valparai_to_Topslip": astar_route((26800, 6800), (206800, -183200), mode="road", subsample_step=3),
    "Trail_Valparai_to_GrassHills": astar_route((26800, 6800), peak_shoulder_xy, mode="road", subsample_step=3),
    "Trail_Sholayar_to_GorgeOverlook": astar_route((-253200, -103200), gorge_overlook_xy, mode="road", subsample_step=3),
    "Trail_Topslip_to_EastValley": astar_route((206800, -183200), conf_xy, mode="road", subsample_step=3),
    "River_GrassHills_to_Confluence": astar_route(spring_xy, conf_xy, mode="river", subsample_step=3),
    "River_Confluence_to_Sholayar": astar_route(conf_xy, (-342000, -105000), mode="river", subsample_step=4),
    "River_GorgeSpillway_to_Crest": astar_route((-359000, -170000), gorge_crest_xy, mode="river", subsample_step=3),
    "River_GorgePlunge_to_Sink": astar_route(plunge_xy, gorge_out_xy, mode="river", subsample_step=3),
}


def closest_crossing(r1, r2):
    best = (1e18, None, None)
    for a in r1:
        for b in r2:
            d = math.hypot(a[0] - b[0], a[1] - b[1])
            if d < best[0]:
                best = (d, a, b)
    return best


c1 = closest_crossing(routes["Trail_Topslip_to_EastValley"][3:-3], routes["River_Confluence_to_Sholayar"][2:-2])
c2 = closest_crossing(routes["Trail_Valparai_to_GrassHills"][3:-3], routes["River_GrassHills_to_Confluence"][2:-2])
c3 = closest_crossing(routes["Road_SW_to_Valparai"][3:-3], routes["River_Confluence_to_Sholayar"][2:-2])

crossings = {
    "Bridge_EastValleyCrossing": {"dist_cm": round(c1[0], 1), "road_pt": c1[1], "river_pt": c1[2]},
    "Bridge_GrassHillsStream": {"dist_cm": round(c2[0], 1), "road_pt": c2[1], "river_pt": c2[2]},
    "Bridge_ValparaiApproach": {"dist_cm": round(c3[0], 1), "road_pt": c3[1], "river_pt": c3[2]},
}

out = {"waypoints": waypoints, "routes": routes, "crossings": crossings}
with open(OUT_JSON, "w", encoding="utf-8") as fh:
    json.dump(out, fh, indent=2)

print("WAYPOINTS:")
for k, v in waypoints.items():
    print(f"  {k:28s}: {v}")
print("CROSSINGS:")
for k, v in crossings.items():
    print(f"  {k:28s}: dist_cm={v['dist_cm']} road={v['road_pt']} river={v['river_pt']}")
print("ROUTES:")
for k, v in routes.items():
    print(f"  {k:34s}: {len(v)} pts, {v[0]} -> {v[-1]}")
