param(
  [Parameter(Mandatory=$true)][int]$TargetPid,
  [Parameter(Mandatory=$true)][string]$RunId,
  [Parameter(Mandatory=$true)][string]$RunDir,
  [Parameter(Mandatory=$true)][string]$StartTimeUtc,
  [string]$ExePath = "",
  [string]$ExeSha256 = ""
)

$ErrorActionPreference = "Continue"
New-Item -ItemType Directory -Force -Path $RunDir | Out-Null
$monitorCsv = Join-Path $RunDir "process_monitor.csv"
$monitorLog = Join-Path $RunDir "monitor.log"
$statusJson = Join-Path $RunDir "monitor_status.json"
$eventsJson = Join-Path $RunDir "windows_events.json"

function Write-MLog([string]$msg) {
  try { $line = "[$((Get-Date).ToUniversalTime().ToString('o'))] $msg"; Add-Content -Path $monitorLog -Value $line -Encoding UTF8 } catch { }
}

try {
  $startUtc = [DateTime]::Parse($StartTimeUtc).ToUniversalTime()
} catch {
  $startUtc = (Get-Date).ToUniversalTime()
}

$header = "timestamp_utc,elapsed_s,pid,exists,responding,cpu_total_ms,working_set_bytes,private_bytes,handle_count,threads"
if (-not (Test-Path $monitorCsv)) { Set-Content -Path $monitorCsv -Value $header -Encoding UTF8 }

$proc = $null
$procHandleKept = $false
$exitCode = $null
$exitTimeUtc = $null
$lastSnapshot = $null
$terminatedObservedAt = $null

Write-MLog "Monitor started. targetPid=$TargetPid runId=$RunId runDir=$RunDir startUtc=$($startUtc.ToString('o'))"

# Acquire and retain process handle/object while alive
try {
  $proc = [System.Diagnostics.Process]::GetProcessById($TargetPid)
  $procHandleKept = $true
  Write-MLog "Acquired process handle for PID $TargetPid"
} catch {
  Write-MLog "WARN: Could not acquire process handle for PID $TargetPid at start: $($_.Exception.Message)"
}

$maxDurationSec = 1200 # safety bound for monitor loop (20 min) without killing player
$loopStart = Get-Date
while ($true) {
  $now = Get-Date
  $nowUtc = $now.ToUniversalTime()
  $elapsed = [math]::Round(($nowUtc - $startUtc).TotalSeconds, 3)
  $exists = $false
  $responding = $null
  $cpuMs = $null
  $ws = $null
  $priv = $null
  $handles = $null
  $threads = $null

  if ($null -ne $proc) {
    try { $proc.Refresh() } catch { }
    try { $exists = -not $proc.HasExited } catch { $exists = $false }
    if ($exists) {
      try { $responding = $proc.Responding } catch { $responding = $null }
      try { $cpuMs = [math]::Round($proc.TotalProcessorTime.TotalMilliseconds, 3) } catch { $cpuMs = $null }
      try { $ws = [int64]$proc.WorkingSet64 } catch { $ws = $null }
      try { $priv = [int64]$proc.PrivateMemorySize64 } catch { $priv = $null }
      try { $handles = $proc.HandleCount } catch { $handles = $null }
      try { $threads = $proc.Threads.Count } catch { $threads = $null }
    } else {
      # Process exited; capture exit info if possible
      if ($null -eq $exitTimeUtc) {
        try { $exitTimeUtc = $proc.ExitTime.ToUniversalTime() } catch { $exitTimeUtc = $nowUtc }
      }
      if ($null -eq $exitCode) {
        try { $exitCode = $proc.ExitCode } catch { $exitCode = $null }
      }
      if ($null -eq $terminatedObservedAt) { $terminatedObservedAt = $nowUtc }
    }
  } else {
    # Fallback: try to observe by PID (no retained handle => exit code likely unavailable)
    $p2 = Get-Process -Id $TargetPid -ErrorAction SilentlyContinue
    if ($null -ne $p2) {
      $exists = $true
      try { $proc = [System.Diagnostics.Process]::GetProcessById($TargetPid); $procHandleKept = $true; Write-MLog "Acquired late process handle for PID $TargetPid" } catch { }
      try { $responding = $p2.Responding } catch { $responding = $null }
      try { $cpuMs = [math]::Round($p2.CPU * 1000.0, 3) } catch { $cpuMs = $null } # best-effort fallback
      try { $ws = [int64]$p2.WorkingSet64 } catch { $ws = $null }
      try { $priv = [int64]$p2.PrivateMemorySize64 } catch { $priv = $null }
      try { $handles = $p2.HandleCount } catch { $handles = $null }
      try { $threads = $p2.Threads.Count } catch { $threads = $null }
    } else {
      $exists = $false
      if ($null -eq $terminatedObservedAt) { $terminatedObservedAt = $nowUtc; if ($null -eq $exitTimeUtc) { $exitTimeUtc = $nowUtc } }
    }
  }

  $snap = [ordered]@{
    timestamp_utc = $nowUtc.ToString('o')
    elapsed_s = $elapsed
    pid = $TargetPid
    exists = $exists
    responding = $responding
    cpu_total_ms = $cpuMs
    working_set_bytes = $ws
    private_bytes = $priv
    handle_count = $handles
    threads = $threads
  }
  $lastSnapshot = $snap

  $line = @(
    $snap.timestamp_utc,
    $snap.elapsed_s,
    $snap.pid,
    $snap.exists,
    $(if ($null -eq $snap.responding) { "" } else { $snap.responding }),
    $(if ($null -eq $snap.cpu_total_ms) { "" } else { $snap.cpu_total_ms }),
    $(if ($null -eq $snap.working_set_bytes) { "" } else { $snap.working_set_bytes }),
    $(if ($null -eq $snap.private_bytes) { "" } else { $snap.private_bytes }),
    $(if ($null -eq $snap.handle_count) { "" } else { $snap.handle_count }),
    $(if ($null -eq $snap.threads) { "" } else { $snap.threads })
  ) -join ','
  try { Add-Content -Path $monitorCsv -Value $line -Encoding UTF8 } catch { Write-MLog "WARN: failed writing monitor row: $($_.Exception.Message)" }

  # Update status incrementally
  $status = [ordered]@{
    run_id = $RunId
    target_pid = $TargetPid
    exe_path = $ExePath
    exe_sha256 = $ExeSha256
    monitor_start_time_utc = $startUtc.ToString('o')
    last_update_utc = $nowUtc.ToString('o')
    process_exists = $exists
    exit_code = $exitCode
    exit_time_utc = $(if ($exitTimeUtc) { $exitTimeUtc.ToString('o') } else { $null })
    terminated_observed_at_utc = $(if ($terminatedObservedAt) { $terminatedObservedAt.ToString('o') } else { $null })
    process_handle_kept = $procHandleKept
    last_snapshot = $lastSnapshot
    monitor_complete = $false
  }
  try { $status | ConvertTo-Json -Depth 6 | Set-Content -Path $statusJson -Encoding UTF8 } catch { }

  if (-not $exists) { break }
  if (((Get-Date) - $loopStart).TotalSeconds -gt $maxDurationSec) {
    Write-MLog "WARN: monitor safety duration reached ($maxDurationSec s) while process still exists; stopping monitor loop without killing player"
    break
  }
  Start-Sleep -Milliseconds 1000
}

# After termination (or safety stop), collect Windows events / WER around termination
$eventSummary = [ordered]@{ collected_utc = (Get-Date).ToUniversalTime().ToString('o'); application = @(); system = @(); wer = @(); notes = @() }
try {
  $center = if ($exitTimeUtc) { [DateTime]$exitTimeUtc } elseif ($terminatedObservedAt) { [DateTime]$terminatedObservedAt } else { (Get-Date).ToUniversalTime() }
  $tStart = $center.AddMinutes(-5)
  $tEnd = $center.AddMinutes(5)
  $eventSummary.window_start_utc = $tStart.ToString('o')
  $eventSummary.window_end_utc = $tEnd.ToString('o')
  $eventSummary.target_pid = $TargetPid
  $eventSummary.run_id = $RunId

  try {
    $app = Get-WinEvent -FilterHashtable @{LogName='Application'; StartTime=$tStart.ToLocalTime(); EndTime=$tEnd.ToLocalTime()} -ErrorAction Stop |
      Where-Object { $_.Message -match "TheWhisperingWilds_QA|$TargetPid|Application Error|Windows Error Reporting|Faulting application" } |
      Select-Object -First 50 TimeCreated,Id,LevelDisplayName,ProviderName,Message
    $eventSummary.application = @($app)
  } catch { $eventSummary.notes += "Application log query failed: $($_.Exception.Message)" }

  try {
    $sys = Get-WinEvent -FilterHashtable @{LogName='System'; StartTime=$tStart.ToLocalTime(); EndTime=$tEnd.ToLocalTime()} -ErrorAction Stop |
      Where-Object { $_.Message -match "TheWhisperingWilds_QA|$TargetPid|terminated|crash|dump|WER" } |
      Select-Object -First 50 TimeCreated,Id,LevelDisplayName,ProviderName,Message
    $eventSummary.system = @($sys)
  } catch { $eventSummary.notes += "System log query failed: $($_.Exception.Message)" }

  try {
    $wer = Get-WinEvent -FilterHashtable @{LogName='Application'; ProviderName='Windows Error Reporting'; StartTime=$tStart.ToLocalTime(); EndTime=$tEnd.ToLocalTime()} -ErrorAction Stop |
      Where-Object { $_.Message -match "TheWhisperingWilds_QA|$TargetPid" } |
      Select-Object -First 50 TimeCreated,Id,LevelDisplayName,ProviderName,Message
    $eventSummary.wer = @($wer)
  } catch { $eventSummary.notes += "WER provider query failed/unavailable: $($_.Exception.Message)" }

  # Common WER report locations
  $werPaths = @(
    Join-Path $env:ProgramData "Microsoft\Windows\WER\ReportQueue"),
    (Join-Path $env:ProgramData "Microsoft\Windows\WER\ReportArchive"),
    (Join-Path $env:LOCALAPPDATA "Microsoft\Windows\WER\ReportQueue"),
    (Join-Path $env:LOCALAPPDATA "Microsoft\Windows\WER\ReportArchive")
  )
  $werHits = @()
  foreach ($wp in $werPaths) {
    try {
      if (Test-Path $wp) {
        $hits = Get-ChildItem -Path $wp -Recurse -Force -ErrorAction SilentlyContinue |
          Where-Object { $_.Name -match "WhisperingWilds_QA" -or ($_.FullName -match "WhisperingWilds_QA") -or ($_.LastWriteTime.ToUniversalTime() -ge $tStart -and $_.LastWriteTime.ToUniversalTime() -le $tEnd -and $_.Name -match "AppCrash|WER") } |
          Select-Object -First 50 FullName,LastWriteTime,Length
        if ($hits) { $werHits += $hits }
      }
    } catch { }
  }
  $eventSummary.wer_paths = @($werHits)
} catch {
  $eventSummary.notes += "Event collection failed: $($_.Exception.Message)"
}
try { $eventSummary | ConvertTo-Json -Depth 8 | Set-Content -Path $eventsJson -Encoding UTF8 } catch { Write-MLog "WARN: failed writing windows_events.json: $($_.Exception.Message)" }

# Final status
$final = [ordered]@{
  run_id = $RunId
  target_pid = $TargetPid
  exe_path = $ExePath
  exe_sha256 = $ExeSha256
  monitor_start_time_utc = $startUtc.ToString('o')
  monitor_end_time_utc = (Get-Date).ToUniversalTime().ToString('o')
  process_exists = $(if ($proc) { try { $proc.Refresh(); -not $proc.HasExited } catch { $false } } else { $false })
  exit_code = $exitCode
  exit_time_utc = $(if ($exitTimeUtc) { $exitTimeUtc.ToString('o') } else { $null })
  terminated_observed_at_utc = $(if ($terminatedObservedAt) { $terminatedObservedAt.ToString('o') } else { $null })
  process_handle_kept = $procHandleKept
  last_snapshot = $lastSnapshot
  windows_events_file = $eventsJson
  monitor_complete = $true
}
try { $final | ConvertTo-Json -Depth 6 | Set-Content -Path $statusJson -Encoding UTF8 } catch { }
Write-MLog "Monitor complete. exit_code=$exitCode exit_time_utc=$($final.exit_time_utc) handle_kept=$procHandleKept"
exit 0
