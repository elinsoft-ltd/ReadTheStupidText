<#
.SYNOPSIS
  Slice 636 item 48: copy what the app on the phone holds that is NOT yet sent (pending crash reports, the run marker, the unclean tail, the rolling log) to this PC.
.DESCRIPTION
  Run this BEFORE anyone advises "delete and reinstall" (or clear data): that wipes the app's unsent crash record and log, and with them the only record of
  the last crash (2026-12-10: the iPhone test of Slice 601 lost the second death's record that way).
    pwsh -NoProfile -File tools/crashes/pull-app-records.ps1 [-Package uk.sirous.dinoreader.dbg] [-OutDir <folder>] [-Serial <adb serial>]
  Android only: it reads <app data>/files/crashes/** with `run-as`, which works for a debuggable (dev) install and NOT for a Play or TestFlight build
  ("package not debuggable", exit 3). For such a build there is no pull: do not advise delete or reinstall; ask the person to open the app once on
  Wi-Fi (it sends its pending reports at the next start) and read the report from the server (tools/crashes/pull-crashes.mjs). On the iPhone the
  system crash logs stay on the phone (pull-iphone.ps1); the app's own unsent files are not reachable from the PC, so the same rule applies.
  Exit 0: files copied, or nothing unsent. Exit 2: no ready phone. Exit 3: the build is not debuggable, so nothing could be read. Exit 4: the listing failed for another reason (permission, run-as error), so "nothing unsent" cannot be claimed.
#>
[CmdletBinding()]
param(
    [string]$Package = 'uk.sirous.dinoreader.dbg',
    [string]$OutDir,
    [string]$Serial,
    # Test hook only: read the `find` listing from this file instead of a phone (no adb).
    [string]$ListingFile
)
$ErrorActionPreference = 'Stop'
$ExitNoPhone = 2
$ExitNotDebuggable = 3
$ExitListingFailed = 4
$RecordsFolder = 'files/crashes'
$NotDebuggablePattern = 'not debuggable|Unknown package|is not an application'

. (Join-Path $PSScriptRoot '..\phone\common.ps1')

function Get-RecordPaths([string]$Phone) {
    $listing = @(Invoke-Adb $Phone @('shell', "run-as $Package find $RecordsFolder -type f 2>&1"))
    return @($listing | ForEach-Object { "$_".Trim() } | Where-Object { $_ })
}

function Copy-Record([string]$Phone, [string]$RemotePath, [string]$Destination) {
    $relative = $RemotePath.Substring($RecordsFolder.Length).TrimStart('/')
    $target = Join-Path $Destination ($relative -replace '/', '\')
    New-Item -ItemType Directory -Force -Path (Split-Path $target) | Out-Null
    $quoted = "'" + ($RemotePath -replace "'", "'\''") + "'"
    Save-RemoteBytes $Phone "run-as $Package cat $quoted" $target
    # Review #5: the path is quoted (a space no longer splits it), and the size must be a number, else the error says what the phone printed.
    $sizeText = (@(Invoke-Adb $Phone @('shell', "run-as $Package wc -c $quoted")) -join ' ').Trim()
    if ($sizeText -notmatch '^(\d+)\b') { throw "Could not read the size of $RemotePath on the phone (wc printed: '$sizeText'). Do not advise delete or reinstall." }
    $remoteSize = [long]$Matches[1]
    $copied = (Get-Item -LiteralPath $target).Length
    if ($remoteSize -ne $copied) { throw "Copy of $RemotePath is not faithful: the phone file is $remoteSize bytes, the copy $copied (an error text, or a cut transfer). Do not advise delete or reinstall." }
    return $target
}

# Review #4: the file's own bytes, streamed straight to disk. Invoke-Adb merges stdout with stderr and splits lines (blank lines gone, CRLF changed, binary broken).
function Save-RemoteBytes([string]$Phone, [string]$RemoteCommand, [string]$Target) {
    $info = New-Object Diagnostics.ProcessStartInfo $script:Adb
    $full = @('-s', $Phone, 'exec-out', $RemoteCommand)
    if ($null -ne $info.ArgumentList) { foreach ($a in $full) { $info.ArgumentList.Add($a) } }
    else { $info.Arguments = ($full | ForEach-Object { ConvertTo-WindowsArgument $_ }) -join ' ' }
    $info.RedirectStandardOutput = $true; $info.RedirectStandardError = $true; $info.UseShellExecute = $false; $info.CreateNoWindow = $true
    $proc = [Diagnostics.Process]::Start($info)
    $err = $proc.StandardError.ReadToEndAsync()
    $stream = [IO.File]::Create($Target)
    try { $proc.StandardOutput.BaseStream.CopyTo($stream) } finally { $stream.Dispose() }
    if (-not $proc.WaitForExit(($script:AdbTransferTimeoutSeconds) * 1000)) { try { $proc.Kill() } catch { }; throw "adb exec-out did not finish for $RemoteCommand." }
    $proc.WaitForExit()
    if ($proc.ExitCode -ne 0) { throw "adb exec-out failed (exit $($proc.ExitCode)) for $RemoteCommand`: $($err.Result)" }
}

$phone = if ($ListingFile) { 'listing-file' } else { Find-Phone $Serial }
if (-not $phone) { Write-Host "NO PHONE: no ready phone over USB or wireless adb."; exit $ExitNoPhone }
if (-not $OutDir) { $OutDir = Join-Path (Resolve-Path (Join-Path $PSScriptRoot '..\..')) ("tmp\app-records\{0}-{1}" -f $Package, (Get-Date -Format 'yyyyMMdd-HHmmss')) }

$paths = if ($ListingFile) { @(Get-Content -LiteralPath $ListingFile | ForEach-Object { "$_".Trim() } | Where-Object { $_ }) } else { Get-RecordPaths $phone }
$refused = $paths | Where-Object { $_ -match $NotDebuggablePattern } | Select-Object -First 1
if ($refused) {
    Write-Host "NOT READABLE: $Package ($refused). Do not advise delete or reinstall: ask the person to open the app once online so it sends its pending reports, then read them from the server."
    exit $ExitNotDebuggable
}
$files = @($paths | Where-Object { $_ -like "$RecordsFolder/*" })
# Check-pass #2: any other line (Permission denied, run-as failed...) means the listing is not trustworthy: never say NOTHING UNSENT. A missing records folder is the one harmless case.
$odd = @($paths | Where-Object { $_ -notlike "$RecordsFolder/*" -and $_ -notmatch 'No such file' })
if ($odd.Count -gt 0) {
    Write-Host "LISTING FAILED: could not list $RecordsFolder of $Package ($($odd -join ' | ')). Unsent records may exist. Do not advise delete or reinstall."
    exit $ExitListingFailed
}
if ($files.Count -eq 0) { Write-Host "NOTHING UNSENT: $Package holds no file under $RecordsFolder on $phone."; exit 0 }
foreach ($path in $files) { Write-Host ("COPIED {0}" -f (Copy-Record $phone $path $OutDir)) }
Write-Host ("RECORDS PULLED: {0} file(s) from {1} on {2} into {3}" -f $files.Count, $Package, $phone, $OutDir)
exit 0
