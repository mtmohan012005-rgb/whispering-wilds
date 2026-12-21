param([string]$OnlyShots = "")
$ErrorActionPreference = "Stop"
$wrpc = "D:\TheWhisperingWilds\WorldData\Scripts\wrpc_atomic.ps1"
$rawShotDir = "D:\TheWhisperingWilds\Saved\Screenshots\WindowsEditor"
$docShotDir = "D:\TheWhisperingWilds\Docs\World\Screenshots"
New-Item -ItemType Directory -Force -Path $docShotDir | Out-Null
Remove-Item (Join-Path $rawShotDir "s5g_c2_*.png") -Force -ErrorAction SilentlyContinue

function Run-RPC([int]$t, [string]$code) {
  for ($attempt = 1; $attempt -le 2; $attempt++) {
    Remove-Item "D:\TheWhisperingWilds\Saved\WWRPC\cmd.json","D:\TheWhisperingWilds\Saved\WWRPC\res.json" -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 120
    $out = & $wrpc -TimeoutSec $t -Code $code
    if ($LASTEXITCODE -eq 0 -and -not ($out -match "TIMEOUT waiting")) { return $out }
  }
  throw "RPC failed: $out"
}

# Pin actors read-only in editor? No, use PIE with large loading range so ALL 64 proxies render smoothly!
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
unreal.SystemLibrary.execute_console_command(w, 'wp.Runtime.OverrideRuntimeSpatialHashLoadingRange -grid=0 -range=1600000')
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

# Wait briefly for all proxies to stream in
Start-Sleep -Seconds 8

$shots = @(
  @{ n="s5g_c2_01_full_landscape.png";    cx= -900000; cy=  900000; cz=  360000; tx=   60000; ty= -200000; tz= 110000 },
  @{ n="s5g_c2_02_yercaud_lake_town.png"; cx= -175000; cy=  245000; cz=  178000; tx= -104000; ty=  130000; tz= 134700 },
  @{ n="s5g_c2_03_kiliyur_gorge.png";     cx= -385000; cy=  -25000; cz=  158000; tx= -250000; ty=   49000; tz= 124000 },
  @{ n="s5g_c2_04_ladys_seat_sh188.png";  cx= -465000; cy=  475000; cz=  162000; tx= -239000; ty=  271000; tz= 135000 },
  @{ n="s5g_c2_05_pagoda_point_east.png"; cx=  445000; cy=  460000; cz=  155000; tx=  207000; ty=  317000; tz= 132000 },
  @{ n="s5g_c2_06_servarayan_crest.png";  cx=  310000; cy= -180000; cz=  195000; tx=   20000; ty= -350000; tz= 160000 },
  @{ n="s5g_c2_07_kuppanur_foothill.png"; cx=  760000; cy=  620000; cz=   58000; tx=  207000; ty=  317000; tz= 125000 },
  @{ n="s5g_c2_08_material_blending.png"; cx= -340000; cy=  410000; cz=  148000; tx= -110000; ty=  180000; tz= 120000 }
)

if ($OnlyShots) {
  $want = $OnlyShots.Split(",") | ForEach-Object { $_.Trim() }
  $shots = @($shots | Where-Object { $nm = $_.n; ($want | Where-Object { $nm -match "s5g_c2_$_" }).Count -gt 0 })
}

foreach ($s in $shots) {
  $rp = Join-Path $rawShotDir $s.n
  Remove-Item $rp -Force -ErrorAction SilentlyContinue
  Run-RPC 60 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
p0 = unreal.Vector(float($($s.cx)), float($($s.cy)), float($($s.cz)))
p1 = unreal.Vector(float($($s.tx)), float($($s.ty)), float($($s.tz)))
rot = unreal.MathLibrary.find_look_at_rotation(p0, p1)
if pawn:
    pawn.set_actor_location_and_rotation(p0, rot, False, False)
pc.set_control_rotation(rot)
unreal.GameplayStatics.flush_level_streaming(w)
result = 'moved'
"@ | Out-Null
  Start-Sleep -Seconds 5
  Run-RPC 35 "import unreal; unreal.AutomationLibrary.take_high_res_screenshot(1280, 720, '$($s.n)', None, False, False, unreal.ComparisonTolerance.LOW, '', 0.0, True); result='s'" | Out-Null
  for ($si = 0; $si -lt 25; $si++) {
    if (Test-Path $rp) { break }
    Start-Sleep -Milliseconds 400
  }
  Start-Sleep -Seconds 1
  if (Test-Path $rp) { Copy-Item $rp (Join-Path $docShotDir $s.n) -Force }
  $dst = Join-Path $docShotDir $s.n
  $sz = if (Test-Path $dst) { (Get-Item $dst).Length } else { 0 }
  Write-Output ("SHOT {0} size={1}" -f $s.n, $sz)
}

Run-RPC 35 "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_end_play(); result='end'" | Out-Null
Start-Sleep -Seconds 2
Write-Output "ALL_SHOTS_DONE"
