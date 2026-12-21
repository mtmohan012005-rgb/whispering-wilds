param([string]$OnlyShots = "")
$ErrorActionPreference = "Stop"
$wrpc = "D:\TheWhisperingWilds\WorldData\Scripts\wrpc_atomic.ps1"
$rawShotDir = "D:\TheWhisperingWilds\Saved\Screenshots\WindowsEditor"
$docShotDir = "D:\TheWhisperingWilds\Docs\World\Screenshots"
New-Item -ItemType Directory -Force -Path $docShotDir | Out-Null

function Run-RPC([int]$t, [string]$code) {
  for ($attempt = 1; $attempt -le 2; $attempt++) {
    Remove-Item "D:\TheWhisperingWilds\Saved\WWRPC\cmd.json","D:\TheWhisperingWilds\Saved\WWRPC\res.json" -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 120
    $out = & $wrpc -TimeoutSec $t -Code $code
    if ($LASTEXITCODE -eq 0 -and -not ($out -match "TIMEOUT waiting")) { return $out }
  }
  throw "RPC failed: $out"
}

Run-RPC 45 "import unreal; les = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem); les.editor_request_begin_play() if not les.is_in_play_in_editor() else None; result='ok'" | Out-Null
Start-Sleep -Seconds 6
for ($i = 0; $i -lt 25; $i++) {
  $ok = Run-RPC 25 "import unreal; w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(); pc = unreal.GameplayStatics.get_player_controller(w, 0) if w else None; result = bool(w and pc and pc.get_controlled_pawn())"
  if ($ok -eq "True") { break }
  Start-Sleep -Seconds 2
}

Run-RPC 45 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
unreal.SystemLibrary.execute_console_command(w, 'Slate.bAllowThrottling 0')
unreal.SystemLibrary.execute_console_command(w, 'r.ScreenPercentage 100')
unreal.SystemLibrary.execute_console_command(w, 'wp.Runtime.OverrideRuntimeSpatialHashLoadingRange -grid=0 -range=260000')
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
result = 'ready'
"@ | Out-Null

$shots = @(
  @{ n="s5f_c4_01_cheyyaru_river.png";        tx=-858405;  ty= 953092; tz=36261; ox= 14000; oy= 14000; oz= 5200; actor="" },
  @{ n="s5f_c4_02_komutteri_lake.png";        tx= 270564;  ty=-542918; tz=69412; ox=-26000; oy= 18000; oz= 9500; actor="" },
  @{ n="s5f_c4_03_alangayam_osm_lake.png";    tx=-1244823; ty=-895129; tz=49093; ox= 32000; oy= 24000; oz=11000; actor="" },
  @{ n="s5f_c4_04_sh215_ghat_hairpins.png";   tx= 797174;  ty=  47476; tz=68027; ox=-18000; oy=-15000; oz= 7200; actor="" },
  @{ n="s5f_c4_05_sh215_verified_bridge.png"; tx= 215703;  ty=-502118; tz=69688; ox=  2400; oy=  3000; oz=  950; actor="Bridge_JVD_OSM_531345106" },
  @{ n="s5f_c4_06_periya_ar_beema_road.png";  tx= -67003;  ty=-621049; tz=71800; ox= 11000; oy=-12000; oz= 5200; actor="" },
  @{ n="s5f_c4_07_dem_inferred_se.png";       tx= 828800;  ty= 772800; tz=24255; ox= 16000; oy= 14000; oz= 4800; actor="" },
  @{ n="s5f_c4_08_kavalur_lakes_sh215.png";   tx=-513384;  ty=-379204; tz=67987; ox= 38000; oy= 26000; oz=14500; actor="" }
)

if ($OnlyShots) {
  $want = $OnlyShots.Split(",") | ForEach-Object { $_.Trim() }
  $shots = @($shots | Where-Object { $nm = $_.n; ($want | Where-Object { $nm -match "s5f_c4_$_" }).Count -gt 0 })
}

foreach ($s in $shots) {
  $rp = Join-Path $rawShotDir $s.n
  Remove-Item $rp -Force -ErrorAction SilentlyContinue
  $shotInfo = Run-RPC 60 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
tx, ty, tz = float($($s.tx)), float($($s.ty)), float($($s.tz))
cx, cy = tx + float($($s.ox)), ty + float($($s.oy))
cz = tz + float($($s.oz))
p0 = unreal.Vector(cx, cy, cz)
p1 = unreal.Vector(tx, ty, tz + 60.0)
rot = unreal.MathLibrary.find_look_at_rotation(p0, p1)
if pawn:
    pawn.set_actor_location_and_rotation(p0, rot, False, False)
    cm = pawn.get_component_by_class(unreal.CharacterMovementComponent)
    if cm: cm.stop_movement_immediately()
pc.set_control_rotation(rot)
unreal.GameplayStatics.flush_level_streaming(w)
# After streaming wait target Z only raises cz if ground under camera is actually higher
hc = unreal.SystemLibrary.line_trace_single(w, unreal.Vector(cx, cy, 220000.0), unreal.Vector(cx, cy, -20000.0), unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True)
if hc and hc.to_tuple()[0]:
    cz_g = float(hc.to_tuple()[4].z)
    if cz_g + 450.0 > cz:
        cz = cz_g + float($($s.oz))
        p0 = unreal.Vector(cx, cy, cz)
        rot = unreal.MathLibrary.find_look_at_rotation(p0, p1)
        if pawn: pawn.set_actor_location_and_rotation(p0, rot, False, False)
        pc.set_control_rotation(rot)
ploc = pawn.get_actor_location() if pawn else p0
result = {'tz': round(tz, 1), 'cz': round(cz, 1), 'pz': round(ploc.z, 1), 'tx': round(tx, 1), 'ty': round(ty, 1)}
"@
  if ($shotInfo -match "ERROR:") { throw "Shot $($s.n) RPC error: $shotInfo" }
  Start-Sleep -Seconds 7
  Run-RPC 35 "import unreal; unreal.AutomationLibrary.take_high_res_screenshot(1280, 720, '$($s.n)', None, False, False, unreal.ComparisonTolerance.LOW, '', 0.0, True); result='s'" | Out-Null
  for ($si = 0; $si -lt 20; $si++) {
    if (Test-Path $rp) { break }
    Start-Sleep -Milliseconds 400
  }
  Start-Sleep -Seconds 1
  if (Test-Path $rp) { Copy-Item $rp (Join-Path $docShotDir $s.n) -Force }
  Write-Output ("SHOT {0} size={1} info={2}" -f $s.n, (Get-Item (Join-Path $docShotDir $s.n)).Length, $shotInfo)
}

Run-RPC 35 "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_end_play(); result='end'" | Out-Null
