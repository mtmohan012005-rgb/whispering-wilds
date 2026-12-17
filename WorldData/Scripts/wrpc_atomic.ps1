param(
  [string]$CodeFile = "",
  [string]$Code = "",
  [int]$TimeoutSec = 120
)
$dir = "D:\TheWhisperingWilds\Saved\WWRPC"
New-Item -ItemType Directory -Force -Path $dir | Out-Null
$cmdPath = Join-Path $dir "cmd.json"
$cmdTmp  = Join-Path $dir "cmd.json.tmp"
$resPath = Join-Path $dir "res.json"
if ($CodeFile -ne "") { $Code = Get-Content -Raw -Path $CodeFile }
if ($Code -eq "") { "no code"; exit 1 }
$id = [Guid]::NewGuid().ToString("N")
$payload = @{ id = $id; code = $Code } | ConvertTo-Json -Compress
if (Test-Path $resPath) { Remove-Item $resPath -Force }
[System.IO.File]::WriteAllText($cmdTmp, $payload, [System.Text.UTF8Encoding]::new($false))
Move-Item -Force -Path $cmdTmp -Destination $cmdPath
$deadline = (Get-Date).AddSeconds($TimeoutSec)
while ((Get-Date) -lt $deadline) {
  Start-Sleep -Milliseconds 300
  if (Test-Path $resPath) {
    try { $res = Get-Content -Raw -Path $resPath | ConvertFrom-Json } catch { continue }
    if ($res.id -eq $id) {
      if ($res.ok) { if ($null -ne $res.result) { $res.result } else { "OK" } }
      else { "ERROR:`n$($res.error)" }
      exit 0
    }
  }
}
"TIMEOUT waiting for editor RPC"
exit 2