"""Compute terrain-hugging A* mountain roads, river channels, waterfall drop, and biome zones."""

import heapq
import json
import math
import numpy as np
from PIL import Image

H16_PATH = r"D:\TheWhisperingWilds\WorldData\Derived\WesternGhats_20km_2017x2017_height16.png"
OUT_JSON = r"D:\TheWhisperingWilds\WorldData\Derived\western_ghats_routes.json"

arr = np.array(Image.open(H16_PATH), dtype=np.float64)
H, W = arr.shape
min_m, max_m = 391.81, 2633.01
scale_z = 437.7353
actor_z_cm = 151240.7

# Exact UE Z from height16 using UE formula: Z = actor_z_cm + (h16 - 32768) * (scale_z / 128.0)
def h16_to_ue_z(hval):
    return actor_z_cm + (hval - 32768.0) * (scale_z / 128.0)

z_cm_grid = h16_to_ue_z(arr)
z_m_grid = z_cm_grid / 100.0
gy, gx = np.gradient(z_m_grid, 10.0)
slope_deg_grid = np.degrees(np.arctan(np.hypot(gx, gy)))

def xy_to_rc(x_cm, y_cm):
    return int(np.clip(round((y_cm + 1008000.0) / 1000.0), 0, H - 1)), int(np.clip(round((x_cm + 1008000.0) / 1000.0), 0, W - 1))

def rc_to_xy(r, c):
    return float(-1008000.0 + c * 1000.0), float(-1008000.0 + r * 1000.0)

# Downsample 4x (40m grid -> 504x504) for super fast A* mountain road/river solver
step = 4
z_ds = z_m_grid[::step, ::step]
sl_ds = slope_deg_grid[::step, ::step]
Hd, Wd = z_ds.shape

def astar_route(start_xy, goal_xy, mode="road", subsample_step=4):
    sr, sc = xy_to_rc(*start_xy)
    gr, gc = xy_to_rc(*goal_xy)
    s = (sr // step, sc // step)
    g = (gr // step, gc // step)
    pq = [(0.0, s)]
    came = {s: None}
    cost_so_far = {s: 0.0}
    dirs = [(-1,0,1.0),(1,0,1.0),(0,-1,1.0),(0,1,1.0),(-1,-1,1.414),(-1,1,1.414),(1,-1,1.414),(1,1,1.414)]
    max_iters = 1000000
    it = 0
    while pq and it < max_iters:
        it += 1
        _, cur = heapq.heappop(pq)
        if cur == g:
            break
        r0, c0 = cur
        z0 = z_ds[r0, c0]
        for dr, dc, dist_mult in dirs:
            rn, cn = r0 + dr, c0 + dc
            if not (1 <= rn < Hd - 1 and 1 <= cn < Wd - 1):
                continue
            zn = z_ds[rn, cn]
            dist_m = 40.0 * dist_mult
            grade = abs(zn - z0) / dist_m
            sl = sl_ds[rn, cn]
            if mode == "road":
                # Smooth mountain road prefers gentle grade (<12%) and avoids sheer cliffs (>28 deg)
                step_cost = dist_m * (1.0 + 4.5 * (grade / 0.12) ** 2 + (0.0 if sl < 22 else ((sl - 22) * 0.8) ** 2))
            else:
                # River prefers valley bottoms and monotonic downhill where possible
                uphill_pen = max(0.0, zn - z0) * 80.0
                step_cost = dist_m * (1.0 + 0.004 * (zn - min_m) + (0.0 if sl < 35 else (sl - 35) * 0.5)) + uphill_pen
            nc = cost_so_far[cur] + step_cost
            nxt = (rn, cn)
            if nxt not in cost_so_far or nc < cost_so_far[nxt]:
                cost_so_far[nxt] = nc
                came[nxt] = cur
                h_est = math.hypot(rn - g[0], cn - g[1]) * 40.0 * 1.8
                heapq.heappush(pq, (nc + h_est, nxt))
    if g not in came:
        raise RuntimeError(f"Route failed from {start_xy} to {goal_xy}")
    path = []
    cur = g
    while cur is not None:
        r_full, c_full = cur[0] * step, cur[1] * step
        x_cm, y_cm = rc_to_xy(r_full, c_full)
        path.append([round(x_cm, 1), round(y_cm, 1), round(float(z_cm_grid[r_full, c_full]), 1), round(float(slope_deg_grid[r_full, c_full]), 1)])
        cur = came[cur]
    path.reverse()
    # Simplify & smooth polyline by picking every subsample_step + endpoint
    pts = path[::subsample_step]
    if pts[-1] != path[-1]:
        pts.append(path[-1])
    return pts

# Find exact waterfall crest and upper headwater source near (320000, 260000) -> flow strictly downhill to Waterfall_Crest
def snap_point(name, x_cm, y_cm):
    r, c = xy_to_rc(x_cm, y_cm)
    return {"name": name, "x": float(x_cm), "y": float(y_cm), "z": round(float(z_cm_grid[r, c]), 1), "elev_m": round(float(z_m_grid[r, c]), 1), "slope": round(float(slope_deg_grid[r, c]), 1)}

# Search near (340000, 300000) for a spring higher than Waterfall_Crest (1880.5m)
r_w0, c_w0 = xy_to_rc(360000, 300000)
sub_z = z_m_grid[max(0, r_w0-120):min(H, r_w0+120), max(0, c_w0-120):min(W, c_w0+120)]
max_idx = np.unravel_index(np.argmax(sub_z), sub_z.shape)
hr = max(0, r_w0-120) + int(max_idx[0])
hc = max(0, c_w0-120) + int(max_idx[1])
spring_x, spring_y = rc_to_xy(hr, hc)

waypoints = {
    "Pykara_Lake": snap_point("Pykara_Lake", -918000, -821000),
    "Mudumalai_Shola_Clearing": snap_point("Mudumalai_Shola_Clearing", -622000, -674000),
    "Ooty_Saddle_Hub": snap_point("Ooty_Saddle_Hub", -61000, -43000),
    "Doddabetta_Peak": snap_point("Doddabetta_Peak", 24000, -406000),
    "Avalanche_Hamlet_Flat": snap_point("Avalanche_Hamlet_Flat", -293000, 572000),
    "Coonoor_Upper_Tea": snap_point("Coonoor_Upper_Tea", 490000, 458000),
    "Coonoor_River_Spring": snap_point("Coonoor_River_Spring", spring_x, spring_y),
    "Waterfall_Crest": snap_point("Waterfall_Crest", 618000, 650000),
    "Waterfall_Plunge": snap_point("Waterfall_Plunge", 650000, 857000),
    "Kallar_Downstream": snap_point("Kallar_Downstream", 820000, 930000),
    "Anamalai_Lookout": snap_point("Anamalai_Lookout", -627000, 588000),
}

# Build connected downhill rivers, roads, and trails
routes = {
    "Road_Mudumalai_to_Ooty": astar_route((-622000, -674000), (-61000, -43000), mode="road", subsample_step=5),
    "Road_Ooty_to_Avalanche": astar_route((-61000, -43000), (-293000, 572000), mode="road", subsample_step=5),
    "Road_Ooty_to_CoonoorTea": astar_route((-61000, -43000), (490000, 458000), mode="road", subsample_step=5),
    "Road_CoonoorTea_to_KallarHairpin": astar_route((490000, 458000), (650000, 857000), mode="road", subsample_step=4),
    "Trail_Avalanche_to_AnamalaiLookout": astar_route((-293000, 572000), (-627000, 588000), mode="road", subsample_step=3),
    "Trail_Pykara_to_Mudumalai": astar_route((-918000, -821000), (-622000, -674000), mode="road", subsample_step=4),
    "River_OotySaddle_to_Avalanche": astar_route((-61000, -43000), (-293000, 572000), mode="river", subsample_step=5),
    "River_CoonoorSpring_to_WaterfallCrest": astar_route((spring_x, spring_y), (618000, 650000), mode="river", subsample_step=4),
    "River_WaterfallPlunge_to_KallarOutflow": astar_route((650000, 857000), (820000, 930000), mode="river", subsample_step=3),
}

# Find closest approach between roads & rivers for TimberBridge placement
def closest_crossing(r1, r2):
    best = (1e18, None, None)
    for i, a in enumerate(r1):
        for j, b in enumerate(r2):
            d = math.hypot(a[0] - b[0], a[1] - b[1])
            if d < best[0]:
                best = (d, a, b)
    return best

c1 = closest_crossing(routes["Road_Ooty_to_Avalanche"][5:-5], routes["River_OotySaddle_to_Avalanche"][5:-5])
c2 = closest_crossing(routes["Road_Ooty_to_CoonoorTea"][5:-5], routes["River_CoonoorSpring_to_WaterfallCrest"][4:-4])
crossings = {
    "Bridge_AvalancheValley": {"dist_cm": round(c1[0], 1), "road_pt": c1[1], "river_pt": c1[2]},
    "Bridge_CoonoorUpperStream": {"dist_cm": round(c2[0], 1), "road_pt": c2[1], "river_pt": c2[2]},
}

out = {"waypoints": waypoints, "routes": routes, "crossings": crossings}
json.dump(out, open(OUT_JSON, "w", encoding="utf-8"), indent=2)
print("WAYPOINTS:")
for k, v in waypoints.items():
    print(f"  {k}: {v}")
print("ROUTES:")
for k, v in routes.items():
    print(f"  {k}: {len(v)} pts, start={v[0]} -> end={v[-1]}")
