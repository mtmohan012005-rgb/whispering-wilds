$ErrorActionPreference = "Stop"
$wrpc = "D:\TheWhisperingWilds\WorldData\Scripts\wrpc_atomic.ps1"
$rawShotDir = "D:\TheWhisperingWilds\Saved\Screenshots\WindowsEditor"
$docShotDir = "D:\TheWhisperingWilds\Docs\World\Screenshots"

function Run-RPC([int]$t, [string]$code) {
  for ($attempt = 1; $attempt -le 2; $attempt++) {
    Remove-Item "D:\TheWhisperingWilds\Saved\WWRPC\cmd.json","D:\TheWhisperingWilds\Saved\WWRPC\res.json" -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 120
    $out = & $wrpc -TimeoutSec $t -Code $code
    if ($LASTEXITCODE -eq 0 -and -not ($out -match "TIMEOUT waiting")) { return $out }
  }
  throw "RPC failed after retry: $out"
}

Run-RPC 45 "import unreal; les = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem); les.editor_request_begin_play() if not les.is_in_play_in_editor() else None; result='ok'" | Out-Null
Start-Sleep -Seconds 6
for ($i = 0; $i -lt 20; $i++) {
  $ok = Run-RPC 25 "import unreal; w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(); pc = unreal.GameplayStatics.get_player_controller(w, 0) if w else None; result = bool(w and pc and pc.get_controlled_pawn())"
  if ($ok -eq "True") { break }
  Start-Sleep -Seconds 2
}

Run-RPC 60 @"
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
    for sa in pawn.get_components_by_class(unreal.SpringArmComponent):
        sa.set_editor_property('do_collision_test', False)
    cm = pawn.get_component_by_class(unreal.CharacterMovementComponent)
    if cm: cm.set_movement_mode(unreal.MovementMode.MOVE_FLYING)
p0 = unreal.Vector(-532202.0, -86012.0, 70645.0)
p1 = unreal.Vector(-528002.0, -81812.0, 69343.0)
rot = unreal.MathLibrary.find_look_at_rotation(p0, p1)
if pawn: pawn.set_actor_location_and_rotation(p0, rot, False, False)
pc.set_control_rotation(rot)
unreal.GameplayStatics.flush_level_streaming(w)
result = 'ready'
"@ | Out-Null
Start-Sleep -Seconds 5

# Capture stat unit + stat gpu screenshot for visual profiling evidence
Remove-Item (Join-Path $rawShotDir "s5f_c3b_statgpu.png") -Force -ErrorAction SilentlyContinue
Run-RPC 30 "import unreal; w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(); unreal.SystemLibrary.execute_console_command(w, 'stat unit'); unreal.SystemLibrary.execute_console_command(w, 'stat gpu'); result='stats'" | Out-Null
Start-Sleep -Seconds 3
Run-RPC 35 "import unreal; unreal.AutomationLibrary.take_high_res_screenshot(1280, 720, 's5f_c3b_statgpu.png', None, False, False, unreal.ComparisonTolerance.LOW, '', 0.0, True); result='shot'" | Out-Null
for ($si = 0; $si -lt 20; $si++) {
  if (Test-Path (Join-Path $rawShotDir "s5f_c3b_statgpu.png")) { break }
  Start-Sleep -Milliseconds 400
}
Start-Sleep -Seconds 1
if (Test-Path (Join-Path $rawShotDir "s5f_c3b_statgpu.png")) { Copy-Item (Join-Path $rawShotDir "s5f_c3b_statgpu.png") (Join-Path $docShotDir "s5f_c3b_statgpu.png") -Force }
Run-RPC 20 "import unreal; w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(); unreal.SystemLibrary.execute_console_command(w, 'stat gpu'); unreal.SystemLibrary.execute_console_command(w, 'stat unit'); result='off'" | Out-Null

# Controlled single-variable A/B toggles at SandalwoodWest (always restore after each!)
$tests = @(
  @{ name="BASE";             on="";                                  off="" },
  @{ name="NO_VOLCLOUD";      on="r.VolumetricCloud 0";               off="r.VolumetricCloud 1" },
  @{ name="NO_SKYATMO";       on="r.SkyAtmosphere 0";                 off="r.SkyAtmosphere 1" },
  @{ name="NO_STATICMESH";    on="ShowFlag.StaticMeshes 0";           off="ShowFlag.StaticMeshes 1" },
  @{ name="NO_LANDSCAPE";     on="ShowFlag.Landscape 0";              off="ShowFlag.Landscape 1" },
  @{ name="NO_SHADOWS";       on="ShowFlag.DynamicShadows 0";         off="ShowFlag.DynamicShadows 1" },
  @{ name="NO_FOG";           on="ShowFlag.Fog 0";                    off="ShowFlag.Fog 1" },
  @{ name="NO_POSTPROC";      on="ShowFlag.PostProcessing 0";         off="ShowFlag.PostProcessing 1" },
  @{ name="NO_MOTIONBLUR";    on="r.MotionBlurQuality 0";             off="r.MotionBlurQuality 4" },
  @{ name="NO_BLOOM";         on="r.BloomQuality 0";                  off="r.BloomQuality 4" },
  @{ name="NO_AA";            on="r.AntiAliasingMethod 0";            off="r.AntiAliasingMethod 2" },
  @{ name="SCREENPCT_75";     on="r.ScreenPercentage 75";             off="r.ScreenPercentage 100" },
  @{ name="NO_TRANSLUCENCY";  on="ShowFlag.Translucency 0";           off="ShowFlag.Translucency 1" },
  @{ name="BASE_RECHECK";     on="";                                  off="" }
)

$prof = @()
foreach ($t in $tests) {
  $outFile = "D:\TheWhisperingWilds\Saved\WWRPC\prof_step.json"
  if (Test-Path $outFile) { Remove-Item $outFile -Force }
  Run-RPC 35 @"
import unreal, json
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
cmd_on = '$($t.on)'
if cmd_on:
    unreal.SystemLibrary.execute_console_command(w, cmd_on)
dts = []
skip = [0]
handle = [None]
def cb(_d):
    if skip[0] < 6:
        skip[0] += 1
        return
    dts.append(float(unreal.GameplayStatics.get_world_delta_seconds(w)) * 1000.0)
    if len(dts) >= 30:
        s = sorted(dts)
        avg = sum(s) / len(s)
        with open(r'D:\TheWhisperingWilds\Saved\WWRPC\prof_step.json', 'w') as f:
            json.dump({'name': '$($t.name)', 'avg_ms': round(avg, 2), 'min_ms': round(s[0], 2), 'max_ms': round(s[-1], 2), 'fps': round(1000.0/avg, 2)}, f)
        cmd_off = '$($t.off)'
        if cmd_off:
            unreal.SystemLibrary.execute_console_command(w, cmd_off)
        unreal.unregister_slate_post_tick_callback(handle[0])
handle[0] = unreal.register_slate_post_tick_callback(cb)
result = 'run'
"@ | Out-Null
  for ($wi = 0; $wi -lt 100; $wi++) {
    Start-Sleep -Milliseconds 250
    if (Test-Path $outFile) { break }
  }
  $o = Get-Content -Raw $outFile | ConvertFrom-Json
  Write-Output ("PROF {0,-16} avg={1,6:N2}ms  fps={2,5:N2}  min={3,5:N2}  max={4,6:N2}" -f $o.name, $o.avg_ms, $o.fps, $o.min_ms, $o.max_ms)
  $prof += $o
}

# Save profiling JSON (LF, no BOM)
$jsonPath = "D:\TheWhisperingWilds\WorldData\Derived\stage5f_c3b_ab_profiling.json"
$txt = ($prof | ConvertTo-Json -Depth 4) -replace "`r`n", "`n"
[System.IO.File]::WriteAllText($jsonPath, ($txt.TrimEnd() + "`n"), [System.Text.UTF8Encoding]::new($false))

Run-RPC 35 "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_end_play(); result='end'" | Out-Null
Write-Output "SAVED=$jsonPath"
