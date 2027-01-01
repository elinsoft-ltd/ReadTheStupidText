# after: dino-launch
# The shelf's list of installed sound languages on Windows (Slice 797). Opt-in: run with -Check dino-installed-audio. Runs after dino-launch (shelf with two test books, kids' mode).
# Stages, each recorded as PASS, FAIL or NOT RUN with the values it saw; the next one still runs:
#   1-probe      with the package's identity, a list of 29 books x 4 languages is saved to one LocalSettings value, and the longest text one value takes is measured. A refused save is an answer, not a failure.
#   2-take-over  an old-style value under dino.shelfaudio.installed, no dino.shelfaudio.installed.txt, a Spanish sound pack on disk: after a start the file holds the book's Spanish pair and the old value is gone.
#   3-restart    after another stop and start the shelf offers Spanish (the language button's accessible name) and the file still holds the pair.
# Stage 2 cannot tell where the pair came from: the app rewrites the list from the packs on disk when the shelf shows, so it proves the file and the removal, not that the old text was parsed (the unit tests do that).
# The settings are reached through Invoke-CommandInDesktopPackage, which starts Windows PowerShell with the app's identity. When that gives no answer the stage is NOT RUN.
# Left behind: the story languages stay English, Spanish and Japanese (the story-language hook has no way back). The planted pack and the probe's own value are removed.
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$OldKey = 'dino.shelfaudio.installed'              # ShelfAudioPacks.cs
$ListFileName = 'dino.shelfaudio.installed.txt'    # ShelfAudioPacks.cs
$ProbeKey = 'dino.check797.probe'                  # this check's own value, never the app's
$TraceFileName = 'window-trace.log'
$LanguageRequestFileName = 'story-language.request'
$Language = 'es'
$SpanishButton = 'Story language: Espa' + [char]0xF1 + 'ol'
$ManifestVersion = 3                               # PremadeAudio.ManifestVersion
$SliceGuess = 4096                                 # the limit in characters the slice expects (8K bytes of UTF-16)
$ProbeCeiling = 20000
$ProbeBooks = 29
$ProbeLanguages = 'en', 'es', 'ja', 'fa'
# Real book ids: FullShelfPlan.BookIds (src/Dino/DinoReader.App/Testing/FullShelfPlan.cs). The rest of the 29 are made up in the same shape (32 lower-case hex digits).
$RealIds = '1ca50c6936cc44788b992726784e8132', 'a02c0731b7ac475a896e9184f3575e7b', '67695905c10a46bd81aa498beab9609e', '6eff8d779a9542fcafa76ae58ba1e96b',
    'e2fb7f5de4ab4c4eb8bd2bb97c91accc', '1f0f0cb207b244368b7aef26028f4ac5', '34efea95400343ac998e9ed99158d370', '32d04b935a5649088293314cc648c825'
$script:Results = @()
$script:Pair = $null
$script:PackFolder = $null

# Runs inside the package's identity. ApplicationData's Values is a WinRT map that Windows PowerShell shows without members, so it is called through IDictionary.
$ChildScript = @'
param([string] $Folder)
$request = [IO.File]::ReadAllText("$Folder\request.json") | ConvertFrom-Json
$answer = @{ error = '' }
try {
    [void][Windows.Foundation.Collections.PropertySet, Windows.Foundation, ContentType = WindowsRuntime]
    [void][Windows.Storage.ApplicationData, Windows.Storage, ContentType = WindowsRuntime]
    $values = [Windows.Storage.ApplicationData]::Current.LocalSettings.Values
    $map = [System.Collections.Generic.IDictionary[string, object]]
    function Invoke-Map([string] $Method, [object[]] $Arguments) {
        try { return $map.GetMethod($Method).Invoke($values, $Arguments) } catch { throw $_.Exception.GetBaseException() }
    }
    function Save-Text([string] $Text) { [void](Invoke-Map 'set_Item' @([string]$request.key, $Text)) }
    function Test-Save([int] $Length) { try { Save-Text ('a' * $Length); return $true } catch { return $false } }
    switch ($request.op) {
        'set' { Save-Text $request.value }
        'remove' { [void](Invoke-Map 'Remove' @([string]$request.key)) }
        'probe' {
            $answer.threw = ''
            try { Save-Text $request.value }
            catch { $e = $_.Exception.GetBaseException(); $answer.threw = '{0} 0x{1:X8} {2}' -f $e.GetType().FullName, $e.HResult, ($e.Message -replace '\s+', ' ').Trim() }
            $answer.same = [bool](Invoke-Map 'ContainsKey' @([string]$request.key)) -and ([string](Invoke-Map 'get_Item' @([string]$request.key)) -ceq [string]$request.value)
            $low = 0; $high = [int]$request.ceiling
            $answer.shortSaves = Test-Save 1
            $answer.ceilingSaves = Test-Save $high
            if ($answer.ceilingSaves) { $low = $high }
            while ($high - $low -gt 1) { $middle = [int][Math]::Floor(($low + $high) / 2); if (Test-Save $middle) { $low = $middle } else { $high = $middle } }
            $answer.longest = $low
            [void](Invoke-Map 'Remove' @([string]$request.key))
        }
    }
    $answer.has = [bool](Invoke-Map 'ContainsKey' @([string]$request.key))
    $answer.value = if ($answer.has) { [string](Invoke-Map 'get_Item' @([string]$request.key)) } else { '' }
}
catch { $e = $_.Exception.GetBaseException(); $answer.error = '{0} 0x{1:X8} {2}' -f $e.GetType().FullName, $e.HResult, $e.Message }
[IO.File]::WriteAllText("$Folder\answer.tmp", ($answer | ConvertTo-Json -Compress))
Move-Item "$Folder\answer.tmp" "$Folder\answer.json" -Force
'@

function Get-DinoWindow {
    $w = Get-AppWindows 'DinoReader.App' | Select-Object -First 1
    if (-not $w) { throw 'the app window is gone' }
    return $w
}

function Find-Visible {
    param([string] $Id)
    try { return Find-UiaVisibleById (Get-DinoWindow) $Id } catch { return $null }
}

function Get-StateFolder { return (Join-Path $env:LOCALAPPDATA "Packages\$((Get-InstalledPackage $PackageName).PackageFamilyName)\LocalState") }

function Get-ListPath { return (Join-Path (Get-StateFolder) $ListFileName) }

function Get-ListLines {
    # Empty while the file is missing or is being replaced.
    try { return @([IO.File]::ReadAllText((Get-ListPath)) -split "`n" | Where-Object { $_ }) } catch { return @() }
}

function Format-List {
    $lines = Get-ListLines
    if (-not (Test-Path (Get-ListPath))) { return 'no file' }
    return "$($lines.Count) line(s): " + (($lines -join ', ') -replace "`t", ' ')
}

function Get-TraceLines {
    $path = Join-Path (Get-StateFolder) $TraceFileName
    if (-not (Test-Path $path)) { return @() }
    return @(Get-Content $path)
}

function Invoke-InPackage {
    # One settings operation (get, set, remove or probe) in a process with the app's identity. The files are in the package's own LocalState, which that process sees unredirected.
    param([string] $Operation, [string] $Key, [string] $Value = '', [int] $TimeoutSec = 30)
    $package = Get-InstalledPackage $PackageName
    $appId = @((Get-AppxPackageManifest -Package $package).Package.Applications.Application)[0].Id
    $folder = Join-Path (Get-StateFolder) "check797-$([Guid]::NewGuid().ToString('N'))"
    $null = New-Item -ItemType Directory -Force $folder
    try {
        [IO.File]::WriteAllText("$folder\child.ps1", $ChildScript)
        [IO.File]::WriteAllText("$folder\request.json", (@{ op = $Operation; key = $Key; value = $Value; ceiling = $ProbeCeiling } | ConvertTo-Json -Compress))
        $shell = Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
        $arguments = "-NoProfile -NonInteractive -WindowStyle Hidden -ExecutionPolicy Bypass -File `"$folder\child.ps1`" -Folder `"$folder`""
        try { Invoke-CommandInDesktopPackage -PackageFamilyName $package.PackageFamilyName -AppId $appId -Command $shell -Args $arguments -ErrorAction Stop }
        catch { throw "NOT RUN: Invoke-CommandInDesktopPackage failed: $($_.Exception.Message)" }
        Wait-Until { Test-Path "$folder\answer.json" } $TimeoutSec "NOT RUN: no answer from the process with the app's identity ($Operation)" | Out-Null
        $answer = [IO.File]::ReadAllText("$folder\answer.json") | ConvertFrom-Json
        if ($answer.error) { throw "NOT RUN: $Operation in the app's identity failed: $($answer.error)" }
        return $answer
    }
    finally { Remove-Item $folder -Recurse -Force -ErrorAction SilentlyContinue }
}

function Get-ProbeText {
    # InstalledShelfAudio.Serialize: language, tab, book id, one pair per line.
    $ids = @($RealIds)
    for ($n = $ids.Count; $n -lt $ProbeBooks; $n++) { $ids += [Guid]::NewGuid().ToString('N') }
    $pairs = foreach ($code in $ProbeLanguages) { foreach ($id in $ids) { "$code`t$id" } }
    return ($pairs -join "`n")
}

function Stop-Dino {
    Get-Process DinoReader.App -ErrorAction SilentlyContinue | Stop-Process -Force
    Wait-Until { -not (Get-Process DinoReader.App -ErrorAction SilentlyContinue) } 10 'the app did not stop' | Out-Null
    Start-Sleep -Milliseconds 1500
}

function Start-Dino {
    Start-PackagedApp (Get-InstalledPackage $PackageName)
    Wait-Until { Get-AppWindows 'DinoReader.App' | Select-Object -First 1 } 30 'the app window did not open' | Out-Null
    Wait-Until { Find-Visible 'GalleryTitle' } 30 'the shelf did not show' | Out-Null
}

function Get-ShelfLanguageName {
    # The accessible name of the shelf's language button, or '' when the shelf offers no choice (the button is hidden under two languages).
    $button = Find-Visible 'GalleryLanguage'
    if ($button) { return $button.Current.Name }
    return ''
}

function Set-StoryLanguage {
    # The story-language hook: English, Spanish and Japanese become the story languages. The app trims the trace, so only a line stamped after the request counts.
    $sentAt = (Get-Date).TimeOfDay
    Set-Content -Path (Join-Path (Get-StateFolder) $LanguageRequestFileName) -Value $Language
    $line = Wait-Until {
        Get-TraceLines | Where-Object { $_ -match '^(\d\d):(\d\d):(\d\d)\.(\d+) HOOK story-language' -and ([TimeSpan]::new(0, [int]$Matches[1], [int]$Matches[2], [int]$Matches[3], [int]$Matches[4].PadRight(3, '0').Substring(0, 3)) -ge $sentAt) } | Select-Object -Last 1
    } 20 'NOT RUN: the story-language hook wrote no line (is the package a -p:DinoTestBooks=true build?)'
    if ($line -notmatch "HOOK story-language ok $Language") { throw "NOT RUN: $line" }
}

function Get-ShelfBookId {
    foreach ($file in Get-ChildItem (Join-Path (Get-StateFolder) 'stories\*\story.json') -ErrorAction SilentlyContinue) {
        $id = [string]([IO.File]::ReadAllText($file.FullName) | ConvertFrom-Json).SourceId
        if ($id -match '^[0-9a-fA-F]{32}$') { return $id.ToLowerInvariant() }
    }
    throw 'NOT RUN: no story on the shelf has a book id (stories\<id>\story.json, SourceId)'
}

function Add-SpanishPack {
    # What AudioPackStore.InstalledVersion reads: audio-packs\<book id>\<language>-v<n>\manifest.json. It holds no clips.
    param([string] $BookId)
    $book = Join-Path (Get-StateFolder) "audio-packs\$BookId"
    if (Get-ChildItem $book -Directory -Filter "$Language-v*" -ErrorAction SilentlyContinue) { throw "NOT RUN: $BookId already has a Spanish sound pack, so the start would prove nothing" }
    $script:PackFolder = Join-Path $book "$Language-v1"
    $null = New-Item -ItemType Directory -Force $script:PackFolder
    [IO.File]::WriteAllText("$script:PackFolder\manifest.json", (@{ version = $ManifestVersion; language = $Language; entries = @() } | ConvertTo-Json -Compress))
}

function Test-Probe {
    $text = Get-ProbeText
    $answer = Invoke-InPackage 'probe' $ProbeKey $text 60
    if (-not $answer.shortSaves) { throw "NOT RUN: not even one character could be saved, so nothing was measured ($($answer.threw))" }
    if ($answer.has) { throw "FAIL the probe's own value $ProbeKey is still there after its removal" }
    $outcome = if ($answer.threw) { "the save threw $($answer.threw)" } else { 'the save did not throw' }
    $limit = if ($answer.ceilingSaves) { "over $ProbeCeiling characters save" } else { "the longest value that saves is $($answer.longest) characters" }
    "$ProbeBooks books x $($ProbeLanguages.Count) languages = $($text.Length) characters (limit expected: $SliceGuess); $outcome; reads back whole: $($answer.same); $limit"
}

function Test-TakeOver {
    Set-StoryLanguage
    Start-Sleep -Milliseconds 2000
    $before = Get-ShelfLanguageName
    if ($before -ceq $SpanishButton) { throw 'NOT RUN: the shelf already offers Spanish before any Spanish pack is there, so the start would prove nothing' }
    $id = Get-ShelfBookId
    Stop-Dino
    Add-SpanishPack $id
    $old = "$Language`t$id"
    Remove-Item (Get-ListPath) -Force -ErrorAction SilentlyContinue
    if (Test-Path (Get-ListPath)) { throw "NOT RUN: $ListFileName could not be removed" }
    $saved = Invoke-InPackage 'set' $OldKey $old
    if ($saved.value -cne $old) { throw "NOT RUN: the old value reads back as '$($saved.value)'" }
    $script:Pair = $old
    Start-Dino
    try { Wait-Until { (Get-ListLines) -ccontains $script:Pair } 30 'no pair' | Out-Null }
    catch { throw "FAIL $ListFileName does not hold '$Language $id' 30 s after the start: $(Format-List)" }
    $left = Invoke-InPackage 'get' $OldKey
    if ($left.has) { throw "FAIL the file is written ($(Format-List)) but the old value is still there: '$($left.value)'" }
    "button before: '$before'; old value '$Language $id' planted; after the start the file holds $(Format-List); the old value is gone"
}

function Test-Restart {
    if (-not $script:Pair) { throw 'NOT RUN: stage 2 planted nothing' }
    Stop-Dino
    Start-Dino
    try { Wait-Until { (Get-ShelfLanguageName) -ceq $SpanishButton } 20 'not offered' | Out-Null }
    catch { throw "FAIL the shelf does not offer Spanish after a restart: the language button says '$(Get-ShelfLanguageName)' (empty: no button); the file holds $(Format-List)" }
    if ((Get-ListLines) -cnotcontains $script:Pair) { throw "FAIL the shelf offers Spanish but the file lost the pair: $(Format-List)" }
    "the language button says '$(Get-ShelfLanguageName)'; the file holds $(Format-List)"
}

function Add-Result {
    # "NOT RUN: <why>" is recorded as NOT RUN, which fails the check like a FAIL.
    param([string] $Name, [scriptblock] $Body)
    try { $detail = & $Body; $script:Results += "PASS $Name $detail" }
    catch {
        $why = $_.Exception.Message
        $ui = try { (Get-VisibleNames (Get-DinoWindow) 25) -join ' / ' } catch { 'no window' }
        $verdict = if ($why -like 'NOT RUN:*') { 'NOT RUN' } else { 'FAIL' }
        $script:Results += "$verdict $Name $($why -replace '^(NOT RUN:|FAIL)\s*', '') UI: $ui"
    }
}

function Restore-Shelf {
    # Takes the planted pack and the old value away and leaves the app running, as dino-launch did.
    if (-not $script:PackFolder) { return 'nothing planted' }
    try {
        Stop-Dino
        Remove-Item $script:PackFolder -Recurse -Force -ErrorAction Stop
        Invoke-InPackage 'remove' $OldKey | Out-Null
        Start-Dino
        return 'planted pack and old value removed'
    }
    catch { return "not complete: $($_.Exception.Message)" }
}

Invoke-Check -ResultFile $ResultFile -Body {
    Wait-Until { Find-Visible 'GalleryTitle' } 30 'the shelf is not showing (dino-launch leaves it open)' | Out-Null
    Add-Result '1-probe' { Test-Probe }
    Add-Result '2-take-over' { Test-TakeOver }
    Add-Result '3-restart' { Test-Restart }
    $tail = @(Get-TraceLines | Select-Object -Last 25) -join ' // '
    $text = ($script:Results -join "`n") + "`nCLEAN-UP: $(Restore-Shelf)`nTRACE-TAIL: $tail"
    if ($script:Results | Where-Object { $_ -like 'FAIL*' -or $_ -like 'NOT RUN*' }) { throw $text }
    $text
}
