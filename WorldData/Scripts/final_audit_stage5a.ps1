$ErrorActionPreference = "Stop"
$wrpc = "D:\TheWhisperingWilds\WorldData\Scripts\wrpc_atomic.ps1"
$logPath = "D:\TheWhisperingWilds\Saved\Logs\TheWhisperingWilds.log"

# 1. Check DefaultEngine.ini preserved
$iniLines = Select-String -Path "D:\TheWhisperingWilds\Config\DefaultEngine.ini" -Pattern "EditorStartupMap|GameDefaultMap|Nanite|DynamicGlobalIlluminationMethod" | ForEach-Object { $_.Line.Trim() }
Write-Output ("DEFAULT_ENGINE_INI=" + ($iniLines -join " | "))

# 2. Check Editor state, Stage 4 assets, Stage 5A assets, and run MAP CHECK on L_TN_WesternGhats
$logStartLines = (Get-Content $logPath).Count

$edAudit = & $wrpc -TimeoutSec 60 -Code @"
import unreal
eal = unreal.EditorAssetLibrary
ues = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem)
les = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
if les.is_in_play_in_editor():
    les.editor_request_end_play()
w = ues.get_editor_world()
if not w or w.get_name() != 'L_TN_WesternGhats':
    les.load_level('/Game/TheWhisperingWilds/Maps/L_TN_WesternGhats')
    w = ues.get_editor_world()

# Stage 4 & 5A asset counts and reference validation
env_art = eal.list_assets('/Game/TheWhisperingWilds/World/EnvironmentArt', recursive=True)
s4_veg_meshes = eal.list_assets('/Game/TheWhisperingWilds/World/Vegetation/Meshes', recursive=True)
ui_assets = eal.list_assets('/Game/TheWhisperingWilds/UI', recursive=True)
world_data = eal.list_assets('/Game/TheWhisperingWilds/World/Data', recursive=True)

# Check critical blueprints have valid generated classes and 0 compile errors
bel = unreal.BlueprintEditorLibrary
bge = unreal.BlueprintGraphEditor
bp_audit = {}
for bp_path in [
    '/Game/TheWhisperingWilds/World/Environment/BP_DayNightDirector',
    '/Game/TheWhisperingWilds/World/Environment/BP_WeatherDirector',
    '/Game/TheWhisperingWilds/World/Environment/BP_WG_WeatherFX',
    '/Game/TheWhisperingWilds/World/Data/BP_WorldPOIMarker',
    '/Game/TheWhisperingWilds/World/Data/BP_WildlifeHabitatZone',
    '/Game/TheWhisperingWilds/UI/BP_WorldMapController',
    '/Game/TheWhisperingWilds/UI/WBP_WorldMap',
]:
    bp = unreal.load_asset(bp_path)
    errs = 0
    warns = 0
    if bp:
        for g in (getattr(bp, 'ubergraph_pages', []) or []) + (getattr(bp, 'function_graphs', []) or []):
            ge = bge.get_graph_editor(g)
            errs += len(list(ge.list_nodes_with_errors()))
            warns += len(list(ge.list_nodes_with_warnings()))
    bp_audit[bp_path.split('/')[-1]] = {'loaded': bp is not None, 'has_class': bool(bp and bp.generated_class()), 'errs': errs, 'warns': warns}

# Run MapCheck on loaded level actors & inspect broken asset refs via PCG/Water/Materials
unreal.SystemLibrary.execute_console_command(w, 'MAP CHECK')

result = {
    'world': w.get_name() if w else None,
    'env_art_cnt': len(env_art),
    's4_veg_mesh_cnt': len(s4_veg_meshes),
    's4_veg_meshes': [x.split('/')[-1].split('.')[0] for x in s4_veg_meshes],
    'ui_cnt': len(ui_assets),
    'world_data_cnt': len(world_data),
    'bp_audit': bp_audit,
}
"@
Write-Output "EDITOR_AUDIT=$edAudit"
Start-Sleep -Seconds 2

# Read any new MapCheck lines emitted cleanly
$newLog = (Get-Content $logPath | Select-Object -Skip $logStartLines)
$mapErrs = $newLog | Select-String -Pattern "MapCheck: Error:" | ForEach-Object { $_.Line }
$mapWarns = $newLog | Select-String -Pattern "MapCheck: Warning:" | ForEach-Object { $_.Line }
$loadErrs = $newLog | Select-String -Pattern "LoadErrors: Error:|Failed to load|Error: .*Missing" | ForEach-Object { $_.Line }
Write-Output ("POST_FIX_MAPCHECK_ERRS=" + ($mapErrs.Count))
$mapErrs | ForEach-Object { Write-Output "  MAP_ERR: $_" }
Write-Output ("POST_FIX_MAPCHECK_WARNS=" + ($mapWarns.Count))
$mapWarns | Select-Object -First 8 | ForEach-Object { Write-Output "  MAP_WARN: $_" }
Write-Output ("POST_FIX_LOAD_ERRS=" + ($loadErrs.Count))
$loadErrs | ForEach-Object { Write-Output "  LOAD_ERR: $_" }

# 3. Clean CoonoorTea (490k, 458k) PIE Benchmark + verify PIE Streaming on World Partition
& $wrpc -TimeoutSec 30 -Code "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_begin_play(); result='begin_tea'" | Out-Null
Start-Sleep -Seconds 5
$started = $false
for ($i = 0; $i -lt 30; $i++) {
  $ok = & $wrpc -TimeoutSec 20 -Code "import unreal; w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(); pc = unreal.GameplayStatics.get_player_controller(w, 0) if w else None; result = bool(w and pc and pc.get_controlled_pawn())"
  if ($ok -eq "True") { $started = $true; break }
  Start-Sleep -Seconds 2
}
if (-not $started) { throw "PIE failed" }
Start-Sleep -Seconds 3

& $wrpc -TimeoutSec 60 -Code @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
unreal.SystemLibrary.execute_console_command(w, 'Slate.bAllowThrottling 0')
unreal.SystemLibrary.execute_console_command(w, 't.MaxFPS 0')
unreal.SystemLibrary.execute_console_command(w, 'r.ScreenPercentage 100')
unreal.SystemLibrary.execute_console_command(w, 'wp.Runtime.OverrideRuntimeSpatialHashLoadingRange -grid=0 -range=220000')
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
p0 = unreal.Vector(485000.0, 452000.0, 176500.0)
p1 = unreal.Vector(494000.0, 462000.0, 173200.0)
rot = unreal.MathLibrary.find_look_at_rotation(p0, p1)
if pawn:
    pawn.set_actor_hidden_in_game(True)
    pawn.set_actor_enable_collision(False)
    cm = pawn.get_component_by_class(unreal.CharacterMovementComponent)
    if cm: cm.set_movement_mode(unreal.MovementMode.MOVE_FLYING)
    pawn.set_actor_location_and_rotation(p0, rot, False, False)
pc.set_control_rotation(rot)
unreal.GameplayStatics.flush_level_streaming(w)
result = 'tea_flushed'
"@ | Out-Null
Start-Sleep -Seconds 6

$teaOut = "D:\TheWhisperingWilds\Saved\WWRPC\bench_tea.json"
if (Test-Path $teaOut) { Remove-Item $teaOut -Force }
& $wrpc -TimeoutSec 30 -Code @"
import unreal, json
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
unreal.GameplayStatics.flush_level_streaming(w)
all_a = unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor)
proxies = sorted([a.get_actor_label() for a in all_a if 'LandscapeStreamingProxy' in a.get_class().get_name()])
pois = sorted([a.get_actor_label() for a in all_a if 'BP_WorldPOIMarker' in a.get_class().get_name()])
habs = sorted([a.get_actor_label() for a in all_a if 'BP_WildlifeHabitatZone' in a.get_class().get_name()])
pcg_inst = sum(c.get_instance_count() for a in all_a for c in a.get_components_by_class(unreal.InstancedStaticMeshComponent))
dts = []
handle = [None]
def tick_cb(_delta):
    dts.append(float(unreal.GameplayStatics.get_world_delta_seconds(w)) * 1000.0)
    if len(dts) >= 30:
        s = sorted(dts)
        avg = sum(s) / len(s)
        payload = {'avg_ms': round(avg, 2), 'min_ms': round(s[0], 2), 'max_ms': round(s[-1], 2), 'fps': round(1000.0 / avg, 1) if avg > 0 else 0, 'actors': len(all_a), 'proxies': len(proxies), 'proxy_sample': proxies[:6], 'pcg_inst': pcg_inst, 'pois': pois, 'habs': habs}
        with open(r'D:\TheWhisperingWilds\Saved\WWRPC\bench_tea.json', 'w') as f: json.dump(payload, f)
        unreal.unregister_slate_post_tick_callback(handle[0])
handle[0] = unreal.register_slate_post_tick_callback(tick_cb)
result = 'sampling_tea'
"@ | Out-Null

for ($wi = 0; $wi -lt 80; $wi++) {
  Start-Sleep -Milliseconds 300
  if (Test-Path $teaOut) { break }
}
$teaJson = Get-Content -Raw $teaOut
$memMb = [math]::Round((Get-Process UnrealEditor | Select-Object -First 1 -ExpandProperty WorkingSet64) / 1MB, 1)
Write-Output "BENCH_COONOOR_TEA mem_mb=${memMb}: $teaJson"

& $wrpc -TimeoutSec 20 -Code "import unreal; les=unreal.get_editor_subsystem(unreal.LevelEditorSubsystem); les.editor_request_end_play() if les.is_in_play_in_editor() else None; result='end_tea'" | Out-Null
