# enforce_renderer_policy.ps1
# Stage 4C: keeps the project on the mandated renderer policy
# (D3D11 / SM5, TAA, no Lumen GI, no Lumen reflections, no Virtual Shadow Maps, no Nanite).
#
# Why this exists: Unreal rewrites Config/DefaultEngine.ini from its in-memory
# RendererSettings when the editor exits, which silently restored
# r.AntiAliasingMethod=4 (TSR) after it had been set to 2 (TAA). The rewrite also
# re-emitted stray "+"/"-" patch-marker lines that are not valid INI. This script
# is idempotent and is run before every measurement / packaging step.
#
# Usage:
#   powershell -NoProfile -ExecutionPolicy Bypass -File enforce_renderer_policy.ps1
#   powershell -NoProfile -ExecutionPolicy Bypass -File enforce_renderer_policy.ps1 -Check

param([switch]$Check)

$ini = 'D:\TheWhisperingWilds\Config\DefaultEngine.ini'
if (-not (Test-Path $ini)) { throw "missing $ini" }

$wanted = [ordered]@{
  'Engine.RendererSettings' = [ordered]@{
    'r.DynamicGlobalIlluminationMethod' = '0'
    'r.ReflectionMethod'                = '2'
    'r.Shadow.Virtual.Enable'           = '0'
    'r.Nanite.ProjectEnabled'           = 'False'
    'r.AntiAliasingMethod'              = '2'
    'r.TemporalAA.Upsampling'           = 'True'
  }
  'WindowsTargetPlatform.WindowsTargetSettings' = [ordered]@{
    'DefaultGraphicsRHI'         = 'DefaultGraphicsRHI_DX11'
    'D3D11TargetedShaderFormats' = 'PCD3D_SM5'
  }
  'SystemSettings' = [ordered]@{
    'r.AntiAliasingMethod'    = '2'
    'r.Shadow.Virtual.Enable' = '0'
    'r.Nanite.ProjectEnabled' = 'False'
  }
}

function Get-SectionName([string]$line) {
  if ($line -match '^\s*\[(.+)\]\s*$') { return ($Matches[1] -replace '^/+Script/', '') }
  return $null
}

$lines = New-Object System.Collections.Generic.List[string]
foreach ($l in (Get-Content $ini)) { $lines.Add($l) }
$changes = New-Object System.Collections.Generic.List[string]

# 1. remove stray patch markers such as "+r.Foo=1" / "-r.Foo=1"
$filtered = New-Object System.Collections.Generic.List[string]
foreach ($l in $lines) {
  if ($l -match '^\s*[+-][A-Za-z_][A-Za-z0-9_.]*=') { $changes.Add("removed patch marker: $($l.Trim())"); continue }
  $filtered.Add($l)
}
$lines = $filtered

# 2. drop duplicate section blocks; keep the first occurrence of each section name
$seen = @{}
$dedup = New-Object System.Collections.Generic.List[string]
$skip = $false
foreach ($l in $lines) {
  $name = Get-SectionName $l
  if ($name) {
    if ($seen.ContainsKey($name)) { $changes.Add("removed duplicate section [$name]"); $skip = $true; continue }
    $seen[$name] = $true
    $skip = $false
    $dedup.Add($l)
    continue
  }
  if ($skip) { continue }
  $dedup.Add($l)
}
$lines = $dedup

# 3. apply keys inside each section
function Find-Section([string]$suffix) {
  for ($i = 0; $i -lt $lines.Count; $i++) {
    $n = Get-SectionName $lines[$i]
    if ($n -eq $suffix) { return $i }
  }
  return -1
}

foreach ($suffix in $wanted.Keys) {
  $keys = $wanted[$suffix]
  $start = Find-Section $suffix
  if ($start -lt 0) {
    $lines.Add('')
    $lines.Add("[/Script/$suffix]")
    $start = $lines.Count - 1
    $changes.Add("section [/Script/$suffix] added")
  }
  $end = $lines.Count
  for ($i = $start + 1; $i -lt $lines.Count; $i++) {
    if (Get-SectionName $lines[$i]) { $end = $i; break }
  }
  foreach ($k in $keys.Keys) {
    $want = "$k=$($keys[$k])"
    $found = $false
    for ($i = $start + 1; $i -lt $end; $i++) {
      if ($lines[$i] -match ('^\s*' + [regex]::Escape($k) + '\s*=')) {
        $found = $true
        if ($lines[$i] -ne $want) { $changes.Add("$($lines[$i].Trim()) -> $want"); $lines[$i] = $want }
      }
    }
    if (-not $found) { $lines.Insert($end, $want); $end++; $changes.Add("$want added to [$suffix]") }
  }
}

if ($Check) {
  if ($changes.Count) { Write-Output 'NOT COMPLIANT:'; $changes | ForEach-Object { Write-Output "  $_" }; exit 1 }
  Write-Output 'renderer policy compliant'
  exit 0
}

if ($changes.Count) {
  Copy-Item $ini "$ini.bak_stage4c" -Force
  [System.IO.File]::WriteAllLines($ini, $lines, [System.Text.UTF8Encoding]::new($false))
  Write-Output "updated $ini"
  $changes | ForEach-Object { Write-Output "  $_" }
} else {
  Write-Output 'renderer policy already compliant'
}
