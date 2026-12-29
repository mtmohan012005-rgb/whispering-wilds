$ErrorActionPreference = "Stop"
$wrpc = "D:\TheWhisperingWilds\WorldData\Scripts\wrpc_atomic.ps1"
$rawShotDir = "D:\TheWhisperingWilds\Saved\Screenshots\WindowsEditor"
$docShotDir = "D:\TheWhisperingWilds\Docs\World\Screenshots"
$outJson = "D:\TheWhisperingWilds\WorldData\Derived\stage5h_c5_sky_weather_map_report.json"
$benchJson = "D:\TheWhisperingWilds\WorldData\Derived\stage5h_c5_weather_benchmarks.json"
New-Item -ItemType Directory -Force -Path $docShotDir | Out-Null

function Invoke-SafeWRPC([int]$TimeoutSec, [string]$Code) {
  $salt = "# c5p" + ("p" * (Get-Random -Minimum 4 -Maximum 30)) + " " + [Guid]::NewGuid().ToString("N")
  for ($attempt = 1; $attempt -le 2; $attempt++) {
    Remove-Item "D:\TheWhisperingWilds\Saved\WWRPC\cmd.json","D:\TheWhisperingWilds\Saved\WWRPC\res.json" -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 130
    $out = & $wrpc -TimeoutSec $TimeoutSec -Code ($salt + "a$attempt`n" + $Code)
    if ($LASTEXITCODE -eq 0 -and -not ($out -match "TIMEOUT waiting for editor RPC")) { return $out }
  }
  throw "WWRPC failed after retry: $out"
}

function Invoke-JsonRPC([int]$TimeoutSec, [string]$Code, [string]$TmpFile) {
  if (Test-Path $TmpFile) { Remove-Item $TmpFile -Force }
  $res = Invoke-SafeWRPC $TimeoutSec $Code
  if ($res -match "^ERROR:") { throw "RPC error: $res" }
  if (-not (Test-Path $TmpFile)) { throw "Missing JSON: $TmpFile ($res)" }
  return (Get-Content -Raw -Encoding UTF8 -Path $TmpFile | ConvertFrom-Json)
}

# Start PIE cleanly on L_TN_Agasthyamalai
Invoke-SafeWRPC 60 @"
import unreal
les = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
if les.is_in_play_in_editor():
    les.editor_request_end_play()
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_editor_world()
assert w and w.get_name() == 'L_TN_Agasthyamalai', f'Wrong world: {w}'
result = 'ready'
"@ | Out-Null
Start-Sleep -Seconds 2
Invoke-SafeWRPC 45 "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_begin_play(); result='begin'" | Out-Null
Start-Sleep -Seconds 5
for ($i = 0; $i -lt 30; $i++) {
  $ok = Invoke-SafeWRPC 25 "import unreal; w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(); pc = unreal.GameplayStatics.get_player_controller(w, 0) if w else None; result = bool(w and pc and pc.get_controlled_pawn())"
  if ($ok -eq "True") { break }
  Start-Sleep -Seconds 2
}
Start-Sleep -Seconds 3

$osInfo = Get-CimInstance Win32_OperatingSystem
$sysTotalMB = [math]::Round($osInfo.TotalVisibleMemorySize/1024, 1)
$sysFreeMB = [math]::Round($osInfo.FreePhysicalMemory/1024, 1)
$bgProcs = @(Get-Process chrome,msedge,RobloxPlayerBeta -ErrorAction SilentlyContinue | Group-Object Name | ForEach-Object {
  [PSCustomObject]@{ name = $_.Name; count = $_.Count; mem_mb = [math]::Round((($_.Group | Measure-Object WorkingSet64 -Sum).Sum / 1MB), 1) }
})
Write-Output ("SYS_MEM total={0}MB free={1}MB BG={2}" -f $sysTotalMB, $sysFreeMB, ($bgProcs | ConvertTo-Json -Compress))

# Configure flying camera overlooking Papanasam/Checkpost/Western Ghats ridge (consistent ground trace!)
$coreTmp = "D:\TheWhisperingWilds\Saved\WWRPC\agy_c5_core.json"
$core = Invoke-JsonRPC 75 @"
import unreal, json
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
unreal.SystemLibrary.execute_console_command(w, 'Slate.bAllowThrottling 0')
unreal.SystemLibrary.execute_console_command(w, 't.MaxFPS 0')
unreal.SystemLibrary.execute_console_command(w, 'r.ScreenPercentage 100')
unreal.SystemLibrary.execute_console_command(w, 'wp.Runtime.OverrideRuntimeSpatialHashLoadingRange -grid=0 -range=128000')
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
    pawn.set_actor_location(unreal.Vector(420000.0, -911000.0, 12500.0), False, False)
unreal.GameplayStatics.flush_level_streaming(w)
all_a = unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor)
vc = next((a for a in all_a if a.get_class().get_name() == 'VolumetricCloud'), None)
vcc = vc.get_component_by_class(unreal.VolumetricCloudComponent) if vc else None
ambs = {}
for a in all_a:
    if isinstance(a, unreal.AmbientSound):
        ac = a.get_component_by_class(unreal.AudioComponent)
        ambs[a.get_actor_label()] = {'sound': ac.sound.get_name() if (ac and ac.sound) else None, 'playing': bool(ac.is_playing()) if ac else False}
payload = {
    'directors': {
        'day_night': sum(1 for a in all_a if 'DayNight' in a.get_class().get_name()),
        'weather': sum(1 for a in all_a if 'WeatherDirector' in a.get_class().get_name()),
        'weather_fx': sum(1 for a in all_a if 'WeatherFX' in a.get_class().get_name()),
        'world_map_ctrl': sum(1 for a in all_a if 'WorldMapController' in a.get_class().get_name()),
    },
    'cloud': {
        'mat': vcc.get_editor_property('material').get_name() if (vcc and vcc.get_editor_property('material')) else None,
        'bottom_km': round(float(vcc.get_editor_property('layer_bottom_altitude')), 2) if vcc else None,
        'height_km': round(float(vcc.get_editor_property('layer_height')), 2) if vcc else None,
        'trace_max_km': round(float(vcc.get_editor_property('tracing_start_max_distance')), 2) if vcc else None,
    },
    'ambient_sounds': ambs,
}
with open(r'$coreTmp', 'w', encoding='utf-8') as f:
    json.dump(payload, f)
result = 'core_ok'
"@ $coreTmp
Start-Sleep -Seconds 3
Write-Output ("C5_CORE=" + ($core | ConvertTo-Json -Compress -Depth 5))

function Aim-Cam([double]$cx, [double]$cy, [double]$alt, [double]$tx, [double]$ty, [double]$tgtAlt, [double]$fbZ = 8300.0) {
  $camRes = Invoke-SafeWRPC 45 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
if pawn: pawn.set_actor_location(unreal.Vector(float($cx), float($cy), float($fbZ) + float($alt)), False, False)
unreal.GameplayStatics.flush_level_streaming(w)
def gz(x, y, fb):
    h = unreal.SystemLibrary.line_trace_single(w, unreal.Vector(x,y,260000.0), unreal.Vector(x,y,-20000.0), unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True)
    hit = bool(h and h.to_tuple()[0])
    return (float(h.to_tuple()[4].z) if hit else fb, hit)
cz, chit = gz(float($cx), float($cy), float($fbZ))
tz, thit = gz(float($tx), float($ty), float($fbZ))
p0 = unreal.Vector(float($cx), float($cy), cz + float($alt))
p1 = unreal.Vector(float($tx), float($ty), tz + float($tgtAlt))
rot = unreal.MathLibrary.find_look_at_rotation(p0, p1)
if pawn: pawn.set_actor_location_and_rotation(p0, rot, False, False)
pc.set_control_rotation(rot)
unreal.GameplayStatics.flush_level_streaming(w)
result = {'p0': [round(p0.x,1), round(p0.y,1), round(p0.z,1)], 'cz': round(cz,1), 'chit': chit, 'tz': round(tz,1), 'thit': thit}
"@
  Write-Host "CAM=$camRes"
}

function Set-SW([double]$hour, [int]$ws, [double]$rain, [double]$wet, [double]$wind, [double]$cloud, [double]$fogMul, [double]$sunMul, [double]$skyMul, [string]$label) {
  $tmp = "D:\TheWhisperingWilds\Saved\WWRPC\agy_c5_sw.json"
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
    'label': '$label', 'hour': float($hour), 'weather_state': int($ws),
    'sun_pitch': round(float(sun.get_actor_rotation().pitch), 2) if sun else None,
    'sun_intensity': round(float(sun.get_component_by_class(unreal.DirectionalLightComponent).intensity), 2) if sun else None,
    'moon_pitch': round(float(moon.get_actor_rotation().pitch), 2) if moon else None,
    'fog_density': round(float(hfc.fog_density), 5) if hfc else None,
    'mpc': {'TimeOfDay': gs('TimeOfDay'), 'NightFactor': gs('NightFactor'), 'RainIntensity': gs('RainIntensity'), 'Wetness': gs('Wetness'), 'WindStrength': gs('WindStrength'), 'CloudCoverage': gs('CloudCoverage'), 'FogMultiplier': gs('FogMultiplier'), 'SunMultiplier': gs('SunMultiplier'), 'SkyMultiplier': gs('SkyMultiplier')},
    'rain_niagara_visible': bool(nc.is_visible()) if nc else None,
}
with open(r'$tmp', 'w', encoding='utf-8') as f:
    json.dump(payload, f)
result = 'ok'
"@ $tmp
  Start-Sleep -Seconds 2
  Write-Host ("SW[$label]=" + ($obj | ConvertTo-Json -Compress -Depth 4))
  return $obj
}

function Shoot-PIE([string]$fname) {
  $rp = Join-Path $rawShotDir $fname
  Remove-Item $rp -Force -ErrorAction SilentlyContinue
  Start-Sleep -Seconds 3
  Invoke-SafeWRPC 35 "import unreal; unreal.AutomationLibrary.take_high_res_screenshot(1280, 720, '$fname', None, False, False, unreal.ComparisonTolerance.LOW, '', 0.0, True); result='s'" | Out-Null
  for ($si = 0; $si -lt 30; $si++) { if (Test-Path $rp) { break }; Start-Sleep -Milliseconds 400 }
  Start-Sleep -Milliseconds 700
  if (Test-Path $rp) { Copy-Item $rp (Join-Path $docShotDir $fname) -Force; Write-Output "SHOT_OK $fname ($((Get-Item $rp).Length) B)" }
  else { Write-Output "SHOT_MISS $fname" }
}

function Bench-State([string]$stateName) {
  $bt = "D:\TheWhisperingWilds\Saved\WWRPC\agy_c5_b.json"
  Remove-Item $bt -Force -ErrorAction SilentlyContinue
  Invoke-SafeWRPC 45 @"
import unreal, json
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
dts = []
h = [None]
def cb(_dt):
    dts.append(float(unreal.GameplayStatics.get_world_delta_seconds(w)) * 1000.0)
    if len(dts) >= 40:
        s = sorted(dts)
        avg = sum(s) / len(s)
        with open(r'$bt', 'w', encoding='utf-8') as f:
            json.dump({'state': '$stateName', 'avg_ms': round(avg,2), 'min_ms': round(s[0],2), 'p95_ms': round(s[int(len(s)*0.95)],2), 'max_ms': round(s[-1],2), 'fps': round(1000.0/avg if avg>0 else 0.0, 2)}, f)
        unreal.unregister_slate_post_tick_callback(h[0])
h[0] = unreal.register_slate_post_tick_callback(cb)
result = 'sampling'
"@ | Out-Null
  for ($wi = 0; $wi -lt 120; $wi++) { Start-Sleep -Milliseconds 300; if (Test-Path $bt) { break } }
  if (-not (Test-Path $bt)) { throw "Bench timeout $stateName" }
  $b = Get-Content -Raw $bt | ConvertFrom-Json
  $mem = [math]::Round((Get-Process UnrealEditor | Select-Object -First 1 -ExpandProperty WorkingSet64) / 1MB, 1)
  $b | Add-Member -NotePropertyName mem_mb -NotePropertyValue $mem -Force
  Write-Host ("BENCH[{0}] fps={1} avg={2}ms p95={3}ms max={4}ms mem={5}MB" -f $stateName, $b.fps, $b.avg_ms, $b.p95_ms, $b.max_ms, $mem)
  return $b
}

# Primary vista: Papanasam + Checkpost + SH-178 bridge + Western Ghats mountain skyline!
Aim-Cam 420000 -911000 3200 398500 -924000 900 8300

# 1. Exact 5 reference Day/Night times + Golden Dusk 17:30 + Clear/Sunset/Night benchmarks
$tod = @()
$benches = @()
$tod += Set-SW  6.20 5 0.04 0.16 0.22 0.38 1.65 0.88 0.88 "Sunrise_0612";   Shoot-PIE "s5h_c5_02_sunrise.png" | Write-Host
$tod += Set-SW  9.50 0 0.00 0.08 0.16 0.28 1.10 1.00 1.00 "Morning_0930";   Shoot-PIE "s5h_c5_01_clear_day.png" | Write-Host; $benches += Bench-State "Clear_Daytime_0930"
$tod += Set-SW 12.50 0 0.00 0.06 0.14 0.26 1.00 1.00 1.00 "Midday_1230"
$tod += Set-SW 17.50 1 0.00 0.10 0.24 0.44 1.35 0.90 0.90 "GoldenDusk_1730"; Shoot-PIE "s5h_c5_03_sunset.png" | Write-Host;    $benches += Bench-State "Sunset_1730"
$tod += Set-SW 18.10 1 0.00 0.10 0.24 0.44 1.35 0.90 0.90 "Sunset_1806"
$tod += Set-SW 23.00 0 0.00 0.04 0.10 0.10 1.00 1.00 1.00 "Night_2300";     Shoot-PIE "s5h_c5_04_night.png" | Write-Host;     $benches += Bench-State "Night_2300"

# 2. Remaining Weather States + Moonlit Forest shot + per-weather benchmarks
# Above PCG_AGY_EvergreenLow_Banatheertham (-420000, 80000, z=59700 cm, 7415 instances!)
Aim-Cam -429000 68000 4500 -414000 84000 600 59700
Start-Sleep -Seconds 4
$wsList = @()
$wsList += Set-SW 23.00 0 0.00 0.04 0.10 0.12 1.05 1.00 1.00 "Moonlit_Forest"; Shoot-PIE "s5h_c5_05_moonlit_forest.png" | Write-Host
$wsList += Set-SW 12.50 1 0.00 0.12 0.24 0.50 1.30 0.92 0.92 "PartlyCloudy"
$wsList += Set-SW 12.50 1 0.00 0.18 0.30 0.86 1.55 0.78 0.84 "Overcast";       Shoot-PIE "s5h_c5_06_overcast_forest.png" | Write-Host; $benches += Bench-State "Overcast"
$wsList += Set-SW 12.50 2 0.38 0.48 0.46 0.68 1.80 0.72 0.80 "LightRain";                                                                 $benches += Bench-State "LightRain"
$wsList += Set-SW 12.50 3 0.90 0.90 0.82 0.92 2.75 0.38 0.58 "HeavyRain";      Shoot-PIE "s5h_c5_07_heavy_rain.png" | Write-Host;      $benches += Bench-State "HeavyRain"
$wsList += Set-SW 12.50 4 1.00 1.00 1.00 1.00 3.25 0.32 0.52 "Thunderstorm";   Shoot-PIE "s5h_c5_08_thunderstorm.png" | Write-Host;    $benches += Bench-State "Thunderstorm"
$wsList += Set-SW  7.25 5 0.04 0.20 0.20 0.42 1.90 0.86 0.88 "MountainMist";   Shoot-PIE "s5h_c5_09_mountain_mist.png" | Write-Host;   $benches += Bench-State "MountainFog_Mist"

# 3. Smooth Weather Transition Ramp Test (Clear 0 -> Thunderstorm 4)
Set-SW 12.0 0 0.0 0.04 0.14 0.18 1.05 1.0 1.0 "PreRamp_Clear" | Out-Null
$rampTmp = "D:\TheWhisperingWilds\Saved\WWRPC\agy_c5_ramp.json"
Remove-Item $rampTmp -Force -ErrorAction SilentlyContinue
Invoke-SafeWRPC 45 @"
import unreal, time, json
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
all_a = unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor)
wd = next((a for a in all_a if 'WeatherDirector' in a.get_class().get_name()), None)
wfx = next((a for a in all_a if 'WeatherFX' in a.get_class().get_name()), None)
nc = wfx.get_component_by_class(unreal.NiagaraComponent) if wfx else None
lt = wfx.get_component_by_class(unreal.PointLightComponent) if wfx else None
wd.set_editor_property('TransitionSpeed', 1.0)
wd.set_editor_property('WeatherState', 4)
st = {'start': time.time(), 'max_rain': 0.0, 'max_wind': 0.0, 'max_tp': 0.0, 'max_lt': 0.0, 'vis_frames': 0, 'frames': 0, 'samples': []}
h = [None]
def cb(_dt):
    st['frames'] += 1
    el = time.time() - st['start']
    r = float(wd.get_editor_property('Rain'))
    wi = float(wd.get_editor_property('Wind'))
    tp = float(wd.get_editor_property('ThunderPulse'))
    li = float(lt.intensity) if lt else 0.0
    st['max_rain'] = max(st['max_rain'], round(r, 3))
    st['max_wind'] = max(st['max_wind'], round(wi, 3))
    st['max_tp'] = max(st['max_tp'], round(tp, 3))
    st['max_lt'] = max(st['max_lt'], round(li, 1))
    if nc and nc.is_visible(): st['vis_frames'] += 1
    if st['frames'] in (1, 15, 35, 70):
        st['samples'].append({'frame': st['frames'], 't': round(el, 2), 'rain': round(r, 3), 'wind': round(wi, 3), 'tp': round(tp, 3)})
    if el >= 4.0:
        st['elapsed_s'] = round(el, 2)
        del st['start']
        with open(r'$rampTmp', 'w', encoding='utf-8') as f: json.dump(st, f)
        unreal.unregister_slate_post_tick_callback(h[0])
h[0] = unreal.register_slate_post_tick_callback(cb)
result = 'watching'
"@ | Out-Null
for ($wi = 0; $wi -lt 30; $wi++) { Start-Sleep -Milliseconds 400; if (Test-Path $rampTmp) { break } }
$ramp = Get-Content -Raw $rampTmp | ConvertFrom-Json
Write-Output ("C5_RAMP=" + ($ramp | ConvertTo-Json -Compress -Depth 4))

# 4. Live WBP_WorldMap test (M key, Papanasam -> Karaiyar marker delta, 14 PIN_AGY_*, FastTravel disabled!)
Set-SW 9.5 0 0.0 0.08 0.16 0.28 1.10 1.0 1.0 "MapTest_Clear" | Out-Null
Invoke-SafeWRPC 45 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
if pawn: pawn.set_actor_location(unreal.Vector(412159.0, -918109.2, 8500.0), False, False)
result = 'at_papanasam'
"@ | Out-Null
Start-Sleep -Seconds 2

Add-Type -TypeDefinition @"
using System;
using System.Drawing;
using System.Runtime.InteropServices;
public class WinCapMap5H {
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
        using (var bmp = new Bitmap(r.R - r.L, r.B - r.T)) {
            using (var g = Graphics.FromImage(bmp)) { IntPtr hdc = g.GetHdc(); PrintWindow(h, hdc, 2); g.ReleaseHdc(hdc); }
            bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }
        return true;
    }
}
"@ -ReferencedAssemblies System.Drawing

$ueProc = Get-Process -Name "UnrealEditor" | Where-Object { $_.MainWindowHandle -ne [IntPtr]::Zero } | Select-Object -First 1
if ($ueProc) {
  [WinCapMap5H]::ShowWindow($ueProc.MainWindowHandle, 9) | Out-Null
  [WinCapMap5H]::SetForegroundWindow($ueProc.MainWindowHandle) | Out-Null
  Start-Sleep -Milliseconds 300
  [WinCapMap5H]::SendM($ueProc.MainWindowHandle)
}
Start-Sleep -Seconds 2

$mTmp1 = "D:\TheWhisperingWilds\Saved\WWRPC\agy_c5_map1.json"
$m1 = Invoke-JsonRPC 45 @"
import unreal, json
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
wmc = next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if 'WorldMapController' in a.get_class().get_name()), None)
wm = next((o for o in unreal.WidgetLibrary.get_all_widgets_of_class(w, unreal.UserWidget, False) if 'WBP_WorldMap' in o.get_class().get_name()), None)
opened_by_m = bool(wm and wm.is_in_viewport() and wm.get_visibility() != unreal.SlateVisibility.COLLAPSED)
if wmc and not opened_by_m:
    wmc.call_method('ToggleWorldMap')
    wm = next((o for o in unreal.WidgetLibrary.get_all_widgets_of_class(w, unreal.UserWidget, False) if 'WBP_WorldMap' in o.get_class().get_name()), None)
if wm: wm.call_method('UpdatePlayerMarker')
pm = wm.get_editor_property('PIN_PlayerMarker') if wm else None
ft = wm.get_editor_property('BTN_FastTravelLocked') if wm else None
atlas_vis = {nm: str(wm.get_editor_property(nm).get_visibility()) for nm in ('IMG_AgasthyamalaiAtlas','IMG_JavadiAtlas','IMG_KalrayanAtlas','IMG_PachaimalaiAtlas','IMG_KolliAtlas','IMG_AnamalaiAtlas') if wm and wm.get_editor_property(nm)}
pin_names = ['PIN_AGY_Papanasam','PIN_AGY_Checkpost','PIN_AGY_Ambasamudram','PIN_AGY_Vikramasingapuram','PIN_AGY_AgasthiyarFalls','PIN_AGY_ManimutharDam','PIN_AGY_ManimutharFalls','PIN_AGY_MundanthuraiGate','PIN_AGY_KaraiyarDamView','PIN_AGY_Banatheertham','PIN_AGY_ServalarValley','PIN_AGY_UpperKodayar','PIN_AGY_ManjolaiCorridor','PIN_AGY_AgasthyamalaPeak']
pin_vis = {nm: str(wm.get_editor_property(nm).get_visibility()) for nm in pin_names if wm and wm.get_editor_property(nm)}
payload = {
    'opened_by_m': opened_by_m, 'in_viewport': bool(wm and wm.is_in_viewport()),
    'status_papanasam': str(wm.get_editor_property('TXT_RegionStatus').get_text()) if wm else None,
    'ft_enabled': bool(ft.get_is_enabled()) if ft else None,
    'pm_papanasam': [round(pm.slot.get_anchors().minimum.x, 4), round(pm.slot.get_anchors().minimum.y, 4)] if (pm and pm.slot) else None,
    'atlas_vis': atlas_vis,
    'agy_pins_visible': sum(1 for v in pin_vis.values() if 'VISIBLE' in v.upper()),
    'agy_pins_total': len(pin_vis),
}
with open(r'$mTmp1', 'w', encoding='utf-8') as f: json.dump(payload, f)
result = 'm1_ok'
"@ $mTmp1
Start-Sleep -Seconds 2
$s11 = Join-Path $docShotDir "s5h_c5_11_world_map_pois.png"
if ($ueProc) { [WinCapMap5H]::Grab($ueProc.MainWindowHandle, $s11) | Out-Null }
Write-Output ("SHOT_OK s5h_c5_11_world_map_pois.png ($((Get-Item $s11).Length) B)")

# Move player to Karaiyar Dam Lookout & verify marker updates cleanly!
Invoke-SafeWRPC 45 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
if pawn: pawn.set_actor_location(unreal.Vector(-194000.0, -246500.0, 23800.0), False, False)
wm = next((o for o in unreal.WidgetLibrary.get_all_widgets_of_class(w, unreal.UserWidget, False) if 'WBP_WorldMap' in o.get_class().get_name()), None)
if wm: wm.call_method('UpdatePlayerMarker')
result = 'at_karaiyar'
"@ | Out-Null
Start-Sleep -Seconds 2
$s12 = Join-Path $docShotDir "s5h_c5_12_player_marker_restricted.png"
if ($ueProc) { [WinCapMap5H]::Grab($ueProc.MainWindowHandle, $s12) | Out-Null }
Write-Output ("SHOT_OK s5h_c5_12_player_marker_restricted.png ($((Get-Item $s12).Length) B)")

$mTmp2 = "D:\TheWhisperingWilds\Saved\WWRPC\agy_c5_map2.json"
$m2 = Invoke-JsonRPC 45 @"
import unreal, json
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
wm = next((o for o in unreal.WidgetLibrary.get_all_widgets_of_class(w, unreal.UserWidget, False) if 'WBP_WorldMap' in o.get_class().get_name()), None)
pm = wm.get_editor_property('PIN_PlayerMarker') if wm else None
pm_kry = [round(pm.slot.get_anchors().minimum.x, 4), round(pm.slot.get_anchors().minimum.y, 4)] if (pm and pm.slot) else None
st_kry = str(wm.get_editor_property('TXT_RegionStatus').get_text()) if wm else None
wmc = next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if 'WorldMapController' in a.get_class().get_name()), None)
if wmc: wmc.call_method('ToggleWorldMap')
closed = bool(not wm or not wm.is_in_viewport() or wm.get_visibility() == unreal.SlateVisibility.COLLAPSED)
with open(r'$mTmp2', 'w', encoding='utf-8') as f: json.dump({'pm_karaiyar': pm_kry, 'status_karaiyar': st_kry, 'closed_cleanly': closed}, f)
result = 'm2_ok'
"@ $mTmp2

$m1 | Add-Member -NotePropertyName pm_karaiyar -NotePropertyValue $m2.pm_karaiyar -Force
$m1 | Add-Member -NotePropertyName status_karaiyar -NotePropertyValue $m2.status_karaiyar -Force
$m1 | Add-Member -NotePropertyName closed_cleanly -NotePropertyValue $m2.closed_cleanly -Force
Write-Output ("C5_MAP=" + ($m1 | ConvertTo-Json -Compress -Depth 4))

Invoke-SafeWRPC 35 "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_end_play(); result='end'" | Out-Null

$rep = [PSCustomObject]@{
  timestamp = (Get-Date).ToString("o")
  map = "L_TN_Agasthyamalai"
  sys_total_mb = $sysTotalMB
  sys_free_mb = $sysFreeMB
  background_load = $bgProcs
  core = $core
  day_night_checks = $tod
  weather_checks = $wsList
  weather_ramp_clear_to_storm = $ramp
  world_map_live = $m1
}
[System.IO.File]::WriteAllText($outJson, ((($rep | ConvertTo-Json -Depth 7) -replace "`r`n","`n").TrimEnd() + "`n"), [System.Text.UTF8Encoding]::new($false))
$bRep = [PSCustomObject]@{
  timestamp = (Get-Date).ToString("o")
  hardware = "Acer One Z14-55N (Intel Core i3-N305, Intel UHD Graphics, 7.75 GiB RAM)"
  resolution = "1280x720"
  rhi = "D3D11 SM5"
  sys_free_mb = $sysFreeMB
  background_load = $bgProcs
  states = $benches
}
[System.IO.File]::WriteAllText($benchJson, ((($bRep | ConvertTo-Json -Depth 6) -replace "`r`n","`n").TrimEnd() + "`n"), [System.Text.UTF8Encoding]::new($false))
Write-Output "SAVED=$outJson AND $benchJson"
