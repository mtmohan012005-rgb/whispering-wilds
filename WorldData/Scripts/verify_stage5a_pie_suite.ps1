$ErrorActionPreference = "Stop"
$wrpc = "C:\Users\mohan\AppData\Local\Temp\opencode\wrpc.ps1"
$rawShotDir = "D:\TheWhisperingWilds\Saved\Screenshots\WindowsEditor"
$docShotDir = "D:\TheWhisperingWilds\Docs\World\Screenshots"
New-Item -ItemType Directory -Force -Path $docShotDir | Out-Null
Remove-Item (Join-Path $rawShotDir "s5a_pie_*.png") -Force -ErrorAction SilentlyContinue

# Ensure clean PIE start on L_TN_WesternGhats
& $wrpc -TimeoutSec 20 -Code "import unreal; les=unreal.get_editor_subsystem(unreal.LevelEditorSubsystem); les.editor_request_end_play() if les.is_in_play_in_editor() else None; result='pre'" | Out-Null
Start-Sleep -Seconds 2
& $wrpc -TimeoutSec 30 -Code "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_begin_play(); result='begin'" | Out-Null
Start-Sleep -Seconds 5

$started = $false
for ($i = 0; $i -lt 30; $i++) {
  $ok = & $wrpc -TimeoutSec 15 -Code "import unreal; w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(); pc = unreal.GameplayStatics.get_player_controller(w, 0) if w else None; result = bool(w and pc and pc.get_controlled_pawn())"
  if ($ok -eq "True") { $started = $true; break }
  Start-Sleep -Seconds 2
}
if (-not $started) { throw "PIE failed to start within 60s" }
Start-Sleep -Seconds 3

# Setup DefaultPawn fly mode + render quality cvars + test NavMesh & Audio & POIs
$coreCheck = & $wrpc -TimeoutSec 30 -Code @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
unreal.SystemLibrary.execute_console_command(w, 'Slate.bAllowThrottling 0')
unreal.SystemLibrary.execute_console_command(w, 't.MaxFPS 0')
unreal.SystemLibrary.execute_console_command(w, 'r.ScreenPercentage 100')
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
pawn_cls = pawn.get_class().get_name() if pawn else None
if pawn:
    pawn.set_actor_hidden_in_game(True)
    pawn.set_actor_enable_collision(False)
    cm = pawn.get_component_by_class(unreal.CharacterMovementComponent)
    if cm: cm.set_movement_mode(unreal.MovementMode.MOVE_FLYING)

# Verify default WP streaming count at Ooty Saddle Hub BEFORE widening range!
all_pre = unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor)
proxies_default_ooty = sorted([a.get_actor_label() for a in all_pre if 'LandscapeStreamingProxy' in a.get_class().get_name()])

# Verify Living World markers, Directors, Audio, NavMesh in PIE
pois = [a.get_actor_label() for a in all_pre if 'BP_WorldPOIMarker' in a.get_class().get_name()]
habs = [a.get_actor_label() for a in all_pre if 'BP_WildlifeHabitatZone' in a.get_class().get_name()]
ambs = {a.get_actor_label(): (a.get_component_by_class(unreal.AudioComponent).is_playing() if a.get_component_by_class(unreal.AudioComponent) else None) for a in all_pre if isinstance(a, unreal.AmbientSound)}

ns = unreal.NavigationSystemV1.get_navigation_system(w)
recast = next((a for a in all_pre if isinstance(a, unreal.RecastNavMesh)), None)
nav_ooty = None
if ns and recast:
    ps = unreal.NavigationSystemV1.project_point_to_navigation(w, unreal.Vector(-60800.0, -42400.0, 206020.0), recast, None, unreal.Vector(800,800,1500))
    pe = unreal.NavigationSystemV1.project_point_to_navigation(w, unreal.Vector(-59400.0, -44200.0, 206020.0), recast, None, unreal.Vector(800,800,1500))
    path = ns.find_path_to_location_synchronously(w, ps, pe) if (ps and pe) else None
    nav_ooty = {'ps': bool(ps), 'pe': bool(pe), 'valid': bool(path and path.is_valid()), 'len_cm': round(float(path.get_path_length()), 1) if path and path.is_valid() else None}

result = {
    'pawn_cls': pawn_cls,
    'proxies_default_ooty_cnt': len(proxies_default_ooty),
    'proxies_default_ooty': proxies_default_ooty,
    'pois_loaded': len(pois),
    'habs_loaded': len(habs),
    'ambs': ambs,
    'nav_ooty': nav_ooty,
}
"@
Write-Output "PIE_CORE=$coreCheck"

function Set-SkyWeather($hour, $ws, $rain, $wet, $wind, $cloud, $fogMul, $sunMul, $skyMul) {
  $res = & $wrpc -TimeoutSec 20 -Code @"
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
tod_mpc = unreal.MaterialLibrary.get_scalar_parameter_value(w, mpc, 'TimeOfDay') if mpc else None
nf_mpc = unreal.MaterialLibrary.get_scalar_parameter_value(w, mpc, 'NightFactor') if mpc else None
sun = next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.DirectionalLight) if a.get_actor_label() == 'DirectionalLight'), None)
moon = next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.DirectionalLight) if a.get_actor_label() == 'MoonDirectionalLight'), None)
rain_vis = None
if wfx:
    nc = wfx.get_component_by_class(unreal.NiagaraComponent)
    rain_vis = bool(nc.is_visible()) if nc else None
result = {
    'hour': float($hour), 'ws': int($ws),
    'sun_pitch': round(float(sun.get_actor_rotation().pitch), 1) if sun else None,
    'moon_int': round(float(moon.get_component_by_class(unreal.DirectionalLightComponent).intensity), 2) if moon else None,
    'rain_mpc': round(float(rain_mpc), 2) if rain_mpc is not None else None,
    'night_mpc': round(float(nf_mpc), 2) if nf_mpc is not None else None,
    'rain_sheet_vis': rain_vis,
}
"@
  Start-Sleep -Seconds 2
  Write-Output "SKY_WEATHER=$res"
}

function Frame-And-Shot($name, $cx, $cy, $cz, $tx, $ty, $tz) {
  $fr = & $wrpc -TimeoutSec 25 -Code @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
unreal.SystemLibrary.execute_console_command(w, 'wp.Runtime.OverrideRuntimeSpatialHashLoadingRange -grid=0 -range=220000')
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
p0 = unreal.Vector(float($cx), float($cy), float($cz))
p1 = unreal.Vector(float($tx), float($ty), float($tz))
rot = unreal.MathLibrary.find_look_at_rotation(p0, p1)
if pawn:
    pawn.set_actor_location_and_rotation(p0, rot, False, False)
pc.set_control_rotation(rot)
unreal.GameplayStatics.flush_level_streaming(w)
pcm = unreal.GameplayStatics.get_player_camera_manager(w, 0)
cam_loc = pcm.get_camera_location() if pcm else None
result = {'cam': (round(cam_loc.x,1), round(cam_loc.y,1), round(cam_loc.z,1)) if cam_loc else None, 'rot_pitch': round(rot.pitch,1), 'rot_yaw': round(rot.yaw,1)}
"@
  Start-Sleep -Seconds 4
  & $wrpc -TimeoutSec 25 -Code "import unreal; unreal.AutomationLibrary.take_high_res_screenshot(1280, 720, '$name.png', None, False, False, unreal.ComparisonTolerance.LOW, '', 0.0, True); result='shot'" | Out-Null
  Start-Sleep -Seconds 3
  Write-Output "SHOT_${name}=$fr"
}

# 1. SKY / DAY-NIGHT PROGRESSION ACROSS 20.16 KM WORLD
# Dawn mist over Pykara Reservoir (Hour 6.2)
Set-SkyWeather 6.2 5 0.05 0.15 0.15 0.45 8.0 0.70 0.75
Frame-And-Shot "s5a_pie_01_sunrise_pykara" -908000 -812000 216800 -922000 -825000 214100

# Crisp Morning at Ooty Saddle Hub Outpost & Watchtower (Hour 9.5)
Set-SkyWeather 9.5 0 0.0 0.0 0.15 0.25 1.0 1.0 1.0
Frame-And-Shot "s5a_pie_02_morning_ooty" -56500 -41500 207400 -61500 -44300 206050

# Noon over Coonoor Tea Terraces & Hills (Hour 12.5)
Set-SkyWeather 12.5 0 0.0 0.0 0.20 0.30 1.0 1.0 1.0
Frame-And-Shot "s5a_pie_03_noon_coonoor_tea" 485000 452000 176500 494000 462000 173200

# Golden Sunset at Avalanche Valley Hamlet + Cottages (Hour 18.1)
Set-SkyWeather 18.1 1 0.0 0.05 0.35 0.50 1.6 0.85 0.85
Frame-And-Shot "s5a_pie_04_sunset_avalanche" -287000 577000 182400 -293500 571500 180750

# Night Sky Stars + Moonlight + Warm Cottage Lanterns at Avalanche Hamlet (Hour 23.0)
Set-SkyWeather 23.0 0 0.0 0.0 0.10 0.08 1.0 1.0 1.0
Frame-And-Shot "s5a_pie_05_night_stars_hamlet" -287000 577000 182200 -294000 569000 183500

# 2. DYNAMIC WEATHER VERIFICATION & FX
# Heavy Rain at Ooty Highway & Outpost (WeatherState 3)
Set-SkyWeather 13.5 3 0.90 0.90 0.85 0.92 3.2 0.35 0.55
Frame-And-Shot "s5a_pie_06_heavy_rain_ooty" -56500 -41500 207400 -61500 -44300 206050

# Thunderstorm & Coonoor Waterfall Plunge (WeatherState 4)
Set-SkyWeather 14.0 4 1.0 1.0 1.0 1.0 4.0 0.30 0.50
Frame-And-Shot "s5a_pie_07_thunderstorm_waterfall" 622000 725000 162000 632000 755000 142000

# Mountain Mist on Doddabetta High Ridge (WeatherState 5)
Set-SkyWeather 8.2 5 0.05 0.20 0.25 0.60 16.0 0.60 0.65
Frame-And-Shot "s5a_pie_08_mist_doddabetta" 19000 -401000 264500 24500 -406500 262800

# 3. GRADUAL WEATHER INTERPOLATION TEST (Clear 0 -> Thunderstorm 4 -> Clear 0) + ThunderPulse Check
Set-SkyWeather 12.0 0 0.0 0.0 0.15 0.10 1.0 1.0 1.0
$interp0 = & $wrpc -TimeoutSec 15 -Code @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
wd = next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if 'WeatherDirector' in a.get_class().get_name()), None)
wfx = next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if 'WeatherFX' in a.get_class().get_name()), None)
nc = wfx.get_component_by_class(unreal.NiagaraComponent) if wfx else None
# Kick off smooth transition Clear(0) -> Thunderstorm(4) with TransitionSpeed=1.0
wd.set_editor_property('TransitionSpeed', 1.0)
wd.set_editor_property('WeatherState', 4)
result = {'t0_rain': round(wd.get_editor_property('Rain'),3), 't0_cloud': round(wd.get_editor_property('Cloud'),3), 't0_vis': bool(nc.is_visible()) if nc else None}
"@
Start-Sleep -Seconds 1
$interp1 = & $wrpc -TimeoutSec 15 -Code "import unreal; w=unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(); wd=next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w,unreal.Actor) if 'WeatherDirector' in a.get_class().get_name()),None); wfx=next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w,unreal.Actor) if 'WeatherFX' in a.get_class().get_name()),None); nc=wfx.get_component_by_class(unreal.NiagaraComponent) if wfx else None; lt=wfx.get_component_by_class(unreal.PointLightComponent) if wfx else None; result={'t1_rain': round(wd.get_editor_property('Rain'),3), 't1_cloud': round(wd.get_editor_property('Cloud'),3), 't1_vis': bool(nc.is_visible()) if nc else None, 't1_lt': round(float(lt.intensity),1) if lt else None}"
Start-Sleep -Seconds 3
$interp3 = & $wrpc -TimeoutSec 15 -Code "import unreal; w=unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(); wd=next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w,unreal.Actor) if 'WeatherDirector' in a.get_class().get_name()),None); wfx=next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w,unreal.Actor) if 'WeatherFX' in a.get_class().get_name()),None); nc=wfx.get_component_by_class(unreal.NiagaraComponent) if wfx else None; result={'t4_rain': round(wd.get_editor_property('Rain'),3), 't4_cloud': round(wd.get_editor_property('Cloud'),3), 't4_wind': round(wd.get_editor_property('Wind'),3), 't4_vis': bool(nc.is_visible()) if nc else None}"
Write-Output "WEATHER_INTERP t0=$interp0 t1=$interp1 t4=$interp3"

# Restore clear noon before streaming/perf benchmarks
Set-SkyWeather 11.5 0 0.0 0.0 0.15 0.25 1.0 1.0 1.0

# 4. MULTI-REGION WORLD PARTITION STREAMING & PERFORMANCE BENCHMARKS
function Bench-Region($rname, $cx, $cy, $cz, $tx, $ty, $tz) {
  & $wrpc -TimeoutSec 25 -Code @"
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
  Start-Sleep -Seconds 4
  $dts = @()
  for ($s = 0; $s -lt 8; $s++) {
    $d = & $wrpc -TimeoutSec 10 -Code "import unreal; w=unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(); result=round(float(unreal.GameplayStatics.get_world_delta_seconds(w))*1000.0, 2)"
    $dts += [double]$d
    Start-Sleep -Milliseconds 250
  }
  $stats = & $wrpc -TimeoutSec 15 -Code @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
all_a = unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor)
proxies = sorted([a.get_actor_label() for a in all_a if 'LandscapeStreamingProxy' in a.get_class().get_name()])
pcg_inst = 0
for a in all_a:
    for c in a.get_components_by_class(unreal.InstancedStaticMeshComponent):
        pcg_inst += c.get_instance_count()
result = {'actors': len(all_a), 'proxies': len(proxies), 'proxy_sample': proxies[:4], 'pcg_inst': pcg_inst}
"@
  $avgMs = [math]::Round(($dts | Measure-Object -Average).Average, 2)
  $maxMs = [math]::Round(($dts | Measure-Object -Maximum).Maximum, 2)
  $fps = if ($avgMs -gt 0) { [math]::Round(1000.0 / $avgMs, 1) } else { 0 }
  $memMb = [math]::Round((Get-Process UnrealEditor | Select-Object -First 1 -ExpandProperty WorkingSet64) / 1MB, 1)
  Write-Output "BENCH_${rname}: avg_ms=$avgMs max_ms=$maxMs fps=$fps mem_mb=$memMb $stats"
}

Bench-Region "OotyHub"          -56500  -41500 207400  -61500  -44300 206050
Bench-Region "PykaraMudumalai" -908000 -812000 216800 -922000 -825000 214100
Bench-Region "AvalancheHamlet" -287000  577000 182400 -293500  571500 180750
Bench-Region "CoonoorFallsTea"  622000  725000 162000  632000  755000 142000

# Also capture final default loading range check at Coonoor (teleport without override to verify streaming unload/reload delta!)
$streamDelta = & $wrpc -TimeoutSec 25 -Code @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
unreal.SystemLibrary.execute_console_command(w, 'wp.Runtime.OverrideRuntimeSpatialHashLoadingRange -grid=0 -range=128000')
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
if pawn: pawn.set_actor_location(unreal.Vector(622000.0, 725000.0, 162000.0), False, False)
unreal.GameplayStatics.flush_level_streaming(w)
all_a = unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor)
proxies_c = sorted([a.get_actor_label() for a in all_a if 'LandscapeStreamingProxy' in a.get_class().get_name()])
pois_c = sorted([a.get_actor_label() for a in all_a if 'BP_WorldPOIMarker' in a.get_class().get_name()])
result = {'coonoor_1280m_proxies': len(proxies_c), 'sample': proxies_c, 'pois': pois_c}
"@
Write-Output "STREAM_DELTA_COONOOR=$streamDelta"

# End PIE cleanly
& $wrpc -TimeoutSec 20 -Code "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_end_play(); result='end'" | Out-Null
Start-Sleep -Seconds 2

# Copy screenshots to Docs/World/Screenshots
foreach ($f in Get-ChildItem (Join-Path $rawShotDir "s5a_pie_*.png")) {
  Copy-Item $f.FullName (Join-Path $docShotDir $f.Name) -Force
}
Get-ChildItem (Join-Path $docShotDir "s5a_pie_*.png") | Select-Object Name, Length
