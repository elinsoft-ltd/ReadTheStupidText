# Slice 541 review #3: a ChatGPT account switch changes the session for every Chrome tab, so a switch while another agent's picture is still being drawn
# loses that picture ("FAILED account changed mid-draw") and its redraw spends quota. Each chatgpt-draw agent therefore leaves an in-flight marker
# in the lock folder (Downloads, next to .gemini-illustrator.lock) from the start of its picture until its grab is done:
#   pwsh chatgpt-inflight.ps1 Mark <owner> -Tab <tabId> -Account <account>   first thing of a picture (before reading the account or attaching), again
#                                                                            after reading the account, in every WAITING pass and before the grab
#                                                                            (writes or refreshes .chatgpt-inflight-<owner>.json, so its age restarts)
#   pwsh chatgpt-inflight.ps1 Mark <owner> -Switching                        account-switch path only: refreshes the switching marker WaitClear wrote (age restarts,
#                                                                            stays `switching`), run before every switch step so it never goes stale mid-switch
#   pwsh chatgpt-inflight.ps1 Clear <owner>                                  after the grab, on every path out (also on FAILED, REFUSED, LIMIT)
#   pwsh chatgpt-inflight.ps1 WaitClear <owner> [-MaxWaitSeconds 270] [-Account <account>]   before an account switch, WITHOUT holding the lock
#   pwsh chatgpt-inflight.ps1 Check <owner>                                  answers at once, no waiting (used again after taking the lock)
# WaitClear waits until no OTHER owner has a marker younger than 5 minutes (older ones belong to a dead agent and are ignored), up to 4.5 minutes
# (so one Bash call of 300 s holds it; no wait in the ChatGPT path is longer than 5 minutes, owner, 2026-12-11, Slice 612). Check is one look. Both ignore the caller's own marker.
# `CLEAR` (exit 0): the caller may take the lock and switch. WaitClear also writes the caller's own marker then, so others see the switch coming.
# `BUSY (...)` (exit 3): the caller never switches; the caller (chatgpt-draw) answers BUSY, and the illustrator starts it again later for the same
# picture. An unreadable marker folder is BUSY too (fail closed): CLEAR authorises a switch.
# (owner, 2026-12-11 (Slice 608): only one ChatGPT account in use at a time; on a limit wait for the other work to finish, then switch.)
# Never wait while holding the lock: the other agent needs it for its grab.
# The marker WaitClear writes has `switching: true`: a FIRST Mark (the caller has no marker yet, i.e. a new picture) waits up to -MarkWaitSeconds
# (default 120) while another owner's fresh switching marker stands, then answers `BUSY (...)` (exit 3) without writing; the switcher rewrites its
# marker as a normal one (Mark <owner> -Tab .. -Account ..) once the switch is done. A refresh Mark (the caller already has a marker) never waits.
# Check-then-write in WaitClear and in a first Mark is atomic: it runs under .chatgpt-inflight.lock, created with CreateNew, held for milliseconds,
# stale after 30 s (a dead holder), so two agents cannot both get CLEAR.
# The marker's `account` field is for diagnostics only (read by a human, never by this script).
param(
  [Parameter(Mandatory = $true, Position = 0)][ValidateSet('Mark', 'Clear', 'WaitClear', 'Check')][string]$Action,
  [Parameter(Mandatory = $true, Position = 1)][string]$Owner,
  [string]$Tab = '',
  [string]$Account = '',
  [int]$MaxWaitSeconds = 270,
  [int]$MarkWaitSeconds = 120,
  [int]$LockWaitSeconds = 5,
  [int]$LockStaleSeconds = 30,
  [int]$FreshSeconds = 300,
  [string]$Folder = '',
  [switch]$Switching
)
$ErrorActionPreference = 'Stop'
if (-not $Folder) { $Folder = Join-Path $env:USERPROFILE 'Downloads' }
$Owner = ($Owner -replace '\s', '_')
$prefix = '.chatgpt-inflight-'
$markerFile = Join-Path $Folder "$prefix$($Owner -replace '[^\w.-]', '_').json"

function Get-OtherMarkers {
  $cutoff = (Get-Date).AddSeconds(-$FreshSeconds)
  # Stop on a read error: the callers answer BUSY (fail closed), never CLEAR.
  Get-ChildItem -LiteralPath $Folder -Filter "$prefix*.json" -Force -ErrorAction Stop |
    Where-Object { $_.FullName -ne $markerFile -and $_.LastWriteTime -ge $cutoff }
}

function Write-Marker([switch]$Quiet, [switch]$Switching) {
  $body = [ordered]@{ owner = $Owner; tab = $Tab; account = $Account; switching = [bool]$Switching; start = (Get-Date -Format o) } | ConvertTo-Json -Compress
  Set-Content -LiteralPath $markerFile -Value $body -Encoding utf8
  if (-not $Quiet) { Write-Host "Marked $Owner in flight" }
}

function Get-Names($others) {
  ($others | ForEach-Object { $_.Name.Substring($prefix.Length) -replace '\.json$', '' }) -join ', '
}

# One look at the other markers: $null when none are fresh, else the owner names. Throws when the folder cannot be read.
function Get-Busy {
  $others = @(Get-OtherMarkers)
  if ($others.Count) { return (Get-Names $others) }
  return $null
}

function Exit-Busy([string]$Text) {
  Write-Host "BUSY ($Text)"
  exit 3
}

function Check-Clear {
  try { $busy = Get-Busy } catch { Exit-Busy "marker folder unreadable: $($_.Exception.Message)" }
  if ($busy) { Exit-Busy "still in flight: $busy" }
  Write-Host 'CLEAR'
}

function Remove-Marker {
  Remove-Item -LiteralPath $markerFile -Force -ErrorAction SilentlyContinue
  Write-Host "Cleared $Owner"
}

# Owner names of other owners whose fresh marker says they are switching the account (an unparseable marker does not count).
function Get-Switching {
  $names = @()
  foreach ($file in @(Get-OtherMarkers)) {
    try { $marker = Get-Content -LiteralPath $file.FullName -Raw | ConvertFrom-Json } catch { continue }
    if ($marker.switching -eq $true) { $names += (Get-Names @($file)) }
  }
  if ($names.Count) { return ($names -join ', ') }
  return $null
}

$lockFile = Join-Path $Folder '.chatgpt-inflight.lock'

# Take the exclusive lock (CreateNew); $true when held, $false when another agent holds it past the wait. Throws when the folder is unusable.
function Enter-Lock {
  if (-not (Test-Path -LiteralPath $Folder -PathType Container)) { throw "folder $Folder does not exist" }
  $until = (Get-Date).AddSeconds($LockWaitSeconds)
  while ($true) {
    try {
      [System.IO.File]::Open($lockFile, 'CreateNew', 'Write', 'None').Dispose()
      return $true
    } catch [System.IO.IOException] {
      $held = Get-Item -LiteralPath $lockFile -Force -ErrorAction SilentlyContinue
      if ($held -and $held.LastWriteTime -lt (Get-Date).AddSeconds(-$LockStaleSeconds)) {
        Remove-Item -LiteralPath $lockFile -Force -ErrorAction SilentlyContinue
        continue
      }
    }
    if ((Get-Date) -ge $until) { return $false }
    Start-Sleep -Milliseconds 50
  }
}

function Exit-Lock { Remove-Item -LiteralPath $lockFile -Force -ErrorAction SilentlyContinue }

# One atomic step under the lock: $Body returns $null when it did its work, else the owner names that stopped it. Exits BUSY when the lock or folder fails.
function Invoke-Locked([scriptblock]$Body) {
  try { $held = Enter-Lock } catch { Exit-Busy "marker folder unreadable: $($_.Exception.Message)" }
  if (-not $held) { Exit-Busy 'another agent is writing the markers; try again' }
  try { return (& $Body) } catch { return "marker folder unreadable: $($_.Exception.Message)" } finally { Exit-Lock }
}

function Wait-Clear {
  $started = Get-Date
  while ($true) {
    $busy = Invoke-Locked { $b = Get-Busy; if (-not $b) { Write-Marker -Quiet -Switching }; $b }
    if (-not $busy) { Write-Host 'CLEAR'; return }
    if ($busy -like 'marker folder unreadable*') { Exit-Busy $busy }
    $waited = [int]((Get-Date) - $started).TotalSeconds
    if ($waited -ge $MaxWaitSeconds) { Exit-Busy "waited $waited s; still in flight: $busy" }
    Start-Sleep -Seconds 1
  }
}

# A first Mark (no marker of the caller's yet) waits while another owner is switching; a refresh just writes.
function Mark-Picture {
  # `Mark <owner> -Switching` (Slice 612 review #7) refreshes the caller's switching marker and keeps it a switching marker: the switch path runs it before every
  # switch step, so the marker (fresh for 5 minutes) is never older than one step while the account changes.
  if (Test-Path -LiteralPath $markerFile) { Write-Marker -Switching:$Switching; return }
  $started = Get-Date
  while ($true) {
    $busy = Invoke-Locked { $s = Get-Switching; if (-not $s) { Write-Marker }; $s }
    if (-not $busy) { return }
    $waited = [int]((Get-Date) - $started).TotalSeconds
    if ($waited -ge $MarkWaitSeconds) { Exit-Busy "waited $waited s; switching the account: $busy" }
    Start-Sleep -Seconds 1
  }
}

switch ($Action) {
  'Mark' { Mark-Picture }
  'Clear' { Remove-Marker }
  'WaitClear' { Wait-Clear }
  'Check' { Check-Clear }
}
