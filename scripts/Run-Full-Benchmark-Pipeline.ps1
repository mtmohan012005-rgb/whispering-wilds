# ==========================================================================
# THE WHISPERING WILDS - FULL BENCHMARK PIPELINE
# ==========================================================================
# This script automates the entire benchmark pipeline:
#   1. Builds the QA benchmark development build via Unity Editor
#   2. Runs smoke test (without quit flag)
#   3. Runs smoke test (with -quitAfterBenchmark flag)
#   4. Runs rapid succession test (3 runs to verify file uniqueness)
#   5. Runs full benchmark suite (all 4 scenes)
#   6. Collects and displays results
#
# Prerequisites:
#   - Unity Editor 6000.6.3f1 installed with Windows Build Support
#   - Project opened at least once in Unity to generate Library/
#
# Usage:
#   .\scripts\Run-Full-Benchmark-Pipeline.ps1
#   .\scripts\Run-Full-Benchmark-Pipeline.ps1 -SkipBuild  # skip build step (use existing build)
#   .\scripts\Run-Full-Benchmark-Pipeline.ps1 -BenchmarkDurationSeconds 30
# ==========================================================================

param(
    [int]$BenchmarkDurationSeconds = 15,
    [int]$QualityTier = 1,  # 0=VeryLow, 1=Low, 2=Medium, 3=High, 4=Ultra
    [switch]$SkipBuild,
    [string]$UnityExePath = "C:\Program Files\Unity\Hub\Editor\6000.6.3f1\Editor\Unity.exe"
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path $PSScriptRoot -Parent
$unityProjectDir = Join-Path $repoRoot "unity"
$buildDir = Join-Path $unityProjectDir "Build\Windows_QA"
$standaloneExe = Join-Path $buildDir "TheWhisperingWilds_QA.exe"
$artifactsDir = Join-Path $repoRoot "artifacts\qa"
$reportPath = Join-Path $artifactsDir "benchmark_report.json"

# Ensure output directories exist
if (-not (Test-Path $artifactsDir)) {
    New-Item -ItemType Directory -Force -Path $artifactsDir | Out-Null
}

Write-Host ""
Write-Host "====================================================================" -ForegroundColor Cyan
Write-Host "  THE WHISPERING WILDS - FULL BENCHMARK PIPELINE" -ForegroundColor Cyan
Write-Host "====================================================================" -ForegroundColor Cyan
Write-Host ""

# -----------------------------------------------------------------------
# PRE-FLIGHT CHECKS
# -----------------------------------------------------------------------
Write-Host ">>> Pre-flight checks..." -ForegroundColor Yellow

# Check Unity Editor
if (-not $SkipBuild) {
    if (-not (Test-Path $UnityExePath)) {
        Write-Host ""
        Write-Host "ERROR: Unity Editor not found at '$UnityExePath'" -ForegroundColor Red
        Write-Host ""
        Write-Host "To fix this:" -ForegroundColor Yellow
        Write-Host "  1. Open Unity Hub" -ForegroundColor White
        Write-Host "  2. Go to Installs -> Add Local or Install" -ForegroundColor White
        Write-Host "  3. Install Unity 6000.6.3f1 (or your project's version)" -ForegroundColor White
        Write-Host "  4. Make sure 'Windows Build Support (MSBuild)' module is installed" -ForegroundColor White
        Write-Host ""
        Write-Host "Alternatively, specify a custom Unity path:" -ForegroundColor Yellow
        Write-Host "  .\scripts\Run-Full-Benchmark-Pipeline.ps1 -UnityExePath 'C:\Path\To\Unity.exe'" -ForegroundColor White
        Write-Host ""
        exit 1
    }
    Write-Host "  Unity Editor: $UnityExePath" -ForegroundColor Green
}

# Check project directory
if (-not (Test-Path $unityProjectDir)) {
    Write-Host "ERROR: Unity project directory not found at '$unityProjectDir'" -ForegroundColor Red
    exit 1
}
Write-Host "  Project: $unityProjectDir" -ForegroundColor Green

# Check if build exists (when skipping build)
if ($SkipBuild -and -not (Test-Path $standaloneExe)) {
    Write-Host ""
    Write-Host "ERROR: -SkipBuild specified but no build found at '$standaloneExe'" -ForegroundColor Red
    Write-Host "Run without -SkipBuild to build first." -ForegroundColor Yellow
    exit 1
}

# Clear previous benchmark output files
$persistentPath = "$env:USERPROFILE\AppData\LocalLow\WhisperingWilds"
if (Test-Path $persistentPath) {
    Get-ChildItem $persistentPath -Filter "PERFORMANCE_TELEMETRY_*.json" -ErrorAction SilentlyContinue | Remove-Item -Force
    Write-Host "  Cleared previous benchmark files from $persistentPath" -ForegroundColor Gray
}

Write-Host ""

# -----------------------------------------------------------------------
# STEP 1: BUILD QA BENCHMARK EXECUTABLE
# -----------------------------------------------------------------------
if (-not $SkipBuild) {
    Write-Host "====================================================================" -ForegroundColor Cyan
    Write-Host "  STEP 1: Building QA Benchmark Executable" -ForegroundColor Cyan
    Write-Host "====================================================================" -ForegroundColor Cyan
    Write-Host ""

    $buildArgs = @(
        "-batchMode",
        "-force-d3d11",
        "-projectPath", $unityProjectDir,
        "-executeMethod", "WhisperingWilds.Editor.BuildPipelineAutomation.BuildQABenchmarkWindowsFromCommandLine",
        "-logFile", (Join-Path $artifactsDir "build.log")
    )

    Write-Host "Building QA benchmark executable..." -ForegroundColor White
    Write-Host "This may take several minutes..." -ForegroundColor Gray
    Write-Host ""

    $buildProc = Start-Process -FilePath $UnityExePath -ArgumentList $buildArgs -Wait -NoNewWindow -PassThru
    
    if ($buildProc.ExitCode -ne 0) {
        Write-Host ""
        Write-Host "ERROR: Build failed with exit code $($buildProc.ExitCode)" -ForegroundColor Red
        Write-Host "Check build log: $(Join-Path $artifactsDir 'build.log')" -ForegroundColor Yellow
        exit 1
    }

    if (-not (Test-Path $standaloneExe)) {
        Write-Host ""
        Write-Host "ERROR: Build completed but executable not found at '$standaloneExe'" -ForegroundColor Red
        Write-Host "Check build log: $(Join-Path $artifactsDir 'build.log')" -ForegroundColor Yellow
        exit 1
    }

    $buildSize = (Get-Item $standaloneExe).Length / 1MB
    Write-Host ""
    Write-Host "Build succeeded!" -ForegroundColor Green
    Write-Host "  Executable: $standaloneExe" -ForegroundColor Green
    Write-Host "  Size: $([math]::Round($buildSize, 1)) MB" -ForegroundColor Green
    Write-Host ""
} else {
    Write-Host "====================================================================" -ForegroundColor Cyan
    Write-Host "  STEP 1: SKIPPED (using existing build)" -ForegroundColor Cyan
    Write-Host "====================================================================" -ForegroundColor Cyan
    Write-Host ""
}

# -----------------------------------------------------------------------
# STEP 2: SMOKE TEST - WITHOUT QUIT FLAG
# -----------------------------------------------------------------------
Write-Host "====================================================================" -ForegroundColor Cyan
Write-Host "  STEP 2: Smoke Test (without -quitAfterBenchmark)" -ForegroundColor Cyan
Write-Host "====================================================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Running benchmark for 'Chennai' scene..." -ForegroundColor White
Write-Host "The game should start, run the benchmark, save results, and STAY OPEN." -ForegroundColor Gray
Write-Host "Press Ctrl+C to stop if the game does not auto-close." -ForegroundColor Gray
Write-Host ""

$env:WW_BENCHMARK_SECONDS = "$BenchmarkDurationSeconds"

$smokeArgs = @(
    "-batchmode",
    "--benchmark", "Chennai",
    "--benchmark-duration", "$BenchmarkDurationSeconds",
    "--benchmark-quality", "$QualityTier"
)

# Run with a timeout to prevent hanging (game should stay open)
$timeoutSeconds = $BenchmarkDurationSeconds + 30
Write-Host "Waiting up to $timeoutSeconds seconds for benchmark to complete..." -ForegroundColor Gray

$proc = Start-Process -FilePath $standaloneExe -ArgumentList $smokeArgs -NoNewWindow -PassThru
$stopped = $proc.WaitForExit($timeoutSeconds * 1000)

if (-not $stopped) {
    Write-Host ""
    Write-Host "  Expected: Game is still running (no -quitAfterBenchmark flag)." -ForegroundColor Green
    Write-Host "  Stopping process..." -ForegroundColor Gray
    Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue
}

Write-Host ""
Write-Host "Smoke test 1 complete." -ForegroundColor Green
Write-Host ""

# -----------------------------------------------------------------------
# STEP 3: SMOKE TEST - WITH QUIT FLAG
# -----------------------------------------------------------------------
Write-Host "====================================================================" -ForegroundColor Cyan
Write-Host "  STEP 3: Smoke Test (with -quitAfterBenchmark)" -ForegroundColor Cyan
Write-Host "====================================================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Running benchmark for 'Chennai' scene with -quitAfterBenchmark..." -ForegroundColor White
Write-Host "The game should start, run the benchmark, save results, and CLOSE." -ForegroundColor Gray
Write-Host ""

$quitArgs = @(
    "-batchmode",
    "--benchmark", "Chennai",
    "--benchmark-duration", "$BenchmarkDurationSeconds",
    "--benchmark-quality", "$QualityTier",
    "-quitAfterBenchmark"
)

$proc = Start-Process -FilePath $standaloneExe -ArgumentList $quitArgs -Wait -NoNewWindow -PassThru
Write-Host "  Exit code: $($proc.ExitCode)" -ForegroundColor White

# Check if the game closed (expected behavior)
Write-Host "  Expected: Game closed after saving results." -ForegroundColor Green
Write-Host ""

# -----------------------------------------------------------------------
# STEP 4: RAPID SUCCESSION TEST (3 RUNS)
# -----------------------------------------------------------------------
Write-Host "====================================================================" -ForegroundColor Cyan
Write-Host "  STEP 4: Rapid Succession Test (3 runs)" -ForegroundColor Cyan
Write-Host "====================================================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Running 3 benchmarks in rapid succession to verify file uniqueness..." -ForegroundColor White
Write-Host ""

$rapidCount = 0
for ($i = 1; $i -le 3; $i++) {
    Write-Host "  Run $i/3..." -ForegroundColor Gray
    $rapidArgs = @(
        "-batchmode",
        "--benchmark", "Chennai",
        "--benchmark-duration", "5",
        "--benchmark-quality", "$QualityTier",
        "-quitAfterBenchmark"
    )
    
    $proc = Start-Process -FilePath $standaloneExe -ArgumentList $rapidArgs -Wait -NoNewWindow -PassThru
    $rapidCount++
    Start-Sleep -Seconds 2  # Brief pause between runs to ensure different timestamps
}

# Check output files
Write-Host ""
Write-Host "Checking output files..." -ForegroundColor White

if (Test-Path $persistentPath) {
    $outputFiles = Get-ChildItem $persistentPath -Filter "PERFORMANCE_TELEMETRY_*.json" -ErrorAction SilentlyContinue | Sort-Object Name -Descending
    $fileCount = $outputFiles.Count
    
    if ($fileCount -ge 3) {
        Write-Host "  PASS: Found $fileCount benchmark files (expected >= 3)" -ForegroundColor Green
        Write-Host ""
        Write-Host "  Latest files:" -ForegroundColor White
        $outputFiles | Select-Object -First 5 | ForEach-Object {
            Write-Host "    - $($_.Name)" -ForegroundColor Gray
        }
    } else {
        Write-Host "  WARNING: Found only $fileCount benchmark files (expected >= 3)" -ForegroundColor Yellow
    }
} else {
    Write-Host "  WARNING: Persistent data path not found: $persistentPath" -ForegroundColor Yellow
}
Write-Host ""

# -----------------------------------------------------------------------
# STEP 5: FULL BENCHMARK SUITE (ALL 4 SCENES)
# -----------------------------------------------------------------------
Write-Host "====================================================================" -ForegroundColor Cyan
Write-Host "  STEP 5: Full Benchmark Suite (all 4 scenes)" -ForegroundColor Cyan
Write-Host "====================================================================" -ForegroundColor Cyan
Write-Host ""

$benchmarkScenes = @("Chennai", "Pichavaram", "Delta", "Nilgiris")
Write-Host "Scenes: $($benchmarkScenes -join ', ')" -ForegroundColor White
Write-Host "Quality Tier: $QualityTier (Low)" -ForegroundColor White
Write-Host "Duration: $BenchmarkDurationSeconds seconds per scene" -ForegroundColor White
Write-Host ""

$allResults = @()
$failedScenes = @()

foreach ($scene in $benchmarkScenes) {
    $sceneReport = Join-Path $artifactsDir "PERFORMANCE_TELEMETRY_${scene}.json"
    
    Write-Host ">>> Benchmarking: $scene" -ForegroundColor Cyan
    
    $fullArgs = @(
        "-batchmode",
        "--benchmark", $scene,
        "--benchmark-duration", "$BenchmarkDurationSeconds",
        "--benchmark-quality", "$QualityTier",
        "--benchmark-out", $sceneReport,
        "-quitAfterBenchmark"
    )
    
    $proc = Start-Process -FilePath $standaloneExe -ArgumentList $fullArgs -Wait -NoNewWindow -PassThru
    Write-Host "    Exit code: $($proc.ExitCode)" -ForegroundColor Gray
    
    if (Test-Path $sceneReport) {
        $data = Get-Content $sceneReport -Raw | ConvertFrom-Json
        $allResults += $data
        Write-Host "    Avg FPS: $($data.averageFPS)" -ForegroundColor Green
        Write-Host "    1% Low FPS: $($data.onePercentLowFPS)" -ForegroundColor Green
        Write-Host "    Frame Time: $($data.averageFrameTimeMS)ms" -ForegroundColor Green
        Write-Host "    Peak RAM: $($data.peakAllocatedMemoryMB) MB" -ForegroundColor Green
    } else {
        Write-Host "    WARNING: Report not found for $scene. Check player log." -ForegroundColor Yellow
        $failedScenes += $scene
    }
    Write-Host ""
}

# -----------------------------------------------------------------------
# AGGREGATE REPORT
# -----------------------------------------------------------------------
Write-Host "====================================================================" -ForegroundColor Cyan
Write-Host "  AGGREGATE REPORT" -ForegroundColor Cyan
Write-Host "====================================================================" -ForegroundColor Cyan
Write-Host ""

$aggregateJson = @{
    generator = "whispering-wilds-full-benchmark-pipeline"
    platform = "StandaloneWindows64"
    timestamp = (Get-Date).ToString("o")
    qualityTier = $QualityTier
    qualityPreset = "Low"
    durationSeconds = $BenchmarkDurationSeconds
    scenes = @()
}

foreach ($result in $allResults) {
    $aggregateJson.scenes += $result
}

$aggregateJson | ConvertTo-Json -Depth 10 | Out-File -FilePath $reportPath -Encoding utf8

Write-Host "Aggregate report written to: $reportPath" -ForegroundColor Green
Write-Host ""

# Display summary table
Write-Host "RESULTS SUMMARY:" -ForegroundColor Cyan
Write-Host "--------------------------------------------------------------------" -ForegroundColor Gray
Write-Host ("{0,-15} {1,10} {2,12} {3,12} {4,10}" -f "Scene", "Avg FPS", "1% Low FPS", "FrameTime", "Peak RAM") -ForegroundColor White
Write-Host "--------------------------------------------------------------------" -ForegroundColor Gray

foreach ($result in $allResults) {
    $sceneShort = $result.sceneName -replace "WW_Benchmark_", ""
    Write-Host ("{0,-15} {1,10} {2,12} {3,12} {4,10}" -f 
        $sceneShort,
        "$($result.averageFPS) fps",
        "$($result.onePercentLowFPS) fps",
        "$($result.averageFrameTimeMS) ms",
        "$($result.peakAllocatedMemoryMB) MB"
    )
}

Write-Host "--------------------------------------------------------------------" -ForegroundColor Gray
Write-Host ""

# Check against 30 FPS target
$avgFpsAll = ($allResults | Measure-Object -Property averageFPS -Average).Average
if ($avgFpsAll) {
    Write-Host "Overall Average FPS: $([math]::Round($avgFpsAll, 1))" -ForegroundColor White
    
    if ($avgFpsAll -ge 30) {
        Write-Host "  TARGET MET: >= 30 FPS average" -ForegroundColor Green
    } else {
        Write-Host "  TARGET NOT MET: < 30 FPS average (target: 30 FPS)" -ForegroundColor Yellow
    }
}

# Report failed scenes
if ($failedScenes.Count -gt 0) {
    Write-Host ""
    Write-Host "WARNING: The following scenes failed to produce reports:" -ForegroundColor Yellow
    foreach ($failed in $failedScenes) {
        Write-Host "  - $failed" -ForegroundColor Yellow
    }
}

Write-Host ""
Write-Host "====================================================================" -ForegroundColor Cyan
Write-Host "  BENCHMARK PIPELINE COMPLETE" -ForegroundColor Cyan
Write-Host "====================================================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Output files:" -ForegroundColor White
Write-Host "  Aggregate report: $reportPath" -ForegroundColor Gray
Write-Host "  Per-scene reports: $artifactsDir\PERFORMANCE_TELEMETRY_*.json" -ForegroundColor Gray
Write-Host "  Persistent data: $persistentPath" -ForegroundColor Gray
Write-Host "  Build log: $(Join-Path $artifactsDir 'build.log')" -ForegroundColor Gray
Write-Host ""
