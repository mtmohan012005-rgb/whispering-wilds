$ErrorActionPreference = "Stop"
$wrpc = "D:\TheWhisperingWilds\WorldData\Scripts\wrpc_atomic.ps1"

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
Start-Sleep -Seconds 4

$cases = @(
  @{ n="V0_BASE";          mat="orig"; h=10.0; b=5.0; tsm=350.0; tm=50.0; vs=1.0;  ss=1.0;  st=0.005; cmd="" },
  @{ n="V1_MI_TN_5E";      mat="tn";   h=5.5;  b=3.2; tsm=340.0; tm=50.0; vs=1.0;  ss=1.0;  st=0.005; cmd="" },
  @{ n="V2_SAMPLES_050";   mat="tn";   h=5.5;  b=3.2; tsm=340.0; tm=35.0; vs=0.5;  ss=0.5;  st=0.05;  cmd="" },
  @{ n="V3_SAMPLES_025";   mat="tn";   h=5.5;  b=3.2; tsm=340.0; tm=25.0; vs=0.25; ss=0.25; st=0.10;  cmd="" },
  @{ n="V4_V2_EMPTY_SKIP"; mat="tn";   h=5.5;  b=3.2; tsm=340.0; tm=35.0; vs=0.5;  ss=0.5;  st=0.05;  cmd="r.VolumetricCloud.EmptySpaceSkipping 1" },
  @{ n="V5_V2_MAXRAY_96";  mat="tn";   h=5.5;  b=3.2; tsm=340.0; tm=35.0; vs=0.5;  ss=0.5;  st=0.05;  cmd="r.VolumetricCloud.ViewRaySampleMaxCount 96;r.VolumetricCloud.Shadow.ViewRaySampleMaxCount 16" },
  @{ n="V6_V3_MAXRAY_48";  mat="tn";   h=5.5;  b=3.2; tsm=340.0; tm=22.0; vs=0.25; ss=0.25; st=0.10;  cmd="r.VolumetricCloud.ViewRaySampleMaxCount 48;r.VolumetricCloud.Shadow.ViewRaySampleMaxCount 8;r.VolumetricCloud.EmptySpaceSkipping 1" },
  @{ n="V7_NO_CLOUDS_BASE";mat="orig"; h=10.0; b=5.0; tsm=350.0; tm=50.0; vs=1.0;  ss=1.0;  st=0.005; cmd="r.VolumetricCloud 0" },
  @{ n="U1_NO_STATICMESH"; mat="orig"; h=10.0; b=5.0; tsm=350.0; tm=50.0; vs=1.0;  ss=1.0;  st=0.005; cmd="r.VolumetricCloud 0;ShowFlag.StaticMeshes 0" },
  @{ n="U2_NO_LANDSCAPE";  mat="orig"; h=10.0; b=5.0; tsm=350.0; tm=50.0; vs=1.0;  ss=1.0;  st=0.005; cmd="r.VolumetricCloud 0;ShowFlag.Landscape 0" },
  @{ n="U3_NO_SKYATMO";    mat="orig"; h=10.0; b=5.0; tsm=350.0; tm=50.0; vs=1.0;  ss=1.0;  st=0.005; cmd="r.VolumetricCloud 0;r.SkyAtmosphere 0" },
  @{ n="U4_NO_FOG";        mat="orig"; h=10.0; b=5.0; tsm=350.0; tm=50.0; vs=1.0;  ss=1.0;  st=0.005; cmd="r.VolumetricCloud 0;ShowFlag.Fog 0" },
  @{ n="U5_NO_AA";         mat="orig"; h=10.0; b=5.0; tsm=350.0; tm=50.0; vs=1.0;  ss=1.0;  st=0.005; cmd="r.VolumetricCloud 0;r.AntiAliasingMethod 0" },
  @{ n="U6_SCREENPCT_75";  mat="orig"; h=10.0; b=5.0; tsm=350.0; tm=50.0; vs=1.0;  ss=1.0;  st=0.005; cmd="r.VolumetricCloud 0;r.ScreenPercentage 75" }
)

$outRows = @()
foreach ($c in $cases) {
  $outFile = "D:\TheWhisperingWilds\Saved\WWRPC\vc_step.json"
  if (Test-Path $outFile) { Remove-Item $outFile -Force }
  Run-RPC 35 @"
import unreal, json
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
# Reset all flags/cvars cleanly before each case
for rc in ('r.VolumetricCloud 1', 'r.VolumetricCloud.EmptySpaceSkipping 0', 'r.VolumetricCloud.ViewRaySampleMaxCount 768', 'r.VolumetricCloud.Shadow.ViewRaySampleMaxCount 80', 'ShowFlag.StaticMeshes 1', 'ShowFlag.Landscape 1', 'r.SkyAtmosphere 1', 'ShowFlag.Fog 1', 'r.AntiAliasingMethod 2', 'r.ScreenPercentage 100'):
    unreal.SystemLibrary.execute_console_command(w, rc)
vc = unreal.GameplayStatics.get_actor_of_class(w, unreal.VolumetricCloud)
if vc:
    comp = vc.get_component_by_class(unreal.VolumetricCloudComponent)
    m_path = '/Game/TheWhisperingWilds/World/Environment/MI_TN_VolumetricClouds' if '$($c.mat)' == 'tn' else '/Engine/EngineSky/VolumetricClouds/m_SimpleVolumetricCloud_Inst'
    comp.set_material(unreal.load_asset(m_path))
    comp.set_layer_height(float($($c.h)))
    comp.set_layer_bottom_altitude(float($($c.b)))
    comp.set_tracing_start_max_distance(float($($c.tsm)))
    comp.set_tracing_max_distance(float($($c.tm)))
    comp.set_view_sample_count_scale(float($($c.vs)))
    comp.set_shadow_view_sample_count_scale(float($($c.ss)))
    comp.set_stop_tracing_transmittance_threshold(float($($c.st)))
cmds = '$($c.cmd)'
if cmds:
    for one in cmds.split(';'):
        unreal.SystemLibrary.execute_console_command(w, one)
dts = []
skip = [0]
handle = [None]
def cb(_d):
    if skip[0] < 8:
        skip[0] += 1
        return
    dts.append(float(unreal.GameplayStatics.get_world_delta_seconds(w)) * 1000.0)
    if len(dts) >= 35:
        s = sorted(dts)
        avg = sum(s) / len(s)
        with open(r'D:\TheWhisperingWilds\Saved\WWRPC\vc_step.json', 'w') as f:
            json.dump({'name': '$($c.n)', 'avg_ms': round(avg, 2), 'min_ms': round(s[0], 2), 'max_ms': round(s[-1], 2), 'fps': round(1000.0/avg, 2)}, f)
        unreal.unregister_slate_post_tick_callback(handle[0])
handle[0] = unreal.register_slate_post_tick_callback(cb)
result = 'run'
"@ | Out-Null
  for ($wi = 0; $wi -lt 100; $wi++) {
    Start-Sleep -Milliseconds 250
    if (Test-Path $outFile) { break }
  }
  $o = Get-Content -Raw $outFile | ConvertFrom-Json
  Write-Output ("VC_PROF {0,-18} avg={1,6:N2}ms  fps={2,5:N2}  min={3,5:N2}  max={4,6:N2}" -f $o.name, $o.avg_ms, $o.fps, $o.min_ms, $o.max_ms)
  $outRows += $o
}

# Reset flags cleanly and end PIE
Run-RPC 35 "import unreal; w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(); [unreal.SystemLibrary.execute_console_command(w, c) for c in ('r.VolumetricCloud 1', 'r.VolumetricCloud.EmptySpaceSkipping 0', 'r.VolumetricCloud.ViewRaySampleMaxCount 768', 'r.VolumetricCloud.Shadow.ViewRaySampleMaxCount 80', 'ShowFlag.StaticMeshes 1', 'ShowFlag.Landscape 1', 'r.SkyAtmosphere 1', 'ShowFlag.Fog 1', 'r.AntiAliasingMethod 2', 'r.ScreenPercentage 100')]; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_end_play(); result='end'" | Out-Null

$jsonPath = "D:\TheWhisperingWilds\WorldData\Derived\stage5f_c3b_cloud_and_foliage_breakdown.json"
$txt = ($outRows | ConvertTo-Json -Depth 4) -replace "`r`n", "`n"
[System.IO.File]::WriteAllText($jsonPath, ($txt.TrimEnd() + "`n"), [System.Text.UTF8Encoding]::new($false))
Write-Output "SAVED=$jsonPath"
