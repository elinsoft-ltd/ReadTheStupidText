# Slice 495: one JSON line for every picture try of a Dino book, in content/dino/<stem>/picture-log.jsonl (Slice 694 part C: the private store holds it, pushed with the book by content.mjs push).
#   pwsh tools/dino/picture-log.ps1 add -Stem <stem> -Page <p> -Event <e> [-Try <n>] [-Group r8] [-Account <email>] [-Model Hydrogen]
#        [-Chat new|same|https://chatgpt.com/c/<id>] [-Attachments a.jpg,b.jpg] [-Prompt <text> | -PromptFile <file>] [-File <path>] [-Reason <text>] [-By illustrator]
#   pwsh tools/dino/picture-log.ps1 show -Stem <stem> [-Page <p>] [-Full]     prints a page's history (-Full adds the prompt)
# Page: cover, back-cover, a page number, or a sheet name such as lineup. Without -Try, `saved` and `refused` start the page's next try
# (highest try so far + 1) and every other event belongs to the page's current try (1 when there is none yet).
# The line is appended under a machine-wide lock as UTF-8, LF, so two illustrators never interleave half lines. The book folder
# is found from -Root, else $env:DINO_PICTURE_LOG_ROOT (test seam), else the checkout this script lives in (never the caller's folder).
# Slice 614: `add` and `check` refuse (exit 1, "picture-log: REFUSED ...") a log path inside the primary checkout; -LogFolder <dir> logs to <dir>/picture-log.jsonl
# instead (a run with no worktree of its own). `check` only prints `LOG OK <path>` or the refusal, so an agent can learn before it draws that its rows have a home.
# Exit codes: 0 done; 1 refused (unknown event, bad stem or page, a log inside the primary checkout) or the log could not be written.
param(
  [Parameter(Mandatory = $true, Position = 0)][ValidateSet('add', 'show', 'check')][string]$Verb,
  [Parameter(Mandatory = $true)][string]$Stem,
  [string]$Page = '',
  [string]$Event = '',
  [int]$Try = 0,
  [string]$Group = '',
  [string]$Account = '',
  [string]$Model = '',
  [ValidatePattern('^(|new|same|https://chatgpt\.com/\S+)$')][string]$Chat = '',   # Slice 610: the real chat address of a ChatGPT picture is allowed too
  [string]$Attachments = '',   # file names joined by a comma (pwsh -File passes a comma list as one string)
  [string]$Prompt = '',
  [string]$PromptFile = '',   # the exact text sent, read as UTF-8 (use it for a multi-line prompt)
  [string]$File = '',
  [string]$Reason = '',
  [string]$ReasonFile = '',   # Slice 496: the reason read as UTF-8 from this file (an owner's note is never put on a command line); wins over -Reason
  [ValidateSet('illustrator', 'reviewer', 'owner', 'coordinator')][string]$By = 'illustrator',
  [string]$Root = '',
  [string]$LogFolder = '',   # Slice 614: a run with no worktree of its own logs to <LogFolder>/picture-log.jsonl (its work folder); the install PR copies the rows into the book's log
  [switch]$Full
)
$ErrorActionPreference = 'Stop'

$logFileName = 'picture-log.jsonl'
$lockName = 'Global\DinoPictureLog'
$lockWaitMilliseconds = 15000
$validEvents = @('refused', 'saved', 'check-pass', 'check-fail', 'review-pass', 'review-fail', 'owner-accept', 'owner-reject', 'installed')
$startsNewTry = @('saved', 'refused')
$stemPattern = '^[a-z0-9][a-z0-9-]*$'
$pagePattern = '^[A-Za-z0-9][A-Za-z0-9._-]*$'
$utf8 = New-Object System.Text.UTF8Encoding($false)

function Stop-Log([string]$message) { Write-Host "picture-log: $message"; exit 1 }

# The checkout this script lives in, never the caller's current folder (no git probe, so $LASTEXITCODE is never touched).
function Resolve-Root {
  if ($Root) { return $Root }
  if ($env:DINO_PICTURE_LOG_ROOT) { return $env:DINO_PICTURE_LOG_ROOT }
  return (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
}

function Get-LogPath {
  # Slice 614: a relative -LogFolder resolves against the PowerShell location (not the .NET process directory), and this one path serves the check and every write.
  if ($LogFolder) { return Join-Path $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($LogFolder) $logFileName }
  Join-Path (Join-Path (Join-Path (Resolve-Root) 'content/dino') $Stem) $logFileName
}

# Slice 614: nothing is written into the primary checkout (owner, 2026-12-11). The primary's .git is a folder; a worktree's .git is a file.
# Walks up from the first folder that exists; a path under no repository is fine (a work folder, a test root).
function Test-InPrimaryCheckout([string]$path) {
  $at = [System.IO.Path]::GetFullPath($path)
  while ($at -and -not (Test-Path -LiteralPath $at)) { $at = [System.IO.Path]::GetDirectoryName($at) }
  while ($at) {
    $git = Join-Path $at '.git'
    # Slice 694 part C: <checkout>/content/dino is the pulled book-store clone with its own .git folder; it is not the checkout, so the walk goes on to the checkout that holds it.
    $isBookStoreClone = (($at -replace '\\', '/').TrimEnd('/') -match '/content/dino$') -and (Test-Path -LiteralPath (Join-Path $at '.git')) -and (Test-Path -LiteralPath (Join-Path (Split-Path (Split-Path $at -Parent) -Parent) 'content.lock'))
    if (-not $isBookStoreClone -and (Test-Path -LiteralPath $git)) { return (Test-Path -LiteralPath $git -PathType Container) }
    $at = [System.IO.Path]::GetDirectoryName($at)
  }
  return $false
}

function Assert-LogOutsidePrimary {
  $path = Get-LogPath
  if (Test-InPrimaryCheckout $path) { Stop-Log "REFUSED: $path is inside the primary checkout (nothing is written there); run from a worktree or pass -LogFolder <a work folder outside it>" }
}

function Read-LogLines([string]$path) {
  if (-not (Test-Path -LiteralPath $path)) { return @() }
  $rows = @()
  $number = 0
  foreach ($text in [System.IO.File]::ReadAllLines($path, $utf8)) {
    $number++
    if (-not $text.Trim()) { continue }
    try { $rows += ($text | ConvertFrom-Json) }
    catch { $script:badLines++; Write-Host "picture-log: WARNING skipped unreadable line $number of $path" }
  }
  return $rows
}

function Get-PageValue([string]$text) {
  $number = 0
  if ([int]::TryParse($text, [ref]$number)) { return $number }
  return $text
}

function Get-NextTry([string]$path) {
  $tries = @()
  foreach ($row in @(Read-LogLines $path | Where-Object { "$($_.page)" -eq $Page })) {
    $value = 0
    if ([int]::TryParse("$($row.try)", [ref]$value)) { $tries += $value }
    else { Write-Host "picture-log: WARNING ignored a non-numeric try '$($row.try)' on page $Page for numbering" }
  }
  $highest = if ($tries.Count) { ($tries | Measure-Object -Maximum).Maximum } else { 0 }
  if ($startsNewTry -contains $Event) { return $highest + 1 }
  return [Math]::Max($highest, 1)
}

# Slice 496: every try of a page is saved at the same path (cand-<page>.jpg), so a `saved` line also keeps this try's own copy of the
# picture (and its .small.jpg) in a tries/ folder beside it, named with the try number, and logs the copy as `kept`. Fails open: '' and a warning.
#   The slow copy runs BEFORE the log mutex is taken (to temp names); inside the mutex, once the try number is known, it is only renamed.
function Copy-TryAside {
  if ($Event -ne 'saved' -or -not $File) { return $null }
  try {
    $source = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($File)
    if (-not (Test-Path -LiteralPath $source -PathType Leaf)) { Write-Host "picture-log: NOTE no kept copy: $source does not exist"; return $null }
    $folder = Join-Path ([System.IO.Path]::GetDirectoryName($source)) 'tries'
    New-Item -ItemType Directory -Force -Path $folder | Out-Null
    $temp = "$Page-pending-$([guid]::NewGuid().ToString('N'))"
    $aside = [pscustomobject]@{ Folder = $folder; Ext = [System.IO.Path]::GetExtension($source); Temp = $temp; HasSmall = $false }
    Copy-Item -LiteralPath $source -Destination (Join-Path $folder ($temp + $aside.Ext)) -Force
    $small = [System.IO.Path]::ChangeExtension($source, '.small.jpg')
    if (Test-Path -LiteralPath $small -PathType Leaf) { Copy-Item -LiteralPath $small -Destination (Join-Path $folder "$temp.small.jpg") -Force; $aside.HasSmall = $true }
    return $aside
  }
  catch {
    if ($aside) { Remove-PendingCopy $aside }
    Write-Host "picture-log: NOTE no kept copy of this try (the log line has no kept): $($_.Exception.Message)"
    return $null
  }
}

function Save-TryCopy($aside, [int]$tryNumber) {
  if (-not $aside) { return '' }
  try {
    $name = "$Page-try$tryNumber"
    $kept = Join-Path $aside.Folder ($name + $aside.Ext)
    Move-Item -LiteralPath (Join-Path $aside.Folder ($aside.Temp + $aside.Ext)) -Destination $kept -Force
    if ($aside.HasSmall) { Move-Item -LiteralPath (Join-Path $aside.Folder "$($aside.Temp).small.jpg") -Destination (Join-Path $aside.Folder "$name.small.jpg") -Force }
    return "tries/$name$($aside.Ext)"   # relative to the saved picture's folder, so the log survives a moved checkout (Slice 496 review)
  }
  catch { Write-Host "picture-log: NOTE no kept copy of this try (the log line has no kept): $($_.Exception.Message)"; return '' }
}

function New-LogLine([int]$tryNumber, $aside) {
  $sent = $Prompt
  $why = $Reason
  if ($PromptFile) {
    try {
      # A relative path means relative to PowerShell's location, not the .NET process folder.
      $promptPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($PromptFile)
      $sent = [System.IO.File]::ReadAllText($promptPath, $utf8)
    }
    catch {
      $why = (@($Reason, 'prompt-unreadable') | Where-Object { $_ }) -join '; '
      Write-Host "picture-log: WARNING could not read -PromptFile '$PromptFile', logged with the -Prompt given (empty if none): $($_.Exception.Message)"
    }
  }
  if ($ReasonFile) {
    try { $why = [System.IO.File]::ReadAllText($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($ReasonFile), $utf8).Trim() }
    catch { Write-Host "picture-log: WARNING could not read -ReasonFile '$ReasonFile', logged with the -Reason given: $($_.Exception.Message)" }
  }
  $files = @($Attachments -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ })
  $row = [ordered]@{
    time = (Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ'); stem = $Stem; page = (Get-PageValue $Page); try = $tryNumber
    group = $Group; account = $Account; model = $Model; chat = $Chat; attachments = $files; prompt = $sent
    event = $Event; file = $File; reason = $why; by = $By
  }
  $kept = Save-TryCopy $aside $tryNumber
  if ($kept) { $row.kept = $kept }
  ($row | ConvertTo-Json -Compress -Depth 4)
}

# The lock is a named mutex, so it covers every process on the machine; an abandoned one (a killed illustrator) still counts as acquired.
function Add-Line {
  $path = Get-LogPath
  New-Item -ItemType Directory -Force -Path ([System.IO.Path]::GetDirectoryName($path)) | Out-Null
  $aside = Copy-TryAside
  $mutex = New-Object System.Threading.Mutex($false, $lockName)
  $held = $false
  try {
    try { $held = $mutex.WaitOne($lockWaitMilliseconds) } catch [System.Threading.AbandonedMutexException] { $held = $true }
    if (-not $held) { Stop-Log "could not get the log lock in $($lockWaitMilliseconds / 1000) s" }
    $tryNumber = if ($Try -gt 0) { $Try } else { Get-NextTry $path }
    $bytes = $utf8.GetBytes((New-LogLine $tryNumber $aside) + "`n")
    $stream = New-Object System.IO.FileStream($path, [System.IO.FileMode]::OpenOrCreate, [System.IO.FileAccess]::ReadWrite, [System.IO.FileShare]::Read)
    try {
      if ($stream.Length -gt 0) {
        $stream.Seek(-1, [System.IO.SeekOrigin]::End) | Out-Null
        $last = $stream.ReadByte()
        if ($last -ne 10) { $bytes = [byte[]](@(10) + $bytes) }   # a log without a final LF: start the record on its own line
      }
      $stream.Seek(0, [System.IO.SeekOrigin]::End) | Out-Null
      $stream.Write($bytes, 0, $bytes.Length); $stream.Flush()
    }
    finally { $stream.Dispose() }
    Write-Host "LOGGED $Stem page $Page try $tryNumber $Event"
  }
  finally {
    if ($held) { $mutex.ReleaseMutex() }
    $mutex.Dispose()
    Remove-PendingCopy $aside
  }
}

# A pending copy not consumed by Save-TryCopy (the lock timed out, or the line was never written) must not stay in tries/.
function Remove-PendingCopy($aside) {
  if (-not $aside) { return }
  Get-ChildItem -LiteralPath $aside.Folder -Filter "$($aside.Temp)*" -File -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue
}

function Show-Page {
  $path = Get-LogPath
  $rows = @(Read-LogLines $path | Where-Object { -not $Page -or "$($_.page)" -eq $Page })
  if (-not $rows.Count) { Write-Host "No log lines for $Stem$(if ($Page) { " page $Page" }) in $path"; return }
  foreach ($row in $rows) {
    $when = if ($row.time -is [datetime]) { $row.time.ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ') } else { "$($row.time)" }   # ConvertFrom-Json turns the time into a date
    Write-Host ("{0} | page {1} try {2} | {3} | {4}/{5} {6} {7} | {8} | {9}" -f $when, $row.page, $row.try, $row.event, $row.by, $row.group, $row.model, $row.account, $row.file, $row.reason)
    if ($Full -and $row.prompt) { Write-Host "    prompt: $($row.prompt)" }
  }
}

if ($Stem -notmatch $stemPattern) { Stop-Log "bad -Stem '$Stem'" }
$script:badLines = 0
if ($Page -and $Page -notmatch $pagePattern) { Stop-Log "bad -Page '$Page'" }
$Page = "$(Get-PageValue $Page)"   # "01" and "1" are one page: store and compare the same form
if ($Verb -eq 'show') { Show-Page; exit 0 }
Assert-LogOutsidePrimary
if ($Verb -eq 'check') { Write-Host "LOG OK $(Get-LogPath)"; exit 0 }
if ($validEvents -notcontains $Event) { Stop-Log "unknown -Event '$Event' (allowed: $($validEvents -join ', '))" }
if (-not $Page) { Stop-Log "bad -Page ''" }
try { Add-Line } catch { Stop-Log "could not write the log: $($_.Exception.Message)" }
exit 0
