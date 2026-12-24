param(
  [string]$Workspace = "C:\Users\mohan\AppData\Local\Temp\opencode\ww_phase1a1_validation_ws",
  [string]$RunId = ""
)

$ErrorActionPreference = "Stop"

$exe = Join-Path $Workspace "unity\Build\Windows_QA\TheWhisperingWilds_QA.exe"
$monitorScript = Join-Path $Workspace "scripts\Monitor-Phase1A5-4-Process.ps1"
if (-not (Test-Path $exe)) { throw "QA executable not found: $exe" }
if (-not (Test-Path $monitorScript)) { throw "Monitor script not found: $monitorScript" }

if ([string]::IsNullOrWhiteSpace($RunId)) {
  $RunId = "phase1a5_4_low_chennai_" + (Get-Date -Format "yyyyMMdd_HHmmss")
}

$baseAuditDir = Join-Path $Workspace "artifacts\phase1a5_4_independent_process_audit"
$runDir = Join-Path $baseAuditDir $RunId
New-Item -ItemType Directory -Force -Path $runDir | Out-Null

$hash = Get-FileHash -Path $exe -Algorithm SHA256
$exeSha256 = $hash.Hash
$startUtc = (Get-Date).ToUniversalTime()

# Controlled test configuration (fixed per Phase 1A.5.4)
$config = [ordered]@{
  width = 1366
  height = 768
  fullscreen = 0
  quality = "Low"
  scene_arg = "Chennai"
  scene_name = "WW_Benchmark_Chennai"
  warmup_seconds = 15
  measurement_seconds = 180
}

$jsonOut = Join-Path $runDir "in_game_result.json"
$playerLog = Join-Path $runDir "player.log"

$playerArgs = @(
  '-screen-width', "$($config.width)",
  '-screen-height', "$($config.height)",
  '-screen-fullscreen', "$($config.fullscreen)",
  '-logFile', $playerLog,
  '--benchmark', $config.scene_arg,
  '--benchmark-duration', "$($config.measurement_seconds)",
  '--warmup-seconds', "$($config.warmup_seconds)",
  '--requested-quality', $config.quality,
  '--requested-width', "$($config.width)",
  '--requested-height', "$($config.height)",
  '--requested-fullscreen', "$($config.fullscreen)",
  '--benchmark-out', $jsonOut,
  '--output-directory', $runDir,
  '--run-id', $RunId,
  '-quitAfterBenchmark'
)

# Start QA player independently and return immediately
$playerProc = Start-Process -FilePath $exe -ArgumentList $playerArgs -PassThru -WorkingDirectory (Split-Path $exe -Parent)
$playerPid = $playerProc.Id
$playerStartLocal = Get-Date

$launchRecord = [ordered]@{
  run_id = $RunId
  pid = $playerPid
  executable_path = $exe
  executable_sha256 = $exeSha256
  executable_size_bytes = (Get-Item $exe).Length
  executable_last_write_time = (Get-Item $exe).LastWriteTime.ToString('o')
  launch_arguments = $playerArgs
  requested_settings = $config
  start_time_utc = $startUtc.ToString('o')
  start_time_local = $playerStartLocal.ToString('o')
  output_directory = $runDir
  benchmark_out_json = $jsonOut
  player_log = $playerLog
  monitor_script = $monitorScript
}
$launchPath = Join-Path $runDir "launch_record.json"
$launchRecord | ConvertTo-Json -Depth 8 | Set-Content -Path $launchPath -Encoding UTF8

# Start independent monitor as a separate Windows PowerShell process
$psExe = "powershell.exe"
$monitorArgs = @(
  '-NoProfile',
  '-ExecutionPolicy', 'Bypass',
  '-File', $monitorScript,
  '-TargetPid', "$playerPid",
  '-RunId', $RunId,
  '-RunDir', $runDir,
  '-StartTimeUtc', $startUtc.ToString('o'),
  '-ExePath', $exe,
  '-ExeSha256', $exeSha256
)
$monitorProc = Start-Process -FilePath $psExe -ArgumentList $monitorArgs -PassThru -WindowStyle Hidden

$launchRecord.monitor_pid = $monitorProc.Id
$launchRecord.monitor_started_utc = (Get-Date).ToUniversalTime().ToString('o')
$launchRecord | ConvertTo-Json -Depth 8 | Set-Content -Path $launchPath -Encoding UTF8

# Summary output and return immediately
$result = [ordered]@{
  status = "LAUNCHED"
  run_id = $RunId
  player_pid = $playerPid
  monitor_pid = $monitorProc.Id
  output_directory = $runDir
  launch_record = $launchPath
  start_time_utc = $startUtc.ToString('o')
}
$result | ConvertTo-Json -Depth 6
exit 0
