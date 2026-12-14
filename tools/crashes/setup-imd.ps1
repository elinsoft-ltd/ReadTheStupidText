# Slice 644: one-time setup of libimobiledevice (idevicecrashreport, ideviceinstaller, idevice_id) for the iPhone crash pull.
#
#   pwsh -NoProfile -File tools/crashes/setup-imd.ps1 [-ImdZip <local zip, checked against the same SHA-256>] [-ImdRoot <the .tools folder>]
#
# Downloads the pinned Windows build once, checks its SHA-256 (a mismatch keeps nothing and exits 4), and unpacks it into
# <worktrees folder>/.tools/libimobiledevice-1.3.17/, the folder every worktree shares (as .phone/ is). Already there: exit 0, no download.
# Prints the folder. pull-iphone.ps1 looks there after -ToolPath and PATH. Exit codes: 3 download failed, 4 hash mismatch.
# Apple's own driver (Apple Devices from the Microsoft Store, or iTunes) is still needed; this script installs nothing on the machine.

[CmdletBinding()]
param(
    [string]$ImdZip,
    [string]$ImdRoot
)

. (Join-Path $PSScriptRoot '..\emulator\activity.ps1')   # Get-WorktreesRoot, the same folder tools/phone keeps .phone/ in

$ImdVersion = '1.3.17'
$ImdZipName = 'libimobiledevice.1.2.1-r1122-win-x64.zip'
$ImdUrl = "https://github.com/libimobiledevice-win32/imobiledevice-net/releases/download/v$ImdVersion/$ImdZipName"
$ImdSha256 = 'd7cb57a71270848c35c3f01006701535aadf6dfb52325863ea368c94a34a2cab'
$ImdMarker = 'idevicecrashreport.exe'
$ImdInstaller = 'ideviceinstaller.exe'
$ExitDownloadFailed = 3
$ExitHashMismatch = 4

function Get-ImdFolder {
    param([string]$Root)
    if (-not $Root) { $Root = Join-Path (Get-WorktreesRoot) '.tools' }
    return Join-Path $Root "libimobiledevice-$ImdVersion"
}

# Both tools must be there: a half-unpacked folder that only has the first one is not set up.
function Test-ImdReady {
    param([string]$Folder)
    foreach ($name in @($ImdMarker, $ImdInstaller)) { if (-not (Test-Path -LiteralPath (Join-Path $Folder $name) -PathType Leaf)) { return $false } }
    return $true
}

function Get-ImdZip {
    param([string]$Local, [string]$Scratch)
    if ($Local) { return $Local }
    $target = Join-Path $Scratch $ImdZipName
    try { Invoke-WebRequest -Uri $ImdUrl -OutFile $target -UseBasicParsing } catch { Write-Output "download of $ImdUrl failed: $($_.Exception.Message)"; exit $ExitDownloadFailed }
    return $target
}

function Invoke-ImdSetup {
    $folder = Get-ImdFolder $ImdRoot
    if (Test-ImdReady $folder) { Write-Output "already set up: $folder"; return }
    $scratch = Join-Path (Split-Path -Parent $folder) (".download-" + [guid]::NewGuid().ToString('N'))   # inside .tools, never the system temp folder
    New-Item -ItemType Directory -Force -Path $scratch | Out-Null
    try {
        $zip = Get-ImdZip $ImdZip $scratch
        $actual = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($actual -ne $ImdSha256) { Write-Output "SHA-256 mismatch for ${zip}: expected $ImdSha256, got $actual. Nothing was unpacked."; exit $ExitHashMismatch }
        Install-Unpacked $zip $scratch $folder
        Write-Output $folder
    } finally { Remove-Item -LiteralPath $scratch -Recurse -Force -ErrorAction SilentlyContinue }
}

# Unpack next to the final folder and rename it into place only when both tools are in it, so an interrupted unpack leaves no half install.
function Install-Unpacked {
    param([string]$Zip, [string]$Scratch, [string]$Folder)
    $staging = Join-Path $Scratch 'unpacked'
    Expand-Archive -LiteralPath $Zip -DestinationPath $staging -Force
    if (-not (Test-ImdReady $staging)) { Write-Output "unpacked $Zip but $ImdMarker and $ImdInstaller are not both in it"; exit $ExitDownloadFailed }
    if (Test-Path -LiteralPath $Folder) { Remove-Item -LiteralPath $Folder -Recurse -Force }   # an earlier half install of this pinned version
    Move-Item -LiteralPath $staging -Destination $Folder
}

if ($MyInvocation.InvocationName -ne '.') { Invoke-ImdSetup }
