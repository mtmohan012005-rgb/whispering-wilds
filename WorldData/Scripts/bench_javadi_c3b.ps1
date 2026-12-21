param(
  [string]$Tag = "baseline",
  [string]$OutJson = "D:\TheWhisperingWilds\WorldData\Derived\stage5f_c3b_baseline.json",
  [string]$ShotPrefix = "s5f_c3b_base",
  [int]$CaptureShots = 1
)
$ErrorActionPreference = "Stop"
$wrpc = "D:\TheWhisperingWilds\WorldData\Scripts\wrpc_atomic.ps1"
$rawShotDir = "D:\TheWhisperingWilds\Saved\Screenshots\WindowsEditor"
$docShotDir = "D:\TheWhisperingWilds\Docs\World\Screenshots"
New-Item -ItemType Directory -Force -Path $docShotDir | Out-Null
if ($CaptureShots -eq 1 -and $ShotPrefix -ne "") {
  Remove-Item (Join-Path $rawShotDir "${ShotPrefix}_*.png") -Force -ErrorAction SilentlyContinue
}

function Invoke-SafeWRPC([int]$TimeoutSec, [string]$Code) {
  for ($attempt = 1; $attempt -le 2; $attempt++) {
    Remove-Item "D:\TheWhisperingWilds\Saved\WWRPC\cmd.json","D:\TheWhisperingWilds\Saved\WWRPC\res.json" -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 120
    $out = & $wrpc -TimeoutSec $TimeoutSec -Code $Code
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

# Start clean PIE (never pin editor actors beforehand!)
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

$osInfo = Get-CimInstance Win32_OperatingSystem
$totalMB = [math]::Round($osInfo.TotalVisibleMemorySize/1024, 1)
$freeMB = [math]::Round($osInfo.FreePhysicalMemory/1024, 1)
$bgProcs = @(Get-Process RobloxPlayerBeta,chrome -ErrorAction SilentlyContinue | Group-Object Name | ForEach-Object {
  [PSCustomObject]@{ name = $_.Name; count = $_.Count; mem_mb = [math]::Round((($_.Group | Measure-Object WorkingSet64 -Sum).Sum / 1MB), 1) }
})
Write-Output ("SYS_MEM total={0}MB free={1}MB BG={2}" -f $totalMB, $freeMB, ($bgProcs | ConvertTo-Json -Compress))

$results = @()

function Bench-Zone($zname, $cx, $cy, $cz, $tx, $ty, $tz, $shotFile) {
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
  Start-Sleep -Seconds 1

  $benchOut = "D:\TheWhisperingWilds\Saved\WWRPC\bench_c3b.json"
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
            'cam': [float($cx), float($cy), float($cz)],
            'tgt': [float($tx), float($ty), float($tz)],
            'avg_ms': round(avg, 2), 'min_ms': round(s[0], 2), 'p95_ms': round(p95, 2), 'max_ms': round(s[-1], 2),
            'fps': round(fps, 2), 'actors': len(all_a), 'proxies': len(proxies),
            'pcg_inst': pcg_inst, 'ism_comps': ism_comps, 'shadow_ism': shadow_ism,
        }
        with open(r'D:\TheWhisperingWilds\Saved\WWRPC\bench_c3b.json', 'w', encoding='utf-8') as f:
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
  Write-Output ("C3B[{0}]_{1} fps={2} avg={3}ms min={4}ms max={5}ms inst={6} ism={7}(sh={8}) mem={9}MB" -f $Tag, $zname, $obj.fps, $obj.avg_ms, $obj.min_ms, $obj.max_ms, $obj.pcg_inst, $obj.ism_comps, $obj.shadow_ism, $memMb)
  $script:results += $obj

  if ($CaptureShots -eq 1 -and $shotFile -ne "") {
    Invoke-SafeWRPC 35 "import unreal; unreal.AutomationLibrary.take_high_res_screenshot(1280, 720, '$shotFile', None, False, False, unreal.ComparisonTolerance.LOW, '', 0.0, True); result='shot'" | Out-Null
    $rp = Join-Path $rawShotDir $shotFile
    for ($si = 0; $si -lt 20; $si++) {
      if (Test-Path $rp) { break }
      Start-Sleep -Milliseconds 400
    }
    Start-Sleep -Seconds 1
    if (Test-Path $rp) { Copy-Item $rp (Join-Path $docShotDir $shotFile) -Force }
  }
}

# Exact same 5 dense-grove viewpoints from Checkpoint 3 + roots closeup + inward Sandalwood elevated view
Bench-Zone "SandalwoodWest"           -532202  -86012  70645  -528002  -81812  69343  "${ShotPrefix}_01_sandalwood.png"
Bench-Zone "BambooBeemaValley"          83102 -635033  67352    87302 -630833  66408  "${ShotPrefix}_02_bamboo.png"
Bench-Zone "AgricultureJamunamarathur" 389054 -305805  76185   393254 -301605  75142  "${ShotPrefix}_03_agriculture.png"
Bench-Zone "KomutteriRiverbank"        293058 -550226  70948   297258 -546026  70695  "${ShotPrefix}_04_komutteri.png"
Bench-Zone "EastEscarpmentRocky"       822198  331667  73989   826398  335867  78026  "${ShotPrefix}_05_rocky_ridge.png"

# Optional extra visual shots (no bench skew): exposed roots closeup & inward elevated grove/clearing view
if ($CaptureShots -eq 1 -and $ShotPrefix -ne "") {
  $extra = @(
    @{ n="${ShotPrefix}_06_roots_closeup.png"; cx=-532138; cy=-185580; cz=71378; tx=-531718; ty=-185160; tz=71265 },
    @{ n="${ShotPrefix}_07_elev_sandalwood.png"; cx=-526300; cy=-80770; cz=74700; tx=-540000; ty=-89100; tz=69500 }
  )
  foreach ($s in $extra) {
    Invoke-SafeWRPC 60 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
p0 = unreal.Vector(float($($s.cx)), float($($s.cy)), float($($s.cz)))
p1 = unreal.Vector(float($($s.tx)), float($($s.ty)), float($($s.tz)))
rot = unreal.MathLibrary.find_look_at_rotation(p0, p1)
if pawn: pawn.set_actor_location_and_rotation(p0, rot, False, False)
pc.set_control_rotation(rot)
unreal.GameplayStatics.flush_level_streaming(w)
result = 'moved'
"@ | Out-Null
    Start-Sleep -Seconds 3
    Invoke-SafeWRPC 35 "import unreal; unreal.AutomationLibrary.take_high_res_screenshot(1280, 720, '$($s.n)', None, False, False, unreal.ComparisonTolerance.LOW, '', 0.0, True); result='shot'" | Out-Null
    $rp = Join-Path $rawShotDir $s.n
    for ($si = 0; $si -lt 20; $si++) {
      if (Test-Path $rp) { break }
      Start-Sleep -Milliseconds 400
    }
    Start-Sleep -Seconds 1
    if (Test-Path $rp) { Copy-Item $rp (Join-Path $docShotDir $s.n) -Force }
  }
}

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
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)
[System.IO.File]::WriteAllText($OutJson, ($jsonText.TrimEnd(" ", "`t", "`r", "`n") + "`n"), $utf8NoBom)
Write-Output ("SAVED={0} mean_fps={1} mean_ms={2} worst_ms={3} mean_mem={4} peak_mem={5}" -f $OutJson, $meanFps, $meanMs, $worstMs, $meanMem, $peakMem)
