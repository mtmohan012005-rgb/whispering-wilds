$ErrorActionPreference = "Stop"
$wrpc = "D:\TheWhisperingWilds\WorldData\Scripts\wrpc_atomic.ps1"
$rawShotDir = "D:\TheWhisperingWilds\Saved\Screenshots\WindowsEditor"
$docShotDir = "D:\TheWhisperingWilds\Docs\World\Screenshots"
New-Item -ItemType Directory -Force -Path $docShotDir | Out-Null
Remove-Item (Join-Path $rawShotDir "s5e_pie_*.png") -Force -ErrorAction SilentlyContinue

function Invoke-SafeWRPC([int]$TimeoutSec, [string]$Code) {
  for ($attempt = 1; $attempt -le 2; $attempt++) {
    Remove-Item "D:\TheWhisperingWilds\Saved\WWRPC\cmd.json","D:\TheWhisperingWilds\Saved\WWRPC\res.json" -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 120
    $payload = if ($attempt -eq 1) { $Code } else { "$Code`n# retry_${attempt}_$(Get-Random)" }
    $out = & $wrpc -TimeoutSec $TimeoutSec -Code $payload
    if ($LASTEXITCODE -eq 0 -and -not ($out -match "TIMEOUT waiting for editor RPC")) { return $out }
    if ($attempt -eq 1) { Write-Host "WWRPC_RETRY=attempt_${attempt}_timeout" }
  }
  throw "WWRPC failed after retry: $out"
}

Invoke-SafeWRPC 120 @"
import unreal
les = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
if les.is_in_play_in_editor():
    les.editor_request_end_play()
ues = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem)
w = ues.get_editor_world()
if not w or w.get_name() != 'L_TN_KalrayanHills':
    les.load_level('/Game/TheWhisperingWilds/Maps/L_TN_KalrayanHills')
result = 'ready_kal'
"@ | Out-Null
Start-Sleep -Seconds 3

Invoke-SafeWRPC 45 "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_begin_play(); result='begin'" | Out-Null
Start-Sleep -Seconds 5

$started = $false
for ($i = 0; $i -lt 30; $i++) {
  $ok = Invoke-SafeWRPC 25 "import unreal; w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(); pc = unreal.GameplayStatics.get_player_controller(w, 0) if w else None; result = bool(w and pc and pc.get_controlled_pawn())"
  if ($ok -eq "True") { $started = $true; break }
  Start-Sleep -Seconds 2
}
if (-not $started) { throw "PIE failed to start on L_TN_KalrayanHills" }
Start-Sleep -Seconds 3

$coreCheck = Invoke-SafeWRPC 60 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
unreal.SystemLibrary.execute_console_command(w, 'Slate.bAllowThrottling 0')
unreal.SystemLibrary.execute_console_command(w, 't.MaxFPS 0')
unreal.SystemLibrary.execute_console_command(w, 'r.ScreenPercentage 100')
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
if pawn:
    pawn.set_actor_hidden_in_game(True)
    pawn.set_actor_enable_collision(False)
    for sa in pawn.get_components_by_class(unreal.SpringArmComponent):
        sa.set_editor_property('do_collision_test', False)
    cm = pawn.get_component_by_class(unreal.CharacterMovementComponent)
    if cm: cm.set_movement_mode(unreal.MovementMode.MOVE_FLYING)

all_pre = unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor)
proxies_def = sorted([a.get_actor_label() for a in all_pre if 'LandscapeStreamingProxy' in a.get_class().get_name()])
pois = sorted([a.get_actor_label() for a in all_pre if 'BP_WorldPOIMarker' in a.get_class().get_name()])
habs = sorted([a.get_actor_label() for a in all_pre if 'BP_WildlifeHabitatZone' in a.get_class().get_name()])
ambs = {a.get_actor_label(): (a.get_component_by_class(unreal.AudioComponent).is_playing() if a.get_component_by_class(unreal.AudioComponent) else None) for a in all_pre if isinstance(a, unreal.AmbientSound)}

ns = unreal.NavigationSystemV1.get_navigation_system(w)
recast = next((a for a in all_pre if isinstance(a, unreal.RecastNavMesh)), None)
nav_vellimalai = None
if ns and recast:
    ps = unreal.NavigationSystemV1.project_point_to_navigation(w, unreal.Vector(-49000.0, 267400.0, 67350.0), recast, None, unreal.Vector(900, 900, 1800))
    pe = unreal.NavigationSystemV1.project_point_to_navigation(w, unreal.Vector(-48100.0, 266600.0, 67350.0), recast, None, unreal.Vector(900, 900, 1800))
    path = ns.find_path_to_location_synchronously(w, ps, pe) if (ps and pe) else None
    nav_vellimalai = {'ps': bool(ps), 'pe': bool(pe), 'valid': bool(path and path.is_valid()), 'len_cm': round(float(path.get_path_length()), 1) if path and path.is_valid() else None}

# Road & bridge collision checks
def trace_hit(x, y):
    hit = unreal.SystemLibrary.line_trace_single(
        w, unreal.Vector(x, y, 250000.0), unreal.Vector(x, y, -50000.0),
        unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True
    )
    if not hit: return None
    t = hit.to_tuple()
    return {'blocking': bool(t[0]), 'z': round(float(t[4].z), 1), 'actor': t[9].get_actor_label() if t[9] else None}

br_coll = {}
for blbl in ('Bridge_KAL_Bridge_GomukhiUpperHighway', 'Bridge_KAL_Bridge_PeriyarGorgeTrail', 'Bridge_KAL_Bridge_ManimukthaNEStream', 'Bridge_KAL_Bridge_KarumanduraiBrook'):
    b = next((a for a in all_pre if a.get_actor_label() == blbl), None)
    if b:
        loc = b.get_actor_location()
        br_coll[blbl] = trace_hit(loc.x, loc.y)
    else:
        br_coll[blbl] = 'not_loaded_at_spawn'

road_coll = None
rs = next((a for a in all_pre if a.get_actor_label().startswith('RoadSeg_KAL_')), None)
if rs:
    rloc = rs.get_actor_location()
    road_coll = trace_hit(rloc.x, rloc.y)

result = {
    'proxies_default_cnt': len(proxies_def),
    'proxies_default': proxies_def[:8],
    'pois_loaded': len(pois),
    'habs_loaded': len(habs),
    'ambs': ambs,
    'nav_vellimalai': nav_vellimalai,
    'bridge_coll_default': br_coll,
    'road_coll_default': road_coll,
}
"@
Write-Output "KAL_PIE_CORE=$coreCheck"

function Set-SkyWeather($hour, $ws, $rain, $wet, $wind, $cloud, $fogMul, $sunMul, $skyMul) {
  $res = Invoke-SafeWRPC 45 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
dn = next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if 'DayNight' in a.get_class().get_name()), None)
wd = next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if 'WeatherDirector' in a.get_class().get_name()), None)
wfx = next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if 'WeatherFX' in a.get_class().get_name()), None)
if wd:
    wd.set_editor_property('WeatherState', int($ws))
    wd.set_editor_property('TransitionSpeed', 50.0)
    wd.set_editor_property('Rain', float($rain))
    wd.set_editor_property('Wetness', float($wet))
    wd.set_editor_property('Wind', float($wind))
    wd.set_editor_property('Cloud', float($cloud))
    wd.set_editor_property('FogMul', float($fogMul))
    wd.set_editor_property('SunMul', float($sunMul))
    wd.set_editor_property('SkyMul', float($skyMul))
    wd.call_method('PublishWeather')
if dn:
    dn.set_editor_property('AutoAdvance', False)
    dn.set_editor_property('Hour', float($hour))
    dn.call_method('ApplyEnvironment')
    dn.call_method('ApplySunTint')
mpc = unreal.load_asset('/Game/TheWhisperingWilds/World/Environment/MPC_Environment')
rain_mpc = unreal.MaterialLibrary.get_scalar_parameter_value(w, mpc, 'RainIntensity') if mpc else None
wet_mpc = unreal.MaterialLibrary.get_scalar_parameter_value(w, mpc, 'Wetness') if mpc else None
nf_mpc = unreal.MaterialLibrary.get_scalar_parameter_value(w, mpc, 'NightFactor') if mpc else None
nc = wfx.get_component_by_class(unreal.NiagaraComponent) if wfx else None
result = {
    'hour': float($hour), 'ws': int($ws),
    'rain_mpc': round(float(rain_mpc), 2) if rain_mpc is not None else None,
    'wet_mpc': round(float(wet_mpc), 2) if wet_mpc is not None else None,
    'night_mpc': round(float(nf_mpc), 2) if nf_mpc is not None else None,
    'rain_vis': bool(nc.is_visible()) if nc else None,
}
"@
  Start-Sleep -Seconds 2
  Write-Output "SKY_WEATHER=$res"
}

function Wait-WPReady([int]$MinProxies = 2) {
  for ($wIdx = 0; $wIdx -lt 12; $wIdx++) {
    $st = Invoke-SafeWRPC 60 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
all_a = unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor)
p_cnt = sum(1 for a in all_a if 'LandscapeStreamingProxy' in a.get_class().get_name())
i_cnt = 0
for a in all_a:
    for c in a.get_components_by_class(unreal.InstancedStaticMeshComponent):
        i_cnt += c.get_instance_count()
result = (p_cnt, i_cnt)
"@
    if ("$st" -match "(\d+),\s*(\d+)") {
      if ([int]$Matches[1] -ge $MinProxies -and [int]$Matches[2] -gt 0) { break }
    }
    Start-Sleep -Seconds 2
  }
  Start-Sleep -Seconds 2
}

function Frame-And-Shot($name, $cx, $cy, $cz, $tx, $ty, $tz) {
  $fr = Invoke-SafeWRPC 120 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
unreal.SystemLibrary.execute_console_command(w, 'wp.Runtime.OverrideRuntimeSpatialHashLoadingRange -grid=0 -range=128000')
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
p0 = unreal.Vector(float($cx), float($cy), float($cz))
p1 = unreal.Vector(float($tx), float($ty), float($tz))
rot = unreal.MathLibrary.find_look_at_rotation(p0, p1)
if pawn: pawn.set_actor_location_and_rotation(p0, rot, False, False)
pc.set_control_rotation(rot)
unreal.GameplayStatics.flush_level_streaming(w)
actual = pawn.get_actor_location() if pawn else p0
result = {'cam': (round(actual.x,1), round(actual.y,1), round(actual.z,1)), 'rot_yaw': round(rot.yaw,1)}
"@
  Start-Sleep -Seconds 4
  Wait-WPReady 2
  Invoke-SafeWRPC 90 "import unreal; unreal.AutomationLibrary.take_high_res_screenshot(1280, 720, '$name.png', None, False, False, unreal.ComparisonTolerance.LOW, '', 0.0, True); result='shot'" | Out-Null
  Start-Sleep -Seconds 3
  Write-Output "SHOT_${name}=$fr"
}

# 1. KALRAYAN BIOMES, SETTLEMENTS, GOMUKHI DAM, PERIYAR FALLS, ORCHARD, CREST, BRIDGE & NIGHT SHOTS
# A. Morning Vellimalai Plateau Market Hub (-49000, 267400, ~67293)
Set-SkyWeather 9.0 0 0.0 0.05 0.16 0.32 1.15 1.0 1.0
Frame-And-Shot "s5e_pie_01_morning_vellimalai_village" -45400 270400 68750 -49000 267400 67350

# B. Early morning sunlight over Gomukhi Dam Reservoir Basin & Masonry Bund Wall (1181318, 441964)
Set-SkyWeather 7.8 5 0.04 0.18 0.22 0.45 1.85 0.88 0.88
Frame-And-Shot "s5e_pie_02_sunrise_gomukhi_dam" 1196000 462000 22400 1135000 412000 18650

# Verify Gomukhi Dam, Periyar Pool, Manimuktha River water collision & ALL 4 bridges collision in PIE
$waterCollRes = Invoke-SafeWRPC 60 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
dam_bund = next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if a.get_actor_label() == 'GomukhiDamWall_KAL_2'), None)
dam_hit = None
if dam_bund:
    loc = dam_bund.get_actor_location()
    hit = unreal.SystemLibrary.line_trace_single(w, unreal.Vector(loc.x, loc.y, loc.z + 2000.0), unreal.Vector(loc.x, loc.y, loc.z - 2000.0), unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True)
    t = hit.to_tuple() if hit else None
    dam_hit = {'blocking': bool(t[0]), 'actor': t[9].get_actor_label() if t[9] else None, 'z': round(float(t[4].z), 1)} if t else None
result = {'dam_bund_hit': dam_hit}
"@
function Probe-WaterAndBridge($lbl, $targetName, $bx, $by, $bz, $kind) {
  Invoke-SafeWRPC 60 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
unreal.SystemLibrary.execute_console_command(w, 'wp.Runtime.OverrideRuntimeSpatialHashLoadingRange -grid=0 -range=128000')
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
if pawn: pawn.set_actor_location(unreal.Vector(float($bx), float($by), float($bz)), False, False)
unreal.GameplayStatics.flush_level_streaming(w)
result = 'warped'
"@ | Out-Null
  Start-Sleep -Seconds 5
  $out = Invoke-SafeWRPC 60 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
unreal.GameplayStatics.flush_level_streaming(w)
a = next((x for x in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if x.get_actor_label() == '$targetName'), None)
if '$kind' == 'water':
    wbc = a.get_water_body_component() if a else None
    result = {'loaded': bool(a), 'coll': str(wbc.get_collision_enabled()) if wbc else None, 'profile': str(wbc.get_collision_profile_name()) if wbc else None}
else:
    hit = unreal.SystemLibrary.line_trace_single(w, unreal.Vector(float($bx), float($by), 250000.0), unreal.Vector(float($bx), float($by), -50000.0), unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True)
    t = hit.to_tuple() if hit else None
    result = {'loaded': bool(a), 'hit': {'blocking': bool(t[0]), 'actor': t[9].get_actor_label() if t[9] else None, 'z': round(float(t[4].z), 1)} if t else None}
"@
  Write-Output "PROBE_${lbl}=$out"
}
Write-Output "KAL_DAM_BUND_COLL=$waterCollRes"
Probe-WaterAndBridge "Water_GomukhiDam" "WaterBodyLake_KAL_GomukhiDam" 1103200.0 392000.0 19500.0 "water"
Probe-WaterAndBridge "Water_PeriyarPool" "WaterBodyLake_KAL_PeriyarPool" 817600.0 93800.0 27000.0 "water"
Probe-WaterAndBridge "Water_ManimukthaTrib" "WaterBodyRiver_KAL_ManimukthaTrib" 898800.0 -772800.0 23000.0 "water"
Probe-WaterAndBridge "Bridge_GomukhiUpperHighway" "Bridge_KAL_Bridge_GomukhiUpperHighway" -33600.0 663600.0 78500.0 "bridge"
Probe-WaterAndBridge "Bridge_PeriyarGorgeTrail" "Bridge_KAL_Bridge_PeriyarGorgeTrail" 1100400.0 268800.0 20000.0 "bridge"
Probe-WaterAndBridge "Bridge_ManimukthaNEStream" "Bridge_KAL_Bridge_ManimukthaNEStream" 898800.0 -772800.0 23000.0 "bridge"
Probe-WaterAndBridge "Bridge_KarumanduraiBrook" "Bridge_KAL_Bridge_KarumanduraiBrook" -999600.0 58800.0 76500.0 "bridge"

# C. Noon Karumandurai Orchard & Millet Horticulture Hub (-971600, -56000)
Set-SkyWeather 11.8 0 0.0 0.05 0.15 0.30 1.05 1.0 1.0
Frame-And-Shot "s5e_pie_03_noon_karumandurai_orchards" -967600 -52400 79850 -971600 -56000 78450

# D. Heavy Northeast Monsoon at Periyar Falls Escarpment & Plunge Pool (817600, 93800)
Set-SkyWeather 13.8 3 0.90 0.90 0.82 0.92 3.0 0.38 0.58
Frame-And-Shot "s5e_pie_04_monsoon_periyar_falls" 846000 72000 32800 742000 146000 41000

# E. Afternoon Cloudy over Chinna Kalrayan Plateau Millet Hamlet (-494200, -562800)
Set-SkyWeather 15.0 1 0.0 0.10 0.24 0.45 1.25 0.96 0.96
Frame-And-Shot "s5e_pie_05_afternoon_chinna_hamlet" -490400 -559200 81400 -494200 -562800 80000

# F. Golden Sunset at Periya Kalrayan 1170m Overlook Watchtower toward 1210m Summit Crest
Set-SkyWeather 17.2 1 0.0 0.06 0.35 0.46 1.35 0.90 0.90
Frame-And-Shot "s5e_pie_06_sunset_periya_overlook" -926200 998800 118500 -946000 1018000 117400

# G. Thunderstorm Rain over Bridge_ManimukthaNEStream (898800, -772800, 21922) + check LightRain state=2
Set-SkyWeather 14.5 4 1.0 1.0 1.0 1.0 3.6 0.32 0.52
Frame-And-Shot "s5e_pie_07_storm_manimuktha_bridge" 903400 -768200 23300 898800 -772800 21980
$brStormColl = Invoke-SafeWRPC 35 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
hit = unreal.SystemLibrary.line_trace_single(w, unreal.Vector(898800.0, -772800.0, 25000.0), unreal.Vector(898800.0, -772800.0, 19000.0), unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True)
t = hit.to_tuple() if hit else None
result = {'blocking': bool(t[0]), 'actor': t[9].get_actor_label() if t[9] else None, 'z': round(float(t[4].z), 1)} if t else None
"@
Write-Output "MANIMUKTHA_BRIDGE_COLL=$brStormColl"

# LightRain state=2 check so all 6 weather states 0..5 are tested in PIE
Set-SkyWeather 10.2 2 0.35 0.45 0.45 0.65 1.8 0.72 0.80

# H. Night Stars, Moonlight & Warm Village Lanterns at Vellimalai Village
Set-SkyWeather 23.0 0 0.0 0.0 0.10 0.08 1.0 1.0 1.0
Frame-And-Shot "s5e_pie_08_night_vellimalai_lanterns" -45400 270400 68750 -49000 267400 67350

# Open WBP_WorldMap via M key / WorldMapController live on L_TN_KalrayanHills
Add-Type -TypeDefinition @"
using System;
using System.Drawing;
using System.Runtime.InteropServices;
public class WinCapMap5E {
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint flags);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int nCmd);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint msg, IntPtr wParam, IntPtr lParam);
    public static void SendM(IntPtr h) {
        PostMessage(h, 0x0100, (IntPtr)0x4D, IntPtr.Zero);
        System.Threading.Thread.Sleep(60);
        PostMessage(h, 0x0101, (IntPtr)0x4D, IntPtr.Zero);
    }
    public static bool Grab(IntPtr h, string path) {
        ShowWindow(h, 9); SetForegroundWindow(h);
        RECT r; if (!GetWindowRect(h, out r)) return false;
        int w = r.R - r.L, ht = r.B - r.T;
        using (var bmp = new Bitmap(w, ht)) {
            using (var g = Graphics.FromImage(bmp)) { IntPtr hdc = g.GetHdc(); PrintWindow(h, hdc, 2); g.ReleaseHdc(hdc); }
            bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }
        return true;
    }
}
"@ -ReferencedAssemblies System.Drawing
$ueProc = Get-Process -Name "UnrealEditor" | Where-Object { $_.MainWindowHandle -ne [IntPtr]::Zero } | Select-Object -First 1
if ($ueProc) {
    [WinCapMap5E]::ShowWindow($ueProc.MainWindowHandle, 9) | Out-Null
    [WinCapMap5E]::SetForegroundWindow($ueProc.MainWindowHandle) | Out-Null
    Start-Sleep -Milliseconds 300
    [WinCapMap5E]::SendM($ueProc.MainWindowHandle)
}
Start-Sleep -Seconds 2
$mapUiState = Invoke-SafeWRPC 35 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
wmc = next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if 'WorldMapController' in a.get_class().get_name()), None)
wm = wmc.get_editor_property('WorldMapWidget') if (wmc and hasattr(wmc, 'WorldMapWidget')) else None
if not wm:
    for o in unreal.WidgetLibrary.get_all_widgets_of_class(w, unreal.UserWidget, False):
        if 'WBP_WorldMap' in o.get_class().get_name():
            wm = o; break
opened_by_m = bool(wm and wm.is_in_viewport() and wm.get_visibility() != unreal.SlateVisibility.COLLAPSED)
if wmc and not opened_by_m:
    wmc.call_method('ToggleWorldMap')
    if not wm:
        for o in unreal.WidgetLibrary.get_all_widgets_of_class(w, unreal.UserWidget, False):
            if 'WBP_WorldMap' in o.get_class().get_name():
                wm = o; break
wm.call_method('UpdatePlayerMarker') if wm else None
status_txt = str(wm.get_editor_property('TXT_RegionStatus').get_text()) if (wm and wm.get_editor_property('TXT_RegionStatus')) else None
ft_btn = wm.get_editor_property('BTN_FastTravelLocked') if wm else None
ft_en = bool(ft_btn.get_is_enabled()) if ft_btn else None
kal_vis = str(wm.get_editor_property('IMG_KalrayanAtlas').get_visibility()) if (wm and wm.get_editor_property('IMG_KalrayanAtlas')) else None
pm = wm.get_editor_property('PIN_PlayerMarker') if wm else None
pm_anc = (round(pm.slot.get_anchors().minimum.x, 3), round(pm.slot.get_anchors().minimum.y, 3)) if (pm and pm.slot) else None
result = {'opened_by_m': opened_by_m, 'in_viewport': bool(wm and wm.is_in_viewport()), 'status': status_txt, 'ft_enabled': ft_en, 'kal_atlas_vis': kal_vis, 'player_marker_min': pm_anc}
"@
Write-Output "WORLD_MAP_LIVE_UI=$mapUiState"
Start-Sleep -Seconds 2
Invoke-SafeWRPC 35 "import unreal; unreal.AutomationLibrary.take_high_res_screenshot(1280, 720, 's5e_pie_09_world_map_kalrayan.png', None, False, False, unreal.ComparisonTolerance.LOW, '', 0.0, True); result='map_shot'" | Out-Null
if ($ueProc) {
    [WinCapMap5E]::Grab($ueProc.MainWindowHandle, (Join-Path $docShotDir "s5e_pie_09_world_map_kalrayan_ui.png")) | Out-Null
}
Start-Sleep -Seconds 2
Invoke-SafeWRPC 45 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
wmc = next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if 'WorldMapController' in a.get_class().get_name()), None)
if wmc: wmc.call_method('ToggleWorldMap')
result = 'map_closed'
"@ | Out-Null

# 2. GRADUAL WEATHER INTERPOLATION & LIGHTNING PULSE MONITOR (Clear 0 -> Thunderstorm 4)
Set-SkyWeather 12.0 0 0.0 0.0 0.15 0.15 1.1 1.0 1.0
Invoke-SafeWRPC 45 @"
import unreal, time, json, os
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
wd = next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if 'WeatherDirector' in a.get_class().get_name()), None)
wfx = next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if 'WeatherFX' in a.get_class().get_name()), None)
nc = wfx.get_component_by_class(unreal.NiagaraComponent) if wfx else None
lt = wfx.get_component_by_class(unreal.PointLightComponent) if wfx else None
wd.set_editor_property('TransitionSpeed', 1.0)
wd.set_editor_property('WeatherState', 4)
t0 = {'rain': round(float(wd.get_editor_property('Rain')),3), 'cloud': round(float(wd.get_editor_property('Cloud')),3), 'vis': bool(nc.is_visible()) if nc else None}
out = r'D:\TheWhisperingWilds\Saved\WWRPC\kal_weather_interp.json'
if os.path.exists(out): os.remove(out)
st = {'start': time.time(), 't0': t0, 'max_rain': 0.0, 'max_tp': 0.0, 'max_lt': 0.0, 'vis_frames': 0, 'frames': 0}
h = [None]
def cb(dt):
    st['frames'] += 1
    r = float(wd.get_editor_property('Rain'))
    tp = float(wd.get_editor_property('ThunderPulse'))
    li = float(lt.intensity) if lt else 0.0
    if r > st['max_rain']: st['max_rain'] = round(r, 3)
    if tp > st['max_tp']: st['max_tp'] = round(tp, 3)
    if li > st['max_lt']: st['max_lt'] = round(li, 1)
    if nc and nc.is_visible(): st['vis_frames'] += 1
    if time.time() - st['start'] >= 4.0:
        with open(out, 'w') as f: json.dump(st, f)
        unreal.unregister_slate_post_tick_callback(h[0])
h[0] = unreal.register_slate_post_tick_callback(cb)
result = 'watching'
"@ | Out-Null
for ($wi = 0; $wi -lt 25; $wi++) {
  Start-Sleep -Milliseconds 400
  if (Test-Path "D:\TheWhisperingWilds\Saved\WWRPC\kal_weather_interp.json") { break }
}
$wRes = Get-Content -Raw "D:\TheWhisperingWilds\Saved\WWRPC\kal_weather_interp.json" -ErrorAction SilentlyContinue
Write-Output "KAL_WEATHER_INTERP=$wRes"

# 3. 30-FRAME CONTINUOUS BENCHMARK ACROSS 5 KALRAYAN ZONES (1280x720, same methodology as Stage 5D)
Set-SkyWeather 11.5 0 0.0 0.08 0.15 0.34 1.15 1.0 1.0
function Bench-Kalrayan($rname, $cx, $cy, $cz, $tx, $ty, $tz) {
  Invoke-SafeWRPC 75 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
unreal.SystemLibrary.execute_console_command(w, 'wp.Runtime.OverrideRuntimeSpatialHashLoadingRange -grid=0 -range=128000')
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
p0 = unreal.Vector(float($cx), float($cy), float($cz))
p1 = unreal.Vector(float($tx), float($ty), float($tz))
rot = unreal.MathLibrary.find_look_at_rotation(p0, p1)
if pawn: pawn.set_actor_location_and_rotation(p0, rot, False, False)
pc.set_control_rotation(rot)
unreal.GameplayStatics.flush_level_streaming(w)
result = 'moved'
"@ | Out-Null
  Start-Sleep -Seconds 7
  Wait-WPReady 2
  Start-Sleep -Seconds 2

  $benchOut = "D:\TheWhisperingWilds\Saved\WWRPC\bench_kal.json"
  if (Test-Path $benchOut) { Remove-Item $benchOut -Force }
  Invoke-SafeWRPC 35 @"
import unreal, json
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
all_a = unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor)
proxies = sorted([a.get_actor_label() for a in all_a if 'LandscapeStreamingProxy' in a.get_class().get_name()])
pcg_inst = 0
for a in all_a:
    for c in a.get_components_by_class(unreal.InstancedStaticMeshComponent):
        pcg_inst += c.get_instance_count()
pc = unreal.GameplayStatics.get_player_controller(w, 0)
p_cur = pc.get_controlled_pawn().get_actor_location() if (pc and pc.get_controlled_pawn()) else unreal.Vector(0,0,0)
dts = []
handle = [None]
def tick_cb(_delta):
    dts.append(float(unreal.GameplayStatics.get_world_delta_seconds(w)) * 1000.0)
    if len(dts) >= 30:
        s = sorted(dts)
        avg = sum(s) / len(s)
        fps = 1000.0 / avg if avg > 0 else 0.0
        payload = {
            'pos': [round(p_cur.x, 1), round(p_cur.y, 1), round(p_cur.z, 1)],
            'avg_ms': round(avg, 2), 'min_ms': round(s[0], 2), 'max_ms': round(s[-1], 2), 'fps': round(fps, 1),
            'actors': len(all_a), 'proxies': len(proxies), 'proxy_sample': proxies[:4], 'pcg_inst': pcg_inst,
        }
        with open(r'D:\TheWhisperingWilds\Saved\WWRPC\bench_kal.json', 'w') as f:
            json.dump(payload, f)
        unreal.unregister_slate_post_tick_callback(handle[0])
handle[0] = unreal.register_slate_post_tick_callback(tick_cb)
result = 'sampling'
"@ | Out-Null
  for ($waitIdx = 0; $waitIdx -lt 100; $waitIdx++) {
    Start-Sleep -Milliseconds 300
    if (Test-Path $benchOut) { break }
  }
  if (-not (Test-Path $benchOut)) { throw "Bench-Kalrayan timed out waiting for $benchOut on $rname" }
  $bJson = Get-Content -Raw $benchOut
  $memMb = [math]::Round((Get-Process UnrealEditor | Select-Object -First 1 -ExpandProperty WorkingSet64) / 1MB, 1)
  Write-Output "BENCH_KAL_${rname} mem_mb=${memMb}: $bJson"
}

Bench-Kalrayan "VellimalaiVillage"    -45400   270400  68750  -49000   267400  67350
Bench-Kalrayan "GomukhiDam"          1196000   462000  22400 1135000   412000  18650
Bench-Kalrayan "PeriyarFalls"         846000    72000  32800  742000   146000  41000
Bench-Kalrayan "KarumanduraiOrchards" -967600  -52400  79850 -971600   -56000  78450
Bench-Kalrayan "ChinnaHamlet"        -490400  -559200  81400 -494200  -562800  80000

# Streaming delta check warping across to Periya Kalrayan Peak Overlook (-931000, 1003800)
Invoke-SafeWRPC 45 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
unreal.SystemLibrary.execute_console_command(w, 'wp.Runtime.OverrideRuntimeSpatialHashLoadingRange -grid=0 -range=128000')
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
if pawn: pawn.set_actor_location(unreal.Vector(-931000.0, 1003800.0, 118500.0), False, False)
unreal.GameplayStatics.flush_level_streaming(w)
result = 'warped'
"@ | Out-Null
Start-Sleep -Seconds 4
Wait-WPReady 3
$streamDelta = Invoke-SafeWRPC 45 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
unreal.GameplayStatics.flush_level_streaming(w)
all_a = unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor)
proxies_s = sorted([a.get_actor_label() for a in all_a if 'LandscapeStreamingProxy' in a.get_class().get_name()])
pois_s = sorted([a.get_actor_label() for a in all_a if 'BP_WorldPOIMarker' in a.get_class().get_name()])
result = {'periyapeak_1280m_proxies': len(proxies_s), 'sample': proxies_s[:6], 'pois': pois_s}
"@
Write-Output "STREAM_DELTA_KAL=$streamDelta"

Invoke-SafeWRPC 35 "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_end_play(); result='end'" | Out-Null
Start-Sleep -Seconds 2

foreach ($f in Get-ChildItem (Join-Path $rawShotDir "s5e_pie_*.png")) {
  Copy-Item $f.FullName (Join-Path $docShotDir $f.Name) -Force
}
Get-ChildItem (Join-Path $docShotDir "s5e_pie_*.png") | Select-Object Name, Length
