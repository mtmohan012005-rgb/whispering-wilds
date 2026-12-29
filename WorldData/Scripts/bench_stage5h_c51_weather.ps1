param(
  [Parameter(Mandatory=$true)][string]$OutJson,
  [Parameter(Mandatory=$true)][string]$Phase,
  [int]$SamplesPerRun = 60,
  [int]$Runs = 3
)
$ErrorActionPreference = "Stop"
$wrpc = "D:\TheWhisperingWilds\WorldData\Scripts\wrpc_atomic.ps1"

function Invoke-SafeWRPC([int]$TimeoutSec, [string]$Code) {
  $salt = "# c51b" + ("b" * (Get-Random -Minimum 4 -Maximum 25)) + " " + [Guid]::NewGuid().ToString("N")
  for ($attempt = 1; $attempt -le 2; $attempt++) {
    Remove-Item "D:\TheWhisperingWilds\Saved\WWRPC\cmd.json","D:\TheWhisperingWilds\Saved\WWRPC\res.json" -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 120
    $out = & $wrpc -TimeoutSec $TimeoutSec -Code ($salt + "a$attempt`n" + $Code)
    if ($LASTEXITCODE -eq 0 -and -not ($out -match "TIMEOUT waiting for editor RPC")) { return $out }
  }
  throw "WWRPC failed: $out"
}

function Get-SysMemMB {
  $os = Get-CimInstance Win32_OperatingSystem
  return [PSCustomObject]@{
    total_mb = [math]::Round($os.TotalVisibleMemorySize/1024, 1)
    free_mb  = [math]::Round($os.FreePhysicalMemory/1024, 1)
  }
}

$bgProcs = @(Get-Process chrome,msedge,firefox,code -ErrorAction SilentlyContinue | Group-Object Name | ForEach-Object {
  [PSCustomObject]@{ name = $_.Name; count = $_.Count; mem_mb = [math]::Round((($_.Group | Measure-Object WorkingSet64 -Sum).Sum/1MB), 1) }
})
$memPre = Get-SysMemMB
Write-Host ("PHASE={0} SYS_PRE total={1}MB free={2}MB BG={3}" -f $Phase, $memPre.total_mb, $memPre.free_mb, ($bgProcs | ConvertTo-Json -Compress))

# Ensure PIE active on L_TN_Agasthyamalai
Invoke-SafeWRPC 60 @"
import unreal
les = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
if les.is_in_play_in_editor():
    les.editor_request_end_play()
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_editor_world()
assert w and w.get_name() == 'L_TN_Agasthyamalai', f'Wrong world: {w}'
result = 'ok'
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

Invoke-SafeWRPC 45 @"
import unreal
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
result = 'pie_cfg_ok'
"@ | Out-Null

function Aim-Cam([double]$cx, [double]$cy, [double]$alt, [double]$tx, [double]$ty, [double]$tgtAlt, [double]$fbZ) {
  $res = Invoke-SafeWRPC 45 @"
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
result = {'p0':[round(p0.x,1),round(p0.y,1),round(p0.z,1)], 'chit':chit}
"@
  Write-Host "CAM=$res"
  Start-Sleep -Seconds 3
}

function Set-Weather([double]$hour, [int]$ws, [double]$rain, [double]$wet, [double]$wind, [double]$cloud, [double]$fogMul, [double]$sunMul, [double]$skyMul) {
  Invoke-SafeWRPC 45 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
all_a = unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor)
dn = next((a for a in all_a if 'DayNight' in a.get_class().get_name()), None)
wd = next((a for a in all_a if 'WeatherDirector' in a.get_class().get_name()), None)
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
result = 'sw_ok'
"@ | Out-Null
  Start-Sleep -Seconds 2
}

function Measure-Run([string]$stateName, [int]$runIdx) {
  $bt = "D:\TheWhisperingWilds\Saved\WWRPC\c51_run.json"
  Remove-Item $bt -Force -ErrorAction SilentlyContinue
  Invoke-SafeWRPC 45 @"
import unreal, json
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
warm = [0]
dts = []
h = [None]
def cb(_dt):
    if warm[0] < 15:
        warm[0] += 1
        return
    dts.append(float(unreal.GameplayStatics.get_world_delta_seconds(w)) * 1000.0)
    if len(dts) >= int($SamplesPerRun):
        s = sorted(dts)
        n = len(s)
        avg = sum(s) / n
        med = s[n // 2] if n % 2 == 1 else (s[n // 2 - 1] + s[n // 2]) * 0.5
        worst = s[-1]
        p95 = s[int(n * 0.95)]
        with open(r'$bt', 'w', encoding='utf-8') as f:
            json.dump({
                'run': int($runIdx),
                'samples': n,
                'fps': round(1000.0 / avg if avg > 0 else 0.0, 2),
                'median_fps': round(1000.0 / med if med > 0 else 0.0, 2),
                'min_fps': round(1000.0 / worst if worst > 0 else 0.0, 2),
                'avg_ms': round(avg, 2),
                'median_ms': round(med, 2),
                'p95_ms': round(p95, 2),
                'worst_hitch_ms': round(worst, 2),
            }, f)
        unreal.unregister_slate_post_tick_callback(h[0])
h[0] = unreal.register_slate_post_tick_callback(cb)
result = 'measuring'
"@ | Out-Null
  for ($wi = 0; $wi -lt 150; $wi++) { Start-Sleep -Milliseconds 300; if (Test-Path $bt) { break } }
  if (-not (Test-Path $bt)) { throw "Bench timeout $stateName run $runIdx" }
  $r = Get-Content -Raw $bt | ConvertFrom-Json
  $ueWs = [math]::Round((Get-Process UnrealEditor | Select-Object -First 1 -ExpandProperty WorkingSet64)/1MB, 1)
  $sys = Get-SysMemMB
  $r | Add-Member -NotePropertyName ue_ws_mb -NotePropertyValue $ueWs -Force
  $r | Add-Member -NotePropertyName sys_free_mb -NotePropertyValue $sys.free_mb -Force
  Write-Host ("  RUN {0} #{1}: fps={2} med_fps={3} min_fps={4} hitch={5}ms ue_ws={6}MB sys_free={7}MB" -f $stateName, $runIdx, $r.fps, $r.median_fps, $r.min_fps, $r.worst_hitch_ms, $ueWs, $sys.free_mb)
  return $r
}

function Median([double[]]$arr) {
  $s = @($arr | Sort-Object)
  $n = $s.Count
  if ($n -eq 0) { return 0.0 }
  if ($n % 2 -eq 1) { return [math]::Round($s[[int]($n/2)], 2) }
  return [math]::Round(($s[$n/2 - 1] + $s[$n/2]) / 2.0, 2)
}

$plan = @(
  @{ name="Clear_Daytime_0930"; zone="Papanasam";     h=9.50;  ws=0; r=0.00; w=0.08; wi=0.16; c=0.28; f=1.10; su=1.00; sk=1.00; cam=@(420000,-911000,3200,398500,-924000,900,8300) },
  @{ name="Sunset_1730";        zone="Papanasam";     h=17.50; ws=1; r=0.00; w=0.10; wi=0.24; c=0.44; f=1.35; su=0.90; sk=0.90; cam=@(420000,-911000,3200,398500,-924000,900,8300) },
  @{ name="Night_2300";         zone="Papanasam";     h=23.00; ws=0; r=0.00; w=0.04; wi=0.10; c=0.10; f=1.00; su=1.00; sk=1.00; cam=@(420000,-911000,3200,398500,-924000,900,8300) },
  @{ name="Overcast";           zone="Banatheertham"; h=12.50; ws=1; r=0.00; w=0.18; wi=0.30; c=0.86; f=1.55; su=0.78; sk=0.84; cam=@(-429000,68000,4500,-414000,84000,600,59700) },
  @{ name="LightRain";          zone="Banatheertham"; h=12.50; ws=2; r=0.38; w=0.48; wi=0.46; c=0.68; f=1.80; su=0.72; sk=0.80; cam=@(-429000,68000,4500,-414000,84000,600,59700) },
  @{ name="HeavyRain";          zone="Banatheertham"; h=12.50; ws=3; r=0.90; w=0.90; wi=0.82; c=0.92; f=2.75; su=0.38; sk=0.58; cam=@(-429000,68000,4500,-414000,84000,600,59700) },
  @{ name="Thunderstorm";       zone="Banatheertham"; h=12.50; ws=4; r=1.00; w=1.00; wi=1.00; c=1.00; f=3.25; su=0.32; sk=0.52; cam=@(-429000,68000,4500,-414000,84000,600,59700) },
  @{ name="MountainFog_Mist";   zone="Banatheertham"; h=7.25;  ws=5; r=0.04; w=0.20; wi=0.20; c=0.42; f=1.90; su=0.86; sk=0.88; cam=@(-429000,68000,4500,-414000,84000,600,59700) }
)

$lastZone = ""
$results = @()
foreach ($item in $plan) {
  if ($item.zone -ne $lastZone) {
    $c = $item.cam
    Aim-Cam $c[0] $c[1] $c[2] $c[3] $c[4] $c[5] $c[6]
    $lastZone = $item.zone
  }
  Write-Host ("STATE={0} ({1})" -f $item.name, $item.zone)
  Set-Weather $item.h $item.ws $item.r $item.w $item.wi $item.c $item.f $item.su $item.sk
  $runList = @()
  for ($ri = 1; $ri -le $Runs; $ri++) {
    $runList += Measure-Run $item.name $ri
  }
  $fpsVals = [double[]]@($runList | ForEach-Object { [double]$_.fps })
  $minVals = [double[]]@($runList | ForEach-Object { [double]$_.min_fps })
  $hitchVals = [double[]]@($runList | ForEach-Object { [double]$_.worst_hitch_ms })
  $wsVals = [double[]]@($runList | ForEach-Object { [double]$_.ue_ws_mb })
  $freeVals = [double[]]@($runList | ForEach-Object { [double]$_.sys_free_mb })
  $meanFps = [math]::Round((($fpsVals | Measure-Object -Average).Average), 2)
  $medFps = Median $fpsVals
  $minFps = [math]::Round((($minVals | Measure-Object -Minimum).Minimum), 2)
  $worstHitch = [math]::Round((($hitchVals | Measure-Object -Maximum).Maximum), 2)
  $agg = [PSCustomObject]@{
    state          = $item.name
    zone           = $item.zone
    mean_fps       = $meanFps
    median_fps     = $medFps
    min_fps        = $minFps
    worst_hitch_ms = $worstHitch
    mean_ue_ws_mb  = [math]::Round((($wsVals | Measure-Object -Average).Average), 1)
    min_sys_free_mb = [math]::Round((($freeVals | Measure-Object -Minimum).Minimum), 1)
    pass_32        = ($meanFps -ge 32.0)
    runs           = $runList
  }
  Write-Host ("AGG[{0}] mean={1} med={2} min_fps={3} worst_hitch={4}ms pass32={5}" -f $item.name, $meanFps, $medFps, $minFps, $worstHitch, $agg.pass_32)
  $results += $agg
}

Invoke-SafeWRPC 35 "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_end_play(); result='end'" | Out-Null

$overallMean = [math]::Round((($results | ForEach-Object { $_.mean_fps } | Measure-Object -Average).Average), 2)
$passCount = @($results | Where-Object { $_.pass_32 }).Count
$report = [PSCustomObject]@{
  timestamp       = (Get-Date).ToString("o")
  phase           = $Phase
  map             = "L_TN_Agasthyamalai"
  hardware        = "Acer One Z14-55N (Intel Core i3-N305, Intel UHD Graphics, 7.75 GiB RAM)"
  resolution      = "1280x720"
  rhi             = "D3D11 SM5"
  nanite          = $false
  runs_per_state  = $Runs
  samples_per_run = $SamplesPerRun
  sys_pre         = $memPre
  background_load = $bgProcs
  overall_mean_fps = $overallMean
  states_pass_32  = $passCount
  states_total    = $results.Count
  states          = $results
}
[System.IO.File]::WriteAllText($OutJson, ((($report | ConvertTo-Json -Depth 7) -replace "`r`n","`n").TrimEnd() + "`n"), [System.Text.UTF8Encoding]::new($false))
Write-Host ("SAVED={0} overall_mean={1} pass_32={2}/{3}" -f $OutJson, $overallMean, $passCount, $results.Count)
