$ErrorActionPreference = "Stop"
$wrpc = "D:\TheWhisperingWilds\WorldData\Scripts\wrpc_atomic.ps1"
$logPath = "D:\TheWhisperingWilds\Saved\Logs\TheWhisperingWilds.log"
$docShotDir = "D:\TheWhisperingWilds\Docs\World\Screenshots"
$rawShotDir = "D:\TheWhisperingWilds\Saved\Screenshots\WindowsEditor"
New-Item -ItemType Directory -Force -Path $docShotDir | Out-Null

function Invoke-SafeWRPC([int]$TimeoutSec, [string]$Code) {
  for ($attempt = 1; $attempt -le 2; $attempt++) {
    Remove-Item "D:\TheWhisperingWilds\Saved\WWRPC\cmd.json","D:\TheWhisperingWilds\Saved\WWRPC\res.json" -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 120
    $payload = if ($attempt -eq 1) { $Code } else { "$Code`n# retry_${attempt}_$(Get-Random)" }
    $out = & $wrpc -TimeoutSec $TimeoutSec -Code $payload
    if ($LASTEXITCODE -eq 0 -and -not ($out -match "TIMEOUT waiting for editor RPC")) { return $out }
  }
  throw "WWRPC failed after retry: $out"
}

# 1. Config & Stage 4/5A preservation check via Git
Set-Location "D:\TheWhisperingWilds"
$branch = git branch --show-current
$iniLines = Select-String -Path "D:\TheWhisperingWilds\Config\DefaultEngine.ini" -Pattern "EditorStartupMap|GameDefaultMap|Nanite|DynamicGlobalIlluminationMethod" | ForEach-Object { $_.Line.Trim() }
Write-Output "BRANCH=$branch"
Write-Output ("DEFAULT_ENGINE_INI=" + ($iniLines -join " | "))

# 2. Load L_TN_Anamalai, audit recursive dependencies, compile all BPs, and run MAP CHECK
$logStartLines = (Get-Content $logPath).Count

$auditJson = & $wrpc -TimeoutSec 120 -Code @"
import unreal
eal = unreal.EditorAssetLibrary
ar = unreal.AssetRegistryHelpers.get_asset_registry()
ues = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem)
les = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
if les.is_in_play_in_editor():
    les.editor_request_end_play()

w = ues.get_editor_world()
if not w or w.get_name() != 'L_TN_Anamalai':
    les.load_level('/Game/TheWhisperingWilds/Maps/L_TN_Anamalai')
    w = ues.get_editor_world()

# Load all World Partition descriptors to audit entire L_TN_Anamalai cleanly
wpbl = unreal.WorldPartitionBlueprintLibrary
descs = wpbl.get_actor_descs()
guids = [d.guid for d in descs]
if guids:
    wpbl.load_actors(guids)

anm_assets = eal.list_assets('/Game/TheWhisperingWilds/World/Anamalai', recursive=True)
roots = [
    '/Game/TheWhisperingWilds/Maps/L_TN_Anamalai',
    '/Game/TheWhisperingWilds/World/Data/DA_Region_Anamalai',
    '/Game/TheWhisperingWilds/World/Data/DA_WorldRegionRegistry',
    '/Game/TheWhisperingWilds/UI/WBP_WorldMap',
    '/Game/TheWhisperingWilds/UI/BP_WorldMapController',
] + [x.split('.')[0] for x in anm_assets]

deps_opt = unreal.AssetRegistryDependencyOptions(
    include_soft_package_references=True,
    include_hard_package_references=True,
    include_searchable_names=False,
    include_soft_management_references=True,
    include_hard_management_references=False,
)
missing = set()
checked_deps = set()
for r in roots:
    deps = ar.get_dependencies(unreal.Name(r), deps_opt) or []
    for d in deps:
        ds = str(d)
        if ds.startswith('/Game/') and ds not in checked_deps:
            checked_deps.add(ds)
            if not eal.does_asset_exist(ds):
                missing.add((r, ds))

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
    errs = warns = 0
    if bp:
        for g in (getattr(bp, 'ubergraph_pages', []) or []) + (getattr(bp, 'function_graphs', []) or []):
            ge = bge.get_graph_editor(g)
            errs += len(list(ge.list_nodes_with_errors()))
            warns += len(list(ge.list_nodes_with_warnings()))
    bp_audit[bp_path.split('/')[-1]] = {'loaded': bp is not None, 'has_class': bool(bp and bp.generated_class()), 'errs': errs, 'warns': warns}

# Inspect actor counts, POIs, Habitats, DataLayers, MainGrid LoadingRange
all_a = unreal.EditorLevelLibrary.get_all_level_actors()
grid_lines = []
try:
    t = unreal.AssetExportTask()
    t.object = w; t.automated = True; t.replace_identical = False
    t.filename = r'C:\Users\mohan\.gemini\antigravity\brain\32fa7b19-77fc-499f-adcf-44a57c5a6a22\scratch\_tmp_anm_world.t3d'
    unreal.Exporter.run_asset_export_task(t)
    with open(t.filename, 'r', encoding='utf-8', errors='ignore') as f:
        for ln in f:
            if any(k in ln for k in ('LoadingRange', 'CellSize', 'GridName')):
                grid_lines.append(ln.strip())
except Exception as e:
    grid_lines.append(str(e))

unreal.SystemLibrary.execute_console_command(w, 'MAP CHECK')

result = {
    'world': w.get_name() if w else None,
    'wp_descs': len(descs),
    'loaded_actors': len(all_a),
    'anm_assets_cnt': len(anm_assets),
    'checked_game_deps': len(checked_deps),
    'missing_deps': sorted(list(missing)),
    'bp_audit': bp_audit,
    'grid_lines': grid_lines[:16],
}
"@
Write-Output "ANAMALAI_AUDIT=$auditJson"
Start-Sleep -Seconds 3

$newLog = (Get-Content $logPath | Select-Object -Skip $logStartLines)
$mapErrs = $newLog | Select-String -Pattern "MapCheck: Error:" | ForEach-Object { $_.Line }
$mapWarns = $newLog | Select-String -Pattern "MapCheck: Warning:" | ForEach-Object { $_.Line }
$loadErrs = $newLog | Select-String -Pattern "LoadErrors: Error:|Failed to load|Error: .*Missing" | ForEach-Object { $_.Line }
Write-Output ("ANM_MAPCHECK_ERRS=" + $mapErrs.Count)
$mapErrs | ForEach-Object { Write-Output "  MAP_ERR: $_" }
Write-Output ("ANM_MAPCHECK_WARNS=" + $mapWarns.Count)
$mapWarns | Select-Object -First 12 | ForEach-Object { Write-Output "  MAP_WARN: $_" }
Write-Output ("ANM_LOAD_ERRS=" + $loadErrs.Count)
$loadErrs | ForEach-Object { Write-Output "  LOAD_ERR: $_" }

# 3. Verify Stage 5A (L_TN_WesternGhats) & Stage 4 (L_TN_TestRegion_Nilgiris, L_WhisperingWilds) open cleanly in PIE
Add-Type -TypeDefinition @"
using System;
using System.Drawing;
using System.Runtime.InteropServices;
public class WinCapPreserve5B {
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint flags);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int nCmd);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    public static bool Grab(IntPtr h, string path) {
        ShowWindow(h, 9); SetForegroundWindow(h);
        RECT r; if (!GetWindowRect(h, out r)) return false;
        int w = r.R - r.L, ht = r.B - r.T;
        using (var bmp = new Bitmap(w, ht)) {
            using (var g = Graphics.FromImage(bmp)) { IntPtr hdc = g.GetHdc(); PrintWindow(h, hdc, 2); g.ReleaseHdc(hdc); }
            bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }
        return true;
    }
}
"@ -ReferencedAssemblies System.Drawing

foreach ($lvlPair in @(
    @("wg", "/Game/TheWhisperingWilds/Maps/L_TN_WesternGhats", "s5b_preserve_wg.png"),
    @("nilgiris", "/Game/TheWhisperingWilds/Maps/L_TN_TestRegion_Nilgiris", "s5b_preserve_nilgiris.png"),
    @("startup", "/Game/TheWhisperingWilds/Maps/L_WhisperingWilds", "s5b_preserve_startup.png")
)) {
    $tag = $lvlPair[0]; $lvl = $lvlPair[1]; $shot = $lvlPair[2]
    $ldRes = Invoke-SafeWRPC 90 "import unreal; result={'loaded': unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).load_level('$lvl')}"
    Start-Sleep -Seconds 2
    $bgRes = Invoke-SafeWRPC 45 "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_begin_play(); result='begin'"
    Start-Sleep -Seconds 5
    $pInfo = Invoke-SafeWRPC 45 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
all_a = unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if w else []
unreal.AutomationLibrary.take_high_res_screenshot(1280, 720, '$shot', None, False, False, unreal.ComparisonTolerance.LOW, '', 0.0, True)
result = {'tag': '$tag', 'world': w.get_name() if w else None, 'actors': len(all_a)}
"@
    Write-Output "PRESERVE_${tag}=$pInfo"
    Start-Sleep -Seconds 2
    if ($tag -eq "wg") {
        Invoke-SafeWRPC 35 "import unreal; w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(); wmc = next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if 'WorldMapController' in a.get_class().get_name()), None); wmc.call_method('ToggleWorldMap') if wmc else None; result='wg_map'" | Out-Null
        Start-Sleep -Seconds 2
        $ueProc = Get-Process -Name "UnrealEditor" | Where-Object { $_.MainWindowHandle -ne [IntPtr]::Zero } | Select-Object -First 1
        if ($ueProc) { [WinCapPreserve5B]::Grab($ueProc.MainWindowHandle, (Join-Path $docShotDir "s5b_preserve_wg_map_ui.png")) | Out-Null }
        Start-Sleep -Seconds 1
        Invoke-SafeWRPC 35 "import unreal; w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(); wmc = next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if 'WorldMapController' in a.get_class().get_name()), None); wmc.call_method('ToggleWorldMap') if wmc else None; result='wg_map_off'" | Out-Null
        Start-Sleep -Seconds 1
    }
    Invoke-SafeWRPC 35 "import unreal; les=unreal.get_editor_subsystem(unreal.LevelEditorSubsystem); les.editor_request_end_play() if les.is_in_play_in_editor() else None; result='end'" | Out-Null
    Start-Sleep -Seconds 2
    $src = Join-Path $rawShotDir $shot
    if (Test-Path $src) { Copy-Item $src (Join-Path $docShotDir $shot) -Force }
}

# Reload L_TN_Anamalai in Editor & verify Git LFS tracking
Invoke-SafeWRPC 90 "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).load_level('/Game/TheWhisperingWilds/Maps/L_TN_Anamalai'); result='restored_anm'" | Out-Null
git lfs status
git status --short --branch
