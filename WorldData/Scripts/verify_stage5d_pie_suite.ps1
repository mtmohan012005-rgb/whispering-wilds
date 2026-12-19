$ErrorActionPreference = "Stop"
$wrpc = "D:\TheWhisperingWilds\WorldData\Scripts\wrpc_atomic.ps1"
$rawShotDir = "D:\TheWhisperingWilds\Saved\Screenshots\WindowsEditor"
$docShotDir = "D:\TheWhisperingWilds\Docs\World\Screenshots"
New-Item -ItemType Directory -Force -Path $docShotDir | Out-Null
Remove-Item (Join-Path $rawShotDir "s5d_pie_*.png") -Force -ErrorAction SilentlyContinue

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
if not w or w.get_name() != 'L_TN_Pachaimalai':
    les.load_level('/Game/TheWhisperingWilds/Maps/L_TN_Pachaimalai')
result = 'ready_pcm'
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
if (-not $started) { throw "PIE failed to start on L_TN_Pachaimalai" }
Start-Sleep -Seconds 3

$coreCheck = Invoke-SafeWRPC 45 @"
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
nav_pachaiyoor = None
if ns and recast:
    ps = unreal.NavigationSystemV1.project_point_to_navigation(w, unreal.Vector(-115200.0, 76800.0, 74821.0), recast, None, unreal.Vector(800, 800, 1500))
    pe = unreal.NavigationSystemV1.project_point_to_navigation(w, unreal.Vector(-114200.0, 76200.0, 74821.0), recast, None, unreal.Vector(800, 800, 1500))
    path = ns.find_path_to_location_synchronously(w, ps, pe) if (ps and pe) else None
    nav_pachaiyoor = {'ps': bool(ps), 'pe': bool(pe), 'valid': bool(path and path.is_valid()), 'len_cm': round(float(path.get_path_length()), 1) if path and path.is_valid() else None}

result = {
    'proxies_default_cnt': len(proxies_def),
    'proxies_default': proxies_def[:8],
    'pois_loaded': len(pois),
    'habs_loaded': len(habs),
    'ambs': ambs,
    'nav_pachaiyoor': nav_pachaiyoor,
}
"@
Write-Output "PCM_PIE_CORE=$coreCheck"

function Set-SkyWeather($hour, $ws, $rain, $wet, $wind, $cloud, $fogMul, $sunMul, $skyMul) {
  $res = Invoke-SafeWRPC 40 @"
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
  $fr = Invoke-SafeWRPC 75 @"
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

# 1. PACHAIMALAI BIOMES, SETTLEMENTS, GHAT, WATERFALL, CHECK-DAM & NIGHT SHOTS
# A. Morning Pachaiyoor Plateau Village, Eco-Pavilion & Gneiss Pillar Shrine
Set-SkyWeather 9.0 0 0.0 0.08 0.16 0.35 1.2 1.0 1.0
Frame-And-Shot "s5d_pie_01_morning_pachaiyoor_village" -111600 79800 76400 -115200 76800 74900

# B. Sunrise Mist over SW Turaiyur Foothill Ghat Approach
Set-SkyWeather 6.5 5 0.04 0.18 0.22 0.48 2.4 0.80 0.82
Frame-And-Shot "s5d_pie_02_sunrise_turaiyur_ghat" -295000 228000 62000 -336000 260000 38500

# C. Noon Kombaiyoor Tapioca, Cashew & Jackfruit Agricultural Hamlet
Set-SkyWeather 11.8 0 0.0 0.08 0.15 0.32 1.05 1.0 1.0
Frame-And-Shot "s5d_pie_03_noon_kombaiyoor_tapioca" -79000 240500 88400 -83200 236800 86850

# D. Afternoon Overcast at Foothill Check-Dam Reservoir & Outflow Stream
Set-SkyWeather 15.0 1 0.0 0.10 0.24 0.45 1.25 0.96 0.96
Frame-And-Shot "s5d_pie_04_afternoon_veeraramar_dam" 301500 -145000 29800 324000 -166000 25100

# E. Heavy Northeast Monsoon Cascade at NE Gorge Waterfall & Plunge Pool
Set-SkyWeather 13.8 3 0.90 0.90 0.82 0.92 3.0 0.38 0.58
Frame-And-Shot "s5d_pie_05_monsoon_koraiyar_falls" 242000 -198000 36500 162000 -156000 48000

# F. Golden Sunset at NW Pachai Peak Shola & Grass Ridge Overlook (1011m beside 1067m apex)
Set-SkyWeather 17.2 1 0.0 0.06 0.35 0.46 1.35 0.90 0.90
Frame-And-Shot "s5d_pie_06_sunset_pachai_peak_shola" -255000 -374500 102600 -251200 -371200 101250

# G. Thunderstorm Rain over Bridge_WestPlateauStream (check wet surface response)
Set-SkyWeather 14.5 4 1.0 1.0 1.0 1.0 3.6 0.32 0.52
Frame-And-Shot "s5d_pie_07_storm_west_bridge" -136200 44000 75400 -132000 48000 73850

# Light Rain check (WeatherState=2) so all 6 weather states 0..5 are verified in PIE
Set-SkyWeather 10.2 2 0.35 0.45 0.45 0.65 1.8 0.72 0.80

# H. Night Stars, Moonlight & Warm Village Lanterns at Pachaiyoor Village & Eco-Pavilion
Set-SkyWeather 23.0 0 0.0 0.0 0.10 0.08 1.0 1.0 1.0
Frame-And-Shot "s5d_pie_08_night_village_lanterns" -111600 79800 76400 -115200 76800 74900

# Open WBP_WorldMap via M key / WorldMapController live on L_TN_Pachaimalai & verify UI widgets + screenshot
Add-Type -TypeDefinition @"
using System;
using System.Drawing;
using System.Runtime.InteropServices;
public class WinCapMap5D {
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
    [WinCapMap5D]::ShowWindow($ueProc.MainWindowHandle, 9) | Out-Null
    [WinCapMap5D]::SetForegroundWindow($ueProc.MainWindowHandle) | Out-Null
    Start-Sleep -Milliseconds 300
    [WinCapMap5D]::SendM($ueProc.MainWindowHandle)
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
pcm_vis = str(wm.get_editor_property('IMG_PachaimalaiAtlas').get_visibility()) if (wm and wm.get_editor_property('IMG_PachaimalaiAtlas')) else None
pm = wm.get_editor_property('PIN_PlayerMarker') if wm else None
pm_anc = (round(pm.slot.get_anchors().minimum.x, 3), round(pm.slot.get_anchors().minimum.y, 3)) if (pm and pm.slot) else None
result = {'opened_by_m': opened_by_m, 'in_viewport': bool(wm and wm.is_in_viewport()), 'status': status_txt, 'ft_enabled': ft_en, 'pcm_atlas_vis': pcm_vis, 'player_marker_min': pm_anc}
"@
Write-Output "WORLD_MAP_LIVE_UI=$mapUiState"
Start-Sleep -Seconds 2
Invoke-SafeWRPC 35 "import unreal; unreal.AutomationLibrary.take_high_res_screenshot(1280, 720, 's5d_pie_09_world_map_pachaimalai.png', None, False, False, unreal.ComparisonTolerance.LOW, '', 0.0, True); result='map_shot'" | Out-Null
if ($ueProc) {
    [WinCapMap5D]::Grab($ueProc.MainWindowHandle, (Join-Path $docShotDir "s5d_pie_09_world_map_pachaimalai_ui.png")) | Out-Null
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
out = r'D:\TheWhisperingWilds\Saved\WWRPC\pcm_weather_interp.json'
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
  if (Test-Path "D:\TheWhisperingWilds\Saved\WWRPC\pcm_weather_interp.json") { break }
}
$wRes = Get-Content -Raw "D:\TheWhisperingWilds\Saved\WWRPC\pcm_weather_interp.json" -ErrorAction SilentlyContinue
Write-Output "PCM_WEATHER_INTERP=$wRes"

# 3. 30-FRAME CONTINUOUS BENCHMARK ACROSS 5 PACHAIMALAI ZONES (1280x720, same methodology as Stage 5C)
Set-SkyWeather 11.5 0 0.0 0.10 0.15 0.35 1.2 1.0 1.0
function Bench-Pachaimalai($rname, $cx, $cy, $cz, $tx, $ty, $tz) {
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

  $benchOut = "D:\TheWhisperingWilds\Saved\WWRPC\bench_pcm.json"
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
        with open(r'D:\TheWhisperingWilds\Saved\WWRPC\bench_pcm.json', 'w') as f:
            json.dump(payload, f)
        unreal.unregister_slate_post_tick_callback(handle[0])
handle[0] = unreal.register_slate_post_tick_callback(tick_cb)
result = 'sampling'
"@ | Out-Null
  for ($waitIdx = 0; $waitIdx -lt 100; $waitIdx++) {
    Start-Sleep -Milliseconds 300
    if (Test-Path $benchOut) { break }
  }
  if (-not (Test-Path $benchOut)) { throw "Bench-Pachaimalai timed out waiting for $benchOut on $rname" }
  $bJson = Get-Content -Raw $benchOut
  $memMb = [math]::Round((Get-Process UnrealEditor | Select-Object -First 1 -ExpandProperty WorkingSet64) / 1MB, 1)
  Write-Output "BENCH_PCM_${rname} mem_mb=${memMb}: $bJson"
}

Bench-Pachaimalai "PachaiyoorVillage"  -111600   79800  76400 -115200   76800  74900
Bench-Pachaimalai "KoraiyarFalls"      242000 -198000  36500  162000 -156000  48000
Bench-Pachaimalai "TuraiyurGhat"      -295000  228000  62000 -336000  260000  38500
Bench-Pachaimalai "KombaiyoorTapioca"  -79000  240500  88400  -83200  236800  86850
Bench-Pachaimalai "VeeraRamarDam"      301500 -145000  29800  324000 -166000  25100

# Streaming delta check warping across to NW PachaiPeak Summit
Invoke-SafeWRPC 45 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
unreal.SystemLibrary.execute_console_command(w, 'wp.Runtime.OverrideRuntimeSpatialHashLoadingRange -grid=0 -range=128000')
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
if pawn: pawn.set_actor_location(unreal.Vector(-255000.0, -374500.0, 102600.0), False, False)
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
result = {'pachaipeak_1280m_proxies': len(proxies_s), 'sample': proxies_s[:6], 'pois': pois_s}
"@
Write-Output "STREAM_DELTA_PCM=$streamDelta"

Invoke-SafeWRPC 35 "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_end_play(); result='end'" | Out-Null
Start-Sleep -Seconds 2

foreach ($f in Get-ChildItem (Join-Path $rawShotDir "s5d_pie_*.png")) {
  Copy-Item $f.FullName (Join-Path $docShotDir $f.Name) -Force
}
Get-ChildItem (Join-Path $docShotDir "s5d_pie_*.png") | Select-Object Name, Length
