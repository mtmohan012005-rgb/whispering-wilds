param([string]$ShotPrefix = "s5h_c4")
$ErrorActionPreference = "Stop"
$wrpc = "D:\TheWhisperingWilds\WorldData\Scripts\wrpc_atomic.ps1"
$rawShotDir = "D:\TheWhisperingWilds\Saved\Screenshots\WindowsEditor"
$docShotDir = "D:\TheWhisperingWilds\Docs\World\Screenshots"
New-Item -ItemType Directory -Force -Path $docShotDir | Out-Null

function Invoke-SafeWRPC([int]$TimeoutSec, [string]$Code) {
  $salt = "# sc4" + ("s" * (Get-Random -Minimum 3 -Maximum 35)) + " " + [Guid]::NewGuid().ToString("N")
  for ($attempt = 1; $attempt -le 2; $attempt++) {
    Remove-Item "D:\TheWhisperingWilds\Saved\WWRPC\cmd.json","D:\TheWhisperingWilds\Saved\WWRPC\res.json" -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 140
    $out = & $wrpc -TimeoutSec $TimeoutSec -Code ($salt + "a$attempt`n" + $Code)
    if ($LASTEXITCODE -eq 0 -and -not ($out -match "TIMEOUT waiting for editor RPC")) { return $out }
  }
  throw "WWRPC failed after retry: $out"
}

Invoke-SafeWRPC 120 @"
import unreal
les = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
if les.is_in_play_in_editor():
    les.editor_request_end_play()
wpb = unreal.WorldPartitionBlueprintLibrary
wpb.load_actors([d.guid for d in wpb.get_actor_descs()])
result = 'loaded_all'
"@ | Out-Null
Start-Sleep -Seconds 3

function Shoot-Editor($file, $cx, $cy, $cz, $tx, $ty, $tz, $showNav=$false) {
  $rp = Join-Path $rawShotDir $file
  if (Test-Path $rp) { Remove-Item $rp -Force }
  $navCmd = if ($showNav) { "unreal.SystemLibrary.execute_console_command(w, 'show Navigation'); unreal.SystemLibrary.execute_console_command(w, 'RebuildNavigation')" } else { "" }
  Invoke-SafeWRPC 45 @"
import unreal
w = unreal.EditorLevelLibrary.get_editor_world()
ues = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem)
p0 = unreal.Vector(float($cx), float($cy), float($cz))
p1 = unreal.Vector(float($tx), float($ty), float($tz))
rot = unreal.MathLibrary.find_look_at_rotation(p0, p1)
ues.set_level_viewport_camera_info(p0, rot)
$navCmd
result = 'cam_set'
"@ | Out-Null
  Start-Sleep -Seconds $(if ($showNav) { 4 } else { 2 })
  Invoke-SafeWRPC 40 "import unreal; unreal.AutomationLibrary.take_high_res_screenshot(1280, 720, '$file', None, False, False, unreal.ComparisonTolerance.LOW, '', 0.0, True); result='shot'" | Out-Null
  for ($i = 0; $i -lt 35; $i++) { if (Test-Path $rp) { break }; Start-Sleep -Milliseconds 400 }
  Start-Sleep -Milliseconds 800
  if (Test-Path $rp) {
    Copy-Item $rp (Join-Path $docShotDir $file) -Force
    Write-Output "SHOT_OK $file ($((Get-Item $rp).Length) B)"
  } else { Write-Output "SHOT_MISS $file" }
}

# 01 Full settlement & POI overview (framing foothills gateways + Manimuthar + Karaiyar)
Shoot-Editor "${ShotPrefix}_01_overview.png"                  1480000  -420000  380000   420000  -860000   10000
# 02 Papanasam Foothill Village environment
Shoot-Editor "${ShotPrefix}_02_papanasam_env.png"              416800  -912200   10400   411800  -917500    8400
# 03 Manimuthar Dam public visitor precinct (looking SW over pavilion toward dam & reservoir)
Shoot-Editor "${ShotPrefix}_03_manimuthar_env.png"             894500  -302800   11800   887000  -291000    9200
# 04 Papanasam Forest Checkpost [FICTIONAL] along SH-178
Shoot-Editor "${ShotPrefix}_04_ranger_checkpost.png"           403500  -921000   10400   398200  -924000    8600
# 05 Agasthiyar Falls POI & visitor shelter approach
Shoot-Editor "${ShotPrefix}_05_agasthiyar_falls_poi.png"       384200  -828500   12400   376000  -821000   10200
# 06 Banatheertham Falls [RESTRICTED] POI zone (no invented structures)
Shoot-Editor "${ShotPrefix}_06_banatheertham_poi.png"         -202000    14000   33500  -234300    34400   28400
# 07 Forest habitat zones (Moist Deciduous / Riparian canopy ridge overlooking valley)
Shoot-Editor "${ShotPrefix}_07_forest_habitat_zones.png"      1115000   -72000   28000  1065000   -30000   17500
# 08 Shola & montane grassland habitat transition (Upper Kodayar / Kakkachi ridge)
Shoot-Editor "${ShotPrefix}_08_shola_montane_habitat.png"      385000   890000  142000   435000   935000  125000
# 09 Navigation visualization (Papanasam + Checkpost + SH-178 bridge w548711522)
Shoot-Editor "${ShotPrefix}_09_navigation_viz.png"             415000  -912000   18500   406000  -924500    8300 $true
# Turn off Navigation overlay cleanly after shot 09!
Invoke-SafeWRPC 30 "import unreal; unreal.SystemLibrary.execute_console_command(unreal.EditorLevelLibrary.get_editor_world(), 'show Navigation'); result='nav_off'" | Out-Null
# 10 Settlement & road integration (Papanasam + SH-178 + Checkpost + bridge)
Shoot-Editor "${ShotPrefix}_10_settlement_road_integration.png" 422500 -929500   14500   405500  -921000    8300
# 11 Bonus: Ambasamudram gateway near SH-40
Shoot-Editor "${ShotPrefix}_11_ambasamudram_sh40.png"          1299500 -823500   10200  1293700  -817000    7300
