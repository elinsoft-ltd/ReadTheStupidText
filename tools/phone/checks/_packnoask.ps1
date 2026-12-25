# Pure logic for the pack-no-ask check (Slice 720 D1): no adb in here. Dot-sourced by pack-no-ask.ps1 after _lib.ps1, and by test-run-checks.ps1.
$script:PackCauseVariable = 'PACK_NO_ASK_CAUSE'   # run-checks passes a check only -Phone and -App, so a single cause is picked through this variable
$script:PackCauseAll = 'all'
# In run order. Cause 2 is last: it lowers the book's recorded version, which outlives the process and would make the packs of a later cause wait too.
$script:PackCauseNames = [ordered]@{ '4' = 'English book, no en pack'; '5' = 'download cancelled by the app'; '2' = 'text behind the store' }
$script:NoPackPattern = 'premade_audio:no_pack\b'
$script:PackDownloadCountPattern = '\[Usage\].*\baudio_pack_download\b.*\bdetail=started\b'

# The causes to run, in order: 'all' (or nothing), or one or more of 2, 4, 5 ('2,5'). Throws on anything else.
function Resolve-PackCauses([string]$Text) {
    $wanted = @("$Text" -split '[,\s]+' | Where-Object { $_ })
    if ($wanted.Count -eq 0 -or $wanted -contains $script:PackCauseAll) { return @($script:PackCauseNames.Keys) }
    foreach ($cause in $wanted) { if (@($script:PackCauseNames.Keys) -notcontains $cause) { throw "Unknown cause '$cause' (known: $($script:PackCauseAll), $(@($script:PackCauseNames.Keys) -join ', '))." } }
    return @($script:PackCauseNames.Keys | Where-Object { $wanted -contains $_ })
}

# What one opening of the book did, from the app's log lines since the opening. Asked = a pack of $Language was asked for, by the pack repair or by a run over the shelf;
# Downloads = started pack downloads the app counted in any language (a check on Asked); Silent = the reason of the first piece shown without a voice.
function Get-PackOpenFacts([string[]]$Lines, [string]$Language) {
    $code = [regex]::Escape($Language)
    $silent = @($Lines | Where-Object { $_ -match $script:SilentPiecePattern }) | Select-Object -First 1
    return [pscustomobject]@{
        NoPack    = @($Lines | Where-Object { $_ -match $script:NoPackPattern }).Count -gt 0
        Asked     = @($Lines | Where-Object { $_ -match "\[AudioPack\] (pack repair \S+/$code v\d+: try starts|pack \S+/$code v\d+: installed|shelf audio ${code}: \d+ book\(s\) need a pack)" }).Count -gt 0
        Installed = @($Lines | Where-Object { $_ -match "\[AudioPack\] pack \S+/$code v\d+: installed" }).Count -gt 0
        Downloads = @($Lines | Where-Object { $_ -match $script:PackDownloadCountPattern }).Count
        Voice     = @($Lines | Where-Object { $_ -match $script:PremadeClipPattern }).Count -gt 0
        Silent    = if ("$silent" -match 'silent piece shown \(sentence -?\d+\)\s*(.*)$') { $Matches[1].Trim() } else { '' }
    }
}

# A cause passes when the pack was asked for and the book read with its voice, at the first opening or at the reopening.
function Get-PackCauseVerdict([string]$Cause, $First, $Reopen) {
    $passed = ($First.Asked -or $Reopen.Asked) -and ($First.Voice -or $Reopen.Voice)
    return [pscustomobject]@{ Cause = $Cause; Passed = [bool]$passed; Detail = (Format-PackCause $Cause ([bool]$passed) $First $Reopen) }
}

# A cause whose state or openings could not be made: no verdict on the app, and never a pass. $First = the facts of the first opening when that was still read.
function Get-PackCauseNotReached([string]$Cause, [string]$Why, $First = $null) {
    $facts = if ($First) { "; first open [$(Format-PackOpen $First)]" } else { '' }
    return [pscustomobject]@{ Cause = $Cause; Passed = $false; Detail = "cause $Cause ($($script:PackCauseNames[$Cause])) NOT REACHED: $Why$facts" }
}

function Format-YesNo([bool]$Value) { if ($Value) { return 'yes' } else { return 'no' } }

function Format-PackOpen($Facts) {
    $silent = if ($Facts.Silent) { ", first silent piece '$($Facts.Silent)'" } else { '' }
    return "no_pack $(Format-YesNo $Facts.NoPack), pack asked for $(Format-YesNo $Facts.Asked), installed $(Format-YesNo $Facts.Installed), downloads counted $($Facts.Downloads), voice $(Format-YesNo $Facts.Voice)$silent"
}

function Format-PackCause([string]$Cause, [bool]$Passed, $First, $Reopen) {
    $repaired = if ($First.Voice) { 'not needed' } else { Format-YesNo $Reopen.Voice }
    return "cause $Cause ($($script:PackCauseNames[$Cause])) $(if ($Passed) { 'PASS' } else { 'FAIL' }): first open [$(Format-PackOpen $First)]; reopen [$(Format-PackOpen $Reopen)]; repaired by a reopen: $repaired"
}

# 'HOOK installed-packs ok <book id> <code,code|none>' -> @{ BookId; Codes }, or $null.
function Read-InstalledPacksAnswer([string]$Line) {
    if ($Line -notmatch 'HOOK installed-packs ok (\S+) (\S+)') { return $null }
    $id = $Matches[1]
    $codes = $Matches[2]
    return [pscustomobject]@{ BookId = $id; Codes = @($codes -split ',' | Where-Object { $_ -and $_ -ne 'none' }) }
}

# 'HOOK story-sides ok ... was <sides> pick=<code>' -> the languages as they were before the hook: @{ Sides; Pick }, or $null.
function Read-StorySidesBefore([string]$Line) {
    if ($Line -notmatch 'HOOK story-sides ok .* was (\S+) pick=(\S+)') { return $null }
    return [pscustomobject]@{ Sides = $Matches[1]; Pick = $Matches[2] }
}
