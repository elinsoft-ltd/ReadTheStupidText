# Slice 541 review #3: a ChatGPT account switch changes the session for every Chrome tab, so a switch while another agent's picture is still being drawn
# loses that picture ("FAILED account changed mid-draw") and its redraw spends quota. Each chatgpt-draw agent therefore leaves an in-flight marker
# in the lock folder (Downloads, next to .gemini-illustrator.lock) from the moment it sends until its grab is done:
#   pwsh chatgpt-inflight.ps1 Mark <owner> -Tab <tabId> -Account <account>   right before __chatgptDraw sends (writes .chatgpt-inflight-<owner>.json)
#   pwsh chatgpt-inflight.ps1 Clear <owner>                                  after the grab, on every path out (also on FAILED, REFUSED, LIMIT)
#   pwsh chatgpt-inflight.ps1 WaitClear <owner> [-MaxWaitSeconds 240]        before an account switch, WITHOUT holding the lock
# WaitClear waits until no OTHER owner has a marker younger than 4 minutes (older ones belong to a dead agent and are ignored), up to 4 minutes, then
# answers and exits 0 either way: `CLEAR` or `CLEAR (waited <n> s; still in flight: <owners>, switching anyway)`. Never wait while holding the lock: the
# other agent needs it for its grab. After WaitClear the caller takes the lock and switches.
param(
  [Parameter(Mandatory = $true, Position = 0)][ValidateSet('Mark', 'Clear', 'WaitClear')][string]$Action,
  [Parameter(Mandatory = $true, Position = 1)][string]$Owner,
  [string]$Tab = '',
  [string]$Account = '',
  [int]$MaxWaitSeconds = 240,
  [int]$FreshSeconds = 240,
  [string]$Folder = ''
)
$ErrorActionPreference = 'Stop'
if (-not $Folder) { $Folder = Join-Path $env:USERPROFILE 'Downloads' }
$Owner = ($Owner -replace '\s', '_')
$prefix = '.chatgpt-inflight-'
$markerFile = Join-Path $Folder "$prefix$($Owner -replace '[^\w.-]', '_').json"

function Get-OtherMarkers {
  $cutoff = (Get-Date).AddSeconds(-$FreshSeconds)
  Get-ChildItem -LiteralPath $Folder -Filter "$prefix*.json" -Force -ErrorAction SilentlyContinue |
    Where-Object { $_.FullName -ne $markerFile -and $_.LastWriteTime -ge $cutoff }
}

function Write-Marker {
  $body = [ordered]@{ owner = $Owner; tab = $Tab; account = $Account; start = (Get-Date -Format o) } | ConvertTo-Json -Compress
  Set-Content -LiteralPath $markerFile -Value $body -Encoding utf8
  Write-Host "Marked $Owner in flight"
}

function Remove-Marker {
  Remove-Item -LiteralPath $markerFile -Force -ErrorAction SilentlyContinue
  Write-Host "Cleared $Owner"
}

function Wait-Clear {
  $started = Get-Date
  while ($true) {
    $others = @(Get-OtherMarkers)
    if (-not $others.Count) { Write-Host 'CLEAR'; return }
    $waited = [int]((Get-Date) - $started).TotalSeconds
    if ($waited -ge $MaxWaitSeconds) {
      $names = ($others | ForEach-Object { $_.Name.Substring($prefix.Length) -replace '\.json$', '' }) -join ', '
      Write-Host "CLEAR (waited $waited s; still in flight: $names, switching anyway)"
      return
    }
    Start-Sleep -Seconds 1
  }
}

switch ($Action) {
  'Mark' { Write-Marker }
  'Clear' { Remove-Marker }
  'WaitClear' { Wait-Clear }
}
