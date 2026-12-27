# check: Apps=dino EstimateSeconds=480 NeedsPack=false Variant=debug
<#
.SYNOPSIS
  memory-read: Dino's memory at the start, after each of ten books read in a row, and after the picture gallery (Slice 720 E2).
.DESCRIPTION
  Reads the app's memory from `dumpsys meminfo` (App Summary: TOTAL PSS, Graphics, Native Heap, Java Heap = Dalvik/ART) and prints one table, in MB. A number that keeps growing from book to book is a leak
  and becomes its own slice; the check itself has no pass criterion, so it reports MEASURED.
  Ten reads cycle through the four Debug test books (each read opens a fresh reading screen: open-book closes the one of another book first). The output says so.
  skip-first-run brings those books only on an app that never chose a language, so the check imports them itself (`import-test-book`); one already on the shelf is left as it is, never copied a second time.
  The hooks get each book's package id, not its file name: they look a book up by id or by its title, and "tortoise-and-hare" is not in the title "The Tortoise and the Hare" (the S21 run of 2026-12-24 failed on it).
  The live store sells two of the four, so on an app with no subscription they are locked and do not open (S21 run 3 of 2026-12-24). `pack-repair mode=no-listing` hides the listing, so nothing counts as sold
  and all four open. The app keeps that in memory only and forgets it at its next launch: the hook itself writes no purchase or subscription record, and nothing has to be put back, also when the check fails. (The import before it does record the four books as any download does.)
  Hiding the listing does not keep the fixture packs in place: it only stops the open-book trigger that, with the listing known, downloads the real pack over the fixture one. A background pack run can still replace a fixture pack.
  skip-first-run does not change a language the app already stored, so the check sets it to the packs' language (fa) with the `set-language` hook.
  Each book is read from page 1 at 2x for -ReadSeconds (or to its end when that comes first), not whole: a whole one takes about 102 s (book-end), and ten of those do not fit the 10-minute budget.
  Only the first book has the fixture audio pack at the start; the others get theirs just before their first read, so all of them play clips.
  Every reading is printed in full as it is taken, so a run that fails midway keeps the numbers it had.
  The gallery is the shelf with the cover pictures: Back from the last book, then `scroll-shelf` down and up so every row's cover is drawn.
  Fails when the test books are not imported, when the store listing is not hidden, when a book does not open or play, when the gallery does not show, when the app process ends, or when a memory number cannot be read (never a 0 in its place).
  Estimate 480 s = about 40 s start-up with the import + ten books of about 42 s (open 5, read 30, settle and dump 4, pack 3) + about 20 s for the gallery. It runs ALONE (`run-checks.ps1 -App dino -Checks memory-read`).
#>
param(
    [Parameter(Mandatory)][string]$Phone,
    [Parameter(Mandatory)][ValidateSet('rtst', 'dino')][string]$App,
    [ValidateRange(1, 30)][int]$Reads = 10,
    [ValidateRange(5, 240)][int]$ReadSeconds = 30
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\common.ps1')
. (Join-Path $PSScriptRoot '_lib.ps1')
. (Join-Path $PSScriptRoot '_device.ps1')

$package = Get-DevPackage $App
# The test books (src/Dino/DinoReader.App/Resources/Raw/testbooks/<name>.dino) with the id in their package.json; test-run-checks.ps1 compares the two.
$testBooks = [ordered]@{
    'three-little-pigs' = '966400017c494fb5b045786f53852c9e'
    'tortoise-and-hare' = '0fa29ae0d09643a9a16a5e586e8c7119'
    'gingerbread-man'   = 'bee62232085d4c1ab50cdf574530f473'
    'good-enough'       = '61bb25b8f132413c82a4208827c7563b'
}
$bookNames = @($testBooks.Keys)
$packLanguage = 'fa'   # the app starts in the language the packs are made for, else the read finds no pack and stays silent
$setupAnswerSeconds = 60
$settleSeconds = 2
$galleryTries = 6
$kbPerMb = 1024

# One number of the dump in MB; a line that is not there is an error, never 0.
function Get-MeminfoMb([string]$Dump, [string]$Name, [string]$Pattern) {
    if ($Dump -notmatch $Pattern) { throw "Cannot read the app's memory: no '$Name' line in dumpsys meminfo $package." }
    return [math]::Round([double]$Matches[1] / $kbPerMb, 1)
}

# The App Summary of one `dumpsys meminfo <package>` dump as a table row (its values are in kB; the first column is PSS).
function ConvertFrom-Meminfo([string]$Dump, [string]$When) {
    return [pscustomobject]@{
        When = $When
        TotalPssMb = Get-MeminfoMb $Dump 'TOTAL PSS' '(?m)^\s*TOTAL(?: PSS)?:\s+(\d+)'
        GraphicsMb = Get-MeminfoMb $Dump 'Graphics' '(?m)^\s*Graphics:\s+(\d+)'
        NativeMb = Get-MeminfoMb $Dump 'Native Heap' '(?m)^\s*Native Heap:\s+(\d+)'
        DalvikMb = Get-MeminfoMb $Dump 'Java Heap' '(?m)^\s*Java Heap:\s+(\d+)'
    }
}

function Read-AppMemory([string]$When) {
    Assert-WithinBudget "reading the app's memory ($When)"
    Start-Sleep -Seconds $settleSeconds
    $row = ConvertFrom-Meminfo ((Invoke-Adb $Phone @('shell', 'dumpsys', 'meminfo', $package)) -join "`n") $When
    Write-Host "   ${When}: total PSS $($row.TotalPssMb) MB, graphics $($row.GraphicsMb) MB, native $($row.NativeMb) MB, Dalvik $($row.DalvikMb) MB"
    return $row
}

# skip-first-run does not change a language the app already stored, so a phone last left in English would read every book silently: set the packs' language with the Debug set-language hook
# (Dino's starts no voice pack and ignores voice=). The error names the stored language when the hook is refused or does not answer.
function Set-PackLanguage([int]$AppPid) {
    $sent = Send-DevHook $Phone $App 'set-language' @{ lang = $packLanguage }
    $answer = Wait-LogMatch $Phone $package $AppPid 'HOOK set-language (ok|failed)' $setupAnswerSeconds $sent "waiting for set-language $packLanguage"
    if (-not $answer -or $answer.Line -notmatch 'HOOK set-language ok') { throw "The app's stored language could not be set to '$packLanguage' (the packs' language; a stored other language plays every book silently): $(if ($answer) { $answer.Line.Trim() } else { "no answer in $setupAnswerSeconds s" })" }
}

# Launches the app fresh, past its first run, in the packs' language; returns its process id.
function Start-DinoPastFirstRun {
    $started = Start-DevAppWithHook $Phone $package 'skip-first-run' $packLanguage
    if (-not (Wait-LogMatch $Phone $package $started 'HOOK skip-first-run ok' $setupAnswerSeconds 0 'waiting for the app to skip first run')) { throw "The skip-first-run hook did not report ok within $setupAnswerSeconds s." }
    Set-PackLanguage $started
    return $started
}

# Puts the four test books on the shelf; the app answers ok at once for a book that is already there.
function Import-TestBooks {
    $sent = Send-DevHook $Phone $App 'import-test-book' @{ id = ($testBooks.Values -join ',') }
    $answer = Wait-LogMatch $Phone $package $appPid 'HOOK import-test-book (ok|failed|fault)' $setupAnswerSeconds $sent 'waiting for the test books to be imported'
    if (-not $answer -or $answer.Line -notmatch 'import-test-book ok') { throw "The test books ($($bookNames -join ', ')) were not imported: $(if ($answer) { $answer.Line.Trim() } else { "no answer in $setupAnswerSeconds s" })" }
}

# Hides the store listing for this launch, so no test book counts as one the store sells and none is locked on the shelf (a locked book answers `open-book failed no reading screen`).
function Hide-StoreListing {
    $sent = Send-DevHook $Phone $App 'pack-repair' @{ mode = 'no-listing' }
    $answer = Wait-LogMatch $Phone $package $appPid 'HOOK pack-repair (ok|failed|fault)' $script:HookAnswerSeconds $sent 'waiting for the app to hide its store listing'
    if (-not $answer -or $answer.Line -notmatch 'pack-repair ok no-listing') { throw "The store listing was not hidden, so sold test books may stay locked: $(if ($answer) { $answer.Line.Trim() } else { "no answer in $($script:HookAnswerSeconds) s" })" }
}

function Install-FixturePack([string]$Book) {
    $sent = Send-DevHook $Phone $App 'install-audio-pack' @{ id = $testBooks[$Book]; lang = $packLanguage }
    $answer = Wait-LogMatch $Phone $package $appPid 'HOOK install-audio-pack (ok|failed)' $setupAnswerSeconds $sent "waiting for the fixture audio pack of $Book"
    if (-not $answer -or $answer.Line -match 'install-audio-pack failed') { throw "The fixture audio pack for '$Book' was not installed: $(if ($answer) { $answer.Line.Trim() } else { "no answer in $setupAnswerSeconds s" })" }
}

# Opens the book and lets it read for ReadSeconds, or to its end; throws when it did not open or nothing was read.
function Read-Book([string]$Book) {
    $sent = Send-DevHook $Phone $App 'open-book' @{ id = $testBooks[$Book]; page = '1'; play = '1'; speed = '2' }
    $opened = Wait-LogMatch $Phone $package $appPid 'HOOK open-book (opened|failed|fault)' $script:HookAnswerSeconds $sent "waiting for the app to open $Book"
    if (-not $opened -or $opened.Line -notmatch $script:BookOpenedPattern) { throw "The book '$Book' did not open: $(if ($opened) { $opened.Line.Trim() } else { "no HOOK open-book line in $($script:HookAnswerSeconds) s" })" }
    Wait-LogMatch $Phone $package $appPid $script:BookFinishedPattern $ReadSeconds $opened.Time "reading $Book" | Out-Null   # no end within the time is the normal case
    # Resolve-BookPlayProof wants the book's end, which this short read does not reach: the clips it played are the proof.
    $clips = @(Get-PidLog $Phone $appPid $opened.Time | Where-Object { $_ -match $script:PremadeClipPattern }).Count
    if ($clips -lt $script:MinimumBookChunks) { throw "'$Book' opened but did not play: $clips clip(s) in $ReadSeconds s, need $($script:MinimumBookChunks)." }
}

function Invoke-ShelfScroll([string]$By) {
    $sent = Send-DevHook $Phone $App 'scroll-shelf' @{ by = $By; ms = '1500' }
    return (Wait-LogMatch $Phone $package $appPid 'HOOK scroll-shelf (ok|failed|fault)' $script:HookAnswerSeconds $sent 'scrolling the picture gallery')
}

# Back closes the reading screen (pressed once: a second Back would leave the app); the scroll hook answers ok only while the shelf shows.
function Show-Gallery {
    Invoke-Adb $Phone @('shell', 'input', 'keyevent', 'KEYCODE_BACK') | Out-Null
    $answer = $null
    foreach ($try in 1..$galleryTries) {
        Start-Sleep -Seconds 1
        $answer = Invoke-ShelfScroll '0.9'
        if ($answer -and $answer.Line -match 'scroll-shelf ok') { break }
    }
    if (-not $answer -or $answer.Line -notmatch 'scroll-shelf ok') { throw "The picture gallery did not show after Back: $(if ($answer) { $answer.Line.Trim() } else { 'no HOOK scroll-shelf line' })" }
    Invoke-ShelfScroll '-0.9' | Out-Null
}

$appPid = Start-DinoPastFirstRun
Import-TestBooks
Hide-StoreListing
Install-FixturePack $bookNames[0]
$rows = @(Read-AppMemory 'start')
foreach ($number in 1..$Reads) {
    $book = $bookNames[($number - 1) % $testBooks.Count]
    if ($number -gt 1 -and $number -le $testBooks.Count) { Install-FixturePack $book }
    Read-Book $book
    $rows += Read-AppMemory "book $number $book"
}
Show-Gallery
$rows += Read-AppMemory 'gallery'

Write-Host (($rows | Format-Table -AutoSize | Out-String).TrimEnd())
$cycled = if ($Reads -gt $testBooks.Count) { " ($($testBooks.Count) test books, read in turn)" } else { '' }
$peak = ($rows | Measure-Object -Property TotalPssMb -Maximum).Maximum
$first = $rows[1]
$last = $rows[$Reads]
return (New-CheckResult $true "$Reads books in a row$cycled, up to $ReadSeconds s each: total PSS start $($rows[0].TotalPssMb) MB, after book 1 $($first.TotalPssMb) MB, after book $Reads $($last.TotalPssMb) MB, gallery $($rows[-1].TotalPssMb) MB, peak $peak MB; graphics $($first.GraphicsMb) -> $($last.GraphicsMb) MB, native $($first.NativeMb) -> $($last.NativeMb) MB, Dalvik $($first.DalvikMb) -> $($last.DalvikMb) MB from book 1 to $Reads" $true)
