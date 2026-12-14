# Slice 644: read the Android phone's own crash and ANR records for Dino Reader (and its dev build) over adb, keep the raw text,
# and print the installed version and the newest crash and ANR per package. Works for a Play build (no debuggable app needed):
# the records come from the system, not from the app's folder. Read-only: no pm clear, no uninstall, no network change.
#
#   pwsh -NoProfile -File tools/crashes/pull-android.ps1 [-Serial <adb serial>] [-OutDir <folder>] [-Frames 8]
#   pwsh -NoProfile -File tools/crashes/pull-android.ps1 -InputDir <folder of saved text>      # no phone: read a saved pull
#
# Device: USB first, else wireless, via tools/phone Find-Phone; an emulator only when -Serial names it.
# Saved under <OutDir>/<yyyyMMdd-HHmmss>/: package-<package>.txt (dumpsys package), dropbox-data_app_crash.txt, dropbox-data_app_anr.txt,
# dropbox-data_app_native_crash.txt (SIGSEGV and the like; the signal and first backtrace lines are printed; also the DEBUG tombstone lines in logcat),
# logcat-crash.txt (logcat -b crash -d). The same file names are what -InputDir reads.
# Exit codes: 2 no phone ready, 4 -InputDir is not a folder.

[CmdletBinding()]
param(
    [string]$Serial,
    [string]$OutDir,
    [string]$InputDir,
    [int]$Frames = 8
)

$ExitNoPhone = 2
$ExitBadInput = 4
$Packages = @('uk.sirous.dinoreader', 'uk.sirous.dinoreader.dbg')
$DropboxTags = @('data_app_crash', 'data_app_anr', 'data_app_native_crash')
$LogcatFile = 'logcat-crash.txt'
$DropboxHeader = '^(?<time>\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}) (?<tag>data_app_\w+)\b'
$RecordHeaderKeys = '^(Process|PID|UID|Flags|Package|Foreground|Process-Runtime|Build|Subject|ErrorId|Activity|Reason|Parent|Category)\b'
$LogcatPrefix = '^(?<time>\d{2}-\d{2} \d{2}:\d{2}:\d{2})\.\d+\s+\d+\s+\d+\s+[A-Z]\s+AndroidRuntime:\s?'
$LogcatDebugPrefix = '^(?<time>\d{2}-\d{2} \d{2}:\d{2}:\d{2})\.\d+\s+\d+\s+\d+\s+[A-Z]\s+DEBUG\s*:\s?'   # debuggerd writes the native tombstone here
$NativeSignal = '^signal \d+ \(\w+'
$NativeFrame = '^#\d+ pc '
$NativeCrashTag = 'data_app_native_crash'

function Get-InstalledPackage {
    param([string]$Text)
    $name = [regex]::Match($Text, '(?m)^\s*versionName=(\S+)')
    $code = [regex]::Match($Text, '(?m)^\s*versionCode=(\d+)')
    if (-not $name.Success) { return $null }
    return [pscustomobject]@{ Name = $name.Groups[1].Value; Code = $code.Groups[1].Value }
}

# A dropbox dump is entries that start with `yyyy-MM-dd HH:mm:ss <tag> (text, N bytes)`; the lines after it belong to that entry.
function Split-DropboxEntries {
    param([string]$Text)
    $entries = @(); $current = $null
    foreach ($line in ($Text -split "`r?`n")) {
        $m = [regex]::Match($line, $DropboxHeader)
        if ($m.Success) {
            if ($current) { $entries += $current }
            $current = [pscustomobject]@{ Time = $m.Groups['time'].Value; Tag = $m.Groups['tag'].Value; Lines = @() }
        } elseif ($current) { $current.Lines += $line.Trim() }
    }
    if ($current) { $entries += $current }
    return $entries
}

function Test-EntryBelongsTo {
    param($Entry, [string]$Package)
    $escaped = [regex]::Escape($Package)
    $pattern = "^(Process: $escaped(,|\s|$)|Package: $escaped\s|Cmdline: $escaped(\s|$)|pid: .*>>> $escaped <<<)"   # the last two are the tombstone's own lines
    foreach ($line in $Entry.Lines) { if ($line -match $pattern) { return $true } }
    return $false
}

function ConvertTo-CrashRecord {
    param($Entry, [string]$Source, [int]$Count)
    $package = $Entry.Lines | Where-Object { $_ -match '^Package: \S+ v(\d+) \((.+)\)' } | Select-Object -First 1
    $m = [regex]::Match("$package",'^Package: \S+ v(\d+) \((.+)\)')
    $subject = $Entry.Lines | Where-Object { $_ -like 'Subject:*' } | Select-Object -First 1
    $signal = $Entry.Lines | Where-Object { $_ -match $NativeSignal } | Select-Object -First 1
    $exception = if ($subject) { $subject } elseif ($signal) { $signal } else { $Entry.Lines | Where-Object { $_ -and $_ -notmatch $RecordHeaderKeys -and $_ -notmatch '^at ' } | Select-Object -First 1 }
    [pscustomobject]@{
        Source = $Source; Time = $Entry.Time; Tag = $Entry.Tag
        Name = $m.Groups[2].Value; Code = $m.Groups[1].Value
        Exception = [string]$exception
        Frames = @($Entry.Lines | Where-Object { $_ -match '^at \S' -or $_ -match $NativeFrame } | Select-Object -First $Count)
    }
}

# `logcat -b crash -d` lines look like `12-14 10:00:00.123  1234  1234 E AndroidRuntime: <text>`; a block starts at FATAL EXCEPTION.
function Split-LogcatCrashes {
    param([string]$Text, [datetime]$Now)
    $entries = @(); $current = $null
    foreach ($line in ($Text -split "`r?`n")) {
        $m = [regex]::Match($line, $LogcatPrefix)
        if (-not $m.Success) { continue }
        $body = $line.Substring($m.Length).Trim()
        if ($body -like 'FATAL EXCEPTION*') {
            if ($current) { $entries += $current }
            $current = [pscustomobject]@{ Time = (Resolve-LogcatTime $m.Groups['time'].Value $Now); Tag = 'logcat_crash'; Lines = @() }
        } elseif ($current) { $current.Lines += $body }
    }
    if ($current) { $entries += $current }
    return $entries
}

# The native tombstone debuggerd prints into the crash buffer: `<time> pid tid F DEBUG   : <line>`, a block starts at the `*** ***` banner.
function Split-LogcatNative {
    param([string]$Text, [datetime]$Now)
    $entries = @(); $current = $null
    foreach ($line in ($Text -split "`r?`n")) {
        $m = [regex]::Match($line, $LogcatDebugPrefix)
        if (-not $m.Success) { continue }
        $body = $line.Substring($m.Length).Trim()
        if ($body -match '^\*\*\* \*\*\*') {
            if ($current) { $entries += $current }
            $current = [pscustomobject]@{ Time = (Resolve-LogcatTime $m.Groups['time'].Value $Now); Tag = 'logcat_native'; Lines = @() }
        } elseif ($current) { $current.Lines += $body }
    }
    if ($current) { $entries += $current }
    return $entries
}

# logcat has no year: take the current one, or the previous when that would be in the future. A date that does not exist in
# that year (02-29 in a non-leap year) stays as the raw text.
function Resolve-LogcatTime {
    param([string]$MonthDayTime, [datetime]$Now)
    $parsed = [datetime]::MinValue
    if (-not [datetime]::TryParseExact("$($Now.Year)-$MonthDayTime", 'yyyy-MM-dd HH:mm:ss', [cultureinfo]::InvariantCulture, [System.Globalization.DateTimeStyles]::None, [ref]$parsed)) { return $MonthDayTime }
    if ($parsed -gt $Now.AddDays(1)) { $parsed = $parsed.AddYears(-1) }
    return $parsed.ToString('yyyy-MM-dd HH:mm:ss')
}

function Get-NewestRecord {
    param($Entries, [string]$Package, [string]$Tag, [string]$Source, [int]$Count)
    $mine = @($Entries | Where-Object { $_.Tag -eq $Tag -and (Test-EntryBelongsTo $_ $Package) } | Sort-Object Time -Descending)
    if ($mine.Count -eq 0) { return $null }
    return ConvertTo-CrashRecord $mine[0] $Source $Count
}

function Write-Record {
    param([string]$Kind, $Record, $Installed)
    if (-not $Record) { Write-Output "  ${Kind}: none recorded"; return }
    $version = if ($Record.Name) { "v$($Record.Name) ($($Record.Code))" } else { 'version not in the record' }
    Write-Output ("  {0}: {1}  {2}  [{3}]" -f $Kind, $Record.Time, $version, $Record.Source)
    Write-Output "    exception: $($Record.Exception)"
    $Record.Frames | ForEach-Object { Write-Output "      $_" }
    if ($Installed -and $Record.Name -and ($Record.Name -ne $Installed.Name -or $Record.Code -ne $Installed.Code)) {
        Write-Output ("    newest {0} is from {1} ({2}), installed is {3} ({4})" -f $Kind, $Record.Name, $Record.Code, $Installed.Name, $Installed.Code)
    }
}

function Write-PackageReport {
    param([string]$Package, [string]$PackageText, $Entries, $LogEntries, [int]$Count, $NativeLogEntries = @())
    $installed = Get-InstalledPackage $PackageText
    if ($installed) { Write-Output ("installed: {0} {1} ({2})" -f $Package, $installed.Name, $installed.Code) } else { Write-Output "installed: $Package not installed" }
    $crash = Get-NewestRecord $Entries $Package 'data_app_crash' 'dropbox' $Count
    if (-not $crash) { $crash = Get-NewestRecord $LogEntries $Package 'logcat_crash' 'logcat' $Count }
    Write-Record 'crash' $crash $installed
    Write-Record 'anr' (Get-NewestRecord $Entries $Package 'data_app_anr' 'dropbox' $Count) $installed
    $native = Get-NewestRecord $Entries $Package $NativeCrashTag 'dropbox' $Count
    if (-not $native) { $native = Get-NewestRecord $NativeLogEntries $Package 'logcat_native' 'logcat' $Count }
    Write-Record 'native crash' $native $installed
}

function Read-SavedText {
    param([string]$Folder, [string]$Name)
    $path = Join-Path $Folder $Name
    if (Test-Path -LiteralPath $path -PathType Leaf) { return (Get-Content -LiteralPath $path -Raw -Encoding UTF8) }
    return ''
}

# One pull: every text the report needs, saved under $Target. adb output arrives as lines (blank lines dropped).
function Save-PhonePull {
    param([string]$PhoneSerial, [string]$Target)
    New-Item -ItemType Directory -Force -Path $Target | Out-Null
    foreach ($package in $Packages) { Save-Text $Target "package-$package.txt" (Invoke-Adb $PhoneSerial @('shell', 'dumpsys', 'package', $package)) }
    foreach ($tag in $DropboxTags) { Save-Text $Target "dropbox-$tag.txt" (Invoke-Adb $PhoneSerial @('shell', 'dumpsys', 'dropbox', '--print', $tag)) }
    Save-Text $Target $LogcatFile (Invoke-Adb $PhoneSerial @('logcat', '-b', 'crash', '-d'))
}

function Save-Text {
    param([string]$Folder, [string]$Name, $Lines)
    Set-Content -LiteralPath (Join-Path $Folder $Name) -Value @($Lines) -Encoding UTF8
}

function Resolve-Source {
    if ($InputDir) {
        if (-not (Test-Path -LiteralPath $InputDir -PathType Container)) { Out-Host -InputObject "-InputDir '$InputDir' is not a folder."; exit $ExitBadInput }   # Out-Host: this function's output is its result
        return $InputDir
    }
    . (Join-Path $PSScriptRoot '..\phone\common.ps1')
    $allow = $Serial -and (Test-EmulatorSerial $Serial)
    $phone = if ($allow) { Find-Phone $Serial -AllowEmulator } else { Find-Phone $Serial }
    if (-not $phone) { Out-Host -InputObject 'NOT RUN: android: no phone ready over adb (USB first, then wireless; an emulator only with -Serial)'; exit $ExitNoPhone }
    $base = if ($OutDir) { $OutDir } else { Join-Path (Split-Path -Parent (Split-Path -Parent $PSScriptRoot)) 'tmp/android-crashes' }
    $target = Join-Path $base (Get-Date -Format 'yyyyMMdd-HHmmss')
    Save-PhonePull $phone $target
    return $target
}

function Invoke-Main {
    $source = Resolve-Source
    Write-Output "records read from $source"
    $dropbox = ($DropboxTags | ForEach-Object { Read-SavedText $source "dropbox-$_.txt" }) -join "`n"
    $entries = @(Split-DropboxEntries $dropbox)
    $logText = Read-SavedText $source $LogcatFile
    $logEntries = @(Split-LogcatCrashes $logText (Get-Date))
    $nativeLogEntries = @(Split-LogcatNative $logText (Get-Date))
    foreach ($package in $Packages) { Write-PackageReport $package (Read-SavedText $source "package-$package.txt") $entries $logEntries $Frames $nativeLogEntries }
}

if ($MyInvocation.InvocationName -ne '.') { Invoke-Main }
