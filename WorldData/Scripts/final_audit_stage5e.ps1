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

Set-Location "D:\TheWhisperingWilds"
$branch = (git branch --show-current).Trim()
$iniLines = Select-String -Path "D:\TheWhisperingWilds\Config\DefaultEngine.ini" -Pattern "EditorStartupMap|GameDefaultMap|Nanite|DynamicGlobalIlluminationMethod" | ForEach-Object { $_.Line.Trim() }
Write-Output "BRANCH=$branch"
Write-Output ("DEFAULT_ENGINE_INI=" + ($iniLines -join " | "))

$logStartLines = (Get-Content $logPath).Count

$auditJson = Invoke-SafeWRPC 240 @"
import unreal, os
eal = unreal.EditorAssetLibrary
ar = unreal.AssetRegistryHelpers.get_asset_registry()
ues = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem)
les = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
if les.is_in_play_in_editor():
    les.editor_request_end_play()

w = ues.get_editor_world()
if not w or w.get_name() != 'L_TN_KalrayanHills':
    les.load_level('/Game/TheWhisperingWilds/Maps/L_TN_KalrayanHills')
    w = ues.get_editor_world()

wpbl = unreal.WorldPartitionBlueprintLibrary
descs = wpbl.get_actor_descs()
if descs:
    wpbl.load_actors([d.guid for d in descs])

kal_assets = eal.list_assets('/Game/TheWhisperingWilds/World/KalrayanHills', recursive=True)
roots = [
    '/Game/TheWhisperingWilds/Maps/L_TN_KalrayanHills',
    '/Game/TheWhisperingWilds/World/Data/DA_Region_KalrayanHills',
    '/Game/TheWhisperingWilds/World/Data/DA_WorldRegionRegistry',
    '/Game/TheWhisperingWilds/UI/T_KAL_WorldMap_Atlas',
    '/Game/TheWhisperingWilds/UI/WBP_WorldMap',
    '/Game/TheWhisperingWilds/UI/BP_WorldMapController',
] + [x.split('.')[0] for x in kal_assets]

deps_opt = unreal.AssetRegistryDependencyOptions(
    include_soft_package_references=True,
    include_hard_package_references=True,
    include_searchable_names=False,
    include_soft_management_references=True,
    include_hard_management_references=False,
)
q = list(roots)
seen = set(roots)
missing = []
checked_ext = 0
checked_reg = 0
content_dir = unreal.Paths.project_content_dir()
while q:
    cur = q.pop(0)
    deps = ar.get_dependencies(unreal.Name(cur), deps_opt) or []
    for d in deps:
        ds = str(d)
        if not ds.startswith('/Game/') or ds in seen:
            continue
        seen.add(ds)
        rel = ds[6:]
        u1 = os.path.join(content_dir, rel + '.uasset')
        u2 = os.path.join(content_dir, rel + '.umap')
        if '__External' in ds:
            checked_ext += 1
            if not (os.path.exists(u1) or os.path.exists(u2)):
                missing.append((cur, ds))
        else:
            checked_reg += 1
            if not eal.does_asset_exist(ds) and not (os.path.exists(u1) or os.path.exists(u2)):
                missing.append((cur, ds))
        q.append(ds)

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

evs = unreal.get_editor_subsystem(unreal.EditorValidatorSubsystem)
val_paths = [x.split('.')[0] for x in kal_assets] + [
    '/Game/TheWhisperingWilds/World/Data/DA_Region_KalrayanHills',
    '/Game/TheWhisperingWilds/World/Data/DA_WorldRegionRegistry',
    '/Game/TheWhisperingWilds/UI/T_KAL_WorldMap_Atlas',
    '/Game/TheWhisperingWilds/UI/WBP_WorldMap',
    '/Game/TheWhisperingWilds/World/DataLayers/DL_KAL_ChinnaKalrayan',
    '/Game/TheWhisperingWilds/World/DataLayers/DL_KAL_PeriyaKalrayan',
    '/Game/TheWhisperingWilds/World/DataLayers/DL_KAL_GomukhiWatershed',
    '/Game/TheWhisperingWilds/World/DataLayers/DL_KAL_ManimukthaValley',
]
val_ads = [eal.find_asset_data(p) for p in val_paths if eal.does_asset_exist(p)]
val_res = evs.validate_assets_with_settings(val_ads, unreal.ValidateAssetsSettings()) if evs else None

all_a = unreal.EditorLevelLibrary.get_all_level_actors()
unreal.SystemLibrary.execute_console_command(w, 'MAP CHECK')
result = {
    'world': w.get_name() if w else None,
    'wp_descs': len(descs),
    'loaded_actors': len(all_a),
    'kal_assets_cnt': len(kal_assets),
    'bfs_seen': len(seen),
    'checked_reg': checked_reg,
    'checked_ext': checked_ext,
    'missing_deps': missing,
    'bp_audit': bp_audit,
    'val_checked': len(val_ads),
    'val_res': str(val_res),
}
"@
Write-Output "KALRAYAN_AUDIT=$auditJson"
Start-Sleep -Seconds 3

$newLog = (Get-Content $logPath | Select-Object -Skip $logStartLines)
$mapErrs = @($newLog | Select-String -Pattern "MapCheck: Error:" | ForEach-Object { $_.Line })
$mapWarns = @($newLog | Select-String -Pattern "MapCheck: Warning:" | ForEach-Object { $_.Line })
$loadErrs = @($newLog | Select-String -Pattern "LoadErrors: Error:|Failed to load|Error: .*Missing" | ForEach-Object { $_.Line })
Write-Output ("KAL_MAPCHECK_ERRS=" + $mapErrs.Count)
$mapErrs | ForEach-Object { Write-Output "  MAP_ERR: $_" }
Write-Output ("KAL_MAPCHECK_WARNS=" + $mapWarns.Count)
$mapWarns | Select-Object -First 12 | ForEach-Object { Write-Output "  MAP_WARN: $_" }
Write-Output ("KAL_LOAD_ERRS=" + $loadErrs.Count)
$loadErrs | ForEach-Object { Write-Output "  LOAD_ERR: $_" }

# Preserve checks across Stage 5D (Pachaimalai), 5C (Kolli), 5B (Anamalai), 5A (Western Ghats), Stage 4 (Nilgiris), & Startup (L_WhisperingWilds)
Add-Type -TypeDefinition @"
using System;
using System.Drawing;
using System.Runtime.InteropServices;
public class WinCapPreserve5E {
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
    @("pachaimalai", "/Game/TheWhisperingWilds/Maps/L_TN_Pachaimalai", "s5e_preserve_pachaimalai.png", "s5e_preserve_pachaimalai_map_ui.png"),
    @("kolli", "/Game/TheWhisperingWilds/Maps/L_TN_KolliHills", "s5e_preserve_kolli.png", "s5e_preserve_kolli_map_ui.png"),
    @("anamalai", "/Game/TheWhisperingWilds/Maps/L_TN_Anamalai", "s5e_preserve_anamalai.png", "s5e_preserve_anamalai_map_ui.png"),
    @("wg", "/Game/TheWhisperingWilds/Maps/L_TN_WesternGhats", "s5e_preserve_wg.png", "s5e_preserve_wg_map_ui.png"),
    @("nilgiris", "/Game/TheWhisperingWilds/Maps/L_TN_TestRegion_Nilgiris", "s5e_preserve_nilgiris.png", ""),
    @("startup", "/Game/TheWhisperingWilds/Maps/L_WhisperingWilds", "s5e_preserve_startup.png", "")
)) {
    $tag = $lvlPair[0]; $lvl = $lvlPair[1]; $shot = $lvlPair[2]; $uiShot = $lvlPair[3]
    Invoke-SafeWRPC 180 "import unreal; result={'loaded': unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).load_level('$lvl')}" | Out-Null
    Start-Sleep -Seconds 3
    Invoke-SafeWRPC 90 "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_begin_play(); result='begin'" | Out-Null
    Start-Sleep -Seconds 5
    for ($pi = 0; $pi -lt 25; $pi++) {
      $rdy = Invoke-SafeWRPC 35 "import unreal; w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world(); result = bool(w)"
      if ($rdy -eq "True") { break }
      Start-Sleep -Seconds 2
    }
    Start-Sleep -Seconds 3
    $pInfo = Invoke-SafeWRPC 90 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
all_a = unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if w else []
unreal.AutomationLibrary.take_high_res_screenshot(1280, 720, '$shot', None, False, False, unreal.ComparisonTolerance.LOW, '', 0.0, True)
result = {'tag': '$tag', 'world': w.get_name() if w else None, 'actors': len(all_a)}
"@
    Write-Output "PRESERVE_${tag}=$pInfo"
    if ($uiShot -ne "") {
        $mapUi = Invoke-SafeWRPC 60 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
wmc = next((a for a in unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor) if 'WorldMapController' in a.get_class().get_name()), None)
if wmc: wmc.call_method('ToggleWorldMap')
wm = next((o for o in unreal.WidgetLibrary.get_all_widgets_of_class(w, unreal.UserWidget, False) if 'WBP_WorldMap' in o.get_class().get_name()), None)
st = str(wm.get_editor_property('TXT_RegionStatus').get_text()) if (wm and wm.get_editor_property('TXT_RegionStatus')) else None
ft = bool(wm.get_editor_property('BTN_FastTravelLocked').get_is_enabled()) if (wm and wm.get_editor_property('BTN_FastTravelLocked')) else None
result = {'status': st, 'ft_enabled': ft}
"@
        Write-Output "PRESERVE_MAP_${tag}=$mapUi"
        Start-Sleep -Seconds 2
        $ueProc = Get-Process -Name "UnrealEditor" | Where-Object { $_.MainWindowHandle -ne [IntPtr]::Zero } | Select-Object -First 1
        if ($ueProc) {
            [WinCapPreserve5E]::Grab($ueProc.MainWindowHandle, (Join-Path $docShotDir $uiShot)) | Out-Null
        }
    }
    Invoke-SafeWRPC 60 "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_end_play(); result='end'" | Out-Null
    Start-Sleep -Seconds 2
    $raw = Join-Path $rawShotDir $shot
    if (Test-Path $raw) { Copy-Item $raw (Join-Path $docShotDir $shot) -Force }
}

Invoke-SafeWRPC 180 "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).load_level('/Game/TheWhisperingWilds/Maps/L_TN_KalrayanHills'); result='reloaded_kal'" | Out-Null
git lfs status
git remote -v
Get-ChildItem (Join-Path $docShotDir "s5e_*.png") | Select-Object Name, Length
