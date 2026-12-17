$ErrorActionPreference = "Stop"
$wrpc = "D:\TheWhisperingWilds\WorldData\Scripts\wrpc_atomic.ps1"
$rawShotDir = "D:\TheWhisperingWilds\Saved\Screenshots\WindowsEditor"
$docShotDir = "D:\TheWhisperingWilds\Docs\World\Screenshots"
New-Item -ItemType Directory -Force -Path $docShotDir | Out-Null
Remove-Item (Join-Path $rawShotDir "s5a_preserve_*.png") -Force -ErrorAction SilentlyContinue

# =========================================================================
# PART A: L_TN_WesternGhats PIE - Thunderstorm Pulses, Streaming, 4-Region Bench
# =========================================================================
& $wrpc -TimeoutSec 30 -Code @"
import unreal
les = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
if les.is_in_play_in_editor():
    les.editor_request_end_play()
ues = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem)
w = ues.get_editor_world()
if not w or w.get_name() != 'L_TN_WesternGhats':
    les.load_level('/Game/TheWhisperingWilds/Maps/L_TN_WesternGhats')
result = 'ready_wg'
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
if (-not $started) { throw "PIE failed to start" }
Start-Sleep -Seconds 3

& $wrpc -TimeoutSec 30 -Code @"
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
    cm = pawn.get_component_by_class(unreal.CharacterMovementComponent)
    if cm: cm.set_movement_mode(unreal.MovementMode.MOVE_FLYING)
result = 'setup_ok'
"@ | Out-Null

# A1. Continuous tick monitoring over 4.5s in WeatherState=4 Thunderstorm (catches Sin(t*1.9)>0.93 peaks!)
& $wrpc -TimeoutSec 30 -Code @"
import unreal, json, time
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
wd = next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if 'WeatherDirector' in a.get_class().get_name()), None)
wfx = next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if 'WeatherFX' in a.get_class().get_name()), None)
if wd:
    wd.set_editor_property('WeatherState', 4)
    wd.set_editor_property('TransitionSpeed', 50.0)
    wd.set_editor_property('Rain', 1.0)
    wd.set_editor_property('Wetness', 1.0)
    wd.set_editor_property('Wind', 1.0)
    wd.set_editor_property('Cloud', 1.0)
    wd.set_editor_property('FogMul', 4.0)
    wd.call_method('PublishWeather')
lt_comp = wfx.get_component_by_class(unreal.PointLightComponent) if wfx else None
nc_comp = wfx.get_component_by_class(unreal.NiagaraComponent) if wfx else None
out_path = r'D:\TheWhisperingWilds\Saved\WWRPC\thunder_watch.json'
if os.path.exists(out_path): os.remove(out_path)
state = {'t0': time.time(), 'max_tp': 0.0, 'max_lt': 0.0, 'min_lt': 9e9, 'frames': 0, 'peaks': 0, 'vis_true_frames': 0}
handle = [None]
def cb(dt):
    state['frames'] += 1
    tp = float(wd.get_editor_property('ThunderPulse')) if wd else 0.0
    li = float(lt_comp.intensity) if lt_comp else 0.0
    vis = bool(nc_comp.is_visible()) if nc_comp else False
    if vis: state['vis_true_frames'] += 1
    if tp > state['max_tp']: state['max_tp'] = tp
    if li > state['max_lt']: state['max_lt'] = li
    if li < state['min_lt']: state['min_lt'] = li
    if tp > 0.5: state['peaks'] += 1
    if time.time() - state['t0'] >= 4.5:
        with open(out_path, 'w') as f: json.dump(state, f)
        unreal.unregister_slate_post_tick_callback(handle[0])
handle[0] = unreal.register_slate_post_tick_callback(cb)
result = 'watching_thunder'
"@ | Out-Null

for ($i = 0; $i -lt 25; $i++) {
  Start-Sleep -Milliseconds 400
  if (Test-Path "D:\TheWhisperingWilds\Saved\WWRPC\thunder_watch.json") { break }
}
$thunderRes = Get-Content -Raw "D:\TheWhisperingWilds\Saved\WWRPC\thunder_watch.json"
Write-Output "THUNDER_WATCH=$thunderRes"

# A2. Restore Clear Noon & verify RainSheetComp auto-hides when RainIntensity < 0.12
$clearChk = & $wrpc -TimeoutSec 30 -Code @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
dn = next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if 'DayNight' in a.get_class().get_name()), None)
wd = next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if 'WeatherDirector' in a.get_class().get_name()), None)
if wd:
    wd.set_editor_property('WeatherState', 0)
    wd.set_editor_property('TransitionSpeed', 50.0)
    wd.set_editor_property('Rain', 0.0); wd.set_editor_property('Wetness', 0.0); wd.set_editor_property('Wind', 0.15); wd.set_editor_property('Cloud', 0.25); wd.set_editor_property('FogMul', 1.0); wd.set_editor_property('SunMul', 1.0); wd.set_editor_property('SkyMul', 1.0)
    wd.call_method('PublishWeather')
if dn:
    dn.set_editor_property('AutoAdvance', False); dn.set_editor_property('Hour', 11.5); dn.call_method('ApplyEnvironment'); dn.call_method('ApplySunTint')
unreal.SystemLibrary.execute_console_command(w, 'wp.Runtime.OverrideRuntimeSpatialHashLoadingRange -grid=0 -range=220000')
result = 'clear_2200'
"@
Start-Sleep -Seconds 1
$clearVis = & $wrpc -TimeoutSec 20 -Code "import unreal; w=unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(); wfx=next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w,unreal.Actor) if 'WeatherFX' in a.get_class().get_name()),None); nc=wfx.get_component_by_class(unreal.NiagaraComponent) if wfx else None; lt=wfx.get_component_by_class(unreal.PointLightComponent) if wfx else None; result={'clear_rain_vis': bool(nc.is_visible()) if nc else None, 'clear_lt_int': round(float(lt.intensity),1) if lt else None}"
Write-Output "CLEAR_FX_CHECK=$clearVis"

# A3. Multi-Region Continuous-Tick Benchmarks (30 frames each after 6s settle!)
function Bench-Region($rname, $cx, $cy, $cz, $tx, $ty, $tz) {
  & $wrpc -TimeoutSec 60 -Code @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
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
  Start-Sleep -Seconds 6

  $benchOut = "D:\TheWhisperingWilds\Saved\WWRPC\bench_region.json"
  if (Test-Path $benchOut) { Remove-Item $benchOut -Force }
  & $wrpc -TimeoutSec 30 -Code @"
import unreal, json
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
all_a = unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor)
proxies = sorted([a.get_actor_label() for a in all_a if 'LandscapeStreamingProxy' in a.get_class().get_name()])
pois = sorted([a.get_actor_label() for a in all_a if 'BP_WorldPOIMarker' in a.get_class().get_name()])
habs = sorted([a.get_actor_label() for a in all_a if 'BP_WildlifeHabitatZone' in a.get_class().get_name()])
pcg_inst = 0
for a in all_a:
    for c in a.get_components_by_class(unreal.InstancedStaticMeshComponent):
        pcg_inst += c.get_instance_count()
dts = []
handle = [None]
def tick_cb(_delta):
    dt_ms = float(unreal.GameplayStatics.get_world_delta_seconds(w)) * 1000.0
    dts.append(dt_ms)
    if len(dts) >= 30:
        s = sorted(dts)
        avg = sum(s) / len(s)
        low1 = s[-1]
        fps = 1000.0 / avg if avg > 0 else 0.0
        payload = {
            'avg_ms': round(avg, 2), 'min_ms': round(s[0], 2), 'max_ms': round(low1, 2), 'fps': round(fps, 1),
            'actors': len(all_a), 'proxies': len(proxies), 'proxy_sample': proxies[:4],
            'pcg_inst': pcg_inst, 'pois': pois, 'habs': habs
        }
        with open(r'D:\TheWhisperingWilds\Saved\WWRPC\bench_region.json', 'w') as f:
            json.dump(payload, f)
        unreal.unregister_slate_post_tick_callback(handle[0])
handle[0] = unreal.register_slate_post_tick_callback(tick_cb)
result = 'sampling'
"@ | Out-Null

  for ($waitIdx = 0; $waitIdx -lt 100; $waitIdx++) {
    Start-Sleep -Milliseconds 300
    if (Test-Path $benchOut) { break }
  }
  $bJson = Get-Content -Raw $benchOut
  $memMb = [math]::Round((Get-Process UnrealEditor | Select-Object -First 1 -ExpandProperty WorkingSet64) / 1MB, 1)
  Write-Output "BENCH_${rname} mem_mb=${memMb}: $bJson"
}

Bench-Region "OotyHub"          -56500  -41500 207400  -61500  -44300 206050
Bench-Region "PykaraMudumalai" -908000 -812000 216800 -922000 -825000 214100
Bench-Region "AvalancheHamlet" -287000  577000 182400 -293500  571500 180750
Bench-Region "CoonoorTea"       485000  452000 176500  494000  462000 173200
Bench-Region "CoonoorFalls"     662000  882000  96000  634000  755000 132000

& $wrpc -TimeoutSec 30 -Code "import unreal; les=unreal.get_editor_subsystem(unreal.LevelEditorSubsystem); les.editor_request_end_play() if les.is_in_play_in_editor() else None; result='end_wg'" | Out-Null
Start-Sleep -Seconds 3

# =========================================================================
# PART B: STAGE 4 PRESERVATION & STARTUP FLOW VERIFICATION
# =========================================================================
$nilCheck = & $wrpc -TimeoutSec 60 -Code @"
import unreal
eal = unreal.EditorAssetLibrary
les = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
temp_assets = {p: eal.does_asset_exist(p) for p in [
    '/Game/TheWhisperingWilds/World/Vegetation/SM_Veg_SholaTree_TEMP',
    '/Game/TheWhisperingWilds/World/Vegetation/SM_Veg_GrassTuft_TEMP',
    '/Game/TheWhisperingWilds/Maps/L_TN_TestRegion_Nilgiris',
    '/Game/TheWhisperingWilds/Maps/L_WhisperingWilds',
]}
loaded = les.load_level('/Game/TheWhisperingWilds/Maps/L_TN_TestRegion_Nilgiris')
result = {'loaded_nilgiris': loaded, 'assets': temp_assets}
"@
Write-Output "STAGE4_ASSETS=$nilCheck"
Start-Sleep -Seconds 3

& $wrpc -TimeoutSec 30 -Code "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_begin_play(); result='begin_nil'" | Out-Null
Start-Sleep -Seconds 6
$nilPie = & $wrpc -TimeoutSec 30 -Code @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
all_a = unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if w else []
proxies = [a for a in all_a if 'LandscapeStreamingProxy' in a.get_class().get_name()]
pcg_i = sum(c.get_instance_count() for a in all_a for c in a.get_components_by_class(unreal.InstancedStaticMeshComponent))
unreal.AutomationLibrary.take_high_res_screenshot(1280, 720, 's5a_preserve_nilgiris.png', None, False, False, unreal.ComparisonTolerance.LOW, '', 0.0, True)
result = {'world': w.get_name() if w else None, 'actors': len(all_a), 'proxies': len(proxies), 'pcg_instances': pcg_i}
"@
Write-Output "NILGIRIS_PIE=$nilPie"
Start-Sleep -Seconds 3
& $wrpc -TimeoutSec 20 -Code "import unreal; les=unreal.get_editor_subsystem(unreal.LevelEditorSubsystem); les.editor_request_end_play() if les.is_in_play_in_editor() else None; result='end_nil'" | Out-Null
Start-Sleep -Seconds 3

# L_WhisperingWilds Startup Flow Check
$startPre = & $wrpc -TimeoutSec 60 -Code "import unreal; result={'loaded_startup': unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).load_level('/Game/TheWhisperingWilds/Maps/L_WhisperingWilds')}"
Write-Output "STARTUP_PRE=$startPre"
Start-Sleep -Seconds 3
& $wrpc -TimeoutSec 30 -Code "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_begin_play(); result='begin_start'" | Out-Null
Start-Sleep -Seconds 6
$startPie = & $wrpc -TimeoutSec 30 -Code @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
all_a = unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if w else []
seq = [a.get_actor_label() for a in all_a if 'Sequence' in a.get_class().get_name() or 'Intro' in a.get_actor_label() or 'Menu' in a.get_actor_label() or 'Director' in a.get_actor_label()]
cams = [a.get_actor_label() for a in all_a if 'Camera' in a.get_class().get_name()]
widgets = [x.get_class().get_name() for x in unreal.WidgetBlueprintLibrary.get_all_widgets_of_class(w, unreal.UserWidget, False)] if hasattr(unreal.WidgetBlueprintLibrary, 'get_all_widgets_of_class') else []
unreal.AutomationLibrary.take_high_res_screenshot(1280, 720, 's5a_preserve_startup.png', None, False, False, unreal.ComparisonTolerance.LOW, '', 0.0, True)
result = {'world': w.get_name() if w else None, 'actors': len(all_a), 'seq_intro': seq[:12], 'cams': cams[:8], 'widgets': widgets}
"@
Write-Output "STARTUP_PIE=$startPie"
Start-Sleep -Seconds 2

Add-Type -TypeDefinition @"
using System;
using System.Drawing;
using System.Runtime.InteropServices;
public class WinCapStart2 {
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
    [WinCapStart2]::Grab($ueProc.MainWindowHandle, (Join-Path $docShotDir "s5a_preserve_startup_win.png")) | Out-Null
}

& $wrpc -TimeoutSec 20 -Code "import unreal; les=unreal.get_editor_subsystem(unreal.LevelEditorSubsystem); les.editor_request_end_play() if les.is_in_play_in_editor() else None; result='end_start'" | Out-Null
Start-Sleep -Seconds 2

# Restore L_TN_WesternGhats in Editor cleanly
& $wrpc -TimeoutSec 60 -Code "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).load_level('/Game/TheWhisperingWilds/Maps/L_TN_WesternGhats'); result='restored_wg'" | Out-Null

foreach ($name in @('s5a_preserve_nilgiris.png', 's5a_preserve_startup.png')) {
  $src = Join-Path $rawShotDir $name
  if (Test-Path $src) { Copy-Item $src (Join-Path $docShotDir $name) -Force }
}
Get-ChildItem $docShotDir -Filter "s5a_*" | Select-Object Name, Length
