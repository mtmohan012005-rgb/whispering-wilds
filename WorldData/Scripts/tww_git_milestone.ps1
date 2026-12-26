<#
.SYNOPSIS
  Safe milestone-based Git commit & optional GitHub push helper for The Whispering Wilds (UE 5.8.4).
.DESCRIPTION
  Enforces Section 2–10 rules: explicit path manifest (no git add . / -A), secret scan,
  Git LFS attribute verification, whitespace check, remote fetch & divergence check,
  NO force-push, and structured completion report output.
#>
param(
  [Parameter(Mandatory=$true)][string]$StepLabel,
  [Parameter(Mandatory=$true)][string]$CommitMessage,
  [Parameter(Mandatory=$true)][string[]]$Paths,
  [string]$Branch = "unreal-main",
  [switch]$Push,
  [bool]$SkipLfsPush = $true
)

$ErrorActionPreference = "Stop"
$Repo = "D:\TheWhisperingWilds"
$ExpectedUrl = "https://github.com/mtmohan012005-rgb/whispering-wilds.git"
Set-Location $Repo

# 1. Verify local branch & remote URL
$curBranch = (git branch --show-current).Trim()
if ($curBranch -ne "main" -and $curBranch -ne $Branch) { throw "Expected local branch 'main' or '$Branch', found '$curBranch'. Aborting." }
$remoteUrl = (git remote get-url origin).Trim()
if ($remoteUrl -ne $ExpectedUrl) { throw "Unexpected origin '$remoteUrl'. Expected '$ExpectedUrl'." }

# 2. Secret & generated-file guard
$forbidden = @($Paths | Where-Object {
  $_ -match "(^|/)\.env($|\.)" -and $_ -notmatch "\.env\.example$" -or
  $_ -match "\.(pem|key|pfx|p12)$" -or
  $_ -match "^(Binaries|Intermediate|DerivedDataCache|Saved|Build|Builds|node_modules)/"
})
if ($forbidden.Count -gt 0) {
  throw "Refusing to stage forbidden/secret/generated paths: $($forbidden -join ', ')"
}

# 3. Verify Git LFS filter coverage on binary assets
$bins = @($Paths | Where-Object { $_ -match "\.(uasset|umap|fbx|obj|wav|mp3|ogg|mp4|mov|png|tga|tif|tiff|exr|hdr)$" })
if ($bins.Count -gt 0) {
  $tmp = [System.IO.Path]::GetTempFileName()
  try {
    [System.IO.File]::WriteAllBytes($tmp, [System.Text.Encoding]::UTF8.GetBytes(($bins -join "`n") + "`n"))
    $attrs = @(cmd /c "git check-attr --stdin filter < `"$tmp`"")
    $nonLfs = @($attrs | Where-Object { $_ -notmatch ": filter: lfs$" })
    if ($nonLfs.Count -gt 0) {
      throw "Binary asset(s) missing LFS tracking:`n$($nonLfs -join "`n")"
    }
  } finally { Remove-Item $tmp -Force -ErrorAction SilentlyContinue }
}

# 4. Stage explicit NUL-delimited manifest
$nul = [System.IO.Path]::GetTempFileName()
try {
  [System.IO.File]::WriteAllBytes($nul, [System.Text.Encoding]::UTF8.GetBytes(($Paths -join [char]0) + [char]0))
  git add --pathspec-from-file="$nul" --pathspec-file-nul
  if ($LASTEXITCODE -ne 0) { throw "git add failed." }
} finally { Remove-Item $nul -Force -ErrorAction SilentlyContinue }

# 5. Validate staged changes & commit
git diff --cached --check
if ($LASTEXITCODE -ne 0) { throw "git diff --cached --check failed (whitespace/conflict marker)." }
$ns = @(git diff --cached --name-status)
if ($ns.Count -eq 0) { Write-Host "NO_STAGED_CHANGES"; exit 0 }
$added = @($ns | Where-Object { $_ -match "^A`t" }).Count
$mod   = @($ns | Where-Object { $_ -match "^M`t" }).Count
$del   = @($ns | Where-Object { $_ -match "^D`t" }).Count

git commit -m "$StepLabel`: $CommitMessage"
if ($LASTEXITCODE -ne 0) { throw "git commit failed." }
$sha = (git rev-parse HEAD).Trim()

$pushStatus = "COMMITTED (local only)"
if ($Push) {
  git fetch origin $Branch
  if ($LASTEXITCODE -ne 0) { throw "git fetch origin $Branch failed." }
  git merge-base --is-ancestor "origin/$Branch" HEAD 2>$null
  if ($LASTEXITCODE -ne 0) {
    $pushStatus = "PUSH FAILED (remote diverged or unrelated history — refusing force-push)"
    Write-Warning $pushStatus
  } else {
    if ($SkipLfsPush) { $env:GIT_LFS_SKIP_PUSH = "1" } else { Remove-Item Env:GIT_LFS_SKIP_PUSH -ErrorAction SilentlyContinue }
    $env:GIT_TERMINAL_PROMPT = "0"
    git push origin "refs/heads/$curBranch`:refs/heads/$Branch"
    if ($LASTEXITCODE -eq 0) {
      $remoteSha = (git ls-remote origin "refs/heads/$Branch").Split("`t")[0].Trim()
      $lfsNote = if ($SkipLfsPush) { " (LFS kept local)" } else { " (with LFS)" }
      $pushStatus = if ($remoteSha -eq $sha) { "PUSHED TO GITHUB$lfsNote" } else { "PUSH FAILED (SHA mismatch)" }
    } else {
      $pushStatus = "PUSH FAILED"
    }
  }
}

[PSCustomObject]@{
  Step       = $StepLabel
  CommitMsg  = $CommitMessage
  Added      = $added
  Modified   = $mod
  Deleted    = $del
  CommitID   = $sha
  Branch     = $Branch
  PushStatus = $pushStatus
} | Format-List
