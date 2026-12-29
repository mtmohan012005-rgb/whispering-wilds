param(
  [string]$Tag = "c2_initial",
  [string]$OutJson = "D:\TheWhisperingWilds\WorldData\Derived\stage5h_c2_performance_benchmark.json",
  [string]$ShotPrefix = "s5h_c2"
)
$ErrorActionPreference = "Stop"
$wrpc = "D:\TheWhisperingWilds\WorldData\Scripts\wrpc_atomic.ps1"
$rawShotDir = "D:\TheWhisperingWilds\Saved\Screenshots\WindowsEditor"
$docShotDir = "D:\TheWhisperingWilds\Docs\World\Screenshots"
New-Item -ItemType Directory -Force -Path $docShotDir | Out-Null

function Invoke-SafeWRPC([int]$TimeoutSec, [string]$Code) {
  $salt = "# bc2" + ("b" * (Get-Random -Minimum 3 -Maximum 40)) + " " + [Guid]::NewGuid().ToString("N")
  for ($attempt = 1; $attempt -le 2; $attempt++) {
    Remove-Item "D:\TheWhisperingWilds\Saved\WWRPC\cmd.json","D:\TheWhisperingWilds\Saved\WWRPC\res.json" -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 140
    $out = & $wrpc -TimeoutSec $TimeoutSec -Code ($salt + "a$attempt`n" + $Code)
    if ($LASTEXITCODE -eq 0 -and -not ($out -match "TIMEOUT waiting for editor RPC")) { return $out }
  }
  throw "WWRPC failed after retry: $out"
}

function Wait-WPReady([int]$sec = 2) {
  Start-Sleep -Seconds $sec
  for ($i = 0; $i -lt 15; $i++) {
    $r = Invoke-SafeWRPC 20 "import unreal; w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(); unreal.GameplayStatics.flush_level_streaming(w); result = 'ok'"
    if ($r -match "ok") { break }
    Start-Sleep -Seconds 1
  }
}

Invoke-SafeWRPC 60 @"
import unreal
les = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
if les.is_in_play_in_editor():
    les.editor_request_end_play()
result = 'ready'
"@ | Out-Null
Start-Sleep -Seconds 2

Invoke-SafeWRPC 45 "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_begin_play(); result='begin'" | Out-Null
Start-Sleep -Seconds 5

$started = $false
for ($i = 0; $i -lt 25; $i++) {
  $ok = Invoke-SafeWRPC 25 "import unreal; w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(); pc = unreal.GameplayStatics.get_player_controller(w, 0) if w else None; result = bool(w and pc and pc.get_controlled_pawn())"
  if ($ok -eq "True") { $started = $true; break }
  Start-Sleep -Seconds 2
}
if (-not $started) { throw "PIE failed to start on L_TN_Agasthyamalai" }
Start-Sleep -Seconds 3

Invoke-SafeWRPC 60 @"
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
        sa.set_editor_property('target_arm_length', 0.0)
        sa.set_editor_property('use_pawn_control_rotation', True)
    cm = pawn.get_component_by_class(unreal.CharacterMovementComponent)
    if cm: cm.set_movement_mode(unreal.MovementMode.MOVE_FLYING)
result = 'pie_configured'
"@ | Out-Null

$osInfo = Get-CimInstance Win32_OperatingSystem
$totalMB = [math]::Round($osInfo.TotalVisibleMemorySize/1024, 1)
$freeMB = [math]::Round($osInfo.FreePhysicalMemory/1024, 1)
$bgProcs = @(Get-Process RobloxPlayerBeta,chrome -ErrorAction SilentlyContinue | Group-Object Name | ForEach-Object {
  [PSCustomObject]@{ name = $_.Name; count = $_.Count; mem_mb = [math]::Round((($_.Group | Measure-Object WorkingSet64 -Sum).Sum / 1MB), 1) }
})
Write-Output ("SYS_MEM total={0}MB free={1}MB BG={2}" -f $totalMB, $freeMB, ($bgProcs | ConvertTo-Json -Compress))

$results = @()

function Bench-Zone($zname, $cx, $cy, $altOffsetCm, $tx, $ty, $tgtOffsetCm, $shotFile) {
  # Move near target first to stream terrain, trace actual ground height, then position cleanly above canopy/slope
  Invoke-SafeWRPC 75 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
unreal.SystemLibrary.execute_console_command(w, 'wp.Runtime.OverrideRuntimeSpatialHashLoadingRange -grid=0 -range=128000')
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
if pawn: pawn.set_actor_location(unreal.Vector(float($cx), float($cy), 180000.0), False, False)
unreal.GameplayStatics.flush_level_streaming(w)
result = 'pre_moved'
"@ | Out-Null
  Start-Sleep -Seconds 4
  Wait-WPReady 2
  $camPos = Invoke-SafeWRPC 60 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
def gz(x, y):
    h = unreal.SystemLibrary.line_trace_single(w, unreal.Vector(x,y,350000.0), unreal.Vector(x,y,-50000.0), unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True)
    return float(h.to_tuple()[4].z) if h else 60000.0
z0 = gz(float($cx), float($cy)) + float($altOffsetCm)
z1 = gz(float($tx), float($ty)) + float($tgtOffsetCm)
p0 = unreal.Vector(float($cx), float($cy), z0)
p1 = unreal.Vector(float($tx), float($ty), z1)
rot = unreal.MathLibrary.find_look_at_rotation(p0, p1)
if pawn: pawn.set_actor_location_and_rotation(p0, rot, False, False)
pc.set_control_rotation(rot)
unreal.GameplayStatics.flush_level_streaming(w)
result = [round(p0.x,1), round(p0.y,1), round(p0.z,1), round(p1.x,1), round(p1.y,1), round(p1.z,1)]
"@
  Start-Sleep -Seconds 3

  $benchOut = "D:\TheWhisperingWilds\Saved\WWRPC\bench_agy_c2.json"
  if (Test-Path $benchOut) { Remove-Item $benchOut -Force }
  Invoke-SafeWRPC 45 @"
import unreal, json
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
all_a = unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor)
proxies = [a.get_actor_label() for a in all_a if 'LandscapeStreamingProxy' in a.get_class().get_name()]
pcg_inst = 0
ism_comps = 0
shadow_ism = 0
for a in all_a:
    for c in a.get_components_by_class(unreal.InstancedStaticMeshComponent):
        cnt = int(c.get_instance_count())
        if cnt > 0:
            pcg_inst += cnt
            ism_comps += 1
            if bool(c.cast_shadow):
                shadow_ism += 1
dts = []
handle = [None]
def tick_cb(_delta):
    dts.append(float(unreal.GameplayStatics.get_world_delta_seconds(w)) * 1000.0)
    if len(dts) >= 40:
        s = sorted(dts)
        avg = sum(s) / len(s)
        p95 = s[int(len(s) * 0.95)]
        fps = 1000.0 / avg if avg > 0 else 0.0
        payload = {
            'zone': '$zname',
            'cam': $camPos[:3],
            'tgt': $camPos[3:],
            'avg_ms': round(avg, 2), 'min_ms': round(s[0], 2), 'p95_ms': round(p95, 2), 'max_ms': round(s[-1], 2),
            'fps': round(fps, 2), 'actors': len(all_a), 'proxies': len(proxies),
            'pcg_inst': pcg_inst, 'ism_comps': ism_comps, 'shadow_ism': shadow_ism,
        }
        with open(r'D:\TheWhisperingWilds\Saved\WWRPC\bench_agy_c2.json', 'w', encoding='utf-8') as f:
            json.dump(payload, f)
        unreal.unregister_slate_post_tick_callback(handle[0])
handle[0] = unreal.register_slate_post_tick_callback(tick_cb)
result = 'sampling'
"@ | Out-Null
  for ($wi = 0; $wi -lt 120; $wi++) {
    Start-Sleep -Milliseconds 300
    if (Test-Path $benchOut) { break }
  }
  if (-not (Test-Path $benchOut)) { throw "Bench timed out on $zname" }
  $obj = Get-Content -Raw $benchOut | ConvertFrom-Json
  $memMb = [math]::Round((Get-Process UnrealEditor | Select-Object -First 1 -ExpandProperty WorkingSet64) / 1MB, 1)
  $obj | Add-Member -NotePropertyName mem_mb -NotePropertyValue $memMb -Force
  Write-Output ("C2[{0}]_{1} fps={2} avg={3}ms p95={4}ms max={5}ms inst={6} ism={7}(sh={8}) px={9} mem={10}MB" -f $Tag, $zname, $obj.fps, $obj.avg_ms, $obj.p95_ms, $obj.max_ms, $obj.pcg_inst, $obj.ism_comps, $obj.shadow_ism, $obj.proxies, $memMb)
  $script:results += $obj

  if ($shotFile -ne "") {
    Invoke-SafeWRPC 35 "import unreal; unreal.AutomationLibrary.take_high_res_screenshot(1280, 720, '$shotFile', None, False, False, unreal.ComparisonTolerance.LOW, '', 0.0, True); result='shot'" | Out-Null
    $rp = Join-Path $rawShotDir $shotFile
    for ($si = 0; $si -lt 25; $si++) {
      if (Test-Path $rp) { break }
      Start-Sleep -Milliseconds 400
    }
    Start-Sleep -Seconds 1
    if (Test-Path $rp) { Copy-Item $rp (Join-Path $docShotDir $shotFile) -Force }
  }
}

# 5 benchmark zones (and capture biome shots simultaneously) + 2 extra biome shots (grassland + semi-evergreen/bamboo)
Bench-Zone "EvergreenLow_Banatheertham" -428000  72000 1800 -412000  88000  600 "${ShotPrefix}_02_evergreen_lowland.png"
Bench-Zone "EvergreenMid_KalakkadW"     1052000 952000 1900 1068000 968000  650 "${ShotPrefix}_03_evergreen_mid.png"
Bench-Zone "Shola_KodayarNorth"          152000 752000 1600  168000 768000  500 "${ShotPrefix}_04_shola.png"
Bench-Zone "Bamboo_PothigaiRavine"      -228000 352000 1700 -212000 368000  550 "${ShotPrefix}_06_bamboo_cane.png"
Bench-Zone "Riparian_ThamirabaraniMid"   132000 -768000 1400 148000 -752000 400 "${ShotPrefix}_07_riparian.png"

# Extra visual screenshot: Montane Grassland (Kakkachi Ridge)
Invoke-SafeWRPC 75 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
if pawn: pawn.set_actor_location(unreal.Vector(432000.0, 932000.0, 180000.0), False, False)
unreal.GameplayStatics.flush_level_streaming(w)
result = 'ok'
"@ | Out-Null
Start-Sleep -Seconds 4
Invoke-SafeWRPC 60 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
def gz(x, y):
    h = unreal.SystemLibrary.line_trace_single(w, unreal.Vector(x,y,350000.0), unreal.Vector(x,y,-50000.0), unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True)
    return float(h.to_tuple()[4].z) if h else 125000.0
p0 = unreal.Vector(430000.0, 930000.0, gz(430000.0, 930000.0) + 1500.0)
p1 = unreal.Vector(448000.0, 948000.0, gz(448000.0, 948000.0) + 350.0)
rot = unreal.MathLibrary.find_look_at_rotation(p0, p1)
if pawn: pawn.set_actor_location_and_rotation(p0, rot, False, False)
pc.set_control_rotation(rot)
unreal.GameplayStatics.flush_level_streaming(w)
result = 'ok'
"@ | Out-Null
Start-Sleep -Seconds 3
Invoke-SafeWRPC 35 "import unreal; unreal.AutomationLibrary.take_high_res_screenshot(1280, 720, '${ShotPrefix}_05_montane_grassland.png', None, False, False, unreal.ComparisonTolerance.LOW, '', 0.0, True); result='shot'" | Out-Null
$rp5 = Join-Path $rawShotDir "${ShotPrefix}_05_montane_grassland.png"
for ($si = 0; $si -lt 25; $si++) { if (Test-Path $rp5) { break }; Start-Sleep -Milliseconds 400 }
Start-Sleep -Seconds 1
if (Test-Path $rp5) { Copy-Item $rp5 (Join-Path $docShotDir "${ShotPrefix}_05_montane_grassland.png") -Force }

Invoke-SafeWRPC 35 "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_end_play(); result='end'" | Out-Null
Start-Sleep -Seconds 2

$meanFps = [math]::Round(($results | Measure-Object fps -Average).Average, 2)
$meanMs = [math]::Round(($results | Measure-Object avg_ms -Average).Average, 2)
$worstMs = [math]::Round(($results | Measure-Object max_ms -Maximum).Maximum, 2)
$peakMem = [math]::Round(($results | Measure-Object mem_mb -Maximum).Maximum, 1)
$meanMem = [math]::Round(($results | Measure-Object mem_mb -Average).Average, 1)

$summary = [PSCustomObject]@{
  tag = $Tag
  timestamp = (Get-Date).ToString("o")
  hardware = "Acer One Z14-55N (Intel Core i3-N305, Intel UHD Graphics, 7.75 GiB RAM)"
  resolution = "1280x720"
  rhi = "D3D11 SM5"
  settings = "Slate.bAllowThrottling=0, t.MaxFPS=0, r.ScreenPercentage=100, wp.grid0.range=128000, 40 frames/zone"
  sys_total_mb = $totalMB
  sys_free_mb = $freeMB
  background_load = $bgProcs
  mean_fps = $meanFps
  mean_frame_ms = $meanMs
  worst_hitch_ms = $worstMs
  mean_mem_mb = $meanMem
  peak_mem_mb = $peakMem
  zones = $results
}
$jsonText = ($summary | ConvertTo-Json -Depth 6) -replace "`r`n", "`n"
[System.IO.File]::WriteAllText($OutJson, ($jsonText.TrimEnd() + "`n"), [System.Text.UTF8Encoding]::new($false))
Write-Output ("SAVED={0} mean_fps={1} mean_ms={2} worst_ms={3} mean_mem={4} peak_mem={5}" -f $OutJson, $meanFps, $meanMs, $worstMs, $meanMem, $peakMem)
