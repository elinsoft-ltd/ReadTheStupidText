<#
.SYNOPSIS
  Builds the headless Windows 11 test VM from scratch (Slice 163) and takes the 'clean' checkpoint.
.DESCRIPTION
  Downloads the current Windows 11 Enterprise evaluation ISO (90-day licence), builds an answer-file DVD, creates a
  Gen2 VM (4 vCPU, 6 GB, no network adapter, no window), installs unattended, signs the VM user in automatically and
  turns Developer Mode on. Then, with a network adapter attached for that one step, it activates the evaluation, installs
  every pending Windows update (rebooting as needed) and switches Windows Update off for good; the adapter is removed and
  the running desktop is checkpointed as 'clean' (so the image is current as of its build date and frozen afterwards).
  The ISO the script downloaded is deleted afterwards (-KeepIso keeps it). Needs Hyper-V Administrators, not elevation.
  A wait with no progress for -StallMin minutes saves a screenshot under <VmRoot>\screens and fails with its path.
  Rebuild with -Force when the evaluation expires (about every 90 days) or the VM is damaged.
  -UpdateOnly (about 15 minutes) is the monthly refresh instead of a rebuild: it restores the existing 'clean', lifts the
  Windows Update freeze for one run, installs the pending updates the same way, freezes it again, takes 'clean-new' and only
  then swaps it in for the old 'clean' (renames first, the slow merge last; any failure or Ctrl+C restores the old one, and it
  refuses to publish when the guest got no network or the update deadline passed). It downloads no ISO, deletes no VM and does
  not extend the evaluation; it cannot be combined with -Force, -IsoPath or -SkipUpdates.
  Slice 493: both modes also clean the Windows Update leftovers inside the guest (DISM component cleanup, download caches,
  logs, temp, hibernation file, trim) before the checkpoint, then shrink the disk file: the checkpoints are merged into
  disk.vhdx, Optimize-VHD compacts it and 'clean' is taken again (a copy of the disk is kept until that passes, so it needs
  the disk's size + 5 GB free on its drive, else only the shrink is skipped). The shrink needs an ELEVATED shell; -SkipCompact
  leaves the disk file alone (then no elevation is needed).
#>
[CmdletBinding()]
param(
    [string] $VmRoot = 'D:\ReadTheStupidText-worktrees\_desktop-vm',
    [string] $VmStorageDir = '',   # where a full build creates the VM's files; empty = $script:DefaultVmStorageDir (C:\RtstDesktopVm\vm, Slice 673 item 6)
    [string] $IsoPath,
    [switch] $Force,
    [int] $InstallTimeoutMin = 75,
    [int] $UpdateTimeoutMin = 120,
    [int] $StallMin = 10,
    [switch] $SkipUpdates,
    [switch] $KeepIso,
    [switch] $UpdateOnly,
    [switch] $SkipCompact
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\_common.ps1"
$script:StallMin = $StallMin
$script:ActiveVmRoot = $VmRoot
$VmStorageDir = Resolve-VmStorageDir -Value $VmStorageDir -Default $script:DefaultVmStorageDir   # once, before anything changes

$EvalCenterPage = 'https://www.microsoft.com/en-us/evalcenter/download-windows-11-enterprise'
$EvalIsoPattern = 'Windows 11 Enterprise ISO 64-bit \(en-US\)[^>]*href="(https://go\.microsoft\.com/fwlink/[^"]+)"'
$VhdSizeBytes = 64GB
$BootKeyCode = 0x58   # virtual-key X; see Send-BootKeys
$OnlineSwitchName = 'Default Switch'
$OnlineAdapterName = 'BuildOnly'
$NetworkWaitPolls = 24
$MaxUpdateRounds = 6
$UpdateRebootTimeoutMin = 90          # Slice 673: a December cumulative update finished at shutdown/boot ("Updates are underway") for over 32 min; 30 was too short
$GuestUpdateDir = 'C:\desktop-test\updates'
$GuestUpdateTask = 'rtst-wu-round'
$ActivationDeadlineSec = 180
$UpdateRebootStallMin = 25
$UpdateServices = 'wuauserv'          # must be Disabled in the read-back
$UpdateSoftServices = 'UsoSvc'        # can be protected and revived by WaaSMedic: only a warning
$DeadTaskPolls = 2
$BlindPollLimit = 4                   # Slice 661: polls in a row with no answer from the guest before it is treated as restarting by itself
$RebootBootMarginMin = 2              # Slice 661: a boot time must be this much newer than the round's start to count as a reboot (clock steps are not reboots)
$RebootedPollsNeeded = 2              # Slice 661: polls in a row that say "rebooted" before the round is ended (each re-reads the result file)
$ReadBackAttempts = 3
$ReadBackPauseSec = 20
$NewCheckpointName = 'clean-new'      # -UpdateOnly: the refreshed image, renamed to 'clean' only once it exists
$OldCheckpointName = 'clean-prev'     # -UpdateOnly: the old 'clean' during the swap (an interrupted swap is repaired by name)
$UpdateOnlyDesktopTimeoutMin = 15
$CleanupStepTimeoutMin = 40           # Slice 493: one guest cleanup step (DISM /ResetBase is the slow one)
$ShrinkRoomExtraBytes = 5GB            # Slice 493: free room the disk backup needs on top of the disk's own size
$ShrinkBackupSuffix = '.shrink-backup' # Slice 493: complete copy of the merged disk; its existence means a shrink was interrupted
$ShrinkAltFolder = 'shrink-backup'      # Slice 673 item 6d: the one other place for the backup, <VmRoot>\shrink-backup\ (same file names); made only when chosen, left empty afterwards
$ShrinkRestoreSuffix = '.restore-partial' # Slice 673 item 6d: a rollback across drives copies the backup to this name beside the disk, then renames it over the disk
$ShrinkMarkerSuffix = '.shrink-state'  # Slice 493: holds the shrink's current state (one of $ShrinkStates) from before the checkpoints merge until it ends; its existence means a shrink was interrupted
$ShrinkStates = 'started', 'merged', 'backup-made', 'optimized', 'clean-retaken', 'verified'   # the shrink state machine in order; 'rolled-back' (disk restored from the backup, 'clean' still to retake) sits beside it
$script:ShrinkOutcome = 'not run'     # what the final summary says about the shrink; the real state, never a guess
$MergeTimeoutMin = 60
$StrayPollLimit = 6                    # Wait-CheckpointMerge: polls (15 s each) with the same unmerged disk file and no merge running before it throws
$script:CleanupIncomplete = $false     # a guest cleanup step timed out: 'clean' is kept but reported as "clean (cleanup incomplete)"
$script:UpdateWarnings = @()           # -UpdateOnly: problems that did not stop the run, repeated in the final summary
$script:UpdateRounds = @()             # each update round's failures and installs (Slice 673 item 7b): a failure a later round installs is no problem at the end

# Runs in the guest as SYSTEM (one round): search, then download and install each update on its own so the status moves.
$GuestUpdateScript = @'
param([string] $StatusFile, [string] $ResultFile)
$ErrorActionPreference = 'Stop'
$CodesOk = 2, 3   # orcSucceeded, orcSucceededWithErrors

function Write-Status([string] $phase, [int] $done, [int] $total, [string] $title) {
    $rx = (Get-NetAdapterStatistics -ErrorAction SilentlyContinue | Measure-Object ReceivedBytes -Sum).Sum
    $cpu = [int](Get-Process TiWorker, TrustedInstaller, MoUsoCoreWorker -ErrorAction SilentlyContinue | Measure-Object CPU -Sum).Sum
    @{ phase = $phase; done = $done; total = $total; title = $title; rx = $rx; cpu = $cpu } | ConvertTo-Json | Set-Content $StatusFile
}

function Install-One($session, $update, [int] $index, [int] $total) {
    if ($update.InstallationBehavior.CanRequestUserInput) { throw 'skipped: the update may ask for user input' }
    if (-not $update.EulaAccepted) { $update.AcceptEula() }
    $coll = New-Object -ComObject Microsoft.Update.UpdateColl
    [void]$coll.Add($update)
    Write-Status 'downloading' $index $total $update.Title
    $downloader = $session.CreateUpdateDownloader()
    $downloader.Updates = $coll
    $d = $downloader.Download()
    if ($d.ResultCode -notin $CodesOk) { throw ('download failed, result code {0}, HRESULT 0x{1:X8}' -f $d.ResultCode, $d.HResult) }
    Write-Status 'installing' $index $total $update.Title
    $installer = $session.CreateUpdateInstaller()
    $installer.Updates = $coll
    $r = $installer.Install()
    if ($r.ResultCode -notin $CodesOk) { throw ('install failed, result code {0}, HRESULT 0x{1:X8}' -f $r.ResultCode, $r.HResult) }
    return @{ ok = $true; reboot = [bool]$r.RebootRequired }
}

# A search can fail right after the network comes up (DNS or NAT not ready, 0x80072EE7 / 0x80072EFD): retry before giving up.
function Search-Updates($session) {
    for ($attempt = 1; $true; $attempt++) {
        # The search result, not .Updates: returning a one-item COM collection unrolls it to a bare update with no Count.
        try { return $session.CreateUpdateSearcher().Search($SearchCriteria) }
        catch { if ($attempt -ge $SearchAttempts) { throw }; Start-Sleep -Seconds $SearchRetryPauseSec }
    }
}

# Software only: no drivers. Feature updates stay in on purpose (the image should carry the latest Windows).
$SearchCriteria = "IsInstalled=0 and IsHidden=0 and Type='Software'"
$SearchAttempts = 3; $SearchRetryPauseSec = 30
$found = 0; $installed = 0; $failed = 0; $reboot = $false; $failure = $null
$failures = New-Object System.Collections.Generic.List[string]
$outcomes = New-Object System.Collections.Generic.List[string]
try {
    $session = New-Object -ComObject Microsoft.Update.Session
    Write-Status 'searching' 0 0 ''
    $updates = (Search-Updates $session).Updates
    $found = $updates.Count
    for ($i = 0; $i -lt $found; $i++) {
        $update = $updates.Item($i)
        try { $one = Install-One $session $update ($i + 1) $found }
        catch { $one = @{ ok = $false; reboot = $false }; $failures.Add("$($update.Title): $($_.Exception.Message)") }
        if ($one.ok) { $installed++ } else { $failed++ }
        if ($one.reboot) { $reboot = $true }
        $outcomes.Add(('{0} {1}' -f $(if ($one.ok) { 'installed' } else { 'FAILED   ' }), $update.Title))
    }
} catch { $failure = $_.Exception.Message }
@{ found = $found; installed = $installed; failed = $failed; reboot = $reboot; error = $failure; failures = @($failures); outcomes = @($outcomes) } | ConvertTo-Json | Set-Content $ResultFile
'@

# Runs in the guest (admin session): returns the warnings for the steps that failed.
$GuestFreezeScript = @'
$ErrorActionPreference = 'Stop'
$warnings = New-Object System.Collections.Generic.List[string]
function Set-Reg([string] $path, [string] $name, [int] $value) {
    if (-not (Test-Path $path)) { New-Item -Path $path -Force | Out-Null }
    New-ItemProperty -Path $path -Name $name -Value $value -PropertyType DWord -Force | Out-Null
}
function Invoke-Step([string] $what, [scriptblock] $step) {
    try { & $step } catch { $warnings.Add("$what failed: $($_.Exception.Message)") }
}
$wu = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate'
Invoke-Step 'Windows Update policies' {
    Set-Reg $wu 'DoNotConnectToWindowsUpdateInternetLocations' 1
    Set-Reg $wu 'SetDisableUXWUAccess' 1
    Set-Reg $wu 'DisableOSUpgrade' 1
    Set-Reg "$wu\AU" 'NoAutoUpdate' 1
    Set-Reg "$wu\AU" 'AUOptions' 1
}
function Disable-UpdateService([string] $svc) {
    # Set-Service can be refused for a protected service: the Start value in the registry (4 = disabled) is the same switch.
    try { Set-Service -Name $svc -StartupType Disabled }
    catch { Set-ItemProperty -Path "HKLM:\SYSTEM\CurrentControlSet\Services\$svc" -Name Start -Value 4 -Type DWord }
    Stop-Service -Name $svc -Force -ErrorAction SilentlyContinue
}
foreach ($svc in 'wuauserv', 'UsoSvc') {   # keep in step with $UpdateServices and $UpdateSoftServices on the host
    Invoke-Step "disabling service $svc" { Disable-UpdateService $svc }
}
foreach ($path in '\Microsoft\Windows\UpdateOrchestrator\', '\Microsoft\Windows\WindowsUpdate\') {
    foreach ($task in (Get-ScheduledTask -TaskPath $path -ErrorAction SilentlyContinue)) {
        Invoke-Step "disabling task $($task.TaskPath)$($task.TaskName)" { Disable-ScheduledTask -TaskPath $task.TaskPath -TaskName $task.TaskName | Out-Null }
    }
}
Invoke-Step 'finish-setting-up screen' { Set-Reg 'HKCU:\Software\Microsoft\Windows\CurrentVersion\UserProfileEngagement' 'ScoobeSystemSettingEnabled' 0 }
Invoke-Step 'tips and suggestions' {
    $cdm = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager'
    foreach ($n in 'SubscribedContent-338389Enabled', 'SubscribedContent-310093Enabled', 'SubscribedContent-338393Enabled', 'SystemPaneSuggestionsEnabled', 'SoftLandingEnabled') { Set-Reg $cdm $n 0 }
    Set-Reg 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\CloudContent' 'DisableSoftLanding' 1
    Set-Reg 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\CloudContent' 'DisableWindowsConsumerFeatures' 1
}
$warnings
'@

function Get-EvalIso {
    param([string] $Dir)
    New-Item -ItemType Directory -Force -Path $Dir | Out-Null
    $existing = Get-ChildItem $Dir -Filter '*.iso' -ErrorAction SilentlyContinue | Where-Object Name -like 'win11-ent-eval*' | Select-Object -First 1
    if ($existing) { return $existing.FullName }
    Write-Host 'Looking up the current evaluation ISO link...'
    $page = (Invoke-WebRequest -Uri $EvalCenterPage -UseBasicParsing).Content
    if ($page -notmatch $EvalIsoPattern) { throw "Evaluation ISO link not found on $EvalCenterPage (page layout changed); pass -IsoPath." }
    $url = $Matches[1] -replace '&amp;', '&'
    $target = Join-Path $Dir 'win11-ent-eval-en-us.iso'
    $partial = "$target.part"
    Write-Host "Downloading $url (about 8 GB) to $partial; resumable, Ctrl+C to stop"
    & curl.exe -fL -# -C - -o $partial $url
    if ($LASTEXITCODE -ne 0) { throw "ISO download failed (curl $LASTEXITCODE); run again to resume." }
    Move-Item $partial $target
    return $target
}

function Write-AnswerStage {
    param([string] $Dir, [pscredential] $Credential)
    $xml = Get-Content "$PSScriptRoot\autounattend.template.xml" -Raw
    $pw = [System.Security.SecurityElement]::Escape($Credential.GetNetworkCredential().Password)
    $xml = $xml.Replace('@@USER@@', $Credential.UserName).Replace('@@PASSWORD@@', $pw)
    $stage = Join-Path $Dir 'answer-stage'
    Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue
    New-Item -ItemType Directory -Force -Path $stage | Out-Null
    [IO.File]::WriteAllText((Join-Path $stage 'autounattend.xml'), $xml, (New-Object Text.UTF8Encoding $false))
    return $stage
}

function Initialize-IsoWriter {
    if ('IsoStreamWriter' -as [type]) { return }
    Add-Type -TypeDefinition @'
using System; using System.IO; using System.Runtime.InteropServices; using System.Runtime.InteropServices.ComTypes;
public static class IsoStreamWriter {
  public static void Write(object comStream, string path) {
    IStream s = (IStream)comStream; STATSTG st; s.Stat(out st, 1);
    byte[] buf = new byte[1 << 20]; IntPtr read = Marshal.AllocHGlobal(4);
    using (FileStream fs = File.Create(path)) {
      long left = st.cbSize;
      while (left > 0) { int n = (int)Math.Min(buf.Length, left); s.Read(buf, n, read); int got = Marshal.ReadInt32(read); if (got == 0) break; fs.Write(buf, 0, got); left -= got; }
    }
    Marshal.FreeHGlobal(read);
  }
}
'@
}

function New-AnswerIso {
    # The answer file holds the VM password, so the staged copy is removed even when the build throws.
    param([string] $Dir, [string] $IsoFile, [pscredential] $Credential)
    $stage = Write-AnswerStage -Dir $Dir -Credential $Credential
    try {
        Initialize-IsoWriter
        $image = New-Object -ComObject IMAPI2FS.MsftFileSystemImage
        $image.FileSystemsToCreate = 3
        $image.VolumeName = 'ANSWER'
        $image.Root.AddTree($stage, $false)
        [IsoStreamWriter]::Write($image.CreateResultImage().ImageStream, $IsoFile)
    } finally { Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue }
}

# Runs in the guest (admin session) for -UpdateOnly: undoes the update switches of $GuestFreezeScript so one update run can work.
$GuestUnfreezeScript = @'
$ErrorActionPreference = 'Stop'
$wu = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate'
foreach ($name in 'DoNotConnectToWindowsUpdateInternetLocations', 'SetDisableUXWUAccess', 'DisableOSUpgrade') {
    Remove-ItemProperty -Path $wu -Name $name -ErrorAction SilentlyContinue
}
foreach ($name in 'NoAutoUpdate', 'AUOptions') { Remove-ItemProperty -Path "$wu\AU" -Name $name -ErrorAction SilentlyContinue }
function Enable-UpdateService([string] $svc) {
    # Same registry fallback as the freeze (3 = manual).
    try { Set-Service -Name $svc -StartupType Manual }
    catch { Set-ItemProperty -Path "HKLM:\SYSTEM\CurrentControlSet\Services\$svc" -Name Start -Value 3 -Type DWord }
}
foreach ($svc in 'wuauserv', 'UsoSvc') {
    try { Enable-UpdateService $svc } catch { Write-Warning "enabling service ${svc}: $($_.Exception.Message)" }
}
try { Start-Service -Name wuauserv }
catch {
    # The service manager can keep the cached start type (disabled) until a reboot; ask it to change the type, then start.
    Write-Warning "starting wuauserv failed ($($_.Exception.Message)); retrying after sc.exe config."
    & sc.exe config wuauserv start= demand | Out-Null
    Start-Service -Name wuauserv
}
'@

function Get-ReclaimableVmBytes {
    # What deleting the old VM (-Force) gives back on the new disk's drive: the sizes of the old VM's deletable files (the list read once, passed in) on that drive; 0 with no files.
    param([string[]] $OldFiles = @())
    $files = @($OldFiles | Where-Object { $_ -and (Test-Path -LiteralPath $_ -PathType Leaf) } | ForEach-Object { [pscustomobject]@{ Path = $_; Length = (Get-Item -LiteralPath $_).Length } })
    return Get-ReclaimableBytes -Files $files -TargetRoot ([IO.Path]::GetPathRoot($VmStorageDir))
}

function Remove-ExistingVm {
    # Deletes only the old VM's own disk files as Hyper-V lists them (read before Remove-VM); never a folder named by a parameter.
    # Remove-VM itself removes the configuration and checkpoint state and merges checkpoints into the disks, but keeps the disk files.
    # -Files is the list read once before anything was touched (Get-OldVmFilesForBuild).
    param([string[]] $Files = @())
    $vm = Get-VM -Name $script:VmName -ErrorAction SilentlyContinue
    if (-not $vm) { return }
    if (-not $Force) { throw "VM '$($script:VmName)' already exists. Use -Force to delete and rebuild it." }
    if ($vm.State -notin 'Off', 'Saved') { Stop-VM -Name $script:VmName -TurnOff -Force }
    Get-VMCheckpoint -VMName $script:VmName | Remove-VMCheckpoint -Confirm:$false
    Remove-VM -Name $script:VmName -Force
    Remove-OldVmFiles -Files $files
}

function Assert-NewDiskPathFree {
    # Before the old VM is touched: a file at the new disk's path is fine only when the old VM owns it (it is about to be deleted).
    # -AfterDelete: the assertion after the delete; whatever is still there then could not be deleted.
    param([string] $DiskPath, [string[]] $OldFiles = @(), [switch] $AfterDelete)
    if (-not (Test-Path -LiteralPath $DiskPath)) { return }
    if ($AfterDelete) { throw "'$DiskPath' could not be deleted, still in use; stop what holds it and run again." }
    $own = @($OldFiles | Where-Object { $_ } | ForEach-Object { [IO.Path]::GetFullPath($_) })
    if ($own -notcontains [IO.Path]::GetFullPath($DiskPath)) { throw "'$DiskPath' already exists and does not belong to the VM; move or delete it and run again." }
}

function Get-OldVmFilesForBuild {
    # The old VM's deletable files, read once (the build passes the list on); none when there is no old VM or no -Force (Remove-ExistingVm then says "Use -Force").
    if (-not $Force -or -not (Get-VM -Name $script:VmName -ErrorAction SilentlyContinue)) { return @() }
    $files = Get-OldVmFiles   # a variable: the call returns one array object
    return $files
}

function New-VmShell {
    param([string] $VhdPath, [string] $InstallIso, [string] $AnswerIso)
    New-VHD -Path $VhdPath -SizeBytes $VhdSizeBytes -Dynamic | Out-Null
    New-VM -Name $script:VmName -Generation 2 -MemoryStartupBytes $script:VmMemoryBytes -VHDPath $VhdPath -Path $VmStorageDir | Out-Null
    # No network adapter on purpose: the app under test must not reach analytics, the Worker or the pack CDN.
    Get-VMNetworkAdapter -VMName $script:VmName | Remove-VMNetworkAdapter
    Set-VMProcessor -VMName $script:VmName -Count 4
    Set-VMMemory -VMName $script:VmName -DynamicMemoryEnabled $false -StartupBytes $script:VmMemoryBytes
    Set-VM -Name $script:VmName -CheckpointType Standard -AutomaticCheckpointsEnabled $false -AutomaticStartAction Nothing -AutomaticStopAction TurnOff
    Enable-VMIntegrationService -VMName $script:VmName -Name 'Guest Service Interface'
    Set-VMFirmware -VMName $script:VmName -EnableSecureBoot On -SecureBootTemplate MicrosoftWindows
    Add-VMDvdDrive -VMName $script:VmName -Path $InstallIso
    Add-VMDvdDrive -VMName $script:VmName -Path $AnswerIso
    $dvd = Get-VMDvdDrive -VMName $script:VmName | Where-Object Path -eq $InstallIso
    $hdd = Get-VMHardDiskDrive -VMName $script:VmName
    Set-VMFirmware -VMName $script:VmName -BootOrder $dvd, $hdd
}

function Send-BootKeys {
    # "Press any key to boot from CD or DVD": tap X through the virtual keyboard for the first 16 seconds. Not Space or
    # Enter: a late key reaches Setup's window, whose focused Cancel button they press ("Are you sure you want to quit?").
    # X is no button's access key there (Cancel is C, Yes/No are Y/N), so a late X does nothing.
    $cs = Get-CimInstance -Namespace root\virtualization\v2 -ClassName Msvm_ComputerSystem -Filter "ElementName='$($script:VmName)'"
    $kb = Get-CimAssociatedInstance -InputObject $cs -ResultClassName Msvm_Keyboard
    1..8 | ForEach-Object { Invoke-CimMethod -InputObject $kb -MethodName TypeKey -Arguments @{ keyCode = $BootKeyCode } | Out-Null; Start-Sleep -Seconds 2 }
}

function Wait-Provisioned {
    # A fresh session per poll: Windows may reboot again after first logon, and a session held across that goes Broken.
    param([pscredential] $Credential)
    $started = Get-Date
    $deadline = $started.AddMinutes($InstallTimeoutMin + 15)
    $nextNote = $started
    $watch = New-StallWatch -What 'Windows Setup and first logon'
    while ((Get-Date) -lt $deadline) {
        $ready = Invoke-FreshGuest -Credential $Credential -Script { (Test-Path C:\Windows\Temp\rtst-provisioned.txt) -and [bool](Get-Process explorer -ErrorAction SilentlyContinue) }
        if ($ready) { return }
        Step-StallWatch -Watch $watch
        if ((Get-Date) -ge $nextNote) {
            Write-Host ("  waiting for Windows Setup and first logon, {0:N0} min" -f ((Get-Date) - $started).TotalMinutes)
            $nextNote = (Get-Date).AddMinutes(1)
        }
        Start-Sleep -Seconds 10
    }
    $png = Save-VmScreenshot -Reason 'provisioning-timeout'
    throw "First-logon provisioning did not finish; screen: $png"
}

function Complete-Guest {
    param([pscredential] $Credential)
    $session = New-VmSession -Credential $Credential
    try {
        Invoke-Command -Session $session -ScriptBlock {
            Remove-Item C:\Windows\Panther\unattend*.xml, C:\Windows\Panther\autounattend*.xml -Force -ErrorAction SilentlyContinue
            Remove-Item C:\Windows\Panther\Unattend, C:\Windows\Panther\UnattendGC -Recurse -Force -ErrorAction SilentlyContinue
            Remove-Item C:\Windows\System32\Sysprep\unattend.xml -Force -ErrorAction SilentlyContinue
            New-Item -ItemType Directory -Force -Path C:\desktop-test | Out-Null
        }
    } finally { Remove-PSSession $session -ErrorAction SilentlyContinue }
}

function Get-GuestBootTime {
    param([pscredential] $Credential)
    $boot = Invoke-FreshGuest -Credential $Credential -Script { (Get-CimInstance Win32_OperatingSystem).LastBootUpTime }
    if (-not $boot) { throw 'Could not read the guest boot time.' }
    return $boot
}

function Get-RoundStartBootTime {
    # The boot time a round starts from (Slice 661). A guest settling after a restart can miss one read: try a few times, then give $null
    # (Get-UpdatePollVerdict then never calls the round "rebooted", and the stall watch still ends a dead guest).
    param([pscredential] $Credential, [int] $Tries = 3)
    for ($i = 1; $i -le $Tries; $i++) {
        $boot = Invoke-FreshGuest -Credential $Credential -Script { (Get-CimInstance Win32_OperatingSystem).LastBootUpTime }
        if ($boot) { return $boot }
        if ($i -lt $Tries) { Start-Sleep -Seconds 10 }
    }
    Write-Warning 'Could not read the guest boot time; this round will not detect a restart by itself.'
    return $null
}

function Wait-Desktop {
    # Ready = a guest that booted AFTER $BootedBefore shows its shell, and keeps showing it (same boot) for $StableSec.
    # Every poll uses a fresh session, so nothing opened before the reboot is ever reused.
    param([pscredential] $Credential, [datetime] $BootedBefore, [int] $StableSec = 60, [int] $TimeoutMin = 10, [int] $StallLimitMin = 0)
    $started = Get-Date
    $deadline = $started.AddMinutes($TimeoutMin)
    $watch = New-StallWatch -What 'the rebooted desktop' -LimitMin $StallLimitMin
    $stableSince = $null
    $stableBoot = $null
    while ((Get-Date) -lt $deadline) {
        $state = Invoke-FreshGuest -Credential $Credential -Script {
            [pscustomobject]@{
                Boot = (Get-CimInstance Win32_OperatingSystem).LastBootUpTime
                Up = [bool](Get-Process explorer -ErrorAction SilentlyContinue) -and [bool](Get-Process StartMenuExperienceHost -ErrorAction SilentlyContinue)
            }
        }
        if ($state -and $state.Up -and $state.Boot -gt $BootedBefore) {
            if (-not $stableSince -or $state.Boot -ne $stableBoot) { $stableSince = Get-Date; $stableBoot = $state.Boot }
            elseif (((Get-Date) - $stableSince).TotalSeconds -ge $StableSec) { return }
        } else { $stableSince = $null }
        Step-StallWatch -Watch $watch -Token "$($state.Boot)|$($state.Up)"
        Write-Host ("  waiting for the rebooted desktop, {0:N0} s" -f ((Get-Date) - $started).TotalSeconds)
        Start-Sleep -Seconds 10
    }
    $png = Save-VmScreenshot -Reason 'desktop-timeout'
    throw "The VM desktop did not come up (after the reboot) and stay up; screen: $png"
}

function Get-GuestWindowsVersion {
    param([pscredential] $Credential)
    $text = Invoke-FreshGuest -Credential $Credential -Script {
        # ProductName still says "Windows 10" on Windows 11; the OS caption is right.
        $k = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion'
        '{0} {1} (build {2}.{3})' -f (Get-CimInstance Win32_OperatingSystem).Caption, $k.DisplayVersion, $k.CurrentBuild, $k.UBR
    }
    if ($text) { return $text }
    return 'unknown (guest not answering)'
}

function Wait-GuestNetwork {
    # True once the guest has a usable IPv4 address (not loopback, not link-local).
    param([pscredential] $Credential)
    for ($i = 0; $i -lt $NetworkWaitPolls; $i++) {
        Start-Sleep -Seconds 5
        $online = Invoke-FreshGuest -Credential $Credential -Script { [bool](Get-NetIPAddress -AddressFamily IPv4 -ErrorAction SilentlyContinue | Where-Object { $_.IPAddress -notmatch '^(127\.|169\.254\.)' }) }
        if ($online) { return $true }
    }
    return $false
}

function Invoke-EvaluationActivation {
    # An evaluation licence starts its 90 days only once Windows has activated it against Microsoft. A failure is a warning, not a stop.
    param([pscredential] $Credential)
    # slmgr can hang with no screen to show for it, so the guest runs it with a deadline and kills it when that passes.
    $result = Invoke-FreshGuest -Credential $Credential -Script {
        $out = Join-Path $env:TEMP 'rtst-slmgr.txt'
        $p = Start-Process cscript -ArgumentList '//nologo', 'C:\Windows\System32\slmgr.vbs', '/ato' -PassThru -WindowStyle Hidden -RedirectStandardOutput $out
        $null = $p.Handle   # Windows PowerShell 5.1 reports ExitCode as null unless the handle is opened before the exit
        if (-not $p.WaitForExit($using:ActivationDeadlineSec * 1000)) { $p.Kill(); return 'TIMEOUT' }
        $text = (Get-Content $out -Raw -ErrorAction SilentlyContinue)
        Remove-Item $out -Force -ErrorAction SilentlyContinue
        if ($null -ne $p.ExitCode -and $p.ExitCode -ne 0) { return "EXIT $($p.ExitCode) $text" }
        return "$text".Trim()
    }
    if (-not $result) { Write-Warning 'Activation did not answer (the evaluation may stay in notification mode).'; return }
    if ($result -eq 'TIMEOUT') { Write-Warning "Activation did not finish within $ActivationDeadlineSec s and was stopped (the evaluation may stay in notification mode)."; return }
    if ($result -like 'EXIT *') { Write-Warning "Activation failed: $result"; return }
    Write-Host "Activation: $result"
}

function Start-UpdateRound {
    # The Windows Update Agent refuses remote callers, so each round runs inside the guest as a one-shot SYSTEM task.
    param([pscredential] $Credential)
    $session = New-VmSession -Credential $Credential
    try {
        Invoke-Command -Session $session -ArgumentList $GuestUpdateScript, $GuestUpdateDir, $GuestUpdateTask -ScriptBlock {
            param($text, $dir, $task)
            New-Item -ItemType Directory -Force -Path $dir | Out-Null
            Remove-Item "$dir\status.json", "$dir\result.json" -Force -ErrorAction SilentlyContinue
            Set-Content -Path "$dir\update-round.ps1" -Value $text -Encoding UTF8
            $arg = "-NoProfile -ExecutionPolicy Bypass -File `"$dir\update-round.ps1`" -StatusFile `"$dir\status.json`" -ResultFile `"$dir\result.json`""
            $action = New-ScheduledTaskAction -Execute 'powershell.exe' -Argument $arg
            $principal = New-ScheduledTaskPrincipal -UserId 'SYSTEM' -LogonType ServiceAccount -RunLevel Highest
            $settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit (New-TimeSpan -Hours 3)
            Unregister-ScheduledTask -TaskName $task -Confirm:$false -ErrorAction SilentlyContinue
            Register-ScheduledTask -TaskName $task -Action $action -Principal $principal -Settings $settings | Out-Null
            Start-ScheduledTask -TaskName $task
        }
    } finally { Remove-PSSession $session -ErrorAction SilentlyContinue }
}

function Read-UpdateFiles {
    param([pscredential] $Credential)
    $dir = $GuestUpdateDir
    $task = $GuestUpdateTask
    return Invoke-FreshGuest -Credential $Credential -Script {
        [pscustomobject]@{
            Status = (Get-Content "$using:dir\status.json" -Raw -ErrorAction SilentlyContinue)
            Result = (Get-Content "$using:dir\result.json" -Raw -ErrorAction SilentlyContinue)
            # Live counters sampled now, so a long download or install shows movement between the guest's status writes.
            Rx = (Get-NetAdapterStatistics -ErrorAction SilentlyContinue | Measure-Object ReceivedBytes -Sum).Sum
            Cpu = [int](Get-Process TiWorker, TrustedInstaller, MoUsoCoreWorker -ErrorAction SilentlyContinue | Measure-Object CPU -Sum).Sum
            TaskState = [string](Get-ScheduledTask -TaskName $using:task -ErrorAction SilentlyContinue).State
            TaskCode = (Get-ScheduledTaskInfo -TaskName $using:task -ErrorAction SilentlyContinue).LastTaskResult
            Boot = (Get-CimInstance Win32_OperatingSystem -ErrorAction SilentlyContinue).LastBootUpTime
        }
    }
}

function ConvertFrom-JsonSafe {
    # A file read mid-write is not valid JSON: treat that as "not ready yet" ($null), never an error.
    param([string] $Text)
    if (-not $Text) { return $null }
    try { return ($Text | ConvertFrom-Json -ErrorAction Stop) } catch { return $null }
}

function Write-UpdateNote {
    # Files says what this poll got back, so a stall report shows which part went missing (Slice 661).
    param([int] $Round, $Status, [datetime] $Started, $Files, $LastStatus)
    $what = if ($Status) { "$($Status.phase) $($Status.done)/$($Status.total) $($Status.title)" } else { 'starting' }
    if (-not $Files) { $what = "guest not answering (last: $(if ($LastStatus) { "$($LastStatus.phase) $($LastStatus.done)/$($LastStatus.total)" } else { 'none' }))" }
    Write-Host ("  updates round {0}/{1}: {2}, {3:N0} min" -f $Round, $MaxUpdateRounds, $what, ((Get-Date) - $Started).TotalMinutes)
    if ($Files) { Write-Host ("    poll: status={0} result={1} task={2} rx={3} cpu={4} boot={5}" -f [bool]$Files.Status, [bool]$Files.Result, $Files.TaskState, $Files.Rx, $Files.Cpu, $Files.Boot) }
}

function Get-UpdatePollVerdict {
    # What one poll of the guest means (Slice 661). 'result' = the round finished; 'rebooted' = the guest booted again since the round
    # started and no result came (Windows restarted by itself after an update, which kills the one-shot task); 'blind' = the guest did
    # not answer (also what a restarting guest looks like); 'working' = anything else.
    # The boot must be newer than the start by $MarginMin minutes (a Hyper-V time sync moves LastBootUpTime by seconds); the caller
    # needs several polls in a row before it believes 'rebooted'.
    param($Files, $BootAtStart, [double] $MarginMin = 2)
    if (-not $Files) { return 'blind' }
    if (ConvertFrom-JsonSafe $Files.Result) { return 'result' }
    if ($BootAtStart -and $Files.Boot -and $Files.TaskState -ne 'Running' -and (([datetime]$Files.Boot) - ([datetime]$BootAtStart)).TotalMinutes -gt $MarginMin) { return 'rebooted' }
    return 'working'
}

function Get-UpdateStallLimit {
    # The stall limit for one poll (Slice 661). A guest that does not answer (maybe restarting by itself) or answers with its update
    # task still Running (installing quietly, status.json missing, Rx/CPU still) gets the long reboot limit; anything else the base one.
    # Since is never reset, so a prompt nobody answers still ends in a screenshot and "stalled" after the long limit.
    param($Files, [int] $Blind, [int] $BlindLimit, [int] $BaseLimit, [int] $LongLimit)
    if ($Blind -ge $BlindLimit) { return $LongLimit }
    if ($Files -and $Files.TaskState -eq 'Running') { return $LongLimit }
    return $BaseLimit
}

function New-RebootedRoundResult {
    # Stands in for the result file a restarted guest never wrote. It is marked synthetic and installed is unknown ($null), so a guest that
    # restarts every round without installing anything still ends at the "nothing installed" stop (Install-AllUpdates).
    return [pscustomobject]@{ found = 1; installed = $null; failed = $null; reboot = $true; synthetic = $true; error = $null; failures = @(); outcomes = @('the guest restarted by itself during the round (no result file)') }
}

function Test-StuckOnSelfRestarts {
    # Two synthetic rounds in a row: the guest keeps restarting and no round ever finished.
    param($Result, [bool] $PreviousWasSynthetic)
    return [bool]($Result -and $Result.synthetic -and $PreviousWasSynthetic)
}

function Assert-UpdateTaskAlive {
    # The guest task exits without a result file when its script dies or the guest reboots by itself: fail the round at once.
    # Two polls in a row, because the task can finish between reading the result file and reading the task state.
    param($Files, [ref] $DeadPolls, [int] $Round)
    if (-not $Files -or -not $Files.TaskState -or $Files.TaskState -eq 'Running') { $DeadPolls.Value = 0; return }
    $DeadPolls.Value++
    if ($DeadPolls.Value -lt $DeadTaskPolls) { return }
    $png = Save-VmScreenshot -Reason 'update-task-ended'
    throw "Windows Update round $Round ended in the guest without a result (task state $($Files.TaskState), last result $($Files.TaskCode)); screen: $png"
}

function Wait-UpdateRound {
    # Polls the guest's status and result files. Progress = the status changing, or bytes received / installer CPU sampled on each poll.
    # Returns $null when the overall deadline passes first (the caller stops the guest task and carries on).
    # $BootAtStart is the guest boot time read BEFORE the round was started, so a reboot before the first answered poll still counts.
    param([pscredential] $Credential, [int] $Round, [datetime] $Deadline, $BootAtStart)
    # A guest that stops answering is restarting by itself after an update (Slice 661): the stall limit is then the reboot one, and a
    # guest that answers again with a newer boot ends the round as "reboot required".
    $watch = New-StallWatch -What "Windows Update round $Round"
    $baseLimit = $watch.LimitMin
    $started = Get-Date
    $nextNote = $started
    $deadPolls = 0; $blind = 0; $rebootedPolls = 0; $lastStatus = $null
    while ((Get-Date) -lt $Deadline) {
        $files = Read-UpdateFiles -Credential $Credential
        $verdict = Get-UpdatePollVerdict -Files $files -BootAtStart $BootAtStart -MarginMin $RebootBootMarginMin
        if ($verdict -eq 'result') { return (ConvertFrom-JsonSafe $files.Result) }
        $rebootedPolls = if ($verdict -eq 'rebooted') { $rebootedPolls + 1 } else { 0 }
        if ($rebootedPolls -ge $RebootedPollsNeeded) { Write-Host '  the guest restarted by itself during the round; treating the round as ended, reboot required'; return (New-RebootedRoundResult) }
        $blind = if ($verdict -eq 'blind') { $blind + 1 } else { 0 }
        if ($blind -eq $BlindPollLimit) { Write-Warning "  the guest has not answered for $BlindPollLimit polls; allowing $UpdateRebootStallMin min for it to come back (it may be restarting by itself)." }
        $watch.LimitMin = Get-UpdateStallLimit -Files $files -Blind $blind -BlindLimit $BlindPollLimit -BaseLimit $baseLimit -LongLimit $UpdateRebootStallMin
        if ($rebootedPolls -eq 0) { Assert-UpdateTaskAlive -Files $files -DeadPolls ([ref]$deadPolls) -Round $Round }
        $statusText = if ($files -and $files.Status) { $files.Status } else { '' }
        $live = if ($files) { "$($files.Rx)|$($files.Cpu)" } else { '' }
        Step-StallWatch -Watch $watch -Token "$statusText|$live"
        $status = ConvertFrom-JsonSafe $statusText
        if ($status) { $lastStatus = $status }
        if ((Get-Date) -ge $nextNote) {
            Write-UpdateNote -Round $Round -Started $started -Status $status -Files $files -LastStatus $lastStatus
            $nextNote = (Get-Date).AddMinutes(1)
        }
        Start-Sleep -Seconds 15
    }
    return $null
}

function Stop-UpdateRound {
    # Best effort: the round is abandoned, so its SYSTEM task must not keep installing into the frozen image.
    param([pscredential] $Credential)
    $task = $GuestUpdateTask
    [void](Invoke-FreshGuest -Credential $Credential -Script { Stop-ScheduledTask -TaskName $using:task -ErrorAction SilentlyContinue })
}

function Restart-GuestGracefully {
    # Windows commits a big update while it shuts down ("Working on updates"). Restart-VM is a hard reset that skips that,
    # so a cumulative update reported as installed never applied (2026-10-28: the build stayed on the old UBR after two rounds).
    # Only a guest that does not answer gets the hard reset.
    param([pscredential] $Credential)
    $asked = Invoke-FreshGuest -Credential $Credential -Script { Restart-Computer -Force; $true }
    if (-not $asked) { Write-Warning 'The guest did not answer a restart request; resetting the VM instead.'; Restart-VM -Name $script:VmName -Force }
}

function Restart-GuestForUpdates {
    param([pscredential] $Credential)
    Write-Host '  an update needs a reboot; restarting Windows (it finishes the update while it shuts down)...'
    $bootedBefore = Get-GuestBootTime -Credential $Credential
    Restart-GuestGracefully -Credential $Credential
    Wait-Desktop -Credential $Credential -BootedBefore $bootedBefore -TimeoutMin $UpdateRebootTimeoutMin -StallLimitMin $UpdateRebootStallMin
}

function Write-OnlineProblem {
    # A full build goes on with what it has (nothing better exists); -UpdateOnly keeps the old 'clean' instead of publishing a no-op or half-done refresh.
    param([string] $Message)
    if ($UpdateOnly) { throw "$Message The old '$($script:CheckpointName)' is kept." }
    Write-Warning $Message
}

function Add-UpdateWarning([string] $message) {
    Write-Warning $message
    $script:UpdateWarnings += $message
}

function Get-UpdateKey {
    # Pure (Slice 673 item 7b). What names one update in a failure ("<title>: <error>") or an install ("<title>"): its KB number when the title has one, else the title.
    param([string] $Text)
    $title = ([string] (($Text -split ': ', 2)[0])).Trim()
    $kb = [regex]::Match($title, 'KB\d+', [System.Text.RegularExpressions.RegexOptions]::IgnoreCase)
    if ($kb.Success) { return $kb.Value.ToUpperInvariant() }
    return $title
}

function Resolve-UpdateFailures {
    # Pure (Slice 673 item 7b). Rounds = objects with Round, Failures (strings "<title>: <error>") and Outcomes (strings, "installed <title>" for an install), in order.
    # A failure that a LATER round installed is Recovered (one entry per update: Key, FailedRound, InstalledRound); every other failure is Remaining, as its own string.
    param($Rounds)
    $remaining = @(); $recovered = @()
    foreach ($round in @($Rounds)) {
        foreach ($f in @($round.Failures)) {
            if (-not $f) { continue }
            $key = Get-UpdateKey $f
            $later = @(@($Rounds) | Where-Object { $_.Round -gt $round.Round -and (@($_.Outcomes) | Where-Object { $_ -match '^installed\s+(.+)$' -and (Get-UpdateKey $Matches[1]) -eq $key }) } | Sort-Object { $_.Round })
            if ($later.Count -eq 0) { $remaining += $f; continue }
            if (-not ($recovered | Where-Object { $_.Key -eq $key })) { $recovered += [pscustomobject]@{ Key = $key; FailedRound = $round.Round; InstalledRound = $later[0].Round } }
        }
    }
    return [pscustomobject]@{ Remaining = $remaining; Recovered = $recovered }
}

function Write-FinalUpdateProblems {
    # The end-of-run list: the per-round "update failed" lines already printed at the time stay; here only a failure that was never installed later is a warning (a recovered one is one info line).
    # Nothing here reaches the exit code or the publish decision: it only prints.
    param([string] $Label)
    $result = Resolve-UpdateFailures -Rounds $script:UpdateRounds
    foreach ($ok in @($result.Recovered)) { Write-Host ("{0} failed on its first try and installed in round {1}" -f $ok.Key, $ok.InstalledRound) }
    $problems = @($script:UpdateWarnings) + @(@($result.Remaining) | ForEach-Object { "update failed: $_" })
    foreach ($w in $problems) { if ($w) { Write-Warning "${Label}: $w" } }
}

function Install-AllUpdates {
    # Install, reboot when required, search again; stops when nothing is left, nothing more installs, or after $MaxUpdateRounds.
    param([pscredential] $Credential)
    $deadline = (Get-Date).AddMinutes($UpdateTimeoutMin)
    $previousSynthetic = $false
    for ($round = 1; $round -le $MaxUpdateRounds; $round++) {
        if ((Get-Date) -ge $deadline) { Write-OnlineProblem "-UpdateTimeoutMin $UpdateTimeoutMin reached before round $round; continuing with what is installed."; return }
        $bootAtStart = Get-RoundStartBootTime -Credential $Credential
        Start-UpdateRound -Credential $Credential
        $r = Wait-UpdateRound -Credential $Credential -Round $round -Deadline $deadline -BootAtStart $bootAtStart
        if (-not $r) {
            Stop-UpdateRound -Credential $Credential
            Write-OnlineProblem "-UpdateTimeoutMin $UpdateTimeoutMin reached during round $round; stopped it, continuing with what is installed."
            return
        }
        Write-Host ("Updates round {0}: found {1}, installed {2}, failed {3}, reboot required: {4}" -f $round, $r.found, $r.installed, $r.failed, $r.reboot)
        foreach ($o in @($r.outcomes)) { if ($o) { Write-Host "  $o" } }
        foreach ($f in @($r.failures)) { if ($f) { Write-Warning "update failed: $f" } }   # at the time; the end-of-run list keeps only what no later round installed (Slice 673 item 7b)
        $script:UpdateRounds += [pscustomobject]@{ Round = $round; Failures = @($r.failures | Where-Object { $_ }); Outcomes = @($r.outcomes | Where-Object { $_ }) }
        if ($r.error) { throw "Windows Update failed in the guest: $($r.error)" }
        if (Test-StuckOnSelfRestarts -Result $r -PreviousWasSynthetic $previousSynthetic) { Add-UpdateWarning "The guest restarted by itself in two rounds in a row and no round finished; stopping at round $round."; return }
        $previousSynthetic = [bool]$r.synthetic
        if ($r.synthetic) {
            # The guest already restarted by itself: wait for its desktop and search again, never restart it a second time.
            $before = if ($bootAtStart) { $bootAtStart } else { [datetime]::MinValue }
            Wait-Desktop -Credential $Credential -BootedBefore $before -TimeoutMin $UpdateRebootTimeoutMin -StallLimitMin $UpdateRebootStallMin
            continue
        }
        if ($null -eq $r.found) { Write-Warning "Round $round reported no update count; searching again."; continue }
        if ($r.found -eq 0) { Write-Host '  Windows is up to date.'; return }
        if ($r.installed -eq 0 -and -not $r.reboot) { Add-UpdateWarning "No update could be installed in round $round; stopping."; return }
        if ($r.reboot) { Restart-GuestForUpdates -Credential $Credential }
    }
    Add-UpdateWarning "Updates were still being found after $MaxUpdateRounds rounds; continuing with what is installed."
}

function Invoke-OnlineBuild {
    # The one step with a network: activate, then install every pending update. The adapter is removed before the checkpoint.
    param([pscredential] $Credential)
    if (-not (Get-VMSwitch -Name $OnlineSwitchName -ErrorAction SilentlyContinue)) { Write-OnlineProblem "No '$OnlineSwitchName' virtual switch: no activation and no updates."; return }
    Write-Host "Attaching a network adapter for activation and updates only ('$OnlineSwitchName')..."
    Add-VMNetworkAdapter -VMName $script:VmName -SwitchName $OnlineSwitchName -Name $OnlineAdapterName
    try {
        if (-not (Wait-GuestNetwork -Credential $Credential)) { Write-OnlineProblem 'The guest got no network address: no activation and no updates.'; return }
        Invoke-EvaluationActivation -Credential $Credential
        if ($SkipUpdates) { Write-Host 'Skipping Windows updates (-SkipUpdates).'; return }
        Install-AllUpdates -Credential $Credential
        Write-Host ("Windows after updates: {0}" -f (Get-GuestWindowsVersion -Credential $Credential))
    } finally { Get-VMNetworkAdapter -VMName $script:VmName -Name $OnlineAdapterName -ErrorAction SilentlyContinue | Remove-VMNetworkAdapter }
}

function Disable-GuestWindowsUpdate {
    # Freezes the image: Windows Update off by policy, services and tasks disabled, no "finish setting up" screen or tips.
    param([pscredential] $Credential)
    Write-Host 'Turning Windows Update off for good...'
    $session = New-VmSession -Credential $Credential
    try {
        $warnings = Invoke-Command -Session $session -ScriptBlock ([scriptblock]::Create($GuestFreezeScript))
        foreach ($w in $warnings) { Write-Warning $w }
        Remove-GuestUpdateLeftovers -Session $session
    } finally { Remove-PSSession $session -ErrorAction SilentlyContinue }
}

function Enable-GuestWindowsUpdate {
    # -UpdateOnly: lifts the freeze for this one run; Disable-GuestWindowsUpdate puts it back before the checkpoint.
    param([pscredential] $Credential)
    Write-Host 'Turning Windows Update on for this run...'
    $session = New-VmSession -Credential $Credential
    try { Invoke-Command -Session $session -ScriptBlock ([scriptblock]::Create($GuestUnfreezeScript)) }
    finally { Remove-PSSession $session -ErrorAction SilentlyContinue }
}

function Remove-GuestUpdateLeftovers {
    # The SYSTEM update task and its folder must not ship inside the 'clean' image.
    param($Session)
    $problems = Invoke-Command -Session $Session -ArgumentList $GuestUpdateTask, $GuestUpdateDir -ScriptBlock {
        param($task, $dir)
        Unregister-ScheduledTask -TaskName $task -Confirm:$false -ErrorAction SilentlyContinue
        Remove-Item $dir -Recurse -Force -ErrorAction SilentlyContinue
        if (Get-ScheduledTask -TaskName $task -ErrorAction SilentlyContinue) { "task $task is still registered" }
        if (Test-Path $dir) { "folder $dir is still there" }
    }
    foreach ($p in $problems) { Write-Warning "update leftovers: $p" }
}

# Slice 493: Windows Update leaves superseded component copies, download caches, logs and temp files behind. Each step is
# best effort (a warning, never a failed refresh); the trim at the end lets the freed blocks reach the VHDX for the shrink.
$GuestCleanupSteps = @(
    @{ Name = 'component store (DISM /StartComponentCleanup /ResetBase)'; Script = {
        & dism.exe /Online /Cleanup-Image /StartComponentCleanup /ResetBase | Out-Null
        if ($LASTEXITCODE -notin 0, 3010) { throw "dism.exe exited with $LASTEXITCODE (a pending reboot blocks it): the component store was NOT cleaned, so the shrink will free little" } } },
    @{ Name = 'SoftwareDistribution\Download'; Script = {
        Get-ChildItem 'C:\Windows\SoftwareDistribution\Download' -Force -ErrorAction SilentlyContinue | Remove-Item -Recurse -Force -ErrorAction SilentlyContinue } },
    @{ Name = 'Delivery Optimization cache'; Script = { Delete-DeliveryOptimizationCache -Force } },
    @{ Name = 'temp folders and CBS logs'; Script = {
        foreach ($dir in 'C:\Windows\Temp', $env:TEMP, 'C:\Windows\Logs\CBS') {
            Get-ChildItem $dir -Force -ErrorAction SilentlyContinue | Remove-Item -Recurse -Force -ErrorAction SilentlyContinue
        } } },
    @{ Name = 'hibernation file (powercfg /h off)'; Script = { & powercfg.exe /h off; if ($LASTEXITCODE -ne 0) { throw "powercfg.exe exited with $LASTEXITCODE" } } },
    @{ Name = 'trim free space (Optimize-Volume -ReTrim)'; Script = { Optimize-Volume -DriveLetter C -ReTrim -ErrorAction Stop } }
)

function Get-GuestUsedGb {
    param([pscredential] $Credential)
    try { $bytes = Invoke-FreshGuest -Credential $Credential -Script { $v = Get-Volume -DriveLetter C; $v.Size - $v.SizeRemaining } }
    catch { return 'unknown' }   # no-fallback: only a printed number; the cleanup itself goes on
    if ($null -eq $bytes) { return 'unknown' }
    return ('{0:N1} GB' -f ($bytes / 1GB))
}

function Wait-CleanupJob {
    # Progress line every 15 s; $false (job stopped) when the step ran past $CleanupStepTimeoutMin. No stall limit: a healthy DISM
    # /ResetBase shows the host no progress for 35 min (the job state is always "Running", it is no progress token).
    param($Job, [string] $Name)
    $started = Get-Date
    while (-not (Wait-Job -Job $Job -Timeout 15)) {
        Write-Host ("  cleaning up: {0}, {1:N0} s" -f $Name, ((Get-Date) - $started).TotalSeconds)
        if (((Get-Date) - $started).TotalMinutes -ge $CleanupStepTimeoutMin) { Stop-Job -Job $Job -ErrorAction SilentlyContinue; return $false }
    }
    return $true
}

function Invoke-GuestCleanupStep {
    # Best effort, NEVER throws (a timeout or a lost session must not discard the installed updates): every problem is a warning.
    # Returns $false when the step timed out, so the caller stops cleaning (the guest may still be servicing), $true otherwise.
    param([pscredential] $Credential, [string] $Name, [scriptblock] $Script)
    $session = $null
    $job = $null
    try {
        $session = New-VmSession -Credential $Credential
        $job = Invoke-Command -Session $session -ScriptBlock $Script -AsJob
        if (-not (Wait-CleanupJob -Job $job -Name $Name)) {
            $script:CleanupIncomplete = $true   # the guest may still be servicing: the final summary says so
            Add-UpdateWarning "guest cleanup step '$Name' timed out after $CleanupStepTimeoutMin min: the remaining cleanup steps are skipped (the installed updates are kept; the checkpoint may carry an unfinished servicing state)"
            return $false
        }
        [void](Receive-Job -Job $job -ErrorAction Stop)
    } catch { Add-UpdateWarning "guest cleanup step '$Name' failed: $($_.Exception.Message)" }   # no-fallback: reported through the warnings list
    finally {
        if ($job) { Remove-Job -Job $job -Force -ErrorAction SilentlyContinue }
        if ($session) { Remove-PSSession $session -ErrorAction SilentlyContinue }
    }
    return $true
}

function Invoke-GuestCleanup {
    # Best effort as a whole: it never throws, so the refresh always goes on to its checkpoint.
    param([pscredential] $Credential)
    try {
        Write-Host ("Cleaning up Windows Update leftovers in the guest (used space before: {0})..." -f (Get-GuestUsedGb -Credential $Credential))
        foreach ($step in $GuestCleanupSteps) {
            Write-Host "  cleanup step: $($step.Name)"
            if (-not (Invoke-GuestCleanupStep -Credential $Credential -Name $step.Name -Script $step.Script)) { break }
        }
        Write-Host ("Guest used space after the cleanup: {0}" -f (Get-GuestUsedGb -Credential $Credential))
    } catch { Add-UpdateWarning "the guest cleanup stopped early: $($_.Exception.Message)" }   # no-fallback: reported through the warnings list
}

# Runs in the guest: lists everything that would let Windows Update run (empty when the image is frozen).
$GuestVerifyScript = @'
param([string[]] $Services, [string[]] $SoftServices)
$problems = New-Object System.Collections.Generic.List[string]
$warnings = New-Object System.Collections.Generic.List[string]
function Test-Policy([string] $path, [string] $name) {
    $v = (Get-ItemProperty -Path $path -Name $name -ErrorAction SilentlyContinue).$name
    if ($v -ne 1) { $problems.Add("policy $path\$name is '$v', expected 1") }
}
$wu = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate'
Test-Policy $wu 'DoNotConnectToWindowsUpdateInternetLocations'
Test-Policy "$wu\AU" 'NoAutoUpdate'
foreach ($name in $Services) {
    $svc = Get-Service -Name $name -ErrorAction SilentlyContinue
    if (-not $svc) { $problems.Add("service $name not found"); continue }
    if ($svc.StartType -ne 'Disabled') { $problems.Add("service $name start type is $($svc.StartType), expected Disabled") }
}
foreach ($name in $SoftServices) {
    $svc = Get-Service -Name $name -ErrorAction SilentlyContinue
    if ($svc -and $svc.StartType -ne 'Disabled') { $warnings.Add("service $name start type is $($svc.StartType)") }
}
[pscustomobject]@{ Answered = $true; Problems = @($problems); Warnings = @($warnings) }
'@

function Read-BackUpdateState {
    # One transient PowerShell Direct failure right after the reboot must not throw away a long build: ask up to $ReadBackAttempts times.
    param([pscredential] $Credential)
    $text = $GuestVerifyScript
    $services = $UpdateServices
    $soft = $UpdateSoftServices
    for ($attempt = 1; $true; $attempt++) {
        $reply = Invoke-FreshGuest -Credential $Credential -Script { & ([scriptblock]::Create($using:text)) $using:services $using:soft }
        if (($reply -and $reply.Answered) -or $attempt -ge $ReadBackAttempts) { return $reply }
        Start-Sleep -Seconds $ReadBackPauseSec
    }
}

function Assert-WindowsUpdateOff {
    # Read-back before the checkpoint: a 'clean' image with Windows Update on must never be taken.
    param([pscredential] $Credential)
    $reply = Read-BackUpdateState -Credential $Credential
    if ($reply) { foreach ($w in @($reply.Warnings)) { if ($w) { Write-Warning "update read-back: $w" } } }
    $adapters = @(Get-VMNetworkAdapter -VMName $script:VmName -ErrorAction SilentlyContinue)
    $problems = if ($reply -and $reply.Answered) { @($reply.Problems) } else { @('the guest did not answer the Windows Update read-back') }
    $all = @($problems) + @($adapters | ForEach-Object { "network adapter $($_.Name) is still attached" })
    if ($all.Count -eq 0) { Write-Host 'Verified: Windows Update is off and the VM has no network adapter.'; return }
    $png = Save-VmScreenshot -Reason 'update-not-off'
    throw "Refusing to checkpoint: $($all -join '; '); screen: $png"
}

function Complete-Build {
    # Detach the media, reboot once so the desktop is settled, and checkpoint it (a full build takes 'clean'; -UpdateOnly takes 'clean-new' first).
    param([pscredential] $Credential, [string] $CheckpointName = $script:CheckpointName)
    Write-Host 'Detaching the media and rebooting once to settle...'
    Get-VMDvdDrive -VMName $script:VmName | Set-VMDvdDrive -Path $null
    Set-VMFirmware -VMName $script:VmName -FirstBootDevice (Get-VMHardDiskDrive -VMName $script:VmName)
    $bootedBefore = Get-GuestBootTime -Credential $Credential
    Restart-GuestGracefully -Credential $Credential
    Wait-Desktop -Credential $Credential -BootedBefore $bootedBefore -TimeoutMin $UpdateRebootTimeoutMin -StallLimitMin $UpdateRebootStallMin
    Assert-WindowsUpdateOff -Credential $Credential
    Checkpoint-VM -Name $script:VmName -SnapshotName $CheckpointName
}

function Test-Checkpoint {
    param([string] $Name)
    $found = Get-VMCheckpoint -VMName $script:VmName -Name $Name -ErrorAction SilentlyContinue
    return [bool]$found
}

function Remove-StrayCheckpoint {
    param([string] $Name)
    if (-not (Test-Checkpoint $Name)) { return }
    Write-Host "Merging the old checkpoint '$Name' away, this can take a few minutes..."
    Get-VMCheckpoint -VMName $script:VmName -Name $Name | Remove-VMCheckpoint -Confirm:$false
}

function Get-SwapState {
    # Where an interrupted refresh stopped: Published (both renames done), Interrupted (between them, the new image is complete), else NotPublished.
    $clean = Test-Checkpoint $script:CheckpointName
    $prev = Test-Checkpoint $OldCheckpointName
    $new = Test-Checkpoint $NewCheckpointName
    if ($clean -and $prev -and -not $new) { return 'Published' }
    if (-not $clean -and $prev -and $new) { return 'Interrupted' }
    return 'NotPublished'
}

function Repair-CheckpointNames {
    # No 'clean' between the two renames: 'clean-new' exists only after its read-back passed, so finish the swap; with only 'clean-prev', rename it back.
    $clean = $script:CheckpointName
    if (-not (Test-Checkpoint $clean) -and (Test-Checkpoint $OldCheckpointName)) {
        if (Test-Checkpoint $NewCheckpointName) {
            Write-Warning "An interrupted refresh left no '$clean': finishing it ('$NewCheckpointName' becomes '$clean')."
            Rename-VMCheckpoint -VMName $script:VmName -Name $NewCheckpointName -NewName $clean
        } else {
            Write-Warning "An interrupted refresh left no '$clean': renaming '$OldCheckpointName' back."
            Rename-VMCheckpoint -VMName $script:VmName -Name $OldCheckpointName -NewName $clean
        }
    }
    if (-not (Test-Checkpoint $clean)) { return }
    foreach ($stray in $NewCheckpointName, $OldCheckpointName) { Remove-StrayCheckpoint $stray }
}

function Assert-UpdateOnlyReady {
    # Fails before touching anything; first repairs the checkpoint names an interrupted run left behind, then a shrink that stopped before the new 'clean'.
    param([pscredential] $Credential)
    if (-not (Get-VM -Name $script:VmName -ErrorAction SilentlyContinue)) { throw "VM '$($script:VmName)' not found: run without -UpdateOnly." }
    Repair-CheckpointNames
    if (Test-ShrinkInterrupted) { Write-Host ("Shrink recovery: {0}." -f (Resume-Shrink -Credential $Credential)) }
    if (-not (Test-Checkpoint $script:CheckpointName)) { throw "Checkpoint '$($script:CheckpointName)' not found: run without -UpdateOnly." }
}

function Publish-NewCheckpoint {
    # The names swap first (instant), the slow disk merge of the old image comes last: there is always a usable 'clean'.
    Stop-VmGracefully   # the shrink later merges this disk: it must not carry a power cut
    Rename-VMCheckpoint -VMName $script:VmName -Name $script:CheckpointName -NewName $OldCheckpointName
    Rename-VMCheckpoint -VMName $script:VmName -Name $NewCheckpointName -NewName $script:CheckpointName
    try { Remove-StrayCheckpoint $OldCheckpointName }
    catch { Write-Warning "Could not remove '$OldCheckpointName' (the next -UpdateOnly removes it): $($_.Exception.Message)" }
}

function Restore-OldClean {
    # A failure here is only a warning: it must never hide the error (or Ctrl+C) that got us here. The next run repairs the names.
    try {
        $state = Get-SwapState
        Repair-CheckpointNames
        Restore-CleanCheckpoint -Quiet
        $name = $script:CheckpointName
        if ($state -eq 'NotPublished') { Write-Warning "Refresh not published: the VM was restored to the old '$name'." }
        else { Write-Warning "The refresh was already swapped in: the VM was restored to the NEW '$name' (state: $state); nothing to redo." }
    } catch { Write-Warning "Could not restore the old '$($script:CheckpointName)': $($_.Exception.Message)" }
}

function Read-RefreshInfo {
    # Best effort: the checkpoint is taken, so a guest that will not answer now must not stop the publish.
    param([pscredential] $Credential)
    $info = @{ Version = 'unknown'; License = [pscustomobject]@{ Days = $null; State = 'unknown' } }
    try {
        $info.Version = Get-GuestWindowsVersion -Credential $Credential
        $session = New-VmSession -Credential $Credential
        try { $info.License = Get-GuestLicense -Session $session } finally { Remove-PSSession $session -ErrorAction SilentlyContinue }
    } catch { Write-Warning "Could not read the Windows version or licence after the refresh: $($_.Exception.Message)" }
    return $info
}

# ---- Slice 493: shrink the disk file. A dynamic VHDX that is the parent of a checkpoint chain cannot be compacted, so every
# checkpoint is merged into it, it is compacted, and 'clean' is taken again from a fresh boot. Optimize-VHD -Mode
# Full/Quick/Retrim work only on a disk mounted read-only; Pretrimmed works on an unmounted one and relies on the guest's own
# ReTrim (done by the cleanup), so that is the mode used (Optimize-VHD docs, Hyper-V module on Microsoft Learn).

function Test-Elevated {
    $principal = [Security.Principal.WindowsPrincipal]::new([Security.Principal.WindowsIdentity]::GetCurrent())
    return $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}

function Assert-CompactAllowed {
    # Optimize-VHD answers 0x80070522 ("A required privilege is not held by the client") without elevation: say so before any work starts.
    if ($SkipCompact) { return }
    if (Test-Elevated) { return }
    throw 'Shrinking the disk file (Optimize-VHD) needs an elevated PowerShell (Run as administrator). Start an elevated shell, or add -SkipCompact to leave the disk file alone.'
}

function Get-DiskChain {
    # The VM's disk files, newest child first, base disk last.
    $files = @()
    $path = (Get-VMHardDiskDrive -VMName $script:VmName -ErrorAction Stop | Select-Object -First 1).Path
    while ($path) { $files += $path; $path = (Get-VHD -Path $path -ErrorAction Stop).ParentPath }   # a vanished avhdx throws: a short chain would pass for the base disk
    return ,$files   # the comma keeps a one-disk chain an array (a bare return unrolls it to a string)
}

function Get-ChainBytes {
    # Hyper-V deletes avhdx files as a merge finishes: a file that vanishes mid-read is a constant token (0), never an error.
    for ($try = 1; $try -le 3; $try++) {
        try {
            # Slice 673 item 7a: Get-DiskChain returns `,$files`, which a pipe passes on as ONE array, so `Get-Item $_` made an array and its .Length was the file COUNT
            # (2 for base + one child: "0.0 GB"). An assignment unwraps it, and the pipe then walks the files one by one.
            $chain = Get-DiskChain
            return [long]($chain | ForEach-Object { (Get-Item $_ -ErrorAction Stop).Length } | Measure-Object -Sum).Sum
        }
        catch { Start-Sleep -Milliseconds 500 }   # no-fallback: the chain changed while it was read; retried, then 0 below
    }
    return 0   # no-fallback: still unreadable; the callers treat 0 as "unknown" (a constant progress token, or a skipped shrink)
}

function Wake-VmForShutdown {
    # A Paused or Saved VM cannot be shut down as it is: bring it back to Running first. A saved state that will not start is
    # discarded (the guest then comes up as after a power cut), with a warning.
    $state = (Get-VM -Name $script:VmName).State
    if ($state -eq 'Paused') { Resume-VM -Name $script:VmName }
    elseif ($state -eq 'Saved') {
        try { Start-VM -Name $script:VmName -ErrorAction Stop }
        catch {
            Write-Warning "The saved VM state could not be resumed ($($_.Exception.Message)): discarding it."
            Remove-VMSavedState -VMName $script:VmName
        }
    }
}

function Wait-VmOff {
    param([int] $Minutes)
    $until = (Get-Date).AddMinutes($Minutes)
    while ((Get-VM -Name $script:VmName).State -ne 'Off' -and (Get-Date) -lt $until) { Start-Sleep -Seconds 3 }
    return ((Get-VM -Name $script:VmName).State -eq 'Off')
}

function Stop-VmGracefully {
    # Shut the guest down through Windows (not a power cut) so the disk the shrink merges and copies is a clean NTFS; power off, with a warning, only if Windows does not finish.
    if ((Get-VM -Name $script:VmName).State -eq 'Off') { return }
    Wake-VmForShutdown
    if ((Get-VM -Name $script:VmName).State -eq 'Off') { return }
    try { Stop-VM -Name $script:VmName -Force -ErrorAction Stop }
    catch {
        Write-Warning "Windows did not shut down cleanly ($($_.Exception.Message)): turning the VM off (power cut)."
        Stop-VM -Name $script:VmName -TurnOff -Force   # no wait: the graceful stop already failed
        return
    }
    if (Wait-VmOff -Minutes 3) { return }   # Stop-VM can return while the guest is still shutting down: give Windows time before the power cut
    Write-Warning 'Windows did not shut down within 3 minutes: turning the VM off (power cut).'
    Stop-VM -Name $script:VmName -TurnOff -Force
}

function Get-MergeState {
    # One snapshot of everything a checkpoint merge changes: checkpoints, the VM status, the disk chain and any .avhd(x) file
    # that is on disk but no longer in the chain (a merge's input, deleted when it ends). $null when the chain moved while it was read.
    try {
        $chain = Get-DiskChain
        $base = $chain[-1]
        $ownName = [IO.Path]::GetFileNameWithoutExtension($base)   # Hyper-V names this VM's checkpoint disks <base name>_<guid>.avhdx
        $files = Get-ChildItem -Path (Split-Path $base) -Filter "${ownName}_*.avhd*" -ErrorAction Stop | Select-Object -ExpandProperty FullName
        $bytes = [long]($chain | ForEach-Object { (Get-Item $_ -ErrorAction Stop).Length } | Measure-Object -Sum).Sum
    } catch { $script:MergeStateError = $_.Exception.Message; return $null }   # no-fallback: the avhdx files vanish as a merge ends; the caller polls again and throws this if it persists
    $inChain = @($chain | ForEach-Object { $_.ToLowerInvariant() })
    return [pscustomobject]@{
        Names   = @(Get-VMCheckpoint -VMName $script:VmName -ErrorAction SilentlyContinue | ForEach-Object Name)
        Merging = "$((Get-VM -Name $script:VmName).Status)" -match 'Merg'
        OnBase  = $chain.Count -eq 1
        Orphans = @($files | Where-Object { $inChain -notcontains $_.ToLowerInvariant() })
        Bytes   = $bytes
    }
}

function Step-StrayDiskFiles {
    # Fail fast (nit 6 of review pass 7): a disk file outside the chain that no merge is working on, unchanged for $StrayPollLimit polls,
    # is a stray one from an earlier failed run or a manual checkpoint; Hyper-V never deletes it, so waiting the full timeout would not help.
    param($Tracker, $Snapshot)
    $orphans = if ($Snapshot) { $Snapshot.Orphans -join ',' } else { '' }
    $same = $Snapshot -and $orphans -and -not $Snapshot.Merging -and $orphans -eq $Tracker.Last
    $Tracker.Polls = if ($same) { $Tracker.Polls + 1 } else { 0 }
    $Tracker.Last = $orphans
    if ($Tracker.Polls -ge $StrayPollLimit) { throw "Stray disk file(s) beside the base disk are not being merged (no merge running for $($Tracker.Polls) polls): $orphans. Hyper-V never deletes them: inspect and delete them, then run -UpdateOnly again." }
}

function Wait-CheckpointMerge {
    # The one wait for checkpoint merges (Remove-VMCheckpoint returns before the disk merge starts or ends). Done = no checkpoint
    # except -KeepCheckpoint, no "Merging" status, no .avhd(x) file outside the chain, and (with nothing kept) the VM on the base
    # disk, seen on two polls in a row. Progress for the stall watch = the status, the chain's bytes or the set of files changing;
    # $MergeTimeoutMin is the backstop.
    param([string[]] $KeepCheckpoint = @())
    $deadline = (Get-Date).AddMinutes($MergeTimeoutMin)
    $watch = New-StallWatch -What 'merging the checkpoints into the base disk'
    $settled = 0
    $unreadable = 0
    $stray = @{ Polls = 0; Last = '' }
    while ($true) {
        $s = Get-MergeState
        $unreadable = if ($s) { 0 } else { $unreadable + 1 }
        if ($unreadable -ge 8) { throw "The disk chain could not be read for $unreadable polls in a row: $script:MergeStateError" }
        Step-StrayDiskFiles -Tracker $stray -Snapshot $s
        $done = $s -and -not $s.Merging -and -not $s.Orphans -and -not @($s.Names | Where-Object { $KeepCheckpoint -notcontains $_ }) -and ($KeepCheckpoint -or $s.OnBase)
        $settled = if ($done) { $settled + 1 } else { 0 }
        if ($settled -ge 2) { return }
        if ((Get-Date) -ge $deadline) { throw "The checkpoint merge did not finish within $MergeTimeoutMin min." }
        $token = if ($s) { "$($s.Merging)|$($s.Bytes)|$($s.Names -join ',')|$($s.Orphans -join ',')" } else { 'chain-moving' }
        Step-StallWatch -Watch $watch -Token $token
        if ($s) { Write-Host ("  merging the checkpoints: {0} checkpoint(s), {1} merge file(s) left" -f @($s.Names).Count, @($s.Orphans).Count) }
        else { Write-Host '  merging the checkpoints: the disk chain is unreadable right now' }
        Start-Sleep -Seconds 15
    }
}

function Remove-AllCheckpoints {
    if (Get-VMCheckpoint -VMName $script:VmName -ErrorAction SilentlyContinue) {
        Write-Host 'Merging every checkpoint into the base disk, this can take several minutes...'
        Get-VMCheckpoint -VMName $script:VmName | Remove-VMCheckpoint -Confirm:$false
    }
    Wait-CheckpointMerge
}

# ---- The shrink state machine (one ordered path; the marker file beside the base disk holds the state reached):
#   started -> merged -> backup-made -> optimized -> clean-retaken -> verified -> (leftovers deleted, marker gone)
#   started   : marker written, nothing changed yet          next: merge every checkpoint into the base disk
#   merged    : one base disk, no checkpoint                  next: copy the disk aside (the backup)
#   backup-made: the backup is complete                       next: Optimize-VHD
#   optimized : the disk is compacted                         next: boot it and take 'clean'
#   clean-retaken: 'clean' exists again                       next: boot read-back (Windows Update off), stop
#   verified  : proven good                                   next: delete the backup, then the marker
#   rolled-back: the backup is back over the disk             next: take 'clean' again (then the same two steps)
# Resume-Shrink is the only recovery: it reads the marker and either finishes the remaining steps (every state except
# backup-made, whose compaction may have been cut off) or rolls back (backup over the disk, 'clean' retaken). A step that
# fails rolls back too; a rollback that fails throws, so the run fails loudly and the marker keeps the state for the next run.

function Get-ShrinkPaths {
    # The base disk and the files that sit beside it; $null for a VM with no disk.
    $chain = Get-DiskChain
    if (-not $chain) { return $null }
    $base = $chain[-1]   # the drive's own path is the newest avhdx; the marker sits beside the base, the backup beside it or in the one alternative folder
    $altBase = Join-Path (Join-Path $script:ActiveVmRoot $ShrinkAltFolder) (Split-Path $base -Leaf)
    $marker = "$base$ShrinkMarkerSuffix"
    $place = Get-ShrinkMarkerPlace $marker
    return [pscustomobject]@{
        Base = $base; Marker = $marker; MarkerTemp = "$base$ShrinkMarkerSuffix.tmp"; RestorePartial = "$base$ShrinkRestoreSuffix"
        Beside = "$base$ShrinkBackupSuffix"; BesidePartial = "$base$ShrinkBackupSuffix.partial"
        Alt = "$altBase$ShrinkBackupSuffix"; AltPartial = "$altBase$ShrinkBackupSuffix.partial"
        Place = $place   # 'beside' or 'alternative': read from the marker (Slice 673 item 6d), else chosen by Select-ShrinkBackupPlace; $null with no marker and no choice yet
        PlaceFromMarker = [bool] $place   # a place read from an earlier run's marker is chosen again at 'merged' when no copy exists yet
    }
}

function Get-ShrinkMarkerPlace {
    # The marker is "<state>" (old format: the copy is beside the disk) or "<state> <place>"; $null when there is no marker.
    param([string] $MarkerPath)
    if (-not (Test-Path $MarkerPath)) { return $null }
    $tokens = @((((Get-Content -Path $MarkerPath -Raw) + '').Trim()) -split '\s+')
    if ($tokens.Count -ge 2 -and $tokens[1] -eq 'alternative') { return 'alternative' }
    return 'beside'
}

function Get-ShrinkBackupPath {
    # The ONE place that says where the backup is: the copy that exists in either place, else the chosen place (beside the disk by default).
    # Two copies is never guessed at: the run fails with a plain line naming both files.
    param($Paths)
    $beside = Test-Path $Paths.Beside
    $alt = Test-Path $Paths.Alt
    if ($beside -and $alt) { throw "Two disk-shrink backups exist: '$($Paths.Beside)' and '$($Paths.Alt)'. The run cannot tell which one is the safe copy of the disk. Delete the one you do not trust, then run New-TestVm.ps1 -UpdateOnly again." }
    if ($alt) { return $Paths.Alt }
    if ($beside) { return $Paths.Beside }
    if ($Paths.Place -eq 'alternative') { return $Paths.Alt }
    return $Paths.Beside
}

function Get-DriveRootOf([string] $Path) { return [IO.Path]::GetPathRoot($Path) }

function Get-ShrinkState {
    param($Paths)
    if (-not (Test-Path $Paths.Marker)) { return $null }
    return @((((Get-Content -Path $Paths.Marker -Raw) + '').Trim()) -split '\s+')[0]   # the first word; the second is the place (Get-ShrinkMarkerPlace)
}

function Set-ShrinkState {
    # The marker carries the place of the copy from the first write after the choice, so it is on disk before the first byte is copied (Slice 673 item 6d).
    param($Paths, [string] $State)
    Write-Host "  shrink state: $State"
    $text = if ($Paths.Place) { "$State $($Paths.Place)" } else { $State }
    Set-Content -Path $Paths.MarkerTemp -Value $text -Encoding ASCII
    Move-Item -Path $Paths.MarkerTemp -Destination $Paths.Marker -Force   # the rename is atomic: a kill never leaves a half-written marker
    $script:ShrinkAt = $State
}

function Resolve-ShrinkState {
    # The state to resume from. A missing or unreadable marker: with a backup and no 'clean' the safe route is the rollback; with a backup and a 'clean'
    # the shrink is not proven (the marker may have been cut off while writing 'clean-retaken'), so the read-back runs before the backup goes; else start over.
    # A state that needs the backup (backup-made, optimized) but finds none means the rollback already moved it back.
    param($Paths, [string] $State)
    $hasBackup = Test-Path (Get-ShrinkBackupPath $Paths)
    if ($State -notin ($ShrinkStates + 'rolled-back')) {
        if (-not $hasBackup) { return 'started' }
        return $(if (Test-Checkpoint $script:CheckpointName) { 'clean-retaken' } else { 'backup-made' })
    }
    Assert-ShrinkBackupVisible -Paths $Paths -State $State   # Slice 673 item 6d: a copy the marker places on another drive that cannot be seen is never "already rolled back"
    if (($State -in 'backup-made', 'optimized') -and -not $hasBackup) { return 'rolled-back' }
    return $State
}

function Test-ShrinkPlaceReadable {
    param($Paths)
    return (Test-DriveRoot (Get-DriveRootOf $Paths.Alt))
}

function Test-DriveRoot([string] $Root) { return (Test-Path -LiteralPath $Root) }

function Assert-ShrinkBackupVisible {
    # The marker names 'alternative' and a state from the copy onward: the copy must be there. It is not told apart from "already restored" by its absence,
    # because the cross-drive restore writes 'rolled-back' before it deletes the copy; at 'verified' the copy may already be deleted (drive readable).
    # Nothing is changed when this throws.
    param($Paths, [string] $State)
    if ($Paths.Place -ne 'alternative' -or $State -notin 'backup-made', 'optimized', 'clean-retaken', 'verified') { return }
    $backup = Get-ShrinkBackupPath $Paths
    if (Test-Path $backup) { return }
    if ($State -eq 'verified' -and (Test-ShrinkPlaceReadable $Paths)) { return }
    throw "the shrink's safety copy should be at $backup but cannot be read (drive missing?): nothing was changed; make the drive available and run again"
}

function New-CleanFromBoot {
    # Boot the current disk and take 'clean' on the running desktop. The VM stays up: the read-back (verified) comes next.
    param([pscredential] $Credential)
    Start-VM -Name $script:VmName | Out-Null
    Wait-Desktop -Credential $Credential -BootedBefore ([datetime]::MinValue) -TimeoutMin $UpdateOnlyDesktopTimeoutMin -StallLimitMin $UpdateRebootStallMin
    Checkpoint-VM -Name $script:VmName -SnapshotName $script:CheckpointName
}

function Assert-CleanVerified {
    # Prove Windows Update is still off in the retaken 'clean' (throws otherwise), then stop gracefully: this disk is the one a later shrink copies.
    param([pscredential] $Credential)
    if ((Get-VM -Name $script:VmName).State -ne 'Running') {
        Restore-CleanCheckpoint -Start
        Wait-Desktop -Credential $Credential -BootedBefore ([datetime]::MinValue) -TimeoutMin $UpdateOnlyDesktopTimeoutMin -StallLimitMin $UpdateRebootStallMin
    }
    Assert-WindowsUpdateOff -Credential $Credential
    Stop-VmGracefully
}

function Remove-ShrinkLeftovers {
    # Last step of the machine: the backup and partial copy go first, the marker last (a stop in between resumes at 'verified' and deletes again).
    param($Paths)
    if (-not $Paths) { return }
    Assert-ShrinkBackupVisible -Paths $Paths -State 'verified'   # a copy on a drive that is gone is never stranded by deleting the marker
    foreach ($file in (Get-ShrinkBackupPath $Paths), $Paths.BesidePartial, $Paths.AltPartial, $Paths.RestorePartial, $Paths.Marker, $Paths.MarkerTemp) {   # the alternative folder itself is never deleted
        if (-not (Test-Path $file)) { continue }
        try { Remove-Item $file -Force }
        catch { Add-UpdateWarning "could not delete '$file' (the next -UpdateOnly tries again): $($_.Exception.Message)" }
    }
}

function Invoke-ShrinkStep {
    # One transition: the work that leads out of $State; returns the state reached ('done' after the last).
    param([string] $State, $Paths, [pscredential] $Credential)
    switch ($State) {
        'started'       { Remove-AllCheckpoints; return 'merged' }
        'merged'        { Set-ShrinkBackupPlaceNow $Paths; [void](Copy-DiskAside -Disk $Paths.Base -Backup (Get-ShrinkBackupPath $Paths)); return 'backup-made' }
        'backup-made'   { Write-Host 'Compacting the disk file (Optimize-VHD -Mode Pretrimmed)...'; Optimize-VHD -Path $Paths.Base -Mode Pretrimmed; return 'optimized' }
        'optimized'     { New-CleanFromBoot -Credential $Credential; return 'clean-retaken' }
        'rolled-back'   { Remove-AllCheckpoints; New-CleanFromBoot -Credential $Credential; return 'clean-retaken' }
        'clean-retaken' { Assert-CleanVerified -Credential $Credential; return 'verified' }
        'verified'      { Remove-ShrinkLeftovers $Paths; return 'done' }
    }
    throw "Unknown shrink state '$State'."
}

function Invoke-ShrinkFrom {
    # Runs the remaining transitions in order; the marker is written after each one, so it always names the last state fully reached.
    param([string] $State, $Paths, [pscredential] $Credential)
    $script:ShrinkAt = $State
    while ($State -ne 'done') {
        $State = Invoke-ShrinkStep -State $State -Paths $Paths -Credential $Credential
        if ($State -ne 'done') { Set-ShrinkState $Paths $State }
    }
}

function Undo-Shrink {
    # Roll back: stop the VM, merge every checkpoint into the base disk (a disk with a chain cannot be replaced), put the backup back
    # over it (one Move: a kill in between never leaves the VM without a disk; no backup yet means the disk is untouched), then retake 'clean'.
    param($Paths, [pscredential] $Credential)
    Assert-ShrinkBackupVisible -Paths $Paths -State $script:ShrinkAt   # before the VM is touched: a copy that cannot be seen changes nothing here
    Write-Warning "Rolling the disk shrink back (state '$script:ShrinkAt')."
    try {
        Stop-VmHard
        Remove-AllCheckpoints
        Restore-ShrinkBackup -Paths $Paths
        Set-ShrinkState $Paths 'rolled-back'
        Invoke-ShrinkFrom -State 'rolled-back' -Paths $Paths -Credential $Credential
    } catch {
        throw (Get-ShrinkFatalMessage -Paths $Paths -Reason $_.Exception.Message)
    }
}

function Get-ShrinkFatalMessage {
    param($Paths, [string] $Reason)
    return "The rollback of the disk shrink failed, there may be NO usable '$($script:CheckpointName)': $Reason. Run New-TestVm.ps1 -UpdateOnly to resume it (state kept in $($Paths.Marker))."
}

function Stop-VmHard {
    # Power off without waiting for Windows: the disk is distrusted anyway. A Saved VM has no power to cut: its saved state is discarded.
    $state = (Get-VM -Name $script:VmName).State
    if ($state -eq 'Off') { return }
    if ($state -eq 'Saved') { Remove-VMSavedState -VMName $script:VmName; return }
    Stop-VM -Name $script:VmName -TurnOff -Force
}

function Invoke-ShrinkGuarded {
    # Forward from $From; any failure rolls back (and returns 'rolled-back'); a failure of the step that retakes 'clean' after a rollback has no way out and throws.
    param([string] $From, $Paths, [pscredential] $Credential)
    try { Invoke-ShrinkFrom -State $From -Paths $Paths -Credential $Credential; return 'shrunk' }
    catch {
        if ($From -eq 'rolled-back') { throw (Get-ShrinkFatalMessage -Paths $Paths -Reason $_.Exception.Message) }
        $script:ShrinkError = $_.Exception.Message
        Write-Warning "The disk shrink failed at '$script:ShrinkAt': $script:ShrinkError"
        Undo-Shrink -Paths $Paths -Credential $Credential
        return 'rolled-back'
    }
}

function Resume-Shrink {
    # The one recovery entry point: read the marker, then finish or roll back. Returns a one-line account of what it did.
    param([pscredential] $Credential)
    $paths = Get-ShrinkPaths
    $state = Resolve-ShrinkState -Paths $paths -State (Get-ShrinkState $paths)
    $script:ShrinkAt = $state
    Write-Warning "A disk shrink was interrupted (state '$state')."
    if ($state -in 'started', 'merged', 'backup-made', 'optimized', 'rolled-back') { Stop-VmGracefully }
    # -SkipCompact or no elevation: never run Optimize-VHD (it needs elevation and the caller asked to leave the disk file alone), only roll back.
    $recoverOnly = $SkipCompact -or -not (Test-Elevated)
    $rolledBack = $true   # structured result: a reworded account never changes whether the recovery warning is raised
    if ($state -eq 'backup-made' -or ($recoverOnly -and $state -in 'started', 'merged')) {
        Undo-Shrink -Paths $paths -Credential $Credential
        $account = "rolled back from '$state'"
    } else {
        $result = Invoke-ShrinkGuarded -From $state -Paths $paths -Credential $Credential
        $rolledBack = ($result -eq 'rolled-back')
        $account = "$result, resumed from '$state'"
    }
    if ($rolledBack) { Add-UpdateWarning "An interrupted disk shrink was recovered: $account." }
    return $account
}

function Test-ShrinkInterrupted {
    # A marker or a backup beside the base disk: a shrink stopped between its start and its last step. A VM with neither (a failed full build) is not one.
    if (-not (Get-VM -Name $script:VmName -ErrorAction SilentlyContinue)) { return $false }
    try { $paths = Get-ShrinkPaths }
    catch { throw "Could not read the VM's disk chain to check for an interrupted shrink: $($_.Exception.Message)" }
    if (-not $paths) { return $false }
    $backup = Get-ShrinkBackupPath $paths   # first, so two copies fail the run plainly even when a marker is there
    return ((Test-Path $paths.Marker) -or (Test-Path $backup) -or (Test-Path $paths.BesidePartial) -or (Test-Path $paths.AltPartial))
}

function Copy-DiskAside {
    # The partial copy and the final one are in the same folder, so the closing rename is atomic on any drive; the alternative folder is made here, only when it is used.
    param([string] $Disk, [string] $Backup)
    $folder = Split-Path $Backup -Parent
    if (-not (Test-Path $folder)) { New-Item -ItemType Directory -Force -Path $folder | Out-Null }
    Write-Host ("Copying the merged disk aside ({0:N1} GB) to {1} so a failed shrink can be undone..." -f ((Get-Item $Disk).Length / 1GB), $Backup)
    Copy-Item $Disk "$Backup.partial" -Force
    Move-Item "$Backup.partial" $Backup -Force   # the rename is the "backup is complete" mark
    return $Backup
}

function Restore-ShrinkBackup {
    # Puts the backup back over the base disk, from wherever it is. Same drive: one Move (atomic, as before). Another drive: a move would be copy + delete,
    # so the marker first says 'backup-made' (any resume then rolls back again), the copy goes to a partial name beside the disk and is renamed over it
    # (atomic); with no room for a second copy the backup is copied over the disk in place. The backup is deleted last: a stop anywhere repeats the rollback.
    param($Paths)
    $backup = Get-ShrinkBackupPath $Paths
    if (-not (Test-Path $backup)) { return }
    if ((Get-DriveRootOf $backup) -eq (Get-DriveRootOf $Paths.Base)) { Move-Item $backup $Paths.Base -Force; return }
    Set-ShrinkState $Paths 'backup-made'
    $gb = (Get-Item $backup).Length / 1GB
    if ((Get-FreeBytes $Paths.Base) -ge (Get-Item $backup).Length + $ShrinkRoomExtraBytes) {
        Write-Host ("Rolling back: copying the safety copy ({0:N1} GB) from {1} to {2}, then renaming it over the disk..." -f $gb, $backup, $Paths.RestorePartial)
        Copy-Item $backup $Paths.RestorePartial -Force
        Move-Item $Paths.RestorePartial $Paths.Base -Force
    } else {
        Write-Warning 'No room for a second copy beside the disk: the backup is copied over the disk in place.'
        Write-Host ("Rolling back: copying the safety copy ({0:N1} GB) from {1} over the disk {2} in place..." -f $gb, $backup, $Paths.Base)
        Copy-Item $backup $Paths.Base -Force
    }
    Set-ShrinkState $Paths 'rolled-back'   # the disk is the copy again: a missing copy is now "deleted", never "drive missing" (Assert-ShrinkBackupVisible)
    Remove-RestoredBackup -Backup $backup
}

function Remove-RestoredBackup {
    # Deletes the copy after a cross-drive restore, for up to the same time as Remove-OldVmFiles; a file that will not go is NOT a failed rollback:
    # warn and go on (the rollback retakes 'clean'; the 'verified' step deletes the copy, found in either place, or the next -UpdateOnly does).
    param([string] $Backup)
    try { Remove-OldVmFiles -Files @($Backup) }
    catch { Add-UpdateWarning "the disk was restored from the safety copy, but the copy at '$Backup' could not be deleted (the next -UpdateOnly deletes it): $($_.Exception.Message)" }
}

function Get-ShrinkBackupChoice {
    # Pure. Where the safety copy goes: 'beside' the disk (its drive has the chain's size + 5 GB free: the rule before 6d), else 'alternative' (the other drive has
    # the same room and the disk's own drive still has MergeBytes + 5 GB for the merge), else $null with a reason that names both drives. MergeBytes is an
    # ESTIMATE (the largest child disk): the Hyper-V docs do not say how much room Remove-VMCheckpoint's merge needs.
    param([long] $ChainBytes, [long] $DiskFree, [long] $AltFree, [bool] $SameDrive, [long] $MergeBytes, [string] $DiskDrive = 'the disk drive', [string] $AltDrive = 'the other drive')
    $need = $ChainBytes + $ShrinkRoomExtraBytes
    $mergeNeed = $MergeBytes + $ShrinkRoomExtraBytes
    $head = 'not enough room on the drive to shrink the disk safely'
    if ($DiskFree -ge $need) { return [pscustomobject]@{ Place = 'beside'; Reason = $null } }
    $why = "drive $DiskDrive needs {0:N1} GB for the copy beside the disk, has {1:N1} GB free" -f ($need / 1GB), ($DiskFree / 1GB)
    if ($SameDrive) { $why += "; the other place for the copy is on the same drive" }
    elseif ($AltFree -lt $need) { $why += "; drive $AltDrive needs {0:N1} GB for the copy, has {1:N1} GB free" -f ($need / 1GB), ($AltFree / 1GB) }
    elseif ($DiskFree -lt $mergeNeed) { $why += "; the copy would go to drive $AltDrive but drive $DiskDrive still needs {0:N1} GB for the merge" -f ($mergeNeed / 1GB) }
    else { return [pscustomobject]@{ Place = 'alternative'; Reason = $null } }
    return [pscustomobject]@{ Place = $null; Reason = ("$head ($why); the cleanup inside the guest still helps the next time") }
}

function Select-ShrinkBackupPlace {
    # Decides once; sets Paths.Place and returns the reason when the shrink must not start (else $null). The beside path reads only the disk's own drive, as before 6d:
    # the other drive and the child sizes ($GetMergeBytes, a scriptblock) are read only when beside does not fit, and a failure reading them is the reason.
    param($Paths, [long] $ChainBytes, [scriptblock] $GetMergeBytes)
    $diskDrive = Get-DriveRootOf $Paths.Base
    $free = Get-FreeBytes $Paths.Base
    Write-Host ("Disk file before the shrink: {0:N1} GB; {1:N1} GB free on the drive." -f ($ChainBytes / 1GB), ($free / 1GB))
    $Paths.PlaceFromMarker = $false
    if ($free -ge $ChainBytes + $ShrinkRoomExtraBytes) { $Paths.Place = 'beside'; return $null }
    $altDrive = Get-DriveRootOf $Paths.Alt
    try {
        $altFree = if ($diskDrive -eq $altDrive) { $free } else { Get-FreeBytes $Paths.Alt }
        $merge = [long] (& $GetMergeBytes)
    } catch {
        $Paths.Place = $null
        $why = "drive $diskDrive needs {0:N1} GB for the copy beside the disk, has {1:N1} GB free" -f (($ChainBytes + $ShrinkRoomExtraBytes) / 1GB), ($free / 1GB)
        return "not enough room on the drive to shrink the disk safely ($why; the other place for the copy could not be read: $($_.Exception.Message)); the cleanup inside the guest still helps the next time"
    }
    Write-Host ("{0:N1} GB free on drive {1}." -f ($altFree / 1GB), $altDrive)
    $choice = Get-ShrinkBackupChoice -ChainBytes $ChainBytes -DiskFree $free -AltFree $altFree -SameDrive ($diskDrive -eq $altDrive) -MergeBytes $merge -DiskDrive $diskDrive -AltDrive $altDrive
    if ($choice.Place) { Write-Host "Shrink backup place: $($choice.Place)$(if ($choice.Place -eq 'alternative') { " ($($Paths.Alt))" })." }
    $Paths.Place = $choice.Place
    return $choice.Reason
}

function Set-ShrinkBackupPlaceNow {
    # A run that resumes at 'merged' with no copy yet chooses again (the place in the marker was chosen before the merge, and the room may have changed): nothing fits, or the
    # other drive cannot be read = a plain throw, which rolls back (the disk is untouched). The new place goes into the marker before the first byte is copied.
    param($Paths)
    if (($Paths.Place -and -not $Paths.PlaceFromMarker) -or (Test-Path (Get-ShrinkBackupPath $Paths))) { return }
    $reason = Select-ShrinkBackupPlace -Paths $Paths -ChainBytes (Get-Item $Paths.Base).Length -GetMergeBytes { 0 }
    if ($reason) { throw $reason }
    Set-ShrinkState $Paths 'merged'
}

function Get-LargestChildBytes {
    # The largest checkpoint (child) disk of the chain, the estimate of what the merge adds to the base disk.
    $chain = Get-DiskChain   # an assignment unwraps the one array Get-DiskChain returns
    $children = @($chain | Select-Object -SkipLast 1)
    if ($children.Count -eq 0) { return 0 }
    return [long]($children | ForEach-Object { (Get-Item $_ -ErrorAction Stop).Length } | Measure-Object -Maximum).Maximum
}

function Get-ShrinkSkipReason {
    # Why the shrink must not start (nothing is changed), or $null. Needs room for the copy; without it only this step is skipped.
    param($Paths, [long] $Before)
    if ($Before -le 0) { return 'could not read the disk file sizes' }
    $memory = Get-HostMemoryProblemForVm -Bytes (Get-VmStartupBytes)   # Slice 673 item 5: once, before the first change (the VM is Off here); after it every boot just tries Start-VM
    if ($memory) { return "the host could not start the VM again after a shrink (the published 'clean' stays as it is): $($memory.TrimEnd('.'))" }
    return (Select-ShrinkBackupPlace -Paths $Paths -ChainBytes $Before -GetMergeBytes { Get-LargestChildBytes })   # Slice 673 item 6d: the one choice of where the safety copy goes, before anything changes
}

function Start-ShrinkMachine {
    # Everything before the first change is only a warning ('skipped'): 'clean' is published and untouched. Returns the paths and the size before, or $null.
    if ($SkipCompact) { $script:ShrinkOutcome = 'skipped (-SkipCompact)'; Write-Host 'Leaving the disk file alone (-SkipCompact).'; return $null }
    try {
        Wait-CheckpointMerge -KeepCheckpoint $script:CheckpointName   # the merge of 'clean-prev' may still run: measure and remove checkpoints only after it
        $paths = Get-ShrinkPaths
        $before = Get-ChainBytes
        $reason = Get-ShrinkSkipReason -Paths $paths -Before $before
    } catch { $reason = "could not prepare ($($_.Exception.Message))" }   # no-fallback: reported through the warnings list below
    if ($reason) { $script:ShrinkOutcome = "skipped ($reason)"; Add-UpdateWarning "Disk shrink skipped, nothing was changed: $reason."; return $null }
    return [pscustomobject]@{ Paths = $paths; Before = $before }
}

function Invoke-ShrinkDisk {
    # Runs with the VM off and a published 'clean'. Skips (a warning) before the first change; after it, every failure rolls back or throws.
    param([pscredential] $Credential)
    $start = Start-ShrinkMachine
    if (-not $start) { return }
    Set-ShrinkState $start.Paths 'started'
    $result = Invoke-ShrinkGuarded -From 'started' -Paths $start.Paths -Credential $Credential
    $after = (Get-Item $start.Paths.Base).Length
    if ($result -eq 'shrunk') { $script:ShrinkOutcome = ("shrunk {0:N1} GB -> {1:N1} GB" -f ($start.Before / 1GB), ($after / 1GB)) }
    else { $script:ShrinkOutcome = "FAILED and rolled back, the old disk size stays ({0:N1} GB): {1}" -f ($after / 1GB), $script:ShrinkError; Add-UpdateWarning "The disk shrink failed and was rolled back: $script:ShrinkError" }
    Write-Host ("Disk file after the shrink: {0:N1} GB (before: {1:N1} GB)." -f ($after / 1GB), ($start.Before / 1GB))
}

function Assert-CleanPresent {
    # The last gate before any "Done": a run that ends without 'clean' fails here, loudly, and never prints a success line.
    if (Test-Checkpoint $script:CheckpointName) { return }
    throw "NO '$($script:CheckpointName)' checkpoint exists (disk shrink: $script:ShrinkOutcome). Run New-TestVm.ps1 -UpdateOnly to resume or repair it."
}

function Get-DoneState {
    # The real end state for the summary line; fails first when 'clean' is missing.
    Assert-CleanPresent
    $cleanNote = if ($script:CleanupIncomplete) { "clean (cleanup incomplete: a guest cleanup step timed out, the updates are kept; run -UpdateOnly again to cleanup)" } else { 'clean' }
    return ("the VM is {0}; checkpoint: {1}; disk shrink: {2}" -f (Get-VM -Name $script:VmName).State.ToString().ToLowerInvariant(), $cleanNote, $script:ShrinkOutcome)
}

function Update-CleanImage {
    # Monthly refresh: the old image plus this month's updates, frozen again. Anything short of a published 'clean' (error or Ctrl+C) restores the old one.
    param([pscredential] $Credential)
    Assert-UpdateOnlyReady -Credential $Credential
    $published = $false
    Assert-HostMemoryForVm -Bytes (Get-VmStartupBytes)   # Slice 673 item 5: the refresh's own first, planned start; the recoveries above never ask. Nothing has changed since Assert-UpdateOnlyReady.
    Assert-DiskRoomForVm -Root (Get-VmDiskRoot) -NeedBytes $script:RefreshDiskNeedBytes   # Slice 673 item 6 (a): same rule as the memory check; the update child disk reached 22.2 GB on 2026-12-18
    try {
        Restore-CleanCheckpoint -Start
        Wait-Desktop -Credential $Credential -BootedBefore ([datetime]::MinValue) -TimeoutMin $UpdateOnlyDesktopTimeoutMin -StallLimitMin $UpdateRebootStallMin
        Enable-GuestWindowsUpdate -Credential $Credential
        Invoke-OnlineBuild -Credential $Credential
        Disable-GuestWindowsUpdate -Credential $Credential
        Invoke-GuestCleanup -Credential $Credential
        Complete-Build -Credential $Credential -CheckpointName $NewCheckpointName
        $script:RefreshInfo = Read-RefreshInfo -Credential $Credential
        Publish-NewCheckpoint
        $published = $true
    } finally {
        if (-not $published) { Restore-OldClean }
    }
    Invoke-ShrinkDisk -Credential $Credential   # throws when the rollback fails: the new 'clean' is published, but the run must not report success
}

function Invoke-UpdateOnly {
    param([pscredential] $Credential)
    $started = Get-Date
    try { Update-CleanImage -Credential $Credential }
    finally { Write-FinalUpdateProblems -Label 'Refresh finished with a problem' }
    $state = Get-DoneState
    Write-LicenseNote -License $script:RefreshInfo.License
    Write-Host ("Done. Checkpoint '{0}' replaced; {1}. Windows: {2}. Windows Update is off. Took {3:N0} minutes." -f $script:CheckpointName, $state, $script:RefreshInfo.Version, ((Get-Date) - $started).TotalMinutes)
}

# ---- main ----
if ($MyInvocation.InvocationName -eq '.') { return }   # dot-sourced for tests: functions only
if ($UpdateOnly -and ($Force -or $IsoPath -or $SkipUpdates)) { throw '-UpdateOnly cannot be combined with -Force, -IsoPath or -SkipUpdates (it never rebuilds or downloads, and exists to install updates).' }
Assert-CompactAllowed
if ($UpdateOnly) {
    $updateCredential = Get-VmCredential
    Enter-VmLock
    try { Invoke-UpdateOnly -Credential $updateCredential } finally { Exit-VmLock }
    return
}
$credential = Get-VmCredential
$iso = if ($IsoPath) { $IsoPath } else { Get-EvalIso -Dir (Join-Path $VmRoot 'media') }
$answerIso = Join-Path $VmRoot 'media\answer.iso'
Enter-VmLock
try {
    Assert-HostMemoryForVm -Bytes $script:VmMemoryBytes   # Slice 673 item 5: the new VM gets the build's size; an old VM that still holds memory is about to be deleted (check skipped)
    $oldFiles = Get-OldVmFilesForBuild   # read once, before the old VM is touched; the reclaim sum, the pre-check and the delete all use this list
    Assert-DiskRoomForVm -Root ([IO.Path]::GetPathRoot($VmStorageDir)) -NeedBytes $script:BuildDiskNeedBytes -ReclaimBytes (Get-ReclaimableVmBytes -OldFiles $oldFiles)   # Slice 673 item 6 (a): the drive the new disk goes to
    # Everything that can fail cheaply runs before the old VM is deleted. An interrupted build leaves the old answer ISO
    # in the VM's DVD drive, which locks the file, so it is ejected first.
    if (Get-VM -Name $script:VmName -ErrorAction SilentlyContinue) { Get-VMDvdDrive -VMName $script:VmName | Where-Object Path -eq $answerIso | Set-VMDvdDrive -Path $null }
    New-AnswerIso -Dir (Join-Path $VmRoot 'media') -IsoFile $answerIso -Credential $credential
    Assert-NewDiskPathFree -DiskPath (Join-Path $VmStorageDir 'disk.vhdx') -OldFiles $oldFiles   # before the old VM is touched
    Remove-ExistingVm -Files $oldFiles
    Assert-NewDiskPathFree -DiskPath (Join-Path $VmStorageDir 'disk.vhdx') -AfterDelete
    New-Item -ItemType Directory -Force -Path $VmStorageDir | Out-Null
    New-VmShell -VhdPath (Join-Path $VmStorageDir 'disk.vhdx') -InstallIso $iso -AnswerIso $answerIso

    Write-Host 'Starting the install (no window; takes 15-30 minutes; Ctrl+C stops waiting, the VM keeps installing)...'
    Start-VM -Name $script:VmName
    Send-BootKeys
    Wait-Provisioned -Credential $credential
    Complete-Guest -Credential $credential
    Invoke-OnlineBuild -Credential $credential
    Disable-GuestWindowsUpdate -Credential $credential
    Invoke-GuestCleanup -Credential $credential
    Complete-Build -Credential $credential
    $windowsVersion = Get-GuestWindowsVersion -Credential $credential
    Stop-VmGracefully
    try { Invoke-ShrinkDisk -Credential $credential }
    finally { Write-FinalUpdateProblems -Label 'Build finished with a problem' }
    $doneState = Get-DoneState
    if (-not $IsoPath -and -not $KeepIso) { Remove-Item $iso -Force -ErrorAction SilentlyContinue; Write-Host "Deleted the downloaded ISO ($iso); -KeepIso keeps it." }
    Write-Host "Done. Checkpoint '$($script:CheckpointName)' taken; $doneState. Windows: $windowsVersion. Windows Update is off; evaluation licence runs out in 90 days."
} finally {
    # The answer ISO holds the VM password: detach it (if the VM still holds it) and delete it on every path.
    if (Get-VM -Name $script:VmName -ErrorAction SilentlyContinue) { Get-VMDvdDrive -VMName $script:VmName -ErrorAction SilentlyContinue | Set-VMDvdDrive -Path $null -ErrorAction SilentlyContinue }
    Remove-Item $answerIso -Force -ErrorAction SilentlyContinue
    Exit-VmLock
}
