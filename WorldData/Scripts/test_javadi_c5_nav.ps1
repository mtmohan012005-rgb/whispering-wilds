$ErrorActionPreference = "Stop"
$wrpc = "D:\TheWhisperingWilds\WorldData\Scripts\wrpc_atomic.ps1"
$outJson = "D:\TheWhisperingWilds\WorldData\Derived\stage5f_c5_nav_verification.json"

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

$zones = @(
  @{ name="Jamunamarathur"; x=  315436; y=-513608; z=71000; dx=1200; dy= 400 },
  @{ name="Kavalanur";      x= -465939; y=-348505; z=69070; dx=1100; dy= 350 },
  @{ name="Alangayam";      x=-1168049; y=-803510; z=50360; dx=1200; dy= 450 },
  @{ name="Komattiyur";     x=  209524; y=-560615; z=70020; dx= 900; dy= 350 },
  @{ name="Patrakadu";      x= 1270824; y=-101304; z=70340; dx= 800; dy= 350 },
  @{ name="BeemaOverlook";  x=  102000; y=-598000; z=65100; dx= 700; dy= 300 },
  @{ name="CheyyarFarm";    x=  847600; y= 749600; z=24890; dx= 900; dy= 350 }
)

$results = @()
foreach ($z in $zones) {
  $res = Run-RPC 60 @"
import unreal, json, math
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
x, y, z0 = float($($z.x)), float($($z.y)), float($($z.z))
if pawn:
    pawn.set_actor_hidden_in_game(True)
    pawn.set_actor_enable_collision(False)
    pawn.set_actor_location(unreal.Vector(x, y, z0 + 1800.0), False, False)
unreal.GameplayStatics.flush_level_streaming(w)
# Query nav after moving near zone
p_start_raw = unreal.Vector(x + 250.0, y + 250.0, z0 + 120.0)
p_end_raw = unreal.Vector(x + float($($z.dx)), y + float($($z.dy)), z0 + 120.0)
ht0 = unreal.SystemLibrary.line_trace_single(w, unreal.Vector(p_start_raw.x, p_start_raw.y, 180000.0), unreal.Vector(p_start_raw.x, p_start_raw.y, -20000.0), unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True)
ht1 = unreal.SystemLibrary.line_trace_single(w, unreal.Vector(p_end_raw.x, p_end_raw.y, 180000.0), unreal.Vector(p_end_raw.x, p_end_raw.y, -20000.0), unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True)
zs = float(ht0.to_tuple()[4].z) if (ht0 and ht0.to_tuple()[0]) else z0
ze = float(ht1.to_tuple()[4].z) if (ht1 and ht1.to_tuple()[0]) else z0
ps = unreal.Vector(p_start_raw.x, p_start_raw.y, zs + 60.0)
pe = unreal.Vector(p_end_raw.x, p_end_raw.y, ze + 60.0)
unreal.SystemLibrary.execute_console_command(w, 'RebuildNavigation')
result = {'zone': '$($z.name)', 'ps': [round(ps.x,1), round(ps.y,1), round(ps.z,1)], 'pe': [round(pe.x,1), round(pe.y,1), round(pe.z,1)]}
"@
  Start-Sleep -Seconds 3
  $q = Run-RPC 45 @"
import unreal, math
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
x, y, z0 = float($($z.x)), float($($z.y)), float($($z.z))
ht0 = unreal.SystemLibrary.line_trace_single(w, unreal.Vector(x+250.0, y+250.0, 180000.0), unreal.Vector(x+250.0, y+250.0, -20000.0), unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True)
ht1 = unreal.SystemLibrary.line_trace_single(w, unreal.Vector(x+float($($z.dx)), y+float($($z.dy)), 180000.0), unreal.Vector(x+float($($z.dx)), y+float($($z.dy)), -20000.0), unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True)
zs = float(ht0.to_tuple()[4].z) if (ht0 and ht0.to_tuple()[0]) else z0
ze = float(ht1.to_tuple()[4].z) if (ht1 and ht1.to_tuple()[0]) else z0
p0 = unreal.Vector(x + 250.0, y + 250.0, zs + 40.0)
p1 = unreal.Vector(x + float($($z.dx)), y + float($($z.dy)), ze + 40.0)
path = unreal.NavigationSystemV1.find_path_to_location_synchronously(w, p0, p1)
nav_ok = bool(path and path.is_valid())
partial = bool(path.is_partial()) if path else True
pts = len(list(path.path_points)) if path else 0
plen = round(float(path.get_path_length()), 1) if (path and hasattr(path, 'get_path_length')) else -1.0
# Also check straight-line distance
sdist = round(math.hypot(p1.x-p0.x, p1.y-p0.y), 1)
result = {'zone': '$($z.name)', 'valid': nav_ok, 'partial': partial, 'pts': pts, 'path_len_cm': plen, 'straight_cm': sdist}
"@
  Write-Output ("NAV: " + $q)
  $results += $q
}

Run-RPC 35 "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_end_play(); result='end'" | Out-Null
$payload = ("[" + ($results -join ",`n") + "]`n") -replace "'", '"' -replace "\bTrue\b", "true" -replace "\bFalse\b", "false"
[System.IO.File]::WriteAllText($outJson, $payload, [System.Text.UTF8Encoding]::new($false))
Write-Output "SAVED=$outJson"
