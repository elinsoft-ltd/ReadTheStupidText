# Pure parsers for the read-aloud-card check (Slice 477): no adb in here. Dot-sourced by read-aloud-card.ps1 after _lib.ps1.
# The dump formats are read by pattern and are NOT yet confirmed on the S21 (the first device run prints what the phone really wrote; every failure carries an excerpt).
$script:ReadAloudChannel = 'read_aloud'   # ReadAloudService.ChannelId
$script:PlaybackStatePlaying = 3
$script:PlaybackStatePaused = 2
$script:PlaybackStateBuffering = 6

# The read-aloud notification records of the package in the dump (Get-NotificationRecords, then only the ones on the read_aloud channel).
function Get-ReadAloudRecords([string[]]$Dump, [string]$Package) {
    return @(Get-NotificationRecords $Dump $Package | Where-Object { $_.Raw -match ('\b' + $script:ReadAloudChannel + '\b') })
}

# The action labels of one record: `[0] "Pause"` lines after `actions=`. An empty list means a record with no action (the Loading card) OR a dump layout this does not know:
# the caller names the record's excerpt in its failure so the first run settles which.
function Get-RecordActionLabels([string]$Raw) {
    $start = $Raw.IndexOf('actions=', [StringComparison]::Ordinal)
    if ($start -lt 0) { return @() }
    return @([regex]::Matches($Raw.Substring($start), '(?m)^\s*\[\d+\]\s+"([^"]+)"') | ForEach-Object { $_.Groups[1].Value })
}

# @{ Found; State; Block }: the media session of the package in `dumpsys media_session`. Found = a `package=<pkg>` line exists; State = the PlaybackState's number (3 playing,
# 2 paused, 6 buffering) or $null when the block shows none. The block runs from that line to the next `package=` line.
function Get-MediaSessionState([string[]]$Dump, [string]$Package) {
    $lines = @($Dump)
    $first = -1
    for ($i = 0; $i -lt $lines.Count; $i++) { if ("$($lines[$i])" -match ('^\s*package=' + [regex]::Escape($Package) + '\s*$')) { $first = $i; break } }
    if ($first -lt 0) { return [pscustomobject]@{ Found = $false; State = $null; Block = '' } }
    $end = $lines.Count
    for ($i = $first + 1; $i -lt $lines.Count; $i++) { if ("$($lines[$i])" -match '^\s*package=') { $end = $i; break } }
    $block = ($lines[$first..($end - 1)] -join "`n")
    $state = if ($block -match 'PlaybackState \{state=(?:\w+\()?(\d+)') { [int]$Matches[1] } else { $null }
    return [pscustomobject]@{ Found = $true; State = $state; Block = $block }
}

# The title of a record is the book's: it must be non-empty, and equal to -ExpectTitle when one is given.
function Get-CardTitleProblem([string]$Title, [string]$ExpectTitle) {
    if (-not $Title.Trim()) { return 'the card has no title' }
    if ($ExpectTitle -and $Title -cne $ExpectTitle) { return "the card title is '$Title', expected '$ExpectTitle'" }
    return $null
}
