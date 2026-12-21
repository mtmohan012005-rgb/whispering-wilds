# Stage 5F Checkpoint 3: 5-Zone Intel UHD PIE Performance Benchmark + Clean PIE Shots + Wind Check
# Methodology matches Stage 5E (1280x720, D3D11 SM5, Slate.bAllowThrottling 0, t.MaxFPS 0,
# r.ScreenPercentage 100, wp.Runtime.OverrideRuntimeSpatialHashLoadingRange -grid=0 -range=128000, 30 frames).
$ErrorActionPreference = "Stop"
$wrpc = "D:\TheWhisperingWilds\WorldData\Scripts\wrpc_atomic.ps1"
$rawShotDir = "D:\TheWhisperingWilds\Saved\Screenshots\WindowsEditor"
$docShotDir = "D:\TheWhisperingWilds\Docs\World\Screenshots"
New-Item -ItemType Directory -Force -Path $docShotDir | Out-Null
Remove-Item (Join-Path $rawShotDir "s5f_c3_pie_*.png"),(Join-Path $rawShotDir "s5f_c3_elev_*.png"),(Join-Path $rawShotDir "s5f_c3_roots_*.png") -Force -ErrorAction SilentlyContinue

function Invoke-SafeWRPC([int]$TimeoutSec, [string]$Code) {
  for ($attempt = 1; $attempt -le 2; $attempt++) {
    Remove-Item "D:\TheWhisperingWilds\Saved\WWRPC\cmd.json","D:\TheWhisperingWilds\Saved\WWRPC\res.json" -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 120
    $out = & $wrpc -TimeoutSec $TimeoutSec -Code $Code
    if ($LASTEXITCODE -eq 0 -and -not ($out -match "TIMEOUT waiting for editor RPC")) { return $out }
  }
  throw "WWRPC failed after retry: $out"
}

function Wait-WPReady([int]$sec = 3) {
  Start-Sleep -Seconds $sec
  for ($i = 0; $i -lt 15; $i++) {
    $r = Invoke-SafeWRPC 20 "import unreal; w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(); unreal.GameplayStatics.flush_level_streaming(w); result = 'ok'"
    if ($r -match "ok") { break }
    Start-Sleep -Seconds 1
  }
}

# Start PIE on L_TN_JavadiHills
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
for ($i = 0; $i -lt 30; $i++) {
  $ok = Invoke-SafeWRPC 25 "import unreal; w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(); pc = unreal.GameplayStatics.get_player_controller(w, 0) if w else None; result = bool(w and pc and pc.get_controlled_pawn())"
  if ($ok -eq "True") { $started = $true; break }
  Start-Sleep -Seconds 2
}
if (-not $started) { throw "PIE failed to start on L_TN_JavadiHills" }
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
    cm = pawn.get_component_by_class(unreal.CharacterMovementComponent)
    if cm: cm.set_movement_mode(unreal.MovementMode.MOVE_FLYING)
result = 'pie_configured'
"@ | Out-Null

# Live MPC_Environment wind parameter test (verify writable at runtime & restored to 0.15)
$windTest = Invoke-SafeWRPC 35 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
mpc = unreal.load_asset('/Game/TheWhisperingWilds/World/Environment/MPC_Environment')
v0 = unreal.MaterialLibrary.get_scalar_parameter_value(w, mpc, 'WindStrength')
unreal.MaterialLibrary.set_scalar_parameter_value(w, mpc, 'WindStrength', 0.85)
v_high = unreal.MaterialLibrary.get_scalar_parameter_value(w, mpc, 'WindStrength')
unreal.MaterialLibrary.set_scalar_parameter_value(w, mpc, 'WindStrength', 0.15)
v_rest = unreal.MaterialLibrary.get_scalar_parameter_value(w, mpc, 'WindStrength')
result = {'initial': round(float(v0), 3), 'gust': round(float(v_high), 3), 'restored': round(float(v_rest), 3)}
"@
Write-Output "MPC_WIND_TEST=$windTest"

$bgLoad = Get-Process | Where-Object { $_.ProcessName -match "Roblox|chrome" } | Select-Object ProcessName, @{N='MemMB';E={[math]::Round($_.WorkingSet64/1MB,1)}} | ConvertTo-Json -Compress
$osMem = Get-CimInstance Win32_OperatingSystem | Select-Object @{N='TotalMB';E={[math]::Round($_.TotalVisibleMemorySize/1024,1)}}, @{N='FreeMB';E={[math]::Round($_.FreePhysicalMemory/1024,1)}} | ConvertTo-Json -Compress
Write-Output "SYS_MEM=$osMem BG=$bgLoad"

$results = @()

function Bench-Zone($zname, $cx, $cy, $cz, $tx, $ty, $tz, $shotName) {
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
  Start-Sleep -Seconds 5
  Wait-WPReady 2
  Start-Sleep -Seconds 1

  if ($shotName) {
    Invoke-SafeWRPC 35 "import unreal; unreal.AutomationLibrary.take_high_res_screenshot(1280, 720, '$shotName', None, False, False, unreal.ComparisonTolerance.LOW, '', 0.0, True); result='shot'" | Out-Null
    Start-Sleep -Seconds 2
  }

  $benchOut = "D:\TheWhisperingWilds\Saved\WWRPC\bench_jvd.json"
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
            'zone': '$zname',
            'pos': [round(p_cur.x, 1), round(p_cur.y, 1), round(p_cur.z, 1)],
            'avg_ms': round(avg, 2), 'min_ms': round(s[0], 2), 'max_ms': round(s[-1], 2), 'fps': round(fps, 1),
            'actors': len(all_a), 'proxies': len(proxies), 'proxy_sample': proxies[:4], 'pcg_inst': pcg_inst,
        }
        with open(r'D:\TheWhisperingWilds\Saved\WWRPC\bench_jvd.json', 'w') as f:
            json.dump(payload, f)
        unreal.unregister_slate_post_tick_callback(handle[0])
handle[0] = unreal.register_slate_post_tick_callback(tick_cb)
result = 'sampling'
"@ | Out-Null
  for ($wi = 0; $wi -lt 100; $wi++) {
    Start-Sleep -Milliseconds 300
    if (Test-Path $benchOut) { break }
  }
  if (-not (Test-Path $benchOut)) { throw "Bench timed out on $zname" }
  $obj = Get-Content -Raw $benchOut | ConvertFrom-Json
  $memMb = [math]::Round((Get-Process UnrealEditor | Select-Object -First 1 -ExpandProperty WorkingSet64) / 1MB, 1)
  $obj | Add-Member -NotePropertyName mem_mb -NotePropertyValue $memMb -Force
  Write-Output ("BENCH_JVD_{0} mem_mb={1}: {2}" -f $zname, $memMb, ($obj | ConvertTo-Json -Compress))
  $script:results += $obj
}

Bench-Zone "SandalwoodWest"             -532202  -86012  70645  -528002  -81812  69343  "s5f_c3_pie_01_sandalwood.png"
Bench-Zone "BambooBeemaValley"            83102 -635033  67352    87302 -630833  66408  "s5f_c3_pie_02_bamboo.png"
Bench-Zone "AgricultureJamunamarathur"   389054 -305805  76185   393254 -301605  75142  "s5f_c3_pie_03_agriculture.png"
Bench-Zone "KomutteriRiverbank"          293058 -550226  70948   297258 -546026  70695  "s5f_c3_pie_04_komutteri.png"
Bench-Zone "EastEscarpmentRocky"         822198  331667  73989   826398  335867  78026  "s5f_c3_pie_05_rocky_ridge.png"

function Capture-ViewOnly($cx, $cy, $cz, $tx, $ty, $tz, $shotName) {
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
  Start-Sleep -Seconds 4
  Wait-WPReady 2
  Invoke-SafeWRPC 35 "import unreal; unreal.AutomationLibrary.take_high_res_screenshot(1280, 720, '$shotName', None, False, False, unreal.ComparisonTolerance.LOW, '', 0.0, True); result='shot'" | Out-Null
  Start-Sleep -Seconds 2
}

# Elevated viewpoints showing organic Perlin2D groves, natural sunlit clearings, and slope transitions
Capture-ViewOnly -552002 -105812 83538 -525002  -78812 69363 "s5f_c3_elev_01_sandalwood_groves.png"
Capture-ViewOnly  617477 -240317 87170  644477 -213317 75870 "s5f_c3_elev_02_dry_deciduous_canopy.png"
Capture-ViewOnly   63302 -654833 77728   90302 -627833 66428 "s5f_c3_elev_03_bamboo_valley.png"
Capture-ViewOnly  802398  311867 89346  829398  338867 78046 "s5f_c3_elev_04_rocky_escarpment.png"
Capture-ViewOnly -532138 -185580 71378 -531718 -185160 71265 "s5f_c3_roots_closeup.png"

Invoke-SafeWRPC 35 "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_end_play(); result='end'" | Out-Null
Start-Sleep -Seconds 2

# Save benchmark JSON
$meanFps = [math]::Round(($results | Measure-Object fps -Average).Average, 2)
$meanMs = [math]::Round(($results | Measure-Object avg_ms -Average).Average, 2)
$peakMem = [math]::Round(($results | Measure-Object mem_mb -Maximum).Maximum, 1)
$meanMem = [math]::Round(($results | Measure-Object mem_mb -Average).Average, 1)
$summary = [PSCustomObject]@{
  hardware = "Acer One Z14-55N (Intel Core i3-N305, Intel UHD Graphics, 7.75 GiB RAM)"
  resolution = "1280x720"
  rhi = "D3D11 SM5"
  stage5e_baseline_fps = 36.78
  sys_mem_snapshot = $osMem
  background_load = $bgLoad
  mean_fps = $meanFps
  mean_frame_ms = $meanMs
  mean_mem_mb = $meanMem
  peak_mem_mb = $peakMem
  zones = $results
}
$jsonOut = "D:\TheWhisperingWilds\WorldData\Derived\stage5f_c3_performance_benchmark.json"
$summary | ConvertTo-Json -Depth 6 | Set-Content -Path $jsonOut -Encoding UTF8
Write-Output "SAVED_BENCH=$jsonOut mean_fps=$meanFps mean_ms=$meanMs peak_mem=$peakMem"

foreach ($f in Get-ChildItem (Join-Path $rawShotDir "s5f_c3_pie_*.png"),(Join-Path $rawShotDir "s5f_c3_elev_*.png"),(Join-Path $rawShotDir "s5f_c3_roots_*.png") -ErrorAction SilentlyContinue) {
  Copy-Item $f.FullName (Join-Path $docShotDir $f.Name) -Force
}
Get-ChildItem (Join-Path $docShotDir "s5f_c3_pie_*.png"),(Join-Path $docShotDir "s5f_c3_elev_*.png"),(Join-Path $docShotDir "s5f_c3_roots_*.png") -ErrorAction SilentlyContinue | Select-Object Name, Length
