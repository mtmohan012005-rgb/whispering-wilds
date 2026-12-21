$ErrorActionPreference = "Stop"
$wrpc = "D:\TheWhisperingWilds\WorldData\Scripts\wrpc_atomic.ps1"
$rawShotDir = "D:\TheWhisperingWilds\Saved\Screenshots\WindowsEditor"
$docShotDir = "D:\TheWhisperingWilds\Docs\World\Screenshots"
$outJson = "D:\TheWhisperingWilds\WorldData\Derived\stage5f_c6_sky_weather_check.json"
New-Item -ItemType Directory -Force -Path $docShotDir | Out-Null
Remove-Item (Join-Path $rawShotDir "s5f_c6_*.png") -Force -ErrorAction SilentlyContinue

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

function Invoke-JsonRPC([int]$TimeoutSec, [string]$Code, [string]$TmpFile) {
  if (Test-Path $TmpFile) { Remove-Item $TmpFile -Force }
  $res = Invoke-SafeWRPC $TimeoutSec $Code
  if ($res -match "^ERROR:") { throw "RPC error: $res" }
  if (-not (Test-Path $TmpFile)) { throw "Expected JSON output not written: $TmpFile (res=$res)" }
  return (Get-Content -Raw -Path $TmpFile | ConvertFrom-Json)
}

# Ensure L_TN_JavadiHills open & clean PIE start
Invoke-SafeWRPC 90 @"
import unreal
les = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
if les.is_in_play_in_editor():
    les.editor_request_end_play()
ues = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem)
w = ues.get_editor_world()
assert w and w.get_name() == 'L_TN_JavadiHills', f'Unexpected world: {w}'
result = 'ready_jvd'
"@ | Out-Null
Start-Sleep -Seconds 2

Invoke-SafeWRPC 45 "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_begin_play(); result='begin'" | Out-Null
Start-Sleep -Seconds 5

$started = $false
for ($i = 0; $i -lt 30; $i++) {
  $ok = Invoke-SafeWRPC 25 "import unreal; w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(); pc = unreal.GameplayStatics.get_player_controller(w, 0) if w else None; result = bool(w and pc and pc.get_controlled_pawn())"
  if ($ok -eq "True") { $started = $true; break }
  Start-Sleep -Seconds 2
}
if (-not $started) { throw "PIE failed to start on L_TN_JavadiHills" }
Start-Sleep -Seconds 3

$coreTmp = "D:\TheWhisperingWilds\Saved\WWRPC\c6_core.json"
$core = Invoke-JsonRPC 60 @"
import unreal, json
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
unreal.SystemLibrary.execute_console_command(w, 'Slate.bAllowThrottling 0')
unreal.SystemLibrary.execute_console_command(w, 't.MaxFPS 0')
unreal.SystemLibrary.execute_console_command(w, 'r.ScreenPercentage 100')
unreal.SystemLibrary.execute_console_command(w, 'wp.Runtime.OverrideRuntimeSpatialHashLoadingRange -grid=0 -range=220000')
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
if pawn:
    pawn.set_actor_hidden_in_game(True)
    pawn.set_actor_enable_collision(False)
    pawn.set_actor_tick_enabled(False)
    for sa in pawn.get_components_by_class(unreal.SpringArmComponent):
        sa.set_editor_property('do_collision_test', False)
        sa.set_editor_property('target_arm_length', 0.0)
        sa.set_editor_property('use_pawn_control_rotation', True)
    cm = pawn.get_component_by_class(unreal.CharacterMovementComponent)
    if cm:
        cm.set_editor_property('gravity_scale', 0.0)
        cm.stop_movement_immediately()
        cm.set_movement_mode(unreal.MovementMode.MOVE_FLYING)
        cm.set_component_tick_enabled(False)

all_a = unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor)
cnt_dn = sum(1 for a in all_a if 'DayNight' in a.get_class().get_name())
cnt_wd = sum(1 for a in all_a if 'WeatherDirector' in a.get_class().get_name())
cnt_fx = sum(1 for a in all_a if 'WeatherFX' in a.get_class().get_name())
cnt_wmc = sum(1 for a in all_a if 'WorldMapController' in a.get_class().get_name())
vc = next((a for a in all_a if a.get_class().get_name() == 'VolumetricCloud'), None)
vcc = vc.get_component_by_class(unreal.VolumetricCloudComponent) if vc else None
ambs = {}
for a in sorted(all_a, key=lambda x: x.get_actor_label()):
    if isinstance(a, unreal.AmbientSound):
        ac = a.get_component_by_class(unreal.AudioComponent)
        ambs[a.get_actor_label()] = {
            'sound': ac.sound.get_name() if (ac and ac.sound) else None,
            'is_playing': bool(ac.is_playing()) if ac else False,
            'spatial_loaded': bool(a.get_editor_property('is_spatially_loaded')),
        }
payload = {
    'directors': {'day_night': cnt_dn, 'weather': cnt_wd, 'weather_fx': cnt_fx, 'world_map_ctrl': cnt_wmc},
    'cloud_preserved': {
        'mat': vcc.get_editor_property('material').get_name() if (vcc and vcc.get_editor_property('material')) else None,
        'bottom_km': round(float(vcc.get_editor_property('layer_bottom_altitude')), 2) if vcc else None,
        'height_km': round(float(vcc.get_editor_property('layer_height')), 2) if vcc else None,
        'trace_max_km': round(float(vcc.get_editor_property('tracing_start_max_distance')), 2) if vcc else None,
    },
    'loaded_ambient_sounds': ambs,
}
with open(r'$coreTmp', 'w', encoding='utf-8') as f:
    json.dump(payload, f)
result = 'core_ok'
"@ $coreTmp
Write-Output ("C6_CORE=" + ($core | ConvertTo-Json -Compress -Depth 5))

function Set-SkyWeather([double]$hour, [int]$ws, [double]$rain, [double]$wet, [double]$wind, [double]$cloud, [double]$fogMul, [double]$sunMul, [double]$skyMul, [string]$label) {
  $swTmp = "D:\TheWhisperingWilds\Saved\WWRPC\c6_sw.json"
  $obj = Invoke-JsonRPC 45 @"
import unreal, json
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
all_a = unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor)
dn = next((a for a in all_a if 'DayNight' in a.get_class().get_name()), None)
wd = next((a for a in all_a if 'WeatherDirector' in a.get_class().get_name()), None)
wfx = next((a for a in all_a if 'WeatherFX' in a.get_class().get_name()), None)
sun = next((a for a in all_a if a.get_actor_label() == 'DirectionalLight'), None)
moon = next((a for a in all_a if a.get_actor_label() == 'MoonDirectionalLight'), None)
fog = next((a for a in all_a if a.get_class().get_name() == 'ExponentialHeightFog'), None)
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
def gs(k):
    v = unreal.MaterialLibrary.get_scalar_parameter_value(w, mpc, k) if mpc else None
    return round(float(v), 3) if v is not None else None
nc = wfx.get_component_by_class(unreal.NiagaraComponent) if wfx else None
hfc = fog.get_component_by_class(unreal.ExponentialHeightFogComponent) if fog else None
payload = {
    'label': '$label',
    'hour': float($hour),
    'weather_state': int($ws),
    'sun_pitch': round(float(sun.get_actor_rotation().pitch), 2) if sun else None,
    'sun_intensity': round(float(sun.get_component_by_class(unreal.DirectionalLightComponent).intensity), 2) if sun else None,
    'moon_pitch': round(float(moon.get_actor_rotation().pitch), 2) if moon else None,
    'fog_density': round(float(hfc.fog_density), 5) if hfc else None,
    'mpc': {
        'TimeOfDay': gs('TimeOfDay'),
        'NightFactor': gs('NightFactor'),
        'RainIntensity': gs('RainIntensity'),
        'Wetness': gs('Wetness'),
        'WindStrength': gs('WindStrength'),
        'CloudCoverage': gs('CloudCoverage'),
        'FogMultiplier': gs('FogMultiplier'),
        'SunMultiplier': gs('SunMultiplier'),
        'SkyMultiplier': gs('SkyMultiplier'),
    },
    'rain_niagara_visible': bool(nc.is_visible()) if nc else None,
}
with open(r'$swTmp', 'w', encoding='utf-8') as f:
    json.dump(payload, f)
result = 'sw_ok'
"@ $swTmp
  Start-Sleep -Seconds 2
  Write-Output ("SW[$label]=" + ($obj | ConvertTo-Json -Compress -Depth 4))
  return $obj
}

# 1. Six Time-of-Day checks
$todResults = @()
$todResults += Set-SkyWeather 6.0  0 0.0 0.04 0.16 0.28 1.25 1.0 1.0 "Sunrise_0600"
$todResults += Set-SkyWeather 9.0  0 0.0 0.04 0.16 0.28 1.10 1.0 1.0 "Morning_0900"
$todResults += Set-SkyWeather 12.5 0 0.0 0.03 0.14 0.24 1.00 1.0 1.0 "Noon_1230"
$todResults += Set-SkyWeather 16.0 0 0.0 0.04 0.18 0.30 1.10 1.0 1.0 "Afternoon_1600"
$todResults += Set-SkyWeather 18.0 1 0.0 0.06 0.24 0.44 1.35 0.92 0.92 "Sunset_1800"
$todResults += Set-SkyWeather 22.5 0 0.0 0.00 0.10 0.08 1.00 1.0 1.0 "Night_2230"

# 2. Six Weather State checks
$weatherResults = @()
$weatherResults += Set-SkyWeather 11.0 0 0.00 0.04 0.14 0.26 1.10 1.00 1.00 "State0_Clear"
$weatherResults += Set-SkyWeather 11.0 1 0.00 0.10 0.26 0.50 1.35 0.90 0.92 "State1_Cloudy"
$weatherResults += Set-SkyWeather 11.0 2 0.35 0.45 0.45 0.68 1.85 0.72 0.80 "State2_LightRain"
$weatherResults += Set-SkyWeather 11.0 3 0.90 0.90 0.82 0.92 2.95 0.38 0.58 "State3_HeavyRain"
$weatherResults += Set-SkyWeather 11.0 4 1.00 1.00 1.00 1.00 3.55 0.32 0.52 "State4_Thunderstorm"
$weatherResults += Set-SkyWeather 7.2  5 0.04 0.18 0.20 0.42 1.90 0.86 0.88 "State5_ValleyMist"

# 3. Gradual Weather Interpolation & Lightning Ramp Test (Clear 0 -> Thunderstorm 4)
Set-SkyWeather 12.0 0 0.0 0.0 0.14 0.18 1.05 1.0 1.0 "PreRamp_Clear" | Out-Null
$rampTmp = "D:\TheWhisperingWilds\Saved\WWRPC\c6_weather_ramp.json"
if (Test-Path $rampTmp) { Remove-Item $rampTmp -Force }
Invoke-SafeWRPC 45 @"
import unreal, time, json, os
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
all_a = unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor)
wd = next((a for a in all_a if 'WeatherDirector' in a.get_class().get_name()), None)
wfx = next((a for a in all_a if 'WeatherFX' in a.get_class().get_name()), None)
nc = wfx.get_component_by_class(unreal.NiagaraComponent) if wfx else None
lt = wfx.get_component_by_class(unreal.PointLightComponent) if wfx else None
wd.set_editor_property('TransitionSpeed', 1.0)
wd.set_editor_property('WeatherState', 4)
t0 = {'rain': round(float(wd.get_editor_property('Rain')), 3), 'cloud': round(float(wd.get_editor_property('Cloud')), 3), 'vis': bool(nc.is_visible()) if nc else None}
st = {'start': time.time(), 't0': t0, 'max_rain': 0.0, 'max_wind': 0.0, 'max_tp': 0.0, 'max_lt': 0.0, 'vis_frames': 0, 'frames': 0, 'samples': []}
h = [None]
def cb(_dt):
    st['frames'] += 1
    el = time.time() - st['start']
    r = float(wd.get_editor_property('Rain'))
    wi = float(wd.get_editor_property('Wind'))
    tp = float(wd.get_editor_property('ThunderPulse'))
    li = float(lt.intensity) if lt else 0.0
    if r > st['max_rain']: st['max_rain'] = round(r, 3)
    if wi > st['max_wind']: st['max_wind'] = round(wi, 3)
    if tp > st['max_tp']: st['max_tp'] = round(tp, 3)
    if li > st['max_lt']: st['max_lt'] = round(li, 1)
    if nc and nc.is_visible(): st['vis_frames'] += 1
    if st['frames'] in (1, 15, 35, 70):
        st['samples'].append({'frame': st['frames'], 't': round(el, 2), 'rain': round(r, 3), 'wind': round(wi, 3), 'tp': round(tp, 3)})
    if el >= 4.0:
        st['elapsed_s'] = round(el, 2)
        del st['start']
        with open(r'$rampTmp', 'w', encoding='utf-8') as f:
            json.dump(st, f)
        unreal.unregister_slate_post_tick_callback(h[0])
h[0] = unreal.register_slate_post_tick_callback(cb)
result = 'watching'
"@ | Out-Null
for ($wi = 0; $wi -lt 30; $wi++) {
  Start-Sleep -Milliseconds 400
  if (Test-Path $rampTmp) { break }
}
if (-not (Test-Path $rampTmp)) { throw "Weather ramp timed out" }
$ramp = Get-Content -Raw -Path $rampTmp | ConvertFrom-Json
Write-Output ("C6_WEATHER_RAMP=" + ($ramp | ConvertTo-Json -Compress -Depth 4))

# 4. Capture 7 live sky/weather screenshots (1280x720)
function Frame-And-Shot([string]$fname, [double]$tx, [double]$ty, [double]$tz, [double]$ox, [double]$oy, [double]$oz) {
  $rp = Join-Path $rawShotDir $fname
  Remove-Item $rp -Force -ErrorAction SilentlyContinue
  $cx = $tx + $ox; $cy = $ty + $oy; $cz = $tz + $oz
  $info = Invoke-SafeWRPC 60 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
p0 = unreal.Vector(float($cx), float($cy), float($cz))
p1 = unreal.Vector(float($tx), float($ty), float($tz) + 140.0)
rot = unreal.MathLibrary.find_look_at_rotation(p0, p1)
if pawn: pawn.set_actor_location_and_rotation(p0, rot, False, False)
pc.set_control_rotation(rot)
unreal.GameplayStatics.flush_level_streaming(w)
hc = unreal.SystemLibrary.line_trace_single(w, unreal.Vector(float($cx), float($cy), 220000.0), unreal.Vector(float($cx), float($cy), -20000.0), unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True)
if hc and hc.to_tuple()[0]:
    cz_g = float(hc.to_tuple()[4].z)
    if cz_g + 260.0 > p0.z:
        p0 = unreal.Vector(float($cx), float($cy), cz_g + max(380.0, float($oz)))
        rot = unreal.MathLibrary.find_look_at_rotation(p0, p1)
        if pawn: pawn.set_actor_location_and_rotation(p0, rot, False, False)
        pc.set_control_rotation(rot)
result = (round(p0.x, 1), round(p0.y, 1), round(p0.z, 1))
"@
  Start-Sleep -Seconds 9
  Invoke-SafeWRPC 35 "import unreal; unreal.AutomationLibrary.take_high_res_screenshot(1280, 720, '$fname', None, False, False, unreal.ComparisonTolerance.LOW, '', 0.0, True); result='s'" | Out-Null
  for ($si = 0; $si -lt 25; $si++) {
    if (Test-Path $rp) { break }
    Start-Sleep -Milliseconds 400
  }
  Start-Sleep -Seconds 1
  if (Test-Path $rp) { Copy-Item $rp (Join-Path $docShotDir $fname) -Force }
  $sz = if (Test-Path (Join-Path $docShotDir $fname)) { (Get-Item (Join-Path $docShotDir $fname)).Length } else { 0 }
  Write-Output "SHOT $fname size=$sz cam=$info"
}

Set-SkyWeather 6.5  5 0.04 0.18 0.22 0.42 1.85 0.88 0.88 "Shot1_Sunrise" | Out-Null
Frame-And-Shot "s5f_c6_01_sunrise_komutteri.png" 209524 -560615 70020 -3600 3800 1900

Set-SkyWeather 9.0  0 0.00 0.04 0.16 0.28 1.10 1.00 1.00 "Shot2_Morning" | Out-Null
Frame-And-Shot "s5f_c6_02_morning_jamunamarathur.png" 315436 -513608 71000 4200 4600 2400

Set-SkyWeather 12.5 0 0.00 0.03 0.14 0.24 1.00 1.00 1.00 "Shot3_Noon" | Out-Null
Frame-And-Shot "s5f_c6_03_noon_kavalur_clear.png" -465939 -348505 69070 4000 4200 2200

Set-SkyWeather 17.6 1 0.00 0.06 0.28 0.46 1.38 0.90 0.90 "Shot4_Sunset" | Out-Null
Frame-And-Shot "s5f_c6_04_sunset_beema_ridge.png" 102000 -598000 65100 2400 2800 1200

Set-SkyWeather 22.8 0 0.00 0.00 0.10 0.08 1.00 1.00 1.00 "Shot5_Night" | Out-Null
Frame-And-Shot "s5f_c6_05_night_jamunamarathur_lanterns.png" 315436 -513608 71000 4200 4600 2400

Set-SkyWeather 13.5 3 0.90 0.90 0.82 0.92 2.95 0.38 0.58 "Shot6_HeavyRain" | Out-Null
Frame-And-Shot "s5f_c6_06_heavy_rain_alangayam.png" -1168049 -803510 50360 4200 4400 2300

Set-SkyWeather 14.5 4 1.00 1.00 1.00 1.00 3.55 0.32 0.52 "Shot7_Thunderstorm" | Out-Null
Frame-And-Shot "s5f_c6_07_thunderstorm_beema_falls.png" 83102 -635033 67352 4200 4200 2200

# 5. Live World Map verification (M key, two positions proving marker updates, BTN_FastTravelLocked disabled)
Set-SkyWeather 9.0 0 0.0 0.04 0.16 0.28 1.10 1.0 1.0 "Shot8_WorldMap" | Out-Null
Invoke-SafeWRPC 45 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
if pawn: pawn.set_actor_location(unreal.Vector(315436.0, -513608.0, 72500.0), False, False)
result = 'at_jm'
"@ | Out-Null
Start-Sleep -Seconds 2

Add-Type -TypeDefinition @"
using System;
using System.Drawing;
using System.Runtime.InteropServices;
public class WinCapMap5F {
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
    [WinCapMap5F]::ShowWindow($ueProc.MainWindowHandle, 9) | Out-Null
    [WinCapMap5F]::SetForegroundWindow($ueProc.MainWindowHandle) | Out-Null
    Start-Sleep -Milliseconds 300
    [WinCapMap5F]::SendM($ueProc.MainWindowHandle)
}
Start-Sleep -Seconds 2

$mapTmp = "D:\TheWhisperingWilds\Saved\WWRPC\c6_world_map.json"
$mapCheck = Invoke-JsonRPC 45 @"
import unreal, json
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
status_jm = str(wm.get_editor_property('TXT_RegionStatus').get_text()) if (wm and wm.get_editor_property('TXT_RegionStatus')) else None
ft_btn = wm.get_editor_property('BTN_FastTravelLocked') if wm else None
ft_en = bool(ft_btn.get_is_enabled()) if ft_btn else None
pm = wm.get_editor_property('PIN_PlayerMarker') if wm else None
pm_jm = [round(pm.slot.get_anchors().minimum.x, 4), round(pm.slot.get_anchors().minimum.y, 4)] if (pm and pm.slot) else None
atlas_vis = {}
for nm in ('IMG_JavadiAtlas', 'IMG_KalrayanAtlas', 'IMG_PachaimalaiAtlas', 'IMG_KolliAtlas', 'IMG_AnamalaiAtlas'):
    aw = wm.get_editor_property(nm) if wm else None
    atlas_vis[nm] = str(aw.get_visibility()) if aw else None
pin_vis = {nm: str(wm.get_editor_property(nm).get_visibility()) for nm in ('PIN_JVD_Jamunamarathur', 'PIN_JVD_Kavalur', 'PIN_JVD_KomutteriLake', 'PIN_JVD_BeemaFalls', 'PIN_JVD_CheyyarFarm') if wm and wm.get_editor_property(nm)}
payload = {
    'opened_by_m': opened_by_m,
    'in_viewport': bool(wm and wm.is_in_viewport()),
    'status_jm': status_jm,
    'ft_enabled': ft_en,
    'player_marker_jm': pm_jm,
    'atlas_vis': atlas_vis,
    'jvd_pin_vis': pin_vis,
}
with open(r'$mapTmp', 'w', encoding='utf-8') as f:
    json.dump(payload, f)
result = 'map_ok'
"@ $mapTmp

Start-Sleep -Seconds 2
$mapShotPath = Join-Path $docShotDir "s5f_c6_08_world_map_javadi_ui.png"
if ($ueProc) {
    [WinCapMap5F]::Grab($ueProc.MainWindowHandle, $mapShotPath) | Out-Null
}
$mapSz = if (Test-Path $mapShotPath) { (Get-Item $mapShotPath).Length } else { 0 }
Write-Output ("SHOT s5f_c6_08_world_map_javadi_ui.png size=$mapSz")

# Move player to Kavalur & verify live marker movement
$mapTmp2 = "D:\TheWhisperingWilds\Saved\WWRPC\c6_world_map_kvl.json"
$mapKvl = Invoke-JsonRPC 45 @"
import unreal, json
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
if pawn: pawn.set_actor_location(unreal.Vector(-465939.0, -348505.0, 70500.0), False, False)
wm = next((o for o in unreal.WidgetLibrary.get_all_widgets_of_class(w, unreal.UserWidget, False) if 'WBP_WorldMap' in o.get_class().get_name()), None)
if wm: wm.call_method('UpdatePlayerMarker')
pm = wm.get_editor_property('PIN_PlayerMarker') if wm else None
pm_kvl = [round(pm.slot.get_anchors().minimum.x, 4), round(pm.slot.get_anchors().minimum.y, 4)] if (pm and pm.slot) else None
status_kvl = str(wm.get_editor_property('TXT_RegionStatus').get_text()) if (wm and wm.get_editor_property('TXT_RegionStatus')) else None
wmc = next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if 'WorldMapController' in a.get_class().get_name()), None)
if wmc: wmc.call_method('ToggleWorldMap')
payload = {'player_marker_kvl': pm_kvl, 'status_kvl': status_kvl, 'closed_cleanly': bool(wm and not wm.is_in_viewport() or (wm and wm.get_visibility() == unreal.SlateVisibility.COLLAPSED))}
with open(r'$mapTmp2', 'w', encoding='utf-8') as f:
    json.dump(payload, f)
result = 'map_kvl_ok'
"@ $mapTmp2

$mapCheck | Add-Member -NotePropertyName player_marker_kvl -NotePropertyValue $mapKvl.player_marker_kvl -Force
$mapCheck | Add-Member -NotePropertyName status_kvl -NotePropertyValue $mapKvl.status_kvl -Force
$mapCheck | Add-Member -NotePropertyName closed_cleanly -NotePropertyValue $mapKvl.closed_cleanly -Force
Write-Output ("C6_WORLD_MAP=" + ($mapCheck | ConvertTo-Json -Compress -Depth 4))

Invoke-SafeWRPC 35 "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_end_play(); result='end'" | Out-Null
Start-Sleep -Seconds 2

$report = [PSCustomObject]@{
  timestamp = (Get-Date).ToString("o")
  map = "L_TN_JavadiHills"
  core = $core
  time_of_day = $todResults
  weather_states = $weatherResults
  weather_ramp_clear_to_storm = $ramp
  world_map_live = $mapCheck
}
$jsonText = ($report | ConvertTo-Json -Depth 7) -replace "`r`n", "`n"
[System.IO.File]::WriteAllText($outJson, ($jsonText.TrimEnd(" ", "`t", "`r", "`n") + "`n"), [System.Text.UTF8Encoding]::new($false))
Write-Output "SAVED=$outJson"
