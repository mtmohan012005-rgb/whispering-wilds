param(
  [string]$ShotPrefix = "s5h_c3"
)
$ErrorActionPreference = "Stop"
$wrpc = "D:\TheWhisperingWilds\WorldData\Scripts\wrpc_atomic.ps1"
$rawShotDir = "D:\TheWhisperingWilds\Saved\Screenshots\WindowsEditor"
$docShotDir = "D:\TheWhisperingWilds\Docs\World\Screenshots"
New-Item -ItemType Directory -Force -Path $docShotDir | Out-Null

function Invoke-SafeWRPC([int]$TimeoutSec, [string]$Code) {
  $salt = "# sc3" + ("s" * (Get-Random -Minimum 3 -Maximum 35)) + " " + [Guid]::NewGuid().ToString("N")
  for ($attempt = 1; $attempt -le 2; $attempt++) {
    Remove-Item "D:\TheWhisperingWilds\Saved\WWRPC\cmd.json","D:\TheWhisperingWilds\Saved\WWRPC\res.json" -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 140
    $out = & $wrpc -TimeoutSec $TimeoutSec -Code ($salt + "a$attempt`n" + $Code)
    if ($LASTEXITCODE -eq 0 -and -not ($out -match "TIMEOUT waiting for editor RPC")) { return $out }
  }
  throw "WWRPC failed after retry: $out"
}

# Ensure all actors are loaded in editor viewport for crisp multi-proxy overview shots
Invoke-SafeWRPC 120 @"
import unreal
les = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
if les.is_in_play_in_editor():
    les.editor_request_end_play()
wpb = unreal.WorldPartitionBlueprintLibrary
guids = [d.guid for d in wpb.get_actor_descs()]
wpb.load_actors(guids)
result = f'loaded_{len(guids)}'
"@ | Out-Null
Start-Sleep -Seconds 3

function Shoot-Editor($file, $cx, $cy, $cz, $tx, $ty, $tz) {
  $rp = Join-Path $rawShotDir $file
  if (Test-Path $rp) { Remove-Item $rp -Force }
  Invoke-SafeWRPC 45 @"
import unreal
ues = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem)
p0 = unreal.Vector(float($cx), float($cy), float($cz))
p1 = unreal.Vector(float($tx), float($ty), float($tz))
rot = unreal.MathLibrary.find_look_at_rotation(p0, p1)
ues.set_level_viewport_camera_info(p0, rot)
result = 'cam_set'
"@ | Out-Null
  Start-Sleep -Seconds 2
  Invoke-SafeWRPC 40 "import unreal; unreal.AutomationLibrary.take_high_res_screenshot(1280, 720, '$file', None, False, False, unreal.ComparisonTolerance.LOW, '', 0.0, True); result='shot'" | Out-Null
  for ($i = 0; $i -lt 35; $i++) {
    if (Test-Path $rp) { break }
    Start-Sleep -Milliseconds 400
  }
  Start-Sleep -Milliseconds 800
  if (Test-Path $rp) {
    Copy-Item $rp (Join-Path $docShotDir $file) -Force
    Write-Output "SHOT_OK $file ($((Get-Item $rp).Length) B)"
  } else {
    Write-Output "SHOT_MISS $file"
  }
}

# 10 required shots + 1 bonus SH-178 ghat road close-up!
# 01 Full hydrology overview (angled inside atmosphere to frame Karaiyar, Manimuthar, Servalar, Kodayar)
Shoot-Editor "${ShotPrefix}_01_overview.png"                 880000  1450000 1120000   110000  -240000   22000
# 02 Karaiyar Upper Dam & Reservoir (way/84158787 + rel/7910017 @ 243.55 m)
Shoot-Editor "${ShotPrefix}_02_karaiyar_reservoir.png"      -115000  -315000   68000  -245000  -170000   24400
# 03 Papanasam Lower Dam & Reservoir (way/1033000561 + way/84158755 @ 194.04 m)
Shoot-Editor "${ShotPrefix}_03_papanasam_lower_dam.png"      385000  -795000   44000   301000  -660000   19400
# 04 Agasthyar Falls (node/979027855 @ 108.4 m)
Shoot-Editor "${ShotPrefix}_04_agasthyar_falls.png"          376000  -836000   13800   373400  -818350   11200
# 05 Banatheertham Falls (node/979028118 @ 283 m above Karaiyar shore)
Shoot-Editor "${ShotPrefix}_05_banatheertham_falls.png"     -202000    14000   32500  -234300    34400   28400
# 06 Manimutharu Reservoir & Dam (rel/1911164 @ 97.04 m + way/84158773)
Shoot-Editor "${ShotPrefix}_06_manimuthar_reservoir.png"    1020000  -355000   52000   824000   -85000    9700
# 07 Servalar Valley & Dam (way/84158768 @ 244.55 m + way/548711530)
Shoot-Editor "${ShotPrefix}_07_servalar_valley.png"         -165000  -645000   74000  -385000  -705000   24500
# 08 Upper Kodayar Reservoir & Kodayar-I Dam (rel/17746777 @ 1316.06 m, island cutout)
Shoot-Editor "${ShotPrefix}_08_upper_kodayar.png"            235000  1135000  178000   612000  1374500  131600
# 09 SH-40 Public Foothills Highway & Bridge (way/96184308 188 m bridge)
Shoot-Editor "${ShotPrefix}_09_sh40_mountain_road.png"      1498000  -738000   20500  1456000  -704600    6200
# 10 Manjolai / Nalumukku [RESTRICTED] Mountain Access Route & Bridge (way/548176490)
Shoot-Editor "${ShotPrefix}_10_manjolai_route_bridge.png"    516000   948000  138500   497900   956000  124900
# 11 Bonus: SH-178 Papanasam-Upper Dam Mountain Road & Bridge (way/548711513 81 m bridge)
Shoot-Editor "${ShotPrefix}_11_sh178_ghat_bridge.png"        204000  -612000   27500   180900  -582700   20450
