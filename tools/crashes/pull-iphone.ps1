# Slice 312: read the iPhone's crash logs from this PC with libimobiledevice's `idevicecrashreport`, keep the .ips files
# under <worktree>/tmp/iphone-crashes, and print the newest crash of Dino and RTST (exception type, faulting thread's top frames).
#
#   pwsh -NoProfile -File tools/crashes/pull-iphone.ps1 [-ToolPath <folder with idevicecrashreport>] [-Udid <udid>] [-Network]
#                                                       [-OutDir <folder>] [-DsymDir <folder>] [-Frames 8]
#   pwsh -NoProfile -File tools/crashes/pull-iphone.ps1 -InputDir <folder of .ips files>     # no phone: read saved reports
#
# The pull uses `-k` (keep): the reports stay on the phone. Needs the phone unlocked, trusted ("Trust This Computer") and paired once
# over a cable (`idevicepair pair`); after that `-Network` works only if Wi-Fi sync is on for the phone (libimobiledevice pairs over
# the network for Apple TV only). The tool is looked up in -ToolPath, then PATH, then <worktrees>/.tools (setup-imd.ps1 fills it);
# when it is missing the script names setup-imd.ps1 and exits 2.
# Slice 644: it also prints the installed Dino/RTST version and build (ideviceinstaller -l, same folder; -InstalledXml reads a saved copy),
# whether the newest crash is from that build, and each app's hang reports (UIKit-runloop-*, header only). -ToolsRoot replaces the .tools folder.

[CmdletBinding()]
param(
    [string]$ToolPath,
    [string]$Udid,
    [switch]$Network,
    [string]$OutDir,
    [string]$InputDir,
    [string]$DsymDir,
    [int]$Frames = 8,
    [switch]$NoPathFallback,
    [string]$ToolsRoot,
    [string]$InstalledXml
)

. (Join-Path $PSScriptRoot 'setup-imd.ps1')   # Get-ImdFolder: the shared <worktrees>/.tools/libimobiledevice-<version> folder

$ToolName = 'idevicecrashreport'
$InstallerName = 'ideviceinstaller'
$ExitToolMissing = 2
$ExitPullFailed = 3
$ExitBadInput = 4
$CrashBugType = '309'
$HangBugType = '228'
$HangNamePrefix = 'UIKit-runloop-'
$BundleApps = [ordered]@{ 'uk.sirous.dinoreader' = 'Dino'; 'uk.sirous.readthestupidtext' = 'RTST' }
$InstallHint = @'
idevicecrashreport was not found (not under -ToolPath, not on PATH, not in the shared .tools folder).
One-time step on this PC (nothing is installed by the pull script itself):
  1. Install Apple Devices (Microsoft Store) or iTunes: it provides the Apple Mobile Device Support driver the tool talks through.
  2. Run: pwsh -NoProfile -File tools/crashes/setup-imd.ps1   (downloads libimobiledevice once, checks its SHA-256)
  3. Run this script again. (Or point -ToolPath at a folder that holds idevicecrashreport.exe.)
  First pairing needs the iPhone cable once: unlock the phone, tap Trust, then run `idevicepair pair`.
'@

# Lookup order: -ToolPath, then PATH, then the shared .tools folder setup-imd.ps1 fills.
function Find-ToolIn {
    param([string]$Folder, [string]$Name)
    if (-not $Folder) { return $null }
    if (Test-Path -LiteralPath $Folder -PathType Leaf) { return $Folder }
    foreach ($candidate in @("$Name.exe", $Name)) {
        $path = Join-Path $Folder $candidate
        if (Test-Path -LiteralPath $path -PathType Leaf) { return $path }
    }
    return $null
}

function Find-CrashTool {
    param([string]$Folder, [string]$Name = $ToolName)
    $given = Find-ToolIn $Folder $Name
    if ($given) { return $given }
    if (-not $NoPathFallback) {
        $found = Get-Command $Name -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($found) { return $found.Source }
    }
    $root = if ($ToolsRoot) { $ToolsRoot } else { $null }
    return Find-ToolIn (Get-ImdFolder $root) $Name
}

# An .ips file is a one-line JSON header, then a body. A crash body is JSON; a hang report's body is plain text, so it keeps its header only.
function Read-Ips {
    param([string]$Path)
    $lines = @(Get-Content -LiteralPath $Path -Encoding UTF8)
    $name = Split-Path -Leaf $Path
    if ($lines.Count -lt 1) { Write-Warning "skipped ${name}: empty file"; return $null }
    try { $meta = $lines[0] | ConvertFrom-Json } catch { Write-Warning "skipped ${name}: header is not JSON: $($_.Exception.Message)"; return $null }
    if (-not $meta) { Write-Warning "skipped ${name}: empty header"; return $null }
    $report = $null
    $body = ($lines | Select-Object -Skip 1) -join "`n"
    if ($body.Trim()) { try { $report = $body | ConvertFrom-Json } catch { $report = $null } }   # a text body is a normal hang report: header fields only
    [pscustomobject]@{ Path = $Path; Meta = $meta; Report = $report }
}

function Test-IsHang {
    param($Ips)
    return ((Split-Path -Leaf $Ips.Path) -like "$HangNamePrefix*") -or ([string]$Ips.Meta.bug_type -eq $HangBugType)
}

# Short version and build of the app that wrote the report: the header has both, the JSON body only the short version.
function Get-ReportVersion {
    param($Ips)
    $short = if ($Ips.Meta.app_version) { [string]$Ips.Meta.app_version } else { [string]$Ips.Report.bundleInfo.CFBundleShortVersionString }
    $build = if ($Ips.Meta.build_version) { [string]$Ips.Meta.build_version } else { [string]$Ips.Report.bundleInfo.CFBundleVersion }
    return [pscustomobject]@{ Short = $short; Build = $build }
}

# `ideviceinstaller -l -o xml` prints a plist: an array of dicts of key/string pairs (nested dicts are skipped).
function ConvertFrom-InstalledApps {
    param([string]$Xml)
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = 'Ignore'
    $reader = [System.Xml.XmlReader]::Create((New-Object System.IO.StringReader $Xml), $settings)
    $doc = New-Object System.Xml.XmlDocument
    $doc.Load($reader)
    $apps = @{}
    foreach ($dict in $doc.SelectNodes('/plist/array/dict')) {
        $map = @{}
        $nodes = @($dict.ChildNodes | Where-Object { $_.NodeType -eq 'Element' })
        for ($i = 0; $i -lt $nodes.Count - 1; $i++) {
            if ($nodes[$i].Name -eq 'key' -and $nodes[$i + 1].Name -eq 'string') { $map[$nodes[$i].InnerText] = $nodes[$i + 1].InnerText }
        }
        if ($map['CFBundleIdentifier']) { $apps[$map['CFBundleIdentifier']] = [pscustomobject]@{ Short = $map['CFBundleShortVersionString']; Build = $map['CFBundleVersion'] } }
    }
    return $apps
}

function Read-InstalledApps {
    param([string]$CrashTool)
    if ($InstalledXml) { return ConvertFrom-InstalledApps (Get-Content -LiteralPath $InstalledXml -Raw -Encoding UTF8) }
    $installer = if ($CrashTool) { Find-ToolIn (Split-Path -Parent $CrashTool) $InstallerName } else { $null }   # same folder as idevicecrashreport
    if (-not $installer) { Out-Host -InputObject "NOT RUN: installed versions: $InstallerName not found (run setup-imd.ps1)"; return $null }   # Out-Host: the function's output is the result
    $toolArgs = @('-l', '-o', 'xml')
    if ($Udid) { $toolArgs += @('-u', $Udid) }
    if ($Network) { $toolArgs += '-n' }
    $text = (& $installer @toolArgs) -join "`n"
    if ($LASTEXITCODE -ne 0 -or $text -notmatch '<plist') { Out-Host -InputObject "NOT RUN: installed versions: $InstallerName exit $LASTEXITCODE (phone locked or not trusted?)"; return $null }
    return ConvertFrom-InstalledApps $text
}

function Write-InstalledApps {
    param($Installed)
    if ($null -eq $Installed) { return }
    foreach ($bundle in $BundleApps.Keys) {
        $app = $Installed[$bundle]
        if ($app) { Write-Output ("installed: {0} {1} ({2})" -f $bundle, $app.Short, $app.Build) }
        else { Write-Output "installed: $bundle not installed" }
    }
}

function Write-InstalledVersusCrash {
    param($Ips, $InstalledApp)
    if (-not $Ips -or -not $InstalledApp) { return }
    $crash = Get-ReportVersion $Ips
    $compareBuilds = [bool]$crash.Build -and [bool]$InstalledApp.Build   # a report with no build value is compared by the short version alone
    $sameBuild = (-not $compareBuilds) -or ($crash.Build -eq $InstalledApp.Build)
    if ($crash.Short -eq $InstalledApp.Short -and $sameBuild) { Write-Output '  newest crash is from the installed build'; return }
    $crashBuild = if ($crash.Build) { " ($($crash.Build))" } else { '' }
    Write-Output ("  newest crash is from {0}{1}, installed is {2} ({3})" -f $crash.Short, $crashBuild, $InstalledApp.Short, $InstalledApp.Build)
}

function Write-Hangs {
    param($Reports, [string]$Bundle)
    $hangs = @($Reports | Where-Object { (Get-BundleId $_) -eq $Bundle -and (Test-IsHang $_) } | Sort-Object { Get-CrashTime $_ } -Descending)
    if ($hangs.Count -eq 0) { Write-Output '  hangs: 0'; return }
    $newest = $hangs[0]
    $version = Get-ReportVersion $newest
    Write-Output ("  hangs: {0}, newest {1} {2}" -f $hangs.Count, (Get-CrashTime $newest).ToString('yyyy-MM-dd HH:mm:ss'), $version.Short)
    Write-Output ("  newest hang: {0} (name {1}, v{2}, build {3}, bug_type {4})" -f $newest.Path, $newest.Meta.name, $version.Short, $version.Build, $newest.Meta.bug_type)
}

function Get-BundleId {
    param($Ips)
    if ($Ips.Report.bundleID) { return [string]$Ips.Report.bundleID }
    return [string]$Ips.Meta.bundleID
}

function Get-CrashTime {
    param($Ips)
    $stamp = if ($Ips.Report.captureTime) { $Ips.Report.captureTime } else { $Ips.Meta.timestamp }
    $parsed = [datetimeoffset]::MinValue
    $text = ([string]$stamp) -replace ' ?([+-]\d{2})(\d{2})$', ' $1:$2'
    $styles = [System.Globalization.DateTimeStyles]::AssumeUniversal
    if ([datetimeoffset]::TryParse($text, [cultureinfo]::InvariantCulture, $styles, [ref]$parsed)) { return $parsed }
    return [datetimeoffset]::MinValue
}

function Get-FaultingFrames {
    param($Ips, [int]$Count)
    $report = $Ips.Report
    $thread = $null
    if ($null -ne $report.faultingThread -and $report.threads) { $thread = $report.threads[[int]$report.faultingThread] }
    if (-not $thread -and $report.threads) { $thread = @($report.threads | Where-Object { $_.triggered }) | Select-Object -First 1 }
    if (-not $thread) { return @('no faulting thread in report') }
    $images = @($report.usedImages)
    $frames = @($thread.frames | Select-Object -First $Count)
    if ($frames.Count -eq 0) { return @('no frames') }
    $frames | ForEach-Object {
        $image = if ($null -ne $_.imageIndex -and $_.imageIndex -lt $images.Count -and $images[$_.imageIndex].name) { [string]$images[$_.imageIndex].name } else { '?' }
        $symbol = if ($_.symbol) { [string]$_.symbol } elseif ($null -ne $_.imageOffset) { '0x{0:x}' -f [int64]$_.imageOffset } else { '?' }
        '{0} {1}' -f $image, $symbol
    }
}

function Get-ExceptionText {
    param($Ips)
    $exception = $Ips.Report.exception
    if (-not $exception) { return 'no exception block' }
    $text = [string]$exception.type
    if ($exception.signal) { $text += " ($($exception.signal))" }
    if ($Ips.Report.termination.indicator) { $text += "; terminated: $($Ips.Report.termination.indicator)" }
    return $text
}

function Test-IsCrash {
    param($Ips)
    return ([string]$Ips.Meta.bug_type -eq $CrashBugType) -or [bool]$Ips.Report.exception
}

function Get-NewestPerApp {
    param($Reports)
    $result = [ordered]@{}
    foreach ($bundle in $BundleApps.Keys) {
        $mine = @($Reports | Where-Object { (Get-BundleId $_) -eq $bundle -and (Test-IsCrash $_) })
        if ($mine.Count -gt 0) { $result[$BundleApps[$bundle]] = $mine | Sort-Object { Get-CrashTime $_ } -Descending | Select-Object -First 1 }
        else { $result[$BundleApps[$bundle]] = $null }
    }
    return $result
}

function Write-AppCrash {
    param([string]$App, $Ips, [int]$Count, [string]$DsymFolder)
    if (-not $Ips) { Write-Output "${App}: no crash report on the phone"; return }
    Write-Output ("{0}: {1}  {2}  v{3}" -f $App, (Get-CrashTime $Ips).ToString('yyyy-MM-dd HH:mm:ss'), $Ips.Path, (Get-ReportVersion $Ips).Short)
    Write-Output ("  exception: {0}" -f (Get-ExceptionText $Ips))
    Write-Output "  faulting thread, top $Count frames:"
    Get-FaultingFrames $Ips $Count | ForEach-Object { Write-Output "    $_" }
    $why = if ($DsymFolder) { "-DsymDir '$DsymFolder' is ignored, this script does not symbolicate" } else { 'no dSYM folder given (Slice 243 keeps none yet)' }
    Write-Output "  not symbolicated: $why; frames show the names in the report or raw offsets."
}

function Invoke-Pull {
    param([string]$Tool, [string]$Target)
    New-Item -ItemType Directory -Force -Path $Target | Out-Null
    $toolArgs = @('-k')
    if ($Udid) { $toolArgs += @('-u', $Udid) }
    if ($Network) { $toolArgs += '-n' }
    $toolArgs += $Target
    & $Tool @toolArgs | Out-Host
    return $LASTEXITCODE
}

function Invoke-Main {
    $source = $InputDir
    $tool = $null
    if ($source) {
        if (-not (Test-Path -LiteralPath $source -PathType Container)) { Write-Output "-InputDir '$source' is not a folder."; exit $ExitBadInput }
        if ($Udid -or $Network) { Write-Warning '-Udid and -Network are ignored with -InputDir (nothing is pulled).' }
    } else {
        $tool = Find-CrashTool $ToolPath
        if (-not $tool) { Write-Output $InstallHint; exit $ExitToolMissing }
        $base = if ($OutDir) { $OutDir } else { Join-Path (Split-Path -Parent (Split-Path -Parent $PSScriptRoot)) 'tmp/iphone-crashes' }
        $source = Join-Path $base (Get-Date -Format 'yyyyMMdd-HHmmss')
        $code = Invoke-Pull $tool $source
        if ($code -ne 0) { Write-Output "$ToolName failed (exit $code): unlock the phone, tap Trust, run idevicepair pair once over the cable; for -Network turn on Wi-Fi sync."; exit $ExitPullFailed }
    }
    $installed = if ($tool -or $InstalledXml) { Read-InstalledApps $tool } else { $null }
    $files = @(Get-ChildItem -LiteralPath $source -Filter *.ips -Recurse -File)
    if ($files.Count -eq 0) { Write-Warning "no .ips files found in ${source}: nothing was pulled (phone has no reports, or the tool copied nothing)." }
    $reports = @($files | ForEach-Object { Read-Ips $_.FullName } | Where-Object { $_ })
    Write-Output ("{0} report(s) read from {1}" -f $reports.Count, $source)
    if ($reports.Count -lt $files.Count) { Write-Output ("{0} .ips file(s) could not be read and were skipped (see warnings): the newest crash may be among them." -f ($files.Count - $reports.Count)) }
    Write-InstalledApps $installed
    $newest = Get-NewestPerApp $reports
    foreach ($bundle in $BundleApps.Keys) {
        $app = $BundleApps[$bundle]
        Write-AppCrash $app $newest[$app] $Frames $DsymDir
        if ($installed) { Write-InstalledVersusCrash $newest[$app] $installed[$bundle] }
        Write-Hangs $reports $bundle
    }
}

if ($MyInvocation.InvocationName -ne '.') { Invoke-Main }
