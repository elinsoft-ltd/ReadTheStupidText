# The book-only steps after the global drawer saved a picture (Slice 694 part D; Slice 557 took them out of the global save).
# The illustrator briefs `chatgpt-draw` with a STAGING `out` path (<out folder>/staging/cand-<page>.jpg); after its `SAVED` answer it runs:
#   pwsh after-save.ps1 -Staged <staging picture> -Path <out folder>/cand-<page>.jpg -BackupFolder <the brief's backup> -LogFolder <absolute content/dino/<stem> of the worktree> [-UserAskedRedo]
#   A relative -LogFolder, or a log folder or picture path inside the primary checkout, is refused (exit 1, nothing replaced).
#   (-Copy: install a copy of an earlier saved try, e.g. an accepted one, and leave the source where it is.)
# It (1) refuses to replace a page on the book's art.md "## Accepted by the user" list unless -UserAskedRedo (only when the user named the page),
# (2) copies a picture it replaces to the backup folder, (3) moves the staged picture into place, (4) writes <name>.small.jpg beside it
# (tools/dino/picture-review-copy.ps1, the one resize function) and (5) writes the line-70 overlay (line70.ps1), then prints ONE line, the one
# the illustrator read from the old gemini-step.ps1: SAVED <path> <WxH> <bytes> bytes | small <path> | line70 <overlay png>
# Exit codes: 0 done; 1 nothing replaced (refused, no staged picture, not a picture); 2 the picture IS saved but the small copy failed
# ("SAVED <path>; small copy failed: <reason>": never draw again, run pwsh tools/dino/picture-review-copy.ps1 <path>) or the line-70
# overlay failed (the full SAVED line with `line70 FAILED(<reason>)`) or the log row of -Staged could not be pointed at the final file (the full
# SAVED line, then `LOG WARNING: ...` and `ERROR: ... picture log row` on stderr: add the row with tools/dino/picture-log.ps1). -Copy never touches the log.
param(
  [Parameter(Mandatory = $true)][string]$Staged,
  [Parameter(Mandatory = $true)][string]$Path,
  [string]$BackupFolder = '',   # book content needs the working folder's previous/ (accepted-pages.ps1, Assert-BackupFolder)
  [switch]$UserAskedRedo,       # only when the user named this page; without it an accepted page is refused
  [string]$LogFolder = '',      # the brief's ABSOLUTE log folder (<worktree>/content/dino/<stem>): its `saved` row for -Staged is pointed at the final file and gets the tries/ copy
  [switch]$Copy                 # Slice 496: install a COPY of an earlier saved try (the owner accepted it); -Staged is never changed or moved
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

. (Join-Path $PSScriptRoot '..\..\..\tools\dino\picture-review-copy.ps1')   # New-ReviewCopy
. (Join-Path $PSScriptRoot 'accepted-pages.ps1')   # Assert-NotAccepted, Assert-BackupFolder, Backup-ReplacedFiles

function Get-FullPath([string]$path) { $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($path) }

function Read-Dimensions([string]$file) {
  $picture = [System.Drawing.Image]::FromFile($file)
  try { return @{ Width = $picture.Width; Height = $picture.Height } }
  finally { $picture.Dispose() }
}

# The staged picture first moves to a temp name beside the target, then replaces the original in one -Force move, so a failure at
# either step leaves the page's picture as it was and the staged picture where it was.
function Move-IntoPlace([string]$source, [string]$final) {
  $temp = "$final.new-$([guid]::NewGuid().ToString('N'))"
  Move-Item -LiteralPath $source -Destination $temp
  try { Move-Item -LiteralPath $temp -Destination $final -Force }
  catch { Move-Item -LiteralPath $temp -Destination $source -Force -ErrorAction SilentlyContinue; throw }
}

# The same page under another picture extension goes only after the new picture is in place (it was backed up first).
function Remove-OtherExtensionOriginals([string]$final) {
  $stem = Join-Path ([System.IO.Path]::GetDirectoryName($final)) ([System.IO.Path]::GetFileNameWithoutExtension($final))
  foreach ($ext in '.jpg', '.jpeg', '.png') {
    if ("$stem$ext" -ne $final) { Remove-Item -LiteralPath "$stem$ext" -ErrorAction SilentlyContinue }
  }
}

# line70.ps1 runs in this process and throws when the overlay cannot be written; the picture is already in place by then, so a
# failure is reported in the SAVED line (and exit 2), never thrown past it.
function Get-OverlayPath([string]$picture) {
  try {
    $text = (& (Join-Path $PSScriptRoot 'line70.ps1') $picture 2>&1 | ForEach-Object { "$_" }) -join "`n"
    $png = $text -split "`n" | Where-Object { $_ -like '*.png' } | Select-Object -Last 1
    if ($LASTEXITCODE -ne 0 -or -not $png) { throw $text }
    return $png.Trim()
  }
  catch {
    $script:Line70Failed = $true
    return "FAILED($("$($_.Exception.Message)" -replace '\s+', ' '))"
  }
}

# Slice 694 part D: the global drawer logged a `saved` row naming the STAGING path. The picture is now at its candidate name, so the
# row (the only `saved` row of this try) is pointed at the final file and gets the per-try copy (`kept`, tries/<page>-try<n>.<ext>
# beside the picture, with its .small.jpg) that the preview page and the Accept-an-earlier-try install read, as picture-log.ps1 did.
$script:Line70Failed = $false
$logLockName = 'Global\DinoPictureLog'   # the same named mutex picture-log.ps1 takes
$logUtf8 = New-Object System.Text.UTF8Encoding($false)

function Test-SamePath([string]$left, [string]$right) {
  if (-not $left -or -not $right) { return $false }
  # a row with an illegal path character (5.1 throws on it) is not the row we look for, and must not fail the lookup of the others
  try { return [System.IO.Path]::GetFullPath($left) -ieq [System.IO.Path]::GetFullPath($right) }
  catch { return $false }
}

# Only a drive-letter path with a separator, a UNC path or a rooted POSIX path counts: `\foo` and `C:foo` are rooted for IsPathRooted but relative to something.
function Test-AbsolutePath([string]$path) {
  if ($path -match '^([A-Za-z]:[\\/]|\\\\|//)') { return $true }
  return $path.StartsWith('/') -and [System.IO.Path]::DirectorySeparatorChar -eq '/'
}

# The saved row is edited as text, not parsed and written back, so every untouched field keeps its exact bytes (ConvertTo-Json re-escapes < > ' and non-ASCII on 5.1).
function ConvertTo-JsonString([string]$text) {
  $escaped = $text.Replace('\', '\\').Replace('"', '\"').Replace("`r", '\r').Replace("`n", '\n').Replace("`t", '\t')
  return '"' + $escaped + '"'
}

function Set-RowFileAndKept([string]$line, [string]$final, [string]$kept) {
  $pattern = '"file"\s*:\s*"(?:[^"\\]|\\.)*"'
  if ($line -notmatch $pattern) { throw 'the saved row has no "file" field' }
  $withFile = ([regex]$pattern).Replace($line, [System.Text.RegularExpressions.MatchEvaluator]{ param($match) '"file":' + (ConvertTo-JsonString $final) }, 1)
  $body = $withFile.TrimEnd()
  if (-not $body.EndsWith('}')) { throw 'the saved row is not a JSON object' }
  return $body.Substring(0, $body.Length - 1) + ',"kept":' + (ConvertTo-JsonString $kept) + '}'
}

# The primary checkout's .git is a folder; a worktree's .git is a file. <checkout>/content/dino is the book-store clone, not the checkout.
function Test-InPrimaryCheckout([string]$path) {
  $at = [System.IO.Path]::GetFullPath($path)
  while ($at -and -not (Test-Path -LiteralPath $at)) { $at = [System.IO.Path]::GetDirectoryName($at) }
  while ($at) {
    $git = Join-Path $at '.git'
    $isBookStoreClone = (($at -replace '\\', '/').TrimEnd('/') -match '/content/dino$') -and (Test-Path -LiteralPath (Join-Path (Split-Path (Split-Path $at -Parent) -Parent) 'content.lock'))
    if (-not $isBookStoreClone -and (Test-Path -LiteralPath $git)) { return (Test-Path -LiteralPath $git -PathType Container) }
    $at = [System.IO.Path]::GetDirectoryName($at)
  }
  return $false
}

function Assert-OutsidePrimary([string]$path, [string]$what) {
  if (Test-InPrimaryCheckout $path) { throw "REFUSED: $what $path is inside the primary checkout (nothing is written there); use the book worktree's absolute path." }
}

function Copy-TryAside([string]$final, [string]$tryName) {
  $folder = Join-Path ([System.IO.Path]::GetDirectoryName($final)) 'tries'
  New-Item -ItemType Directory -Force -Path $folder | Out-Null
  $ext = [System.IO.Path]::GetExtension($final)
  Copy-Item -LiteralPath $final -Destination (Join-Path $folder "$tryName$ext") -Force
  $small = [System.IO.Path]::ChangeExtension($final, '.small.jpg')
  if (Test-Path -LiteralPath $small -PathType Leaf) { Copy-Item -LiteralPath $small -Destination (Join-Path $folder "$tryName.small.jpg") -Force }
  return "tries/$tryName$ext"
}

function Find-SavedRow([string[]]$lines, [string]$stagedPath) {
  for ($i = $lines.Count - 1; $i -ge 0; $i--) {
    try { $row = $lines[$i] | ConvertFrom-Json } catch { continue }
    if ($row.event -eq 'saved' -and -not $row.kept -and (Test-SamePath "$($row.file)" $stagedPath)) { return $i }
  }
  return -1
}

function Update-SavedRow([string]$logFolder, [string]$stagedPath, [string]$final) {
  $logPath = Join-Path $logFolder 'picture-log.jsonl'
  if (-not (Test-Path -LiteralPath $logPath -PathType Leaf)) { throw "no picture log at $logPath" }
  $mutex = New-Object System.Threading.Mutex($false, $logLockName)
  $held = $false
  try {
    try { $held = $mutex.WaitOne(10000) } catch [System.Threading.AbandonedMutexException] { $held = $true }
    if (-not $held) { throw 'could not get the log lock in 10 s' }
    $lines = @([System.IO.File]::ReadAllLines($logPath, $logUtf8))
    $index = Find-SavedRow $lines $stagedPath
    if ($index -lt 0) { throw "no saved row names $stagedPath" }
    $row = $lines[$index] | ConvertFrom-Json
    # a row with no page or try would be kept as `-try.jpg` / `3-try.jpg` and the next sheet would overwrite it: refuse, the row is added by hand
    if ("$($row.page)" -eq '' -or "$($row.try)" -eq '') { throw "the saved row has no page or no try, so no name for its kept copy can be made" }
    $kept = Copy-TryAside $final "$($row.page)-try$($row.try)"
    $lines[$index] = Set-RowFileAndKept $lines[$index] $final $kept
    $temp = "$logPath.new-$([guid]::NewGuid().ToString('N'))"
    try {
      [System.IO.File]::WriteAllText($temp, (($lines -join "`n") + "`n"), $logUtf8)
      Move-Item -LiteralPath $temp -Destination $logPath -Force
    }
    catch { Remove-Item -LiteralPath $temp -Force -ErrorAction SilentlyContinue; throw }
  }
  finally { if ($held) { $mutex.ReleaseMutex() }; $mutex.Dispose() }
}

function Get-SizeWarning([int]$width, [int]$height) {
  if ([math]::Abs($width * 4 - $height * 3) -gt $height * 0.03) { return " | WARNING: $Path is not 3:4, so it is probably the wrong picture." }
  return ''
}

$source = Get-FullPath $Staged
# The picture keeps its own extension (a high-res copy may be a .png): only the base name comes from -Path.
$target = [System.IO.Path]::ChangeExtension((Get-FullPath $Path), ([System.IO.Path]::GetExtension($source)).ToLowerInvariant())
if ($LogFolder -and -not (Test-AbsolutePath $LogFolder)) { throw "REFUSED: -LogFolder must be an absolute path (a relative one lands in whatever folder this process runs in): $LogFolder" }
Assert-OutsidePrimary $target 'the picture path'
if ($LogFolder) { Assert-OutsidePrimary $LogFolder 'the log folder' }
Assert-NotAccepted $target $UserAskedRedo.IsPresent   # throws before anything is touched
Assert-BackupFolder $target $BackupFolder
if (-not (Test-Path -LiteralPath $source -PathType Leaf)) { throw "No staged picture at $source (the drawer's SAVED line names it)." }
if ($source -ieq $target) { throw "-Staged and -Path are the same file: $source" }
$global:LASTEXITCODE = 0
$backups = @(Backup-ReplacedFiles $target $BackupFolder)
foreach ($kept in $backups) { Write-Host "Previous picture kept at $kept" }   # not $copy: PowerShell names are case-insensitive and $Copy is the switch
$size = Read-Dimensions $source   # a file that is not a picture fails here, before anything is replaced
if ($Copy) { Copy-Item -LiteralPath $source -Destination $target -Force } else { Move-IntoPlace $source $target }
Remove-OtherExtensionOriginals $target
$bytes = (Get-Item -LiteralPath $target).Length
$smallError = $null
try { $small = New-ReviewCopy $target }
catch {
  $smallError = $_.Exception.Message
  # a small copy left from the page's earlier picture would show the old picture beside the new one
  $stale = [System.IO.Path]::ChangeExtension($target, '.small.jpg')
  if (Test-Path -LiteralPath $stale -PathType Leaf) { Remove-Item -LiteralPath $stale -Force -ErrorAction SilentlyContinue }
}
# The row is updated before a failed small copy exits 2, so the try keeps its final file and `kept` copy in that case too.
# -Copy installs a copy of a try that already has its row and kept copy, so it leaves the log alone on purpose.
$logError = $null
if ($LogFolder -and -not $Copy) {
  try { Update-SavedRow (Get-FullPath $LogFolder) $source $target }
  catch {
    $logError = $_.Exception.Message
    Write-Host "LOG WARNING: the saved row was not pointed at $target and has no kept copy ($logError); add it with tools/dino/picture-log.ps1"
  }
}
# Every failure is named on stderr, so the illustrator's `picture log row was not updated` rule fires whichever other failure came with it.
function Write-LogRowError { if ($logError) { [Console]::Error.WriteLine("ERROR: saved $target but its picture log row was not updated: $logError") } }
if ($smallError) {
  [Console]::Error.WriteLine("ERROR: saved $target but no small copy: $smallError. Run: pwsh tools/dino/picture-review-copy.ps1 $target")
  Write-LogRowError
  Write-Host "SAVED $target; small copy failed: $smallError"
  exit 2
}
$overlay = Get-OverlayPath $target
Write-Host "SAVED $target $($size.Width)x$($size.Height) $bytes bytes | small $small | line70 $overlay$(Get-SizeWarning $size.Width $size.Height)"
if ($script:Line70Failed) {
  [Console]::Error.WriteLine("ERROR: saved $target but the line-70 overlay failed: $overlay")
  Write-LogRowError
  exit 2
}
if ($logError) {
  Write-LogRowError
  exit 2
}
