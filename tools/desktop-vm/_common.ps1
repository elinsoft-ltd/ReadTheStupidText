# Shared by New-TestVm.ps1, Reset-TestVm.ps1 and Invoke-DesktopTest.ps1 (dot-source it).
# Slice 163: docs/plan/slices/163-desktop-tests-in-hyperv-vm.md

# Slice 713. Not there in the admin-only copy that Register-ElevatedRunner.ps1 makes: an elevated refresh runs no script a session can edit, so it does not ask the PC lock.
$script:HasPcLock = Test-Path (Join-Path $PSScriptRoot '..\pc-lock-check.ps1')
if ($script:HasPcLock) { . (Join-Path $PSScriptRoot '..\pc-lock-check.ps1') }
$script:DefaultVmRoot = 'D:\ReadTheStupidText-worktrees\_desktop-vm'
$script:VmName = 'rtst-desktop-test'
$script:CheckpointName = 'clean'
$script:VmUser = 'Administrator'
$script:SecretsFile = 'D:\secrets\readthestupidtext\secrets.env'
$script:SecretKey = 'DESKTOP_VM_PASSWORD'
$script:GuestWorkDir = 'C:\desktop-test'
$script:SessionTimeoutSec = 600
# The guest clock can lag the host by up to the evaluation period after a restore; start the certificate that far back.
$script:CertBackdateDays = 90
$script:LockName = 'Global\rtst-desktop-test-vm'
$script:LicenseWarnDays = 14
# A wait with no sign of progress for this long is a stuck screen nobody can answer: screenshot and throw (see Step-StallWatch).
$script:StallMin = 10
$script:ActiveVmRoot = $script:DefaultVmRoot
$script:ScreenshotWidth = 1024
$script:ScreenshotHeight = 768
$script:ScreenshotCimClass = 'Msvm_VirtualSystemManagementService'
$script:VirtualizationNamespace = 'root\virtualization\v2'
$script:VhdProgressBucketBytes = 16MB
# A guest using more CPU than this (percent, from Hyper-V) is working even if the disk is not growing (offline servicing, "Working on updates").
$script:BusyCpuPercent = 5
# Slice 673 item 5: the VM's static memory (New-VmShell) and the extra the host keeps free beyond it when a refresh or build checks for room before starting the VM.
$script:VmMemoryBytes = 6GB
$script:StartHeadroomMB = 512
$script:TopMemoryUserCount = 3
# Slice 673 item 6 (c): the VM's own files (VHDX, checkpoints, VM config) live here, not under <VmRoot>\vm (the owner moved the VM to C: on 2026-12-18 because D: ran full).
# -VmRoot keeps screens, media, crash-evidence and sign.
$script:DefaultVmStorageDir = 'C:\RtstDesktopVm\vm'
# Slice 673 item 6 (a): free room a run needs on the VM disk's drive before its first planned VM start.
# Refresh: on 2026-12-18 the update child disk reached 22.2 GB with the last update unfinished and drive D: ran full, so 30 GB.
$script:RefreshDiskNeedBytes = 30GB
# Full build: a fresh build wrote a 25 GB VHDX (read after the 2026-10-28 build), plus 5 GB for the guest's growth while it checks out (the same margin as $ShrinkRoomExtraBytes), so 30 GB.
$script:BuildDiskNeedBytes = 30GB

# Pure (tested by test-refresh-disk.ps1): $null when the drive has room, else one plain line naming the drive, the needed and the free GB.
function Get-StartDiskProblem {
    param([string] $Drive, [long] $NeedBytes, [long] $FreeBytes)
    if ($FreeBytes -ge $NeedBytes) { return $null }
    $need = ($NeedBytes / 1GB).ToString('0.0', [cultureinfo]::InvariantCulture)
    $free = ($FreeBytes / 1GB).ToString('0.0', [cultureinfo]::InvariantCulture)
    return "Not enough free disk space for the VM '$($script:VmName)': drive $Drive needs $need GB, only $free GB free. Free some space on drive $Drive and run it again; the VM was not started and nothing was changed."
}

# Pure (tested by test-refresh-disk.ps1): $null unless Hyper-V paused the VM for a critical error (PausedCritical: its disk is full), else one plain line.
# Plain 'Paused' is not listed: nothing here pauses the VM on purpose, but Wake-VmForShutdown resumes a Paused one, so a wait must not throw on it.
function Get-PausedVmProblem {
    param([string] $State, [string] $Drive, [long] $FreeBytes)
    if ($State -ne 'PausedCritical') { return $null }
    $free = ($FreeBytes / 1GB).ToString('0.0', [cultureinfo]::InvariantCulture)
    return "Hyper-V paused the VM '$($script:VmName)' (state PausedCritical: its disk is full): drive $Drive has $free GB free. Free space on drive $Drive and run it again."
}

# drive-letter paths only: a UNC path throws and a mounted-folder path reads the parent drive
function Get-FreeBytes([string] $path) { return [IO.DriveInfo]::new([IO.Path]::GetPathRoot($path)).AvailableFreeSpace }

# The drive root (like C:\) that holds the VM's disk, read from Hyper-V; $null when the VM has no disk.
function Get-VmDiskRoot {
    $path = (Get-VMHardDiskDrive -VMName $script:VmName -ErrorAction Stop | Select-Object -First 1).Path
    if (-not $path) { return $null }
    return [IO.Path]::GetPathRoot($path)
}

# Pure (tested by test-refresh-disk.ps1): the -VmStorageDir value the build uses, resolved once at the start.
# Empty = the default. Must be an absolute path with a drive letter and must not resolve to a drive root (C:/, C:\., C:\x\.. all refused).
function Resolve-VmStorageDir {
    param([string] $Value, [string] $Default)
    if (-not $Value) { $Value = $Default }
    if ($Value -notmatch '^[A-Za-z]:[\\/]') { throw "-VmStorageDir '$Value' is not an absolute path with a drive letter (like C:\RtstDesktopVm\vm)." }
    $full = [IO.Path]::GetFullPath($Value)
    $root = [IO.Path]::GetPathRoot($full)
    if ($full.TrimEnd('\') -eq $root.TrimEnd('\')) { throw "-VmStorageDir '$Value' is a drive root ($root): give a folder." }
    return $full.TrimEnd('\')
}

# Pure (tested by test-refresh-disk.ps1): the bytes deleting the old VM's own files gives back on the new disk's drive.
# -Files is a list of objects with Path and Length; only those on the same drive as -TargetRoot count; no files = 0.
function Get-ReclaimableBytes {
    param([object[]] $Files = @(), [string] $TargetRoot)
    $sum = [long]0
    foreach ($f in $Files) {
        if ([IO.Path]::GetPathRoot($f.Path) -ieq $TargetRoot) { $sum += [long]$f.Length }
    }
    return $sum
}

# The old VM's own disk files as Hyper-V reports them (its disks and each checkpoint's disks, with every parent): full paths, nothing else.
function Get-OldVmFiles {
    # Read once, before the old VM is touched; no other VM is ever read. Only files inside this VM's own folder with a name this script's builds make are listed.
    $folder = (Get-VM -Name $script:VmName -ErrorAction Stop).Path
    $info = Get-VmDiskChainInfo -VmName $script:VmName -Strict   # a variable, not @(...): the call returns one array object
    $all = @($info | ForEach-Object Path)
    $keep = @(Select-DeletableVmFiles -Paths $all -VmFolder $folder -VmName $script:VmName)
    $left = @($all | Where-Object { $keep -notcontains $_ })
    if ($left) { Write-Warning "Not deleting disk files outside the VM's own folder '$folder' or not named disk.vhdx / disk_*.avhdx: $($left -join '; ')" }
    return ,$keep
}

# Each disk file of a VM (its disks and each checkpoint's disks) with every parent up the chain: objects with Path and IsParent. -Strict throws when the VM's own disks cannot be read.
function Get-VmDiskChainInfo {
    param([string] $VmName, [switch] $Strict)
    $ea = if ($Strict) { 'Stop' } else { 'SilentlyContinue' }
    $paths = @(Get-VMHardDiskDrive -VMName $VmName -ErrorAction $ea | ForEach-Object Path)
    foreach ($snap in @(Get-VMSnapshot -VMName $VmName -ErrorAction SilentlyContinue)) {
        $paths += @(Get-VMHardDiskDrive -VMSnapshot $snap -ErrorAction SilentlyContinue | ForEach-Object Path)
    }
    $files = @()
    foreach ($p in $paths) {
        $isParent = $false
        while ($p -and @($files | Where-Object { $_.Path -ieq $p }).Count -eq 0) {
            $files += [pscustomobject]@{ Path = $p; IsParent = $isParent }
            $isParent = $true
            try { $p = (Get-VHD -Path $p -ErrorAction Stop).ParentPath } catch { $p = $null }   # no-fallback: a vanished or unreadable file ends this chain; what was listed is still deleted
        }
    }
    return ,$files
}

# Pure (tested by test-refresh-disk.ps1): the paths that may be deleted from the old VM's disk chain. A file qualifies only when BOTH hold:
# its full path lies inside the VM's own Hyper-V folder (case-insensitive, folder + separator as prefix; an empty folder or a drive root allows nothing), or, when the folder's leaf is the VM's name (the New-VM -Path layout), sits directly in that folder's parent (not a drive root),
# and its name is one this script's builds make: disk.vhdx or disk_<guid>.avhdx. A disk shared with another VM lives elsewhere or under another name, so it is kept without reading any other VM.
function Select-DeletableVmFiles {
    param([string[]] $Paths = @(), [string] $VmFolder, [string] $VmName)
    if (-not $VmFolder -or $VmFolder -notmatch '^[A-Za-z]:[\\/]') { return @() }
    $folder = [IO.Path]::GetFullPath($VmFolder)
    if ($folder.TrimEnd('\') -ieq [IO.Path]::GetPathRoot($folder).TrimEnd('\')) { return @() }
    $prefix = $folder.TrimEnd('\') + '\'
    # The layout New-VmShell makes: New-VM -Path X gives the VM the folder X\<VmName>, and the disk is X\disk.vhdx (a file directly in the parent).
    $parentPrefix = $null
    $parent = [IO.Path]::GetDirectoryName($folder.TrimEnd('\'))
    if ($VmName -and $parent -and [IO.Path]::GetFileName($folder.TrimEnd('\')) -ieq $VmName -and $parent.TrimEnd('\') -ine [IO.Path]::GetPathRoot($parent).TrimEnd('\')) { $parentPrefix = $parent.TrimEnd('\') + '\' }
    $keep = @()
    foreach ($p in $Paths) {
        if (-not $p -or $p -notmatch '^[A-Za-z]:[\\/]') { continue }
        $full = [IO.Path]::GetFullPath($p)
        $name = [IO.Path]::GetFileName($full)
        $inParent = $parentPrefix -and $full.StartsWith($parentPrefix, [StringComparison]::OrdinalIgnoreCase) -and $full.Length -eq $parentPrefix.Length + $name.Length
        if (-not $inParent -and -not $full.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) { continue }
        if ($name -ieq 'disk.vhdx' -or $name -imatch '^disk_.+\.avhdx$') { $keep += $p }
    }
    return $keep
}

# Deletes exactly the listed files, each by its full path, only if it still exists. Never a folder, never recursive.
# Tries every file; a locked one (a checkpoint merge may still hold it) is retried for $script:OldVmFileDeleteSeconds, then all leftovers are named in one throw.
$script:OldVmFileDeleteSeconds = 60
function Remove-OldVmFiles {
    param([string[]] $Files = @())
    $left = @($Files | Where-Object { $_ -and (Test-Path -LiteralPath $_ -PathType Leaf) })
    if ($left) { Write-Host "Deleting $($left.Count) old VM disk files (waits up to $($script:OldVmFileDeleteSeconds) s for a file still in use)" }
    $deadline = (Get-Date).AddSeconds($script:OldVmFileDeleteSeconds)
    $lastNote = [datetime]::MinValue
    while ($left) {
        $still = @()
        foreach ($f in $left) {
            try { Remove-Item -LiteralPath $f -Force -ErrorAction Stop }
            catch { if (Test-Path -LiteralPath $f -PathType Leaf) { $still += $f } }   # no-fallback: kept in the list, retried, then named in the throw below
        }
        $left = $still
        if ($left -and ((Get-Date) - $lastNote).TotalSeconds -ge 10) {
            $lastNote = Get-Date
            foreach ($f in $left) { Write-Host "Still waiting for '$f' to be released." }
        }
        if ($left -and (Get-Date) -lt $deadline) { Start-Sleep -Seconds 1 } elseif ($left) { break }
    }
    if ($left) { throw "these old VM disk files could not be deleted: $($left -join '; '); delete them and run again." }
}

# Fails (throws the plain line) before anything changes. -Root is the drive that will hold the VM's disk; -ReclaimBytes is room a deleted old VM gives back first.
function Assert-DiskRoomForVm {
    param([string] $Root, [long] $NeedBytes, [long] $ReclaimBytes = 0)
    $free = (Get-FreeBytes $Root) + $ReclaimBytes
    $problem = Get-StartDiskProblem -Drive $Root.TrimEnd('\') -NeedBytes $NeedBytes -FreeBytes $free
    if ($problem) { throw $problem }
    Write-Host ("Free-disk check ok: drive {0} needs {1:N1} GB, {2:N1} GB free." -f $Root.TrimEnd('\'), ($NeedBytes / 1GB), ($free / 1GB))
}

# Called on every poll of every wait (Step-StallWatch): a VM Hyper-V paused for a full disk never answers, so say so at once (screenshot, one plain line)
# instead of "guest not answering" until the stall limit. The caller's own failure handling (a refresh restores the old 'clean') is the one a stall takes.
function Assert-VmNotPaused {
    try { $state = (Get-VM -Name $script:VmName -ErrorAction Stop).State.ToString() } catch { return }   # no-fallback: an unreadable VM is the stall watch's job
    if ($state -ne 'PausedCritical') { return }
    $root = $null; $free = 0
    try { $root = Get-VmDiskRoot; $free = Get-FreeBytes $root } catch { Write-Warning "Could not read the VM disk's drive: $($_.Exception.Message)" }
    $drive = if ($root) { $root.TrimEnd('\') } else { '(unknown)' }
    $png = Save-VmScreenshot -Reason 'paused'
    throw ("$(Get-PausedVmProblem -State $state -Drive $drive -FreeBytes $free); screen: $png")
}

# Pure (tested by test-refresh-memory.ps1): $null when the host has room, else one plain line naming the needed and the free memory and the largest users.
function Get-StartMemoryProblem {
    param([int] $NeedMB, [int] $FreeMB, [object[]] $TopUsers = @())
    if ($FreeMB -ge $NeedMB) { return $null }
    $users = @($TopUsers | ForEach-Object { '{0} {1} {2} GB' -f $_.Count, $_.Name, ([double]$_.GB).ToString('0.0', [cultureinfo]::InvariantCulture) }) -join ', '
    $line = "Not enough free memory to start the VM '$($script:VmName)': needs $NeedMB MB, only $FreeMB MB free."
    if ($users) { $line += " Largest memory users: $users." }
    return "$line Close some of them and run it again; the VM was not started and nothing was changed."
}

# Process memory grouped by name, biggest first (impure: reads the host).
function Get-TopMemoryUsers {
    param([int] $Top = $script:TopMemoryUserCount)
    $groups = Get-Process -ErrorAction SilentlyContinue | Group-Object ProcessName | ForEach-Object {
        $sum = 0.0; foreach ($p in $_.Group) { $sum += $p.WorkingSet64 }
        [pscustomobject]@{ Name = $_.Name; Count = $_.Count; GB = [math]::Round($sum / 1GB, 1) }
    }
    return @($groups | Sort-Object GB -Descending | Select-Object -First $Top)
}

# The memory a VM of this size needs from the host: its startup memory plus the headroom.
function Get-StartMemoryNeedMB {
    param([long] $Bytes)
    return [int]($Bytes / 1MB) + $script:StartHeadroomMB
}

# The existing VM's configured startup memory (what a restart of that VM takes), else the build's size.
function Get-VmStartupBytes {
    try { return [long](Get-VMMemory -VMName $script:VmName -ErrorAction Stop).Startup } catch { return [long]$script:VmMemoryBytes }
}

# Fails (throws the plain line) before anything changes. -Bytes is the size of the VM about to be started. A VM that holds memory already: skipped with a log line.
function Assert-HostMemoryForVm {
    param([long] $Bytes)
    if (Test-VmHoldsMemory) { Write-Host "Free-memory check skipped: '$($script:VmName)' is not Off or Saved (it holds its memory, or is about to be deleted)."; return }
    $problem = Get-HostMemoryProblemForVm -Bytes $Bytes
    if ($problem) { throw $problem }
    Write-Host "Free-memory check ok: needs $($script:LastMemoryNeedMB) MB, $($script:LastMemoryFreeMB) MB free."
}

# True unless the VM is Off or Saved (Running, Paused, PausedCritical, Starting, Stopping ... all hold their memory). A missing or unreadable VM does not.
function Test-VmHoldsMemory {
    try { return ((Get-VM -Name $script:VmName -ErrorAction Stop).State.ToString() -notin 'Off', 'Saved') } catch { return $false }
}

# Non-throwing (Slice 673 item 5): $null when the VM holds memory, else the same line Get-StartMemoryProblem gives for a VM of -Bytes.
# Asked only where a run makes its own first, planned VM start (the refresh, the full build, the shrink); never on a recovery path.
function Get-HostMemoryProblemForVm {
    param([long] $Bytes)
    if (Test-VmHoldsMemory) { return $null }
    $script:LastMemoryNeedMB = Get-StartMemoryNeedMB -Bytes $Bytes
    $script:LastMemoryFreeMB = [int]((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory / 1KB)   # FreePhysicalMemory is in KB
    return Get-StartMemoryProblem -NeedMB $script:LastMemoryNeedMB -FreeMB $script:LastMemoryFreeMB -TopUsers (Get-TopMemoryUsers)
}

function Get-VmCredential {
    $password = $env:RTST_VM_PASSWORD
    if (-not $password) {
        if (-not (Test-Path $script:SecretsFile)) { throw "Password not found: set RTST_VM_PASSWORD or restore $script:SecretsFile (manage-secrets skill)." }
        $line = Select-String -Path $script:SecretsFile -Pattern "^$($script:SecretKey)=(.+)$" | Select-Object -First 1
        if (-not $line) { throw "$($script:SecretKey) is not in $script:SecretsFile." }
        $password = $line.Matches[0].Groups[1].Value.Trim()
    }
    $secure = ConvertTo-SecureString $password -AsPlainText -Force
    return New-Object System.Management.Automation.PSCredential($script:VmUser, $secure)
}

function Get-VmPassword {
    $cred = Get-VmCredential
    return $cred.GetNetworkCredential().Password
}

function Get-VmThumbnail {
    # Asks the host (no guest session needed) for the VM's screen as raw RGB565 bytes.
    $cs = Get-CimInstance -Namespace $script:VirtualizationNamespace -ClassName Msvm_ComputerSystem -Filter "ElementName='$($script:VmName)'"
    $svc = Get-CimInstance -Namespace $script:VirtualizationNamespace -ClassName $script:ScreenshotCimClass
    $out = Invoke-CimMethod -InputObject $svc -MethodName GetVirtualSystemThumbnailImage -Arguments @{
        TargetSystem = $cs; WidthPixels = [uint16]$script:ScreenshotWidth; HeightPixels = [uint16]$script:ScreenshotHeight }
    $pixelBytes = $script:ScreenshotWidth * $script:ScreenshotHeight * 2
    if (-not $out.ImageData -or $out.ImageData.Length -lt $pixelBytes) { throw 'No screen image returned (is the VM running?).' }
    # The data carries a short header (4 bytes seen) before the pixels; the pixels are the last width*height*2 bytes.
    return [byte[]]$out.ImageData[($out.ImageData.Length - $pixelBytes)..($out.ImageData.Length - 1)]
}

function ConvertTo-Png {
    param([byte[]] $Rgb565, [string] $Path)
    Add-Type -AssemblyName System.Drawing
    $w = $script:ScreenshotWidth
    $h = $script:ScreenshotHeight
    $bmp = New-Object System.Drawing.Bitmap($w, $h, [System.Drawing.Imaging.PixelFormat]::Format16bppRgb565)
    try {
        $rect = New-Object System.Drawing.Rectangle(0, 0, $w, $h)
        $bits = $bmp.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::WriteOnly, $bmp.PixelFormat)
        for ($y = 0; $y -lt $h; $y++) { [Runtime.InteropServices.Marshal]::Copy($Rgb565, $y * $w * 2, [IntPtr]($bits.Scan0.ToInt64() + $y * $bits.Stride), $w * 2) }
        $bmp.UnlockBits($bits)
        $bmp.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png)
    } finally { $bmp.Dispose() }
}

function Save-VmScreenshot {
    # Saves the VM screen as <VmRoot>\screens\<time>-<reason>.png and returns the path; $null (with a warning) when it cannot.
    param([string] $Reason = 'screen')
    try {
        $dir = Join-Path $script:ActiveVmRoot 'screens'
        New-Item -ItemType Directory -Force -Path $dir | Out-Null
        $safe = $Reason -replace '[^A-Za-z0-9_-]', '-'
        $path = Join-Path $dir ("{0}-{1}.png" -f (Get-Date -Format 'yyyyMMdd-HHmmss'), $safe)
        ConvertTo-Png -Rgb565 (Get-VmThumbnail) -Path $path
        return $path
    } catch {
        Write-Warning "Could not save a screenshot: $($_.Exception.Message)"
        return $null
    }
}

function Get-ScreenText {
    # The screenshot path for a message, or a plain note when none could be saved.
    param([string] $Path)
    if ($Path) { return $Path }
    return '(screenshot unavailable)'
}

function Get-VmProgressToken {
    # Something that changes while the VM is working: power state, heartbeat, and the disk growing (an installing Windows writes to it).
    try {
        $vm = Get-VM -Name $script:VmName -ErrorAction Stop
        $disk = (Get-VMHardDiskDrive -VMName $script:VmName | Select-Object -First 1).Path
        $bucket = [long]((Get-Item $disk).Length / $script:VhdProgressBucketBytes)
        return "$($vm.State)|$($vm.Heartbeat)|$bucket"
    } catch { return 'unknown' }
}

function Test-VmBusy {
    try { return ((Get-VM -Name $script:VmName -ErrorAction Stop).CPUUsage -ge $script:BusyCpuPercent) } catch { return $false }
}

function New-StallWatch {
    # $LimitMin 0 means the shared $script:StallMin; reboot waits pass a longer limit.
    param([Parameter(Mandatory)] [string] $What, [int] $LimitMin = 0)
    $limit = if ($LimitMin -gt 0) { $LimitMin } else { $script:StallMin }
    return [pscustomobject]@{ What = $What; Token = $null; Since = Get-Date; LimitMin = $limit }
}

function Step-StallWatch {
    # Call on every poll with a token that changes when anything moves. No change for StallMin minutes: screenshot and throw.
    param([Parameter(Mandatory)] $Watch, [string] $Token = '')
    Assert-VmNotPaused   # Slice 673 item 6 (b): every wait passes here on each poll
    $full = "$(Get-VmProgressToken)|$Token"
    if ($full -ne $Watch.Token) { $Watch.Token = $full; $Watch.Since = Get-Date; return }
    if (Test-VmBusy) { $Watch.Since = Get-Date; return }
    if (((Get-Date) - $Watch.Since).TotalMinutes -lt $Watch.LimitMin) { return }
    $png = Save-VmScreenshot -Reason 'stalled'
    throw "stalled: $($Watch.What) (no progress for $($Watch.LimitMin) min); screen: $png"
}

function New-VmSession {
    # Opens a PowerShell Direct session, retrying until the guest is up (heartbeat, logon and WinRM-less channel).
    param([Parameter(Mandatory)] [pscredential] $Credential, [int] $TimeoutSec = $script:SessionTimeoutSec)
    $deadline = (Get-Date).AddSeconds($TimeoutSec)
    $lastError = $null
    $started = Get-Date
    $nextNote = $started.AddSeconds(30)
    $watch = New-StallWatch -What 'a PowerShell Direct session to the VM'
    while ((Get-Date) -lt $deadline) {
        try {
            return New-PSSession -VMName $script:VmName -Credential $Credential -ErrorAction Stop
        } catch {
            $lastError = $_.Exception.Message
            if ((Get-Date) -ge $nextNote) {
                Write-Host ("  waiting for the VM to accept a session, {0:N0} s" -f ((Get-Date) - $started).TotalSeconds)
                $nextNote = (Get-Date).AddSeconds(30)
            }
            Step-StallWatch -Watch $watch
            Start-Sleep -Seconds 5
        }
    }
    $png = Save-VmScreenshot -Reason 'no-session'
    throw "No PowerShell Direct session to $($script:VmName) within $TimeoutSec s. Last error: $lastError; screen: $png"
}

function Restore-CleanCheckpoint {
    param([switch] $Start, [switch] $Quiet)
    $vm = Get-VM -Name $script:VmName -ErrorAction Stop
    if ($vm.State -notin 'Off', 'Saved') { Stop-VM -Name $script:VmName -TurnOff -Force }
    $snap = Get-VMCheckpoint -VMName $script:VmName -Name $script:CheckpointName -ErrorAction SilentlyContinue
    if (-not $snap) { throw "Checkpoint '$($script:CheckpointName)' not found. If a refresh was interrupted, run New-TestVm.ps1 -UpdateOnly: it repairs the checkpoint names. Otherwise rebuild with New-TestVm.ps1 -Force." }
    Restore-VMCheckpoint -VMCheckpoint $snap -Confirm:$false
    if ($Start) { Start-VM -Name $script:VmName | Out-Null }
    if (-not $Quiet) { Write-Host "VM restored to checkpoint '$($script:CheckpointName)'." }
}

function Get-ProcessorProblem {
    # Slice 764 item 5: pure. The processor count can only be changed while the VM is off; Set-VmProcessorCount drops a restored saved state first, so anything but Off here stops the run with a plain message before it starts.
    param([string] $State, [int] $Count)
    if ($Count -lt 1) { return "-Processors $Count is not a processor count (1 or more)." }
    if ($State -ne 'Off') { return "the VM is '$State' after the restore of '$($script:CheckpointName)', not Off, so its processor count cannot be changed. Run without -Processors."; }
    return $null
}

function Set-VmProcessorCount {
    # Slice 764 item 5: sets the restored VM's processor count while it is off, then starts it. The checkpoint itself is never changed; the restore at the end of a run puts the count back.
    # 'clean' is a saved state (taken with the VM running) and a saved state keeps its count, so the VM's own copy of it is dropped first: the guest then boots cold and signs in by itself (Wait-GuestDesktop waits for that).
    param([Parameter(Mandatory)] [int] $Count)
    if ("$((Get-VM -Name $script:VmName -ErrorAction Stop).State)" -eq 'Saved') { Remove-VMSavedState -VMName $script:VmName -Confirm:$false }
    $problem = Get-ProcessorProblem -State "$((Get-VM -Name $script:VmName -ErrorAction Stop).State)" -Count $Count
    if ($problem) { throw "Cannot set $Count processors: $problem" }
    Set-VMProcessor -VMName $script:VmName -Count $Count
    Write-Host "VM processors set to $Count for this run (the restore of '$($script:CheckpointName)' at the end puts the count back)."
    Start-VM -Name $script:VmName | Out-Null
}

function Wait-GuestDesktop {
    # Slice 764 item 5: after a cold boot a PowerShell Direct session opens before the user is signed in; the checks and the package install need the desktop.
    param([Parameter(Mandatory)] $Session, [int] $TimeoutSec = 180)
    Write-Host "Waiting up to $TimeoutSec s for the VM desktop (the shell and the start menu host)..."
    $deadline = (Get-Date).AddSeconds($TimeoutSec)
    while ((Get-Date) -lt $deadline) {
        Assert-VmNotPaused   # Slice 673 item 6 (b): a paused VM stops the wait with its cause
        $up = Invoke-Command -Session $Session -ScriptBlock { [bool](Get-Process explorer -ErrorAction SilentlyContinue) -and [bool](Get-Process StartMenuExperienceHost -ErrorAction SilentlyContinue) }
        if ($up) { return }
        Start-Sleep -Seconds 3
    }
    throw "The VM desktop did not come up within $TimeoutSec s of a cold boot; screen: $(Get-ScreenText (Save-VmScreenshot -Reason 'cold-boot-desktop'))"
}

function Test-CheckCold {
    # Slice 764 item 5: a check whose first lines carry `# cold-start` measures the first start after the guest booted, so the harness runs it FIRST, before the app's first check
    # (dino-onboarding-keys starts the app, which would turn the cold start warm); it works on the app's first-run page.
    param([Parameter(Mandatory)] [string] $Path)
    foreach ($line in (Get-Content $Path -TotalCount 12)) { if ($line -match '^#\s*cold-start\s*$') { return $true } }
    return $false
}

function Test-CheckRestart {
    # Slice 777 part B: a check whose first lines carry `# restart-before` needs Windows restarted after the check before it; the installed app and its data stay.
    param([Parameter(Mandatory)] [string] $Path)
    foreach ($line in (Get-Content $Path -TotalCount 12)) { if ($line -match '^#\s*restart-before\s*$') { return $true } }
    return $false
}

function Get-GuestBootTicks {
    param([Parameter(Mandatory)] $Session)
    return (Invoke-Command -Session $Session -ErrorAction Stop -ScriptBlock { (Get-CimInstance Win32_OperatingSystem).LastBootUpTime.Ticks })
}

function Restart-Guest {
    # Restarts Windows from inside the guest (Restart-VM pulls the plug and can lose data) and returns a session of the new boot, once its desktop is up. Nothing is restored: the app stays installed.
    param([Parameter(Mandatory)] $Session, [Parameter(Mandatory)] [pscredential] $Credential, [int] $TimeoutSec = 180)
    $before = Get-GuestBootTicks -Session $Session
    Write-Host 'Restarting Windows in the VM...'
    try { Invoke-Command -Session $Session -ScriptBlock { shutdown.exe /r /f /t 0 } } catch { Write-Host "the session broke off as Windows went down ($($_.Exception.Message))" }
    Remove-PSSession $Session -ErrorAction SilentlyContinue
    $deadline = (Get-Date).AddSeconds($TimeoutSec)
    while ((Get-Date) -lt $deadline) {
        $next = New-VmSession -Credential $Credential -TimeoutSec ([math]::Max(10, [int]($deadline - (Get-Date)).TotalSeconds))
        $boot = try { Get-GuestBootTicks -Session $next } catch { $before }   # a session of the boot that is going down breaks: not the new one yet
        if (($boot - $before) -gt [TimeSpan]::FromSeconds(5).Ticks) { Wait-GuestDesktop -Session $next; return $next }
        Remove-PSSession $next -ErrorAction SilentlyContinue
        Start-Sleep -Seconds 2
    }
    throw "The VM did not restart within $TimeoutSec s; screen: $(Get-ScreenText (Save-VmScreenshot -Reason 'guest-restart'))"
}

function Invoke-InteractiveScript {
    # Runs a script file already inside the guest in the signed-in user's desktop session (UIA, tray and hotkeys need it;
    # a PowerShell Direct session is a separate non-interactive logon). Returns the parsed result file.
    param(
        [Parameter(Mandatory)] $Session,
        [Parameter(Mandatory)] [string] $GuestScript,
        [string[]] $ScriptArgs = @(),
        [int] $TimeoutSec = 240
    )
    $result = "$($script:GuestWorkDir)\results\$([IO.Path]::GetFileNameWithoutExtension($GuestScript)).json"
    $user = $script:VmUser
    return Invoke-Command -Session $Session -ArgumentList $GuestScript, $result, $ScriptArgs, $user, $TimeoutSec -ScriptBlock {
        param($script, $resultFile, $scriptArgs, $user, $timeout)
        $ErrorActionPreference = 'Stop'
        New-Item -ItemType Directory -Force -Path (Split-Path $resultFile) | Out-Null
        Remove-Item $resultFile -ErrorAction SilentlyContinue
        $argText = ($scriptArgs | ForEach-Object { "'$_'" }) -join ' '
        $cmd = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -Command `"& '$script' -ResultFile '$resultFile' $argText`""
        $action = New-ScheduledTaskAction -Execute 'powershell.exe' -Argument $cmd
        $principal = New-ScheduledTaskPrincipal -UserId "$env:COMPUTERNAME\$user" -LogonType Interactive -RunLevel Highest
        $settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit (New-TimeSpan -Seconds ($timeout + 30))
        $name = 'rtst-check'
        Unregister-ScheduledTask -TaskName $name -Confirm:$false -ErrorAction SilentlyContinue
        Register-ScheduledTask -TaskName $name -Action $action -Principal $principal -Settings $settings | Out-Null
        Start-ScheduledTask -TaskName $name
        $deadline = (Get-Date).AddSeconds($timeout)
        while ((Get-Date) -lt $deadline -and -not (Test-Path $resultFile)) { Start-Sleep -Milliseconds 500 }
        $lastResult = (Get-ScheduledTaskInfo -TaskName $name -ErrorAction SilentlyContinue).LastTaskResult
        Stop-ScheduledTask -TaskName $name -ErrorAction SilentlyContinue
        Unregister-ScheduledTask -TaskName $name -Confirm:$false -ErrorAction SilentlyContinue
        if (-not (Test-Path $resultFile)) { return [pscustomobject]@{ pass = $false; noResult = $true; message = "no result within $timeout s (script crashed or hung; its task was stopped; LastTaskResult=$lastResult)" } }
        return Get-Content $resultFile -Raw | ConvertFrom-Json
    }
}

function Get-SignTool {
    $roots = @("${env:ProgramFiles(x86)}\Windows Kits\10\bin", "$env:USERPROFILE\.nuget\packages\microsoft.windows.sdk.buildtools", $env:NUGET_PACKAGES, "$env:NUGET_PACKAGES\microsoft.windows.sdk.buildtools") | Where-Object { $_ -and (Test-Path $_) }
    $tool = $roots | ForEach-Object { Get-ChildItem $_ -Recurse -Filter signtool.exe -ErrorAction SilentlyContinue } |
        Where-Object { $_.FullName -match '\\x64\\' } | Sort-Object FullName -Descending | Select-Object -First 1
    if (-not $tool) { throw 'signtool.exe not found (Windows SDK or the Microsoft.Windows.SDK.BuildTools NuGet package).' }
    return $tool.FullName
}

function Get-MsixPublisher {
    param([string] $Msix)
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = [IO.Compression.ZipFile]::OpenRead($Msix)
    try {
        $entry = $zip.GetEntry('AppxManifest.xml')
        $reader = New-Object IO.StreamReader($entry.Open())
        try { $xml = [xml]$reader.ReadToEnd() } finally { $reader.Dispose() }
        return $xml.Package.Identity.Publisher
    } finally { $zip.Dispose() }
}

function New-SignedCopy {
    # The CI MSIX is unsigned and the Store publisher is not in the "unsigned namespace", so Add-AppxPackage -AllowUnsigned
    # refuses it. Sign a COPY with a throw-away certificate whose subject is the manifest publisher; the public part is
    # trusted inside the VM only. The certificate and its private key are deleted from the host in the same call.
    param([Parameter(Mandatory)] [string] $Msix, [Parameter(Mandatory)] [string] $WorkDir)
    New-Item -ItemType Directory -Force -Path $WorkDir | Out-Null
    $signed = Join-Path $WorkDir 'app.msix'
    $cerPath = Join-Path $WorkDir 'signer.cer'
    Copy-Item $Msix $signed -Force
    $cert = New-SelfSignedCertificate -Type Custom -Subject (Get-MsixPublisher $Msix) -KeyUsage DigitalSignature -FriendlyName 'rtst-desktop-test (throw-away)' `
        -CertStoreLocation Cert:\CurrentUser\My -NotBefore (Get-Date).AddDays(-$script:CertBackdateDays) -NotAfter (Get-Date).AddDays(2) -TextExtension @('2.5.29.37={text}1.3.6.1.5.5.7.3.3', '2.5.29.19={text}')
    try {
        Export-Certificate -Cert $cert -FilePath $cerPath | Out-Null
        & (Get-SignTool) sign /fd SHA256 /sha1 $cert.Thumbprint $signed | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "signtool failed ($LASTEXITCODE)." }
    } finally {
        Remove-Item "Cert:\CurrentUser\My\$($cert.Thumbprint)" -DeleteKey -Force -ErrorAction SilentlyContinue
    }
    return [pscustomobject]@{ Msix = $signed; Cer = $cerPath }
}

function Enter-VmLock {
    # One run at a time per host: the VM, its guest folder and its scheduled task are shared by every session.
    $script:VmLock = New-Object System.Threading.Mutex($false, $script:LockName)
    $started = Get-Date
    while ($true) {
        if ($script:HasPcLock) { Wait-PcLockFree 'the test VM' }   # asked before every try: the PC lock may have been taken during the wait
        try { $got = $script:VmLock.WaitOne(5000) } catch [System.Threading.AbandonedMutexException] { $got = $true }
        if ($got) { if ($script:HasPcLock) { Add-PcLockInside 'vm' }; return }
        Write-Host ("  VM busy (another desktop test or build holds it), waiting {0:N0} s... (Ctrl+C to give up)" -f ((Get-Date) - $started).TotalSeconds)
    }
}

function Exit-VmLock {
    if ($script:VmLock) { try { $script:VmLock.ReleaseMutex() } catch { } $script:VmLock.Dispose(); $script:VmLock = $null }
    if ($script:HasPcLock) { Remove-PcLockInside 'vm' }
}

function Get-GuestLicense {
    # The Windows evaluation licence as the guest sees it (Slice 175): Days = whole days left (null when none is counting), State = a one-word summary.
    # SoftwareLicensingProduct.LicenseStatus: 1 licensed, 5 notification (an evaluation that never started, or ran out).
    param([Parameter(Mandatory)] $Session)
    try {
        return Invoke-Command -Session $Session -ErrorAction Stop -ScriptBlock {
        $product = Get-CimInstance SoftwareLicensingProduct -Filter "PartialProductKey IS NOT NULL AND ApplicationId='55c92734-d682-4d71-983e-d6ec3f16059f'" | Select-Object -First 1
        if (-not $product) { return [pscustomobject]@{ Status = $null; Days = $null; State = 'unknown' } }
        $days = if ($product -and $product.LicenseStatus -eq 1 -and $product.GracePeriodRemaining -gt 0) { [int][Math]::Floor($product.GracePeriodRemaining / 1440) } else { $null }
        $state = switch ($product.LicenseStatus) { 1 { if ($product.GracePeriodRemaining -eq 0) { 'licensed (no expiry)' } else { 'licensed' } } 5 { 'expired or never started (notification mode)' } default { "status $($product.LicenseStatus)" } }
        [pscustomobject]@{ Status = [int]$product.LicenseStatus; Days = $days; State = $state }
        }
    }
    catch {
        return [pscustomobject]@{ Status = $null; Days = $null; State = 'unknown' }
    }
}

function Write-LicenseNote {
    # Prints the remaining evaluation days, and a warning with the rebuild command under the limit or when the licence is not counting.
    param([Parameter(Mandatory)] $License, [int] $WarnDays = $script:LicenseWarnDays)
    $rebuild = 'tools\desktop-vm\New-TestVm.ps1 -Force'
    if ($License.State -eq 'unknown') { Write-Host 'VM licence: unknown (could not be read in the guest).'; return }
    if ($null -eq $License.Days -and $License.State -eq 'licensed (no expiry)') { Write-Host 'VM licence: licensed (no expiry).'; return }
    if ($null -eq $License.Days) { Write-Warning "VM licence: $($License.State). Short runs still work, but Windows shuts the VM down hourly once it has expired. Rebuild with $rebuild"; return }
    if ($License.Days -lt $WarnDays) { Write-Warning "VM licence: $($License.Days) day(s) left (warning under $WarnDays). Rebuild with $rebuild"; return }
    Write-Host "VM licence: $($License.Days) day(s) left."
}

function Invoke-FreshGuest {
    # Runs a script block in a brand-new session and closes it again; returns $null when the guest is not answering yet.
    # Never keep a session across a guest reboot: it goes Broken.
    param([Parameter(Mandatory)] [pscredential] $Credential, [Parameter(Mandatory)] [scriptblock] $Script)
    $session = $null
    try {
        $session = New-PSSession -VMName $script:VmName -Credential $Credential -ErrorAction Stop
        return Invoke-Command -Session $session -ScriptBlock $Script -ErrorAction Stop
    } catch {
        return $null
    } finally { if ($session) { Remove-PSSession $session -ErrorAction SilentlyContinue } }
}

# ---- Slice 207: preflight. A check may carry a header line `# needs: network, voice-pack`; the runner tests those in the guest before the check runs.
$script:PreflightExitCode = 3
$script:PreflightNoGo = 'VM PREFLIGHT NO-GO'
$script:NetworkProbeUrl = 'https://readthestupidtext.sirous.uk/'
$script:NetworkProbeSeconds = 10
$script:KnownNeeds = @('network', 'voice-pack')
# Pack ids from Application/Reading/PackConstants.cs (SupertonicPackId, StorytellerPackId). The Windows app keeps a pack at
# <package>\LocalCache\packs\<id> (Infrastructure/Reading/PackFolders.cs: ApplicationData.LocalCacheFolder + "packs").
$script:VoicePackIds = @{ rtst = 'supertonic-3' }  # Dino has no voice pack (Slice 663), so a Dino check never declares voice-pack
$script:PackSubfolder = 'LocalCache\packs'

function Get-CheckNeeds {
    # The needs a check script declares in its first lines (`# needs: network, voice-pack`); an unknown word throws, so a typo never skips a guard.
    param([Parameter(Mandatory)] [string] $Path)
    $needs = @()
    foreach ($line in (Get-Content $Path -TotalCount 12)) {
        if ($line -notmatch '^#\s*needs:\s*(.+?)\s*$') { continue }
        foreach ($word in ($Matches[1] -split '\s*,\s*')) {
            if ($script:KnownNeeds -cnotcontains $word) { throw "$Path declares the unknown need '$word' (known: $($script:KnownNeeds -join ', '))." }
            $needs += $word
        }
    }
    return @($needs | Select-Object -Unique)
}

function Get-CheckAfter {
    # Slice 269: the checks a check needs to have run before it, from a header line `# after: dino-launch, dino-open-book` in its first lines. `-Check <name>` runs them in that order
    # (after the app's first check) instead of the caller having to know the order; a name that is not a check file throws.
    # Slice 393 item 13: the chain is followed (dino-reorder -> dino-launch -> dino-onboarding -> dino-onboarding-keys), prerequisites first, so `-Check dino-reorder` finishes the first run before dino-launch looks for the shelf.
    param([Parameter(Mandatory)] [string] $Path, [Parameter(Mandatory)] [string] $ChecksDir, [string[]] $Visiting = @())
    $after = @()
    $Visiting += [IO.Path]::GetFileNameWithoutExtension($Path)
    foreach ($line in (Get-Content $Path -TotalCount 12)) {
        if ($line -notmatch '^#\s*after:\s*(.+?)\s*$') { continue }
        foreach ($name in ($Matches[1] -split '\s*,\s*')) {
            $file = Join-Path $ChecksDir "$name.ps1"
            if (-not (Test-Path $file)) { throw "$Path declares '# after: $name' but there is no such check file." }
            if ($Visiting -contains $name) { throw "$Path declares '# after: $name', which is a loop in the after chain ($($Visiting -join ' -> '))." }
            foreach ($prerequisite in @(Get-CheckAfter $file $ChecksDir $Visiting) + $name) {
                if ($after -notcontains $prerequisite) { $after += $prerequisite }   # first occurrence wins: a diamond (c needs a and b, both need c's prerequisite) lists each check once, prerequisites first
            }
        }
    }
    return @($after)
}

function Test-GuestNetwork {
    # Any HTTP answer from the site counts as network (even an error status); a timeout or DNS failure does not.
    param([Parameter(Mandatory)] $Session)
    return [bool](Invoke-Command -Session $Session -ArgumentList $script:NetworkProbeUrl, $script:NetworkProbeSeconds -ScriptBlock {
        param($url, $seconds)
        try { Invoke-WebRequest -Uri $url -UseBasicParsing -TimeoutSec $seconds | Out-Null; return $true }
        catch { return [bool]($_.Exception.Response) }
    })
}

function Test-GuestVoicePack {
    # True when an installed copy of the package has the pack complete by the app's own test: the manifest (pack.json) in LocalCache\packs\<id>
    # or in its version subfolder (WindowsVoicePackService.LoadInstalled). A half-extracted pack has none.
    param([Parameter(Mandatory)] $Session, [Parameter(Mandatory)] [string] $PackageName, [Parameter(Mandatory)] [string] $PackId)
    return [bool](Invoke-Command -Session $Session -ArgumentList $PackageName, $PackId, $script:PackSubfolder, $script:PackManifestFile -ScriptBlock {
        param($name, $pack, $sub, $manifest)
        $packages = @(Get-ChildItem (Join-Path $env:LOCALAPPDATA 'Packages') -Directory -Filter "${name}_*" -ErrorAction SilentlyContinue)
        foreach ($dir in $packages) {
            $folder = Join-Path $dir.FullName "$sub\$pack"
            if (-not (Test-Path $folder)) { continue }
            if (Test-Path (Join-Path $folder $manifest)) { return $true }
            if (Get-ChildItem $folder -Directory -ErrorAction SilentlyContinue | Where-Object { Test-Path (Join-Path $_.FullName $manifest) }) { return $true }
        }
        return $false
    })
}

function Get-PreflightMissing {
    # The needed items the guest lacks, as words for the NO-GO line (empty when all are there).
    param([Parameter(Mandatory)] $Session, [string[]] $Needs, [Parameter(Mandatory)] [string] $PackageName, [string] $PackId)
    $missing = @()
    if (($Needs -contains 'network') -and -not (Test-GuestNetwork -Session $Session)) { $missing += 'network' }
    if (($Needs -contains 'voice-pack') -and -not (Test-GuestVoicePack -Session $Session -PackageName $PackageName -PackId $PackId)) { $missing += "voice-pack ($PackId)" }
    return $missing
}

# ---- Slice 215: a voice pack copied into the offline guest (-WithPack). The VM has no internet by design and the clean checkpoint has no pack, so the app would show "Preparing the voice".
$script:PackManifestFile = 'pack.json'  # the manifest name PackConstants.ManifestFileName; tools\phone\common.ps1 has its own copy
$script:PackCatalogFile = 'src\Shared\Sirous.Reading.Application\Reading\PackConstants.cs'

function Get-PackCatalogUrl {
    # The pinned packs.json URL, read from PackConstants.CatalogUrl so a bump of the pinned release is followed here.
    $repo = Resolve-Path (Join-Path $PSScriptRoot '..\..')
    $text = Get-Content (Join-Path $repo $script:PackCatalogFile) -Raw
    $m = [regex]::Match($text, 'CatalogUrl\s*=\s*"(?<url>[^"]+)"')
    if (-not $m.Success) { throw "Could not find CatalogUrl in $($script:PackCatalogFile)." }
    return $m.Groups['url'].Value
}

function Get-HostPackZip {
    # The pack's zip from the packs release, downloaded once to <worktrees>\_builds\packs and checked against the catalog's sha256 every time.
    param([Parameter(Mandatory)] [string] $PackId)
    $catalog = Invoke-RestMethod -Uri (Get-PackCatalogUrl) -UseBasicParsing
    $pack = @($catalog | Where-Object { $_.id -eq $PackId }) | Select-Object -First 1
    if (-not $pack) { throw "-WithPack ${PackId}: the pinned packs.json lists no such pack." }
    $dir = Join-Path (Join-Path (Get-WorktreesRoot) '_builds') 'packs'
    $null = New-Item -ItemType Directory -Force $dir
    $zip = Join-Path $dir "$PackId-$($pack.version).zip"
    if (-not (Test-Path $zip) -or (Get-FileHash $zip -Algorithm SHA256).Hash -ne $pack.sha256.ToUpperInvariant()) {
        Write-Host "Downloading the $PackId pack ($([int]($pack.sizeBytes / 1MB)) MB) to $zip (once)..."
        # The progress bar makes Invoke-WebRequest many times slower on a zip this size (Windows PowerShell 5.1, pwsh before 7.4).
        $oldProgress = $ProgressPreference
        $ProgressPreference = 'SilentlyContinue'
        try { Invoke-WebRequest -Uri $pack.url -OutFile $zip -UseBasicParsing } finally { $ProgressPreference = $oldProgress }
        if ((Get-FileHash $zip -Algorithm SHA256).Hash -ne $pack.sha256.ToUpperInvariant()) { Remove-Item $zip -Force; throw "-WithPack ${PackId}: the downloaded zip does not match the catalog's sha256." }
    }
    return $zip
}

# Slice 259 item 4: what the guest knows about a dead app. Runs in the guest (Invoke-Command) or on the host in the self-test (test-crash-evidence.ps1).
# Writes into $out: events.txt (Application-log errors since $since that name the exe, or say there were none), wer\ (Windows Error Reporting reports of the exe
# since $since, copied), trace-tail-<file>.txt (last lines of LocalState\window-trace.log and every TempState\logs\*.log of the package).
$script:CrashEvidenceTailLines = 200
$script:CrashEvidenceTimeoutSeconds = 60  # each guest call of Copy-CrashEvidence; the step runs inside the VM lock
$script:CrashEvidenceBlock = {
    param([string] $out, [string] $exe, [string] $pkgName, [datetime] $since, [int] $tail)
    New-Item -ItemType Directory -Force -Path $out | Out-Null
    $events = @(Get-WinEvent -FilterHashtable @{ LogName = 'Application'; StartTime = $since; Level = 1, 2 } -ErrorAction SilentlyContinue |
        Where-Object { $_.Message -like "*$exe*" -or $_.ProviderName -eq 'Windows Error Reporting' })
    $text = if ($events.Count -eq 0) { "No Application-log errors naming $exe since $since." } else { ($events | ForEach-Object { "$($_.TimeCreated.ToString('o')) [$($_.ProviderName)] $($_.Message)`r`n" }) -join "`r`n" }
    Set-Content -Path (Join-Path $out 'events.txt') -Value $text -Encoding UTF8
    $werRoots = @((Join-Path $env:ProgramData 'Microsoft\Windows\WER\ReportArchive'), (Join-Path $env:ProgramData 'Microsoft\Windows\WER\ReportQueue'))
    $werOut = Join-Path $out 'wer'
    foreach ($root in $werRoots) {
        Get-ChildItem $root -Directory -ErrorAction SilentlyContinue | Where-Object { $_.Name -like "*$exe*" -and $_.LastWriteTime -ge $since } |
            ForEach-Object {
                # One folder per report (the archive and the queue can hold the same name: the later copy gets a suffix), so the layout does not depend on how many reports match.
                New-Item -ItemType Directory -Force -Path $werOut | Out-Null
                $target = Join-Path $werOut $_.Name
                if (Test-Path $target) { $target = Join-Path $werOut "$($_.Name)-$(Split-Path $root -Leaf)" }
                Copy-Item $_.FullName -Destination $target -Recurse -Force
            }
    }
    $pkgDir = Get-ChildItem (Join-Path $env:LOCALAPPDATA 'Packages') -Directory -Filter "${pkgName}_*" -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $pkgDir) { Set-Content -Path (Join-Path $out 'trace-tail-none.txt') -Value "No Packages\${pkgName}_* folder for this user." -Encoding UTF8; return }
    $logs = @(Get-Item (Join-Path $pkgDir.FullName 'LocalState\window-trace.log') -ErrorAction SilentlyContinue) + @(Get-ChildItem (Join-Path $pkgDir.FullName 'TempState\logs') -Filter *.log -ErrorAction SilentlyContinue)
    foreach ($log in $logs) { Get-Content $log.FullName -Tail $tail -ErrorAction SilentlyContinue | Set-Content -Path (Join-Path $out "trace-tail-$($log.Name).txt") -Encoding UTF8 }
}

function Copy-FromSessionBounded {
    # Copy-Item -FromSession on its own runspace (the live session object is passed, not a copy) so a hung guest ends in a timeout instead of holding the caller.
    param([Parameter(Mandatory)] $Session, [Parameter(Mandatory)] [string] $Path, [Parameter(Mandatory)] [string] $Destination, [Parameter(Mandatory)] [int] $TimeoutSeconds)
    $ps = [powershell]::Create()
    [void]$ps.AddScript({ param($s, $p, $d) Copy-Item -FromSession $s -Path $p -Destination $d -Recurse -Force -ErrorAction Stop }).AddArgument($Session).AddArgument($Path).AddArgument($Destination)
    $handle = $ps.BeginInvoke()
    if (-not $handle.AsyncWaitHandle.WaitOne($TimeoutSeconds * 1000)) {
        # Abandoned: the guest is not answering, the VM is restored next. Stop the copy and dispose its runspace if it stops in a few seconds, so it no longer holds the shared session;
        # a copy that will not stop is left to the restore (disposing it now would block on the dead guest).
        $stop = $ps.BeginStop($null, $null)
        if ($stop.AsyncWaitHandle.WaitOne(5000)) { $ps.Dispose() }
        throw "copying from the guest did not finish within $TimeoutSeconds s"
    }
    $failure = $null
    try { $ps.EndInvoke($handle) | Out-Null; if ($ps.HadErrors) { $failure = $ps.Streams.Error[0].Exception.Message } }
    catch { $failure = $_.Exception.Message }
    finally { $ps.Dispose() }
    if ($failure) { throw $failure }
}

function Copy-CrashEvidence {
    # Called when a check fails or the harness throws (the app may have died): copies the guest's evidence into a host folder before the VM is restored.
    param([Parameter(Mandatory)] $Session, [Parameter(Mandatory)] [string] $HostDir, [Parameter(Mandatory)] [string] $ExeName, [Parameter(Mandatory)] [string] $PackageName, [Parameter(Mandatory)] [datetime] $Since)
    $guestDir = "$($script:GuestWorkDir)\crash-evidence"
    try {
        # Runs inside the VM lock with a guest that may be dead or hung: both guest calls are bounded, so the lock and the reset to clean are always reached.
        if ($Session.State -ne 'Opened') { throw "the guest session is $($Session.State)" }
        $job = Invoke-Command -Session $Session -ScriptBlock $script:CrashEvidenceBlock -ArgumentList $guestDir, $ExeName, $PackageName, $Since, $script:CrashEvidenceTailLines -AsJob
        if (-not (Wait-Job $job -Timeout $script:CrashEvidenceTimeoutSeconds)) { Stop-Job $job; Remove-Job $job -Force; throw "the guest did not answer within $($script:CrashEvidenceTimeoutSeconds) s" }
        Receive-Job $job -ErrorAction Stop | Out-Null
        Remove-Job $job -Force
        New-Item -ItemType Directory -Force -Path $HostDir | Out-Null
        Copy-FromSessionBounded -Session $Session -Path "$guestDir\*" -Destination $HostDir -TimeoutSeconds $script:CrashEvidenceTimeoutSeconds
        Write-Host "CRASH EVIDENCE: copied the guest's event log errors, WER reports and app trace tail to $HostDir"
    } catch { Write-Warning "Crash evidence could not be collected: $($_.Exception.Message)" }
}

function Copy-PackToGuest {
    # Copies the zip into the guest and unpacks it as the unversioned pack layout (pack.json directly in LocalCache\packs\<id>, no `active` file),
    # which the app reads as installed (PackVersionFolders.Resolve). Run after the install, before the preflight.
    param([Parameter(Mandatory)] $Session, [Parameter(Mandatory)] [string] $PackageName, [Parameter(Mandatory)] [string] $PackId)
    $zip = Get-HostPackZip -PackId $PackId
    $guestZip = "$($script:GuestWorkDir)\pack-$PackId.zip"
    Write-Host "Copying the $PackId pack into the VM (it stays offline)..."
    Copy-Item -ToSession $Session -Path $zip -Destination $guestZip
    Invoke-Command -Session $Session -ArgumentList $PackageName, $PackId, $script:PackSubfolder, $script:PackManifestFile, $guestZip -ScriptBlock {
        param($name, $pack, $sub, $manifest, $zipPath)
        $pkgDir = Get-ChildItem (Join-Path $env:LOCALAPPDATA 'Packages') -Directory -Filter "${name}_*" -ErrorAction SilentlyContinue | Select-Object -First 1
        if (-not $pkgDir) { throw "no Packages\${name}_* folder in the guest: the package is not installed for this user" }
        $target = Join-Path $pkgDir.FullName "$sub\$pack"
        Remove-Item $target -Recurse -Force -ErrorAction SilentlyContinue
        $scratch = "$target.extracting"
        Remove-Item $scratch -Recurse -Force -ErrorAction SilentlyContinue
        Expand-Archive -Path $zipPath -DestinationPath $scratch -Force
        Remove-Item $zipPath -Force
        # Same rule as the app's installer (LocatePayload): one top-level folder holding the manifest, or a flat zip.
        $folders = @(Get-ChildItem $scratch -Directory)
        $payload = if ($folders.Count -eq 1 -and (Test-Path (Join-Path $folders[0].FullName $manifest))) { $folders[0].FullName } else { $scratch }
        if (-not (Test-Path (Join-Path $payload $manifest))) { Remove-Item $scratch -Recurse -Force; throw "the unpacked $pack has no $manifest at its top level or in its single top-level folder (the zip layout changed?)" }
        Move-Item $payload $target
        Remove-Item $scratch -Recurse -Force -ErrorAction SilentlyContinue
    }
}
