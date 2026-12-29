param(
  [string]$Tag = "c4_cold_reload",
  [string]$OutJson = "D:\TheWhisperingWilds\WorldData\Derived\stage5h_c4_performance_benchmark.json"
)
$ErrorActionPreference = "Stop"
$wrpc = "D:\TheWhisperingWilds\WorldData\Scripts\wrpc_atomic.ps1"

function Invoke-SafeWRPC([int]$TimeoutSec, [string]$Code) {
  $salt = "# bc4" + ("c" * (Get-Random -Minimum 3 -Maximum 40)) + " " + [Guid]::NewGuid().ToString("N")
  for ($attempt = 1; $attempt -le 2; $attempt++) {
    Remove-Item "D:\TheWhisperingWilds\Saved\WWRPC\cmd.json","D:\TheWhisperingWilds\Saved\WWRPC\res.json" -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 140
    $out = & $wrpc -TimeoutSec $TimeoutSec -Code ($salt + "a$attempt`n" + $Code)
    if ($LASTEXITCODE -eq 0 -and -not ($out -match "TIMEOUT waiting for editor RPC")) { return $out }
  }
  throw "WWRPC failed after retry: $out"
}

Invoke-SafeWRPC 45 "import unreal; les=unreal.get_editor_subsystem(unreal.LevelEditorSubsystem); les.editor_request_end_play() if les.is_in_play_in_editor() else None; result='ready'" | Out-Null
Start-Sleep -Seconds 2
Invoke-SafeWRPC 45 "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_begin_play(); result='begin'" | Out-Null
Start-Sleep -Seconds 5

for ($i = 0; $i -lt 25; $i++) {
  $ok = Invoke-SafeWRPC 25 "import unreal; w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(); pc = unreal.GameplayStatics.get_player_controller(w, 0) if w else None; result = bool(w and pc and pc.get_controlled_pawn())"
  if ($ok -eq "True") { break }
  Start-Sleep -Seconds 2
}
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
$results = @()

function Bench-Zone($zname, $cx, $cy, $zFallback, $altOffsetCm, $tx, $ty, $tgtOffsetCm) {
  Invoke-SafeWRPC 75 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
unreal.SystemLibrary.execute_console_command(w, 'wp.Runtime.OverrideRuntimeSpatialHashLoadingRange -grid=0 -range=128000')
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
if pawn: pawn.set_actor_location(unreal.Vector(float($cx), float($cy), float($zFallback) + 2500.0), False, False)
unreal.GameplayStatics.flush_level_streaming(w)
result = 'pre_moved'
"@ | Out-Null
  Start-Sleep -Seconds 5
  $camPos = Invoke-SafeWRPC 60 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
def gz(x, y):
    h = unreal.SystemLibrary.line_trace_single(w, unreal.Vector(x,y,250000.0), unreal.Vector(x,y,-20000.0), unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True)
    return float(h.to_tuple()[4].z) if (h and h.to_tuple()[0]) else float($zFallback)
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
  $benchOut = "D:\TheWhisperingWilds\Saved\WWRPC\bench_agy_c4.json"
  if (Test-Path $benchOut) { Remove-Item $benchOut -Force }
  Invoke-SafeWRPC 45 @"
import unreal, json
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
all_a = unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor)
proxies = sum(1 for a in all_a if 'LandscapeStreamingProxy' in a.get_class().get_name())
pcg_inst = 0
for a in all_a:
    for c in a.get_components_by_class(unreal.InstancedStaticMeshComponent):
        pcg_inst += int(c.get_instance_count())
dts = []
handle = [None]
def tick_cb(_delta):
    dts.append(float(unreal.GameplayStatics.get_world_delta_seconds(w)) * 1000.0)
    if len(dts) >= 40:
        s = sorted(dts)
        avg = sum(s) / len(s)
        payload = {
            'zone': '$zname', 'cam': $camPos[:3], 'tgt': $camPos[3:],
            'avg_ms': round(avg, 2), 'min_ms': round(s[0], 2), 'p95_ms': round(s[int(len(s)*0.95)], 2), 'max_ms': round(s[-1], 2),
            'fps': round(1000.0/avg if avg>0 else 0.0, 2), 'actors': len(all_a), 'proxies': proxies, 'pcg_inst': pcg_inst,
        }
        with open(r'D:\TheWhisperingWilds\Saved\WWRPC\bench_agy_c4.json', 'w', encoding='utf-8') as f:
            json.dump(payload, f)
        unreal.unregister_slate_post_tick_callback(handle[0])
handle[0] = unreal.register_slate_post_tick_callback(tick_cb)
result = 'sampling'
"@ | Out-Null
  for ($wi = 0; $wi -lt 120; $wi++) { Start-Sleep -Milliseconds 300; if (Test-Path $benchOut) { break } }
  if (-not (Test-Path $benchOut)) { throw "Bench timed out on $zname" }
  $obj = Get-Content -Raw $benchOut | ConvertFrom-Json
  $memMb = [math]::Round((Get-Process UnrealEditor | Select-Object -First 1 -ExpandProperty WorkingSet64) / 1MB, 1)
  $obj | Add-Member -NotePropertyName mem_mb -NotePropertyValue $memMb -Force
  Write-Output ("C4[{0}]_{1} fps={2} avg={3}ms p95={4}ms max={5}ms inst={6} px={7} mem={8}MB" -f $Tag, $zname, $obj.fps, $obj.avg_ms, $obj.p95_ms, $obj.max_ms, $obj.pcg_inst, $obj.proxies, $memMb)
  $script:results += $obj
}

# 5 matched C2 forest zones (using exact DEM fallback Z) + 2 C4 settlement zones!
Bench-Zone "EvergreenLow_Banatheertham" -428000  72000  59700 1800 -412000  88000  600
Bench-Zone "EvergreenMid_KalakkadW"     1052000 952000 120700 1900 1068000 968000  650
Bench-Zone "Shola_KodayarNorth"          152000 752000 129200 1600  168000 768000  500
Bench-Zone "Bamboo_PothigaiRavine"      -228000 352000  61400 1700 -212000 368000  550
Bench-Zone "Riparian_ThamirabaraniMid"   132000 -768000 22000 1400  148000 -752000 400
Bench-Zone "Papanasam_Village"           416800 -913500  8220 2200  412160 -918110 250
Bench-Zone "Manimuthar_PublicPrecinct"   893000 -301500  8300 2200  888500 -296500 250

Invoke-SafeWRPC 35 "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_end_play(); result='end'" | Out-Null
Start-Sleep -Seconds 2

$c2Five = $results[0..4]
$c2MeanFps = [math]::Round(($c2Five | Measure-Object fps -Average).Average, 2)
$meanFps = [math]::Round(($results | Measure-Object fps -Average).Average, 2)
$summary = [PSCustomObject]@{
  tag = $Tag
  timestamp = (Get-Date).ToString("o")
  hardware = "Acer One Z14-55N (Intel Core i3-N305, Intel UHD Graphics, 7.75 GiB RAM)"
  resolution = "1280x720"
  rhi = "D3D11 SM5"
  sys_total_mb = $totalMB
  sys_free_mb = $freeMB
  background_load = $bgProcs
  c2_matched_5zone_mean_fps = $c2MeanFps
  all_7zone_mean_fps = $meanFps
  mean_frame_ms = [math]::Round(($results | Measure-Object avg_ms -Average).Average, 2)
  worst_hitch_ms = [math]::Round(($results | Measure-Object max_ms -Maximum).Maximum, 2)
  mean_mem_mb = [math]::Round(($results | Measure-Object mem_mb -Average).Average, 1)
  peak_mem_mb = [math]::Round(($results | Measure-Object mem_mb -Maximum).Maximum, 1)
  zones = $results
}
[System.IO.File]::WriteAllText($OutJson, ((($summary | ConvertTo-Json -Depth 6) -replace "`r`n", "`n").TrimEnd() + "`n"), [System.Text.UTF8Encoding]::new($false))
Write-Output ("SAVED={0} c2_5zone={1} all_7zone={2} peak_mem={3}" -f $OutJson, $c2MeanFps, $meanFps, $summary.peak_mem_mb)
