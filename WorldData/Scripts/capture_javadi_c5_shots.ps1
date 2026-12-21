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
result = 'ready'
"@ | Out-Null

# Exact DEM elevations in cm so cameras NEVER fall underground while WP streams
$shots = @(
  @{ n="s5f_c5_01_jamunamarathur_hub.png";    tx=  315436; ty=-513608; tz=71000; ox=  4200; oy=  4600; oz= 2400 },
  @{ n="s5f_c5_02_jamunamarathur_street.png"; tx=  314600; ty=-512900; tz=71000; ox=  1650; oy=  -650; oz=  460 },
  @{ n="s5f_c5_03_kavalanur_settlement.png";  tx= -465939; ty=-348505; tz=69070; ox=  4000; oy=  4200; oz= 2200 },
  @{ n="s5f_c5_04_alangayam_gateway.png";     tx=-1168049; ty=-803510; tz=50360; ox=  4200; oy=  4400; oz= 2300 },
  @{ n="s5f_c5_05_komattiyur_lakeview.png";   tx=  209524; ty=-560615; tz=70020; ox= -3600; oy=  3800; oz= 1900 },
  @{ n="s5f_c5_06_beema_viewpoint.png";       tx=  102000; ty=-598000; tz=65100; ox=  2400; oy=  2800; oz= 1200 },
  @{ n="s5f_c5_07_cheyyar_farmstead.png";     tx=  847600; ty= 749600; tz=24890; ox=  3600; oy=  3800; oz= 1750 },
  @{ n="s5f_c5_08_kavalur_outpost.png";       tx= -488000; ty=-268000; tz=69570; ox=  2600; oy=  2800; oz= 1250 }
)

if ($OnlyShots) {
  $want = $OnlyShots.Split(",") | ForEach-Object { $_.Trim() }
  $shots = @($shots | Where-Object { $nm = $_.n; ($want | Where-Object { $nm -match "s5f_c5_$_" }).Count -gt 0 })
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
p1 = unreal.Vector(tx, ty, tz + 140.0)
rot = unreal.MathLibrary.find_look_at_rotation(p0, p1)
if pawn:
    pawn.set_actor_location_and_rotation(p0, rot, False, False)
    cm = pawn.get_component_by_class(unreal.CharacterMovementComponent)
    if cm: cm.stop_movement_immediately()
pc.set_control_rotation(rot)
unreal.GameplayStatics.flush_level_streaming(w)
# Raise camera if actual ground directly underneath camera is higher than tz
hc = unreal.SystemLibrary.line_trace_single(w, unreal.Vector(cx, cy, 220000.0), unreal.Vector(cx, cy, -20000.0), unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True)
if hc and hc.to_tuple()[0]:
    cz_g = float(hc.to_tuple()[4].z)
    if cz_g + 260.0 > cz:
        cz = cz_g + max(380.0, float($($s.oz)))
        p0 = unreal.Vector(cx, cy, cz)
        rot = unreal.MathLibrary.find_look_at_rotation(p0, p1)
        if pawn: pawn.set_actor_location_and_rotation(p0, rot, False, False)
        pc.set_control_rotation(rot)
result = {'tz': round(tz, 1), 'cz': round(cz, 1)}
"@
  if ($shotInfo -match "ERROR:") { throw "Shot $($s.n) error: $shotInfo" }
  Start-Sleep -Seconds 9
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
