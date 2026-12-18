$ErrorActionPreference = "Stop"
$wrpc = "D:\TheWhisperingWilds\WorldData\Scripts\wrpc_atomic.ps1"
$rawShotDir = "D:\TheWhisperingWilds\Saved\Screenshots\WindowsEditor"
$docShotDir = "D:\TheWhisperingWilds\Docs\World\Screenshots"
New-Item -ItemType Directory -Force -Path $docShotDir | Out-Null
Remove-Item (Join-Path $rawShotDir "s5b_pie_*.png") -Force -ErrorAction SilentlyContinue

function Invoke-SafeWRPC([int]$TimeoutSec, [string]$Code) {
  for ($attempt = 1; $attempt -le 2; $attempt++) {
    Remove-Item "D:\TheWhisperingWilds\Saved\WWRPC\cmd.json","D:\TheWhisperingWilds\Saved\WWRPC\res.json" -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 120
    $payload = if ($attempt -eq 1) { $Code } else { "$Code`n# retry_${attempt}_$(Get-Random)" }
    $out = & $wrpc -TimeoutSec $TimeoutSec -Code $payload
    if ($LASTEXITCODE -eq 0 -and -not ($out -match "TIMEOUT waiting for editor RPC")) { return $out }
    if ($attempt -eq 1) { Write-Output "WWRPC_RETRY=attempt_${attempt}_timeout" }
  }
  throw "WWRPC failed after retry: $out"
}

# Ensure clean PIE session on L_TN_Anamalai
& $wrpc -TimeoutSec 30 -Code @"
import unreal
les = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
if les.is_in_play_in_editor():
    les.editor_request_end_play()
ues = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem)
w = ues.get_editor_world()
if not w or w.get_name() != 'L_TN_Anamalai':
    les.load_level('/Game/TheWhisperingWilds/Maps/L_TN_Anamalai')
result = 'ready_anm'
"@ | Out-Null
Start-Sleep -Seconds 3

& $wrpc -TimeoutSec 30 -Code "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_begin_play(); result='begin'" | Out-Null
Start-Sleep -Seconds 5

$started = $false
for ($i = 0; $i -lt 30; $i++) {
  $ok = & $wrpc -TimeoutSec 20 -Code "import unreal; w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(); pc = unreal.GameplayStatics.get_player_controller(w, 0) if w else None; result = bool(w and pc and pc.get_controlled_pawn())"
  if ($ok -eq "True") { $started = $true; break }
  Start-Sleep -Seconds 2
}
if (-not $started) { throw "PIE failed to start on L_TN_Anamalai" }
Start-Sleep -Seconds 3

# Setup fly mode + 1280x720 benchmark cvars + default LoadingRange streaming & POI/Habitat/Audio/NavMesh check
$coreCheck = & $wrpc -TimeoutSec 30 -Code @"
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
proxies_default_valparai = sorted([a.get_actor_label() for a in all_pre if 'LandscapeStreamingProxy' in a.get_class().get_name()])
pois = sorted([a.get_actor_label() for a in all_pre if 'BP_WorldPOIMarker' in a.get_class().get_name()])
habs = sorted([a.get_actor_label() for a in all_pre if 'BP_WildlifeHabitatZone' in a.get_class().get_name()])
ambs = {a.get_actor_label(): (a.get_component_by_class(unreal.AudioComponent).is_playing() if a.get_component_by_class(unreal.AudioComponent) else None) for a in all_pre if isinstance(a, unreal.AmbientSound)}

ns = unreal.NavigationSystemV1.get_navigation_system(w)
recast = next((a for a in all_pre if isinstance(a, unreal.RecastNavMesh)), None)
nav_valparai = None
if ns and recast:
    ps = unreal.NavigationSystemV1.project_point_to_navigation(w, unreal.Vector(26800.0, 6800.0, 111785.0), recast, None, unreal.Vector(800, 800, 1500))
    pe = unreal.NavigationSystemV1.project_point_to_navigation(w, unreal.Vector(27900.0, 5800.0, 111785.0), recast, None, unreal.Vector(800, 800, 1500))
    path = ns.find_path_to_location_synchronously(w, ps, pe) if (ps and pe) else None
    nav_valparai = {'ps': bool(ps), 'pe': bool(pe), 'valid': bool(path and path.is_valid()), 'len_cm': round(float(path.get_path_length()), 1) if path and path.is_valid() else None}

result = {
    'proxies_default_cnt': len(proxies_default_valparai),
    'proxies_default': proxies_default_valparai[:8],
    'pois_loaded': len(pois),
    'habs_loaded': len(habs),
    'ambs': ambs,
    'nav_valparai': nav_valparai,
}
"@
Write-Output "ANM_PIE_CORE=$coreCheck"

function Set-SkyWeather($hour, $ws, $rain, $wet, $wind, $cloud, $fogMul, $sunMul, $skyMul) {
  $res = Invoke-SafeWRPC 35 @"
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

function Frame-And-Shot($name, $cx, $cy, $cz, $tx, $ty, $tz) {
  $fr = Invoke-SafeWRPC 45 @"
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
  $shotRes = Invoke-SafeWRPC 35 "import unreal; unreal.AutomationLibrary.take_high_res_screenshot(1280, 720, '$name.png', None, False, False, unreal.ComparisonTolerance.LOW, '', 0.0, True); result='shot'"
  Start-Sleep -Seconds 3
  Write-Output "SHOT_${name}=$fr"
}

# 1. ANAMALAI BIOMES, SKY, WATERFALL, WET RAIN & NIGHT SCREENSHOTS
# Clear Morning at Valparai Timber Station (Hub)
Set-SkyWeather 9.2 0 0.0 0.10 0.18 0.35 1.35 1.0 1.0
Frame-And-Shot "s5b_pie_01_morning_valparai_station" 29800 4200 113100 26400 6800 112050

# Upper Sholayar Reservoir & Watch Station (Sunrise Mist - cam clearly above 1039m ground!)
Set-SkyWeather 6.6 5 0.05 0.25 0.20 0.50 4.5 0.78 0.80
Frame-And-Shot "s5b_pie_02_sunrise_sholayar_reservoir" -318000 -105000 105600 -359665 -106256 99750

# Sholayar Gorge Waterfall Cascade & Gorge Pool (Tropical Rain / Monsoon Squall)
Set-SkyWeather 13.5 3 0.90 0.90 0.85 0.92 3.2 0.35 0.55
Frame-And-Shot "s5b_pie_03_monsoon_sholayar_waterfall" -361500 -378000 79500 -352000 -320000 91000

# Topslip-Inspired Moist Deciduous & Bamboo Trail + Camp (Noon Clear)
Set-SkyWeather 12.2 0 0.0 0.05 0.20 0.30 1.1 1.0 1.0
Frame-And-Shot "s5b_pie_04_noon_topslip_deciduous" 202500 -187000 115200 207500 -183000 113600

# Grass Hills Crest Montane Grassland & Tahr Habitat (Sunset Golden Light)
Set-SkyWeather 17.8 1 0.0 0.05 0.38 0.48 1.5 0.88 0.88
Frame-And-Shot "s5b_pie_05_sunset_grasshills_peak" 374500 276200 155900 378200 279400 155100

# Kadamparai Valley Approach Bridge & Rainforest Canopy under Thunderstorm (WeatherState 4)
Set-SkyWeather 14.5 4 1.0 1.0 1.0 1.0 3.8 0.32 0.52
Frame-And-Shot "s5b_pie_06_storm_valley_bridge" -84500 61500 106800 -77500 67200 105050

# Night Stars + Moonlight + Warm Station Lanterns at Valparai Timber Station
Set-SkyWeather 23.0 0 0.0 0.0 0.10 0.08 1.0 1.0 1.0
Frame-And-Shot "s5b_pie_07_night_valparai_lanterns" 29800 4200 113100 26400 6800 112050

# Open WBP_WorldMap live on L_TN_Anamalai & screenshot (verify TN_ANAMALAI live tracking & Fast Travel Locked)
Invoke-SafeWRPC 35 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
wmc = next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if 'WorldMapController' in a.get_class().get_name()), None)
if wmc: wmc.call_method('ToggleWorldMap')
result = 'map_opened'
"@ | Out-Null
Start-Sleep -Seconds 2
Invoke-SafeWRPC 35 "import unreal; unreal.AutomationLibrary.take_high_res_screenshot(1280, 720, 's5b_pie_08_world_map_anamalai.png', None, False, False, unreal.ComparisonTolerance.LOW, '', 0.0, True); result='map_shot'" | Out-Null
Add-Type -TypeDefinition @"
using System;
using System.Drawing;
using System.Runtime.InteropServices;
public class WinCapMap5B {
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint flags);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int nCmd);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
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
    [WinCapMap5B]::Grab($ueProc.MainWindowHandle, (Join-Path $docShotDir "s5b_pie_08_world_map_anamalai_ui.png")) | Out-Null
}
Start-Sleep -Seconds 2
Invoke-SafeWRPC 45 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
wmc = next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if 'WorldMapController' in a.get_class().get_name()), None)
if wmc: wmc.call_method('ToggleWorldMap')
result = 'map_closed'
"@ | Out-Null

# 1B. GRADUAL WEATHER INTERPOLATION & LIGHTNING PULSE TEST (Clear 0 -> Thunderstorm 4)
Set-SkyWeather 12.0 0 0.0 0.0 0.15 0.15 1.1 1.0 1.0
$wInterp = Invoke-SafeWRPC 45 @"
import unreal, time, json
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
wd = next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if 'WeatherDirector' in a.get_class().get_name()), None)
wfx = next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if 'WeatherFX' in a.get_class().get_name()), None)
nc = wfx.get_component_by_class(unreal.NiagaraComponent) if wfx else None
lt = wfx.get_component_by_class(unreal.PointLightComponent) if wfx else None
wd.set_editor_property('TransitionSpeed', 1.0)
wd.set_editor_property('WeatherState', 4)
t0 = {'rain': round(float(wd.get_editor_property('Rain')),3), 'cloud': round(float(wd.get_editor_property('Cloud')),3), 'vis': bool(nc.is_visible()) if nc else None}
out = r'D:\TheWhisperingWilds\Saved\WWRPC\anm_weather_interp.json'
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
"@
for ($wi = 0; $wi -lt 25; $wi++) {
  Start-Sleep -Milliseconds 400
  if (Test-Path "D:\TheWhisperingWilds\Saved\WWRPC\anm_weather_interp.json") { break }
}
$wRes = Get-Content -Raw "D:\TheWhisperingWilds\Saved\WWRPC\anm_weather_interp.json" -ErrorAction SilentlyContinue
Write-Output "ANM_WEATHER_INTERP=$wRes"

# 2. CONTINUOUS-TICK 30-FRAME PERFORMANCE BENCHMARKS ON SAME HARDWARE & 1280x720 (Stage 5B vs Stage 5A!)
Set-SkyWeather 11.5 0 0.0 0.10 0.15 0.30 1.2 1.0 1.0
function Bench-Anamalai($rname, $cx, $cy, $cz, $tx, $ty, $tz) {
  $mvRes = Invoke-SafeWRPC 45 @"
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
result = {'moved': (round(actual.x,1), round(actual.y,1), round(actual.z,1))}
"@
  Start-Sleep -Seconds 8

  $benchOut = "D:\TheWhisperingWilds\Saved\WWRPC\bench_anm.json"
  if (Test-Path $benchOut) { Remove-Item $benchOut -Force }
  $sampleRes = Invoke-SafeWRPC 35 @"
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
        with open(r'D:\TheWhisperingWilds\Saved\WWRPC\bench_anm.json', 'w') as f:
            json.dump(payload, f)
        unreal.unregister_slate_post_tick_callback(handle[0])
handle[0] = unreal.register_slate_post_tick_callback(tick_cb)
result = 'sampling'
"@ | Out-Null
  for ($waitIdx = 0; $waitIdx -lt 100; $waitIdx++) {
    Start-Sleep -Milliseconds 300
    if (Test-Path $benchOut) { break }
  }
  if (-not (Test-Path $benchOut)) { throw "Bench-Anamalai timed out waiting for $benchOut on $rname" }
  $bJson = Get-Content -Raw $benchOut
  $memMb = [math]::Round((Get-Process UnrealEditor | Select-Object -First 1 -ExpandProperty WorkingSet64) / 1MB, 1)
  Write-Output "BENCH_ANM_${rname} mem_mb=${memMb}: $bJson"
}

Bench-Anamalai "ValparaiHub"        29800    4200 113100   26400    6800 112050
Bench-Anamalai "SholayarWaterfall" -361500 -378000  79500 -352000 -320000  91000
Bench-Anamalai "TopslipDeciduous"   202500 -187000 115200  207500 -183000 113600
Bench-Anamalai "GrassHillsPeak"     374500  276200 155900  378200  279400 155100
Bench-Anamalai "ValleyEstate"      -228500  212000 108800 -222500  217500 106800

# Verify streaming delta when warping from ValleyEstate to NE Corner Topslip
Invoke-SafeWRPC 45 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
unreal.SystemLibrary.execute_console_command(w, 'wp.Runtime.OverrideRuntimeSpatialHashLoadingRange -grid=0 -range=128000')
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
if pawn: pawn.set_actor_location(unreal.Vector(202500.0, -187000.0, 115200.0), False, False)
unreal.GameplayStatics.flush_level_streaming(w)
result = 'warped_to_topslip'
"@ | Out-Null
Start-Sleep -Seconds 5
$streamDelta = Invoke-SafeWRPC 45 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
unreal.GameplayStatics.flush_level_streaming(w)
all_a = unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor)
proxies_t = sorted([a.get_actor_label() for a in all_a if 'LandscapeStreamingProxy' in a.get_class().get_name()])
pois_t = sorted([a.get_actor_label() for a in all_a if 'BP_WorldPOIMarker' in a.get_class().get_name()])
result = {'topslip_1280m_proxies': len(proxies_t), 'sample': proxies_t[:6], 'pois': pois_t}
"@
Write-Output "STREAM_DELTA_ANM=$streamDelta"

Invoke-SafeWRPC 35 "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_end_play(); result='end'" | Out-Null
Start-Sleep -Seconds 2

foreach ($f in Get-ChildItem (Join-Path $rawShotDir "s5b_pie_*.png")) {
  Copy-Item $f.FullName (Join-Path $docShotDir $f.Name) -Force
}
Get-ChildItem (Join-Path $docShotDir "s5b_pie_*.png") | Select-Object Name, Length
