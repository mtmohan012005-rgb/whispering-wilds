param(
    [int]$BenchmarkDurationSeconds = 15,
    [string]$OutReport = "artifacts\qa\benchmark_report.json",
    [string]$LogFile = "artifacts\qa\benchmark_headless.log",
    [switch]$Standalone,
    [string]$StandaloneExe,
    [int]$QualityTier = 1  # 0=VeryLow, 1=Low, 2=Medium, 3=High, 4=Ultra
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path $PSScriptRoot -Parent
$unityExe = "C:\Program Files\Unity\Hub\Editor\6000.6.3f1\Editor\Unity.exe"
$projectDir = Join-Path $repoRoot "unity"
$reportPath = Join-Path $repoRoot $OutReport
$logPath = Join-Path $repoRoot $LogFile

$outDir = Split-Path $reportPath -Parent
if (-not (Test-Path $outDir)) {
    New-Item -ItemType Directory -Force -Path $outDir | Out-Null
}

$env:WW_BENCHMARK_SECONDS = "$BenchmarkDurationSeconds"

# Scene names for benchmarking (used by both Editor and standalone modes)
$benchmarkScenes = @("Chennai", "Pichavaram", "Delta", "Nilgiris")

if ($Standalone) {
    # -----------------------------------------------------------------------
    # STANDALONE MODE: Run benchmarks against a built executable
    # -----------------------------------------------------------------------
    if (-not $StandaloneExe) {
        # Default: look for the build in the standard Unity build output location
        $StandaloneExe = Join-Path $repoRoot "Builds\WhisperingWilds.exe"
    }

    if (-not (Test-Path $StandaloneExe)) {
        Write-Error "Standalone executable not found at '$StandaloneExe'. Build the game first."
        exit 1
    }

    Write-Host "=========================================="
    Write-Host "Running Standalone Benchmarks"
    Write-Host "=========================================="
    Write-Host "Executable: $StandaloneExe"
    Write-Host "Scenes: $($benchmarkScenes -join ', ')"
    Write-Host "Quality Tier: $QualityTier"
    Write-Host "Duration: $BenchmarkDurationSeconds s"
    Write-Host ""

    $allReports = @()
    foreach ($scene in $benchmarkScenes) {
        $sceneReport = Join-Path $outDir "PERFORMANCE_TELEMETRY_${scene}.json"

        Write-Host ">>> Benchmarking: $scene"
        $standaloneArgs = @(
            "-batchmode",
            "--benchmark", $scene,
            "--benchmark-duration", "$BenchmarkDurationSeconds",
            "--benchmark-quality", "$QualityTier",
            "--benchmark-out", $sceneReport
        )

        $proc = Start-Process -FilePath $StandaloneExe -ArgumentList $standaloneArgs -Wait -NoNewWindow -PassThru
        Write-Host "    Exit code: $($proc.ExitCode)"

        if (Test-Path $sceneReport) {
            $allReports += Get-Content $sceneReport -Raw
        }
        else {
            Write-Warning "    Report not found for $scene. Check the player log."
        }
    }

    # Aggregate all scene reports into a single file
    $aggregateJson = @{
        generator = "whispering-wilds-standalone-benchmark"
        platform = "StandaloneWindows64"
        timestamp = (Get-Date).ToString("o")
        qualityTier = $QualityTier
        durationSeconds = $BenchmarkDurationSeconds
        scenes = @()
    }

    foreach ($scene in $benchmarkScenes) {
        $sceneReport = Join-Path $outDir "PERFORMANCE_TELEMETRY_${scene}.json"
        if (Test-Path $sceneReport) {
            $data = Get-Content $sceneReport -Raw | ConvertFrom-Json
            $aggregateJson.scenes += $data
        }
    }

    $aggregateJson | ConvertTo-Json -Depth 10 | Out-File -FilePath $reportPath -Encoding utf8
    Write-Host ""
    Write-Host "Aggregate report written to $reportPath"
    Get-Content $reportPath
    exit 0
}

# -----------------------------------------------------------------------
# EDITOR MODE: Run benchmarks via Unity Editor batch mode (legacy)
# -----------------------------------------------------------------------
$unityArgs = @(
    "-batchMode",
    "-force-d3d11",
    "-projectPath", $projectDir,
    "-executeMethod", "WhisperingWilds.Editor.QA.RunHeadlessBenchmark.RunFromCommandLine",
    "-benchmarkScene", "Assets/_Project/Scenes/WW_Benchmark_Chennai.unity",
    "-benchmarkScene", "Assets/_Project/Scenes/WW_Benchmark_Pichavaram.unity",
    "-benchmarkScene", "Assets/_Project/Scenes/WW_Benchmark_Delta.unity",
    "-benchmarkScene", "Assets/_Project/Scenes/WW_Benchmark_Nilgiris.unity",
    "-benchmarkTimeout", "120",
    "-benchmarkOut", $reportPath,
    "-logFile", $logPath
)

Write-Host "=========================================="
Write-Host "Running 4 Whispering Wilds Benchmarks (Editor Mode)"
Write-Host "=========================================="
Write-Host "Unity: $unityExe"
Write-Host "Scenes: Chennai, Pichavaram, Delta, Nilgiris"
Write-Host "Report: $reportPath"
Write-Host "Log: $logPath"
Write-Host ""

$proc = Start-Process -FilePath $unityExe -ArgumentList $unityArgs -Wait -NoNewWindow -PassThru
Write-Host "Unity exited with code: $($proc.ExitCode)"

if (Test-Path $reportPath) {
    Write-Host "Benchmark report successfully generated at $reportPath"
    Get-Content $reportPath
} else {
    Write-Warning "Benchmark report not found at $reportPath. Check log at $logPath"
}
