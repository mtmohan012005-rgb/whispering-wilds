$ErrorActionPreference = "Stop"
$wrpc = "D:\TheWhisperingWilds\WorldData\Scripts\wrpc_atomic.ps1"
$outJson = "D:\TheWhisperingWilds\WorldData\Derived\stage5h_c4_nav_verification.json"

function Run-RPC([int]$t, [string]$code) {
  $salt = "# c4nv" + ("n" * (Get-Random -Minimum 3 -Maximum 30)) + " " + [Guid]::NewGuid().ToString("N")
  for ($attempt = 1; $attempt -le 2; $attempt++) {
    Remove-Item "D:\TheWhisperingWilds\Saved\WWRPC\cmd.json","D:\TheWhisperingWilds\Saved\WWRPC\res.json" -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 130
    $out = & $wrpc -TimeoutSec $t -Code ($salt + "a$attempt`n" + $code)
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

$tests = @(
  @{ name="Papanasam_Accessible";       expect=$true;  x= 412359; y=-917400; z=  8221; dx= 1000; dy= -150 },
  @{ name="Ambasamudram_Accessible";    expect=$true;  x=1293708; y=-817005; z=  7086; dx= 1100; dy= 400 },
  @{ name="Vikramasingapuram_Access";   expect=$true;  x= 652507; y=-930803; z=  8550; dx=  900; dy= 350 },
  @{ name="ManimutharPublic_Access";    expect=$true;  x= 888900; y=-297600; z=  8300; dx=  900; dy= -300 },
  @{ name="AgasthiyarFalls_Access";     expect=$true;  x= 378900; y=-824200; z=  9660; dx=  700; dy= -250 },
  @{ name="SH178_Bridge_w548711522";    expect=$true;  x= 412200; y=-925800; z=  8200; dx=-4000; dy=  50 },
  @{ name="Manimuthar_Reservoir_Block"; expect=$false; x= 823679; y= -77421; z=  9704; dx= 2500; dy=2500 },
  @{ name="Banatheertham_Core_Block";   expect=$false; x=-234329; y=  34374; z= 28300; dx= 1500; dy=1500 },
  @{ name="Servalar_Core_Block";        expect=$false; x=-422139; y=-719223; z= 24455; dx= 2000; dy=1000 },
  @{ name="Manjolai_Restor_Block";      expect=$false; x= 838919; y= 661700; z= 94471; dx= 1500; dy=1500 },
  @{ name="UpperKodayar_Restor_Block";  expect=$false; x= 612005; y=1374514; z=131606; dx= 2000; dy=2000 },
  @{ name="Agasthyamala_Peak_Block";    expect=$false; x=-926845; y= 154600; z=181640; dx= 1000; dy=1000 }
)

$results = @()
foreach ($z in $tests) {
  Run-RPC 60 @"
import unreal
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
unreal.SystemLibrary.execute_console_command(w, 'wp.Runtime.OverrideRuntimeSpatialHashLoadingRange -grid=0 -range=128000')
pc = unreal.GameplayStatics.get_player_controller(w, 0)
pawn = pc.get_controlled_pawn()
if pawn:
    pawn.set_actor_hidden_in_game(True)
    pawn.set_actor_enable_collision(False)
    pawn.set_actor_location(unreal.Vector(float($($z.x)), float($($z.y)), float($($z.z)) + 1600.0), False, False)
unreal.GameplayStatics.flush_level_streaming(w)
unreal.SystemLibrary.execute_console_command(w, 'RebuildNavigation')
result = 'moved'
"@ | Out-Null
  Start-Sleep -Seconds 3
  $q = Run-RPC 45 @"
import unreal, math, time
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
x, y, z0 = float($($z.x)), float($($z.y)), float($($z.z))
ht0 = unreal.SystemLibrary.line_trace_single(w, unreal.Vector(x, y, 250000.0), unreal.Vector(x, y, -20000.0), unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True)
ht1 = unreal.SystemLibrary.line_trace_single(w, unreal.Vector(x+float($($z.dx)), y+float($($z.dy)), 250000.0), unreal.Vector(x+float($($z.dx)), y+float($($z.dy)), -20000.0), unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True)
zs = float(ht0.to_tuple()[4].z) if (ht0 and ht0.to_tuple()[0]) else z0
ze = float(ht1.to_tuple()[4].z) if (ht1 and ht1.to_tuple()[0]) else z0
p0 = unreal.Vector(x, y, zs + 40.0)
p1 = unreal.Vector(x + float($($z.dx)), y + float($($z.dy)), ze + 40.0)
t0 = time.time()
path = unreal.NavigationSystemV1.find_path_to_location_synchronously(w, p0, p1)
qms = round((time.time() - t0) * 1000.0, 2)
nav_ok = bool(path and path.is_valid())
partial = bool(path.is_partial()) if path else True
pts = len(list(path.path_points)) if path else 0
plen = round(float(path.get_path_length()), 1) if (path and hasattr(path, 'get_path_length')) else -1.0
sdist = round(math.hypot(p1.x - p0.x, p1.y - p0.y), 1)
result = {'zone': '$($z.name)', 'expect_nav': $($z.expect.ToString()), 'valid': nav_ok, 'partial': partial, 'pts': pts, 'path_len_cm': plen, 'straight_cm': sdist, 'query_ms': qms, 'pass': (nav_ok == $($z.expect.ToString()))}
"@
  Write-Output ("NAV: " + $q)
  $results += $q
}

Run-RPC 35 "import unreal; unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).editor_request_end_play(); result='end'" | Out-Null
$payload = ("[" + ($results -join ",`n") + "]`n") -replace "'", '"' -replace "\bTrue\b", "true" -replace "\bFalse\b", "false"
[System.IO.File]::WriteAllText($outJson, $payload, [System.Text.UTF8Encoding]::new($false))
Write-Output "SAVED=$outJson"
