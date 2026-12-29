param([string]$OnlyShots = "")
$ErrorActionPreference = "Stop"
$wrpc = "D:\TheWhisperingWilds\WorldData\Scripts\wrpc_atomic.ps1"
$rawShotDir = "D:\TheWhisperingWilds\Saved\Screenshots\WindowsEditor"
$docShotDir = "D:\TheWhisperingWilds\Docs\World\Screenshots"
New-Item -ItemType Directory -Force -Path $docShotDir | Out-Null

function Run-RPC([int]$t, [string]$code) {
  $salt = "# " + ("s" * (Get-Random -Minimum 3 -Maximum 40)) + " " + [Guid]::NewGuid().ToString("N")
  $full = $salt + "`n" + $code
  for ($attempt = 1; $attempt -le 2; $attempt++) {
    Remove-Item "D:\TheWhisperingWilds\Saved\WWRPC\cmd.json","D:\TheWhisperingWilds\Saved\WWRPC\res.json" -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 150
    $out = & $wrpc -TimeoutSec $t -Code $full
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
unreal.SystemLibrary.execute_console_command(w, 'wp.Runtime.OverrideRuntimeSpatialHashLoadingRange -grid=0 -range=2600000')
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

Start-Sleep -Seconds 10

# Note: keep overview camera safely beneath template skydome ceiling (~450000 cm)
$shots = @(
  @{ n="s5h_c1_01_full_landscape.png";         cx= 1350000; cy=-1350000; cz=  295000; tx= -350000; ty=  250000; tz=  90000 },
  @{ n="s5h_c1_02_agasthyakoodam_crest.png";   cx= -450000; cy=  -50000; cz=  245000; tx= -926400; ty=  153600; tz= 175000 },
  @{ n="s5h_c1_03_karaiyar_banatheertham.png"; cx=  150000; cy= -280000; cz=  135000; tx= -235200; ty=   33600; tz=  32000 },
  @{ n="s5h_c1_04_servalar_mundanthurai.png";  cx=  180000; cy= -760000; cz=  115000; tx= -278400; ty= -664000; tz=  26000 },
  @{ n="s5h_c1_05_papanasam_agasthiyar.png";   cx=  680000; cy=-1120000; cz=   55000; tx=  369600; ty= -817600; tz=  15000 },
  @{ n="s5h_c1_06_manimuthar_manjolai.png";    cx= 1180000; cy= -520000; cz=   98000; tx=  838400; ty=  664000; tz=  94000 },
  @{ n="s5h_c1_07_upper_kodayar_sengal.png";   cx= 1120000; cy=  550000; cz=  185000; tx= 1516800; ty=  974400; tz=  62000 },
  @{ n="s5h_c1_08_material_blending.png";      cx=  650000; cy=  220000; cz=  160000; tx=  880000; ty=  450000; tz=  98000 }
)

if ($OnlyShots) {
  $want = $OnlyShots.Split(",") | ForEach-Object { $_.Trim() }
  $shots = @($shots | Where-Object { $nm = $_.n; ($want | Where-Object { $nm -match "s5h_c1_$_" }).Count -gt 0 })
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
