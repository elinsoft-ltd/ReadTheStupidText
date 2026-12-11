<#
.SYNOPSIS
  One-time owner step (Slice 600): registers the on-demand scheduled task "Rtst-DesktopVm-Refresh" that runs
  New-TestVm.ps1 -UpdateOnly with the highest privileges, so a session (never elevated) can start the VM refresh with
  Start-ElevatedRefresh.ps1.

.DESCRIPTION
  Run it in an ELEVATED PowerShell 7 shell:
      pwsh -NoProfile -File <repo>\tools\desktop-vm\Register-ElevatedRunner.ps1
  What the task runs is NOT the repo checkout (a session can edit that): registration copies New-TestVm.ps1, _common.ps1 and
  autounattend.template.xml into %ProgramData%\RtstDesktopVm\runner (ACL: SYSTEM and Administrators only, inheritance removed)
  and writes the fixed wrapper run-refresh.ps1 beside them. The task has no trigger (on demand only) and runs that wrapper
  as the registering user at the highest run level (the owner must be logged on, hidden window). The wrapper runs the copied
  `New-TestVm.ps1 -UpdateOnly` in a child pwsh and always writes result.txt ("EXIT <code>") into
  %ProgramData%\RtstDesktopVm\logs (SYSTEM and Administrators write, Users read), next to refresh.log.
  RE-RUN THIS SCRIPT after New-TestVm.ps1, _common.ps1 or autounattend.template.xml change: it replaces the copy and the task.
  -DryRun prints the task definition and registers nothing (no elevation needed; used by the self-check).
#>
param(
    [switch] $DryRun
)
$ErrorActionPreference = 'Stop'

# Keep TaskName and the folder names in sync with Start-ElevatedRefresh.ps1.
$TaskName = 'Rtst-DesktopVm-Refresh'
$RootName = 'RtstDesktopVm'
$ExecutionLimitHours = 8   # the task is killed at this limit; Start-ElevatedRefresh.ps1 waits longer by default (500 min)
# Trust boundary: the copied files are admin-only, but New-TestVm.ps1 -UpdateOnly (run elevated) still reads user-writable data
# (_common.ps1 defaults to D:\ReadTheStupidText-worktrees\_desktop-vm and D:\secrets\...); that data is trusted input.
# Only these are copied. New-TestVm.ps1 -UpdateOnly uses only the VM helpers of _common.ps1 (checked 2026-12-10 against its
# calls), never the repo-relative ones (Get-PackCatalogUrl resolves $PSScriptRoot\..\.., Get-HostPackZip uses Get-WorktreesRoot,
# defined nowhere here). If -UpdateOnly ever needs one of those, copy what it needs here.
$CopiedFiles = @('New-TestVm.ps1', '_common.ps1', 'autounattend.template.xml')
$SidSystem = '*S-1-5-18'
$SidAdmins = '*S-1-5-32-544'
$SidUsers = '*S-1-5-32-545'

function Get-ElevatedRefreshSpec {
    # Pure: builds the task definition from the ProgramData root; touches nothing.
    param([string] $Root, [string] $PwshPath)
    $runnerDir = Join-Path $Root 'runner'
    $wrapper = Join-Path $runnerDir 'run-refresh.ps1'
    return [pscustomobject]@{
        TaskName  = $TaskName
        Execute   = $PwshPath
        Argument  = "-NoProfile -NonInteractive -WindowStyle Hidden -File `"$wrapper`""
        RunnerDir = $runnerDir
        LogDir    = Join-Path $Root 'logs'
        Root      = $Root
        RunLevel  = 'Highest'
        Trigger   = 'none (on demand)'
    }
}

function Get-WrapperText {
    # The fixed script the task runs (lives in the admin-only runner folder). It never takes a parameter.
    return @'
$ErrorActionPreference = 'Stop'
$logDir = Join-Path (Split-Path $PSScriptRoot -Parent) 'logs'
$log = Join-Path $logDir 'refresh.log'
$result = Join-Path $logDir 'result.txt'
$code = 1
$logDirOk = $false
try {
    if ((Get-Item -LiteralPath $logDir -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Refusing to write through the link $logDir." }
    $logDirOk = $true
    foreach ($file in $log, $result) {
        if (Test-Path -LiteralPath $file) {
            if ((Get-Item -LiteralPath $file -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Refusing to write through the link $file." }
            Remove-Item -LiteralPath $file -Force
        }
    }
    $child = Join-Path $PSHOME 'pwsh.exe'
    # Only machine-wide module folders: a user-level or inherited PSModulePath would autoload a planted module as admin.
    $env:PSModulePath = (Join-Path $PSHOME 'Modules'), (Join-Path $env:ProgramFiles 'PowerShell\Modules'), (Join-Path $env:windir 'System32\WindowsPowerShell\v1.0\Modules') -join ';'
    & $child -NoProfile -NonInteractive -File (Join-Path $PSScriptRoot 'New-TestVm.ps1') -UpdateOnly *>&1 | Out-File -LiteralPath $log -Encoding utf8
    $code = $LASTEXITCODE
}
catch {
    if ($logDirOk) { "WRAPPER ERROR: $($_ | Out-String)" | Out-File -LiteralPath $log -Encoding utf8 -Append }
    $code = 1
}
finally {
    if ($logDirOk) {
        $tmp = Join-Path $logDir 'result.tmp'
        Set-Content -LiteralPath $tmp -Value ('EXIT ' + $code)
        Move-Item -LiteralPath $tmp -Destination $result -Force
    }
}
'@
}

function Test-Elevated {
    $id = [Security.Principal.WindowsIdentity]::GetCurrent()
    return ([Security.Principal.WindowsPrincipal]::new($id)).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}

function Invoke-Icacls {
    param([string[]] $IcaclsArgs)
    & icacls.exe @IcaclsArgs | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "icacls $($IcaclsArgs -join ' ') failed with exit code $LASTEXITCODE." }
}

function Lock-Folder {
    # Owner Administrators, no inherited rights; SYSTEM and Administrators full control, plus read for Users when asked.
    param([string] $Path, [switch] $UsersRead)
    Invoke-Icacls @($Path, '/setowner', $SidAdmins)
    Invoke-Icacls @($Path, '/inheritance:r', '/grant:r', "${SidSystem}:(OI)(CI)F", "${SidAdmins}:(OI)(CI)F")
    if ($UsersRead) { Invoke-Icacls @($Path, '/grant:r', "${SidUsers}:(OI)(CI)RX") }
}

function New-CleanFolder {
    # A folder a user may have pre-created (or turned into a link) is removed first, so only this script's own folder is used.
    param([string] $Path)
    if (Test-Path -LiteralPath $Path) { Remove-Item -LiteralPath $Path -Recurse -Force }
    New-Item -ItemType Directory -Path $Path | Out-Null
}

function Install-RunnerFiles {
    param($Spec, [string] $SourceDir)
    New-CleanFolder $Spec.Root
    Lock-Folder $Spec.Root -UsersRead
    New-Item -ItemType Directory -Path $Spec.RunnerDir | Out-Null
    Lock-Folder $Spec.RunnerDir
    New-Item -ItemType Directory -Path $Spec.LogDir | Out-Null
    foreach ($name in $CopiedFiles) { Copy-Item -LiteralPath (Join-Path $SourceDir $name) -Destination $Spec.RunnerDir }
    Set-Content -LiteralPath (Join-Path $Spec.RunnerDir 'run-refresh.ps1') -Value (Get-WrapperText)
}

function Register-ElevatedRefreshTask {
    param($Spec)
    $action = New-ScheduledTaskAction -Execute $Spec.Execute -Argument $Spec.Argument
    $principal = New-ScheduledTaskPrincipal -UserId ([Security.Principal.WindowsIdentity]::GetCurrent().Name) -LogonType Interactive -RunLevel Highest
    $settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit (New-TimeSpan -Hours $ExecutionLimitHours) -MultipleInstances IgnoreNew
    Register-ScheduledTask -TaskName $Spec.TaskName -Action $action -Principal $principal -Settings $settings -Force | Out-Null
}

function Test-AdminOnlyWrite {
    # True when only SYSTEM, Administrators, TrustedInstaller and the owner-less CREATOR OWNER may write to $Path (a file or a folder).
    param([string] $Path)
    $trusted = @('S-1-5-18', 'S-1-5-32-544', 'S-1-3-0', 'S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464')
    $writeMask = [Security.AccessControl.FileSystemRights]'WriteData, AppendData, WriteAttributes, WriteExtendedAttributes, Delete, DeleteSubdirectoriesAndFiles, ChangePermissions, TakeOwnership'
    $acl = Get-Acl -LiteralPath $Path
    $ownerSid = $acl.GetOwner([Security.Principal.SecurityIdentifier]).Value
    if ($ownerSid -notin $trusted) { return $false }
    foreach ($rule in $acl.GetAccessRules($true, $true, [Security.Principal.SecurityIdentifier])) {
        if ($rule.AccessControlType -ne 'Allow' -or $rule.IdentityReference.Value -in $trusted) { continue }
        if ($rule.FileSystemRights -band $writeMask) { return $false }
    }
    return $true
}

function Get-SafePwshPath {
    # The pwsh.exe the elevated task may run: this shell's, or the machine-wide install, and only when its file and folder are
    # admin-only (a user-writable copy, e.g. under WindowsApps or a per-user folder, would hand elevated code to a non-admin).
    $candidates = @((Get-Process -Id $PID).Path, (Join-Path $env:ProgramFiles 'PowerShell\7\pwsh.exe')) | Select-Object -Unique
    foreach ($path in $candidates) {
        if (-not (Test-Path -LiteralPath $path)) { continue }
        $safe = Test-AdminOnlyWrite $path
        # Every folder above it too, up to (not including) the drive root, whose default ACL lets users create folders.
        for ($dir = Split-Path $path -Parent; $safe -and (Split-Path $dir -Parent); $dir = Split-Path $dir -Parent) { $safe = Test-AdminOnlyWrite $dir }
        if ($safe) { return $path }
    }
    return $null
}

$pwsh = Get-SafePwshPath
if ($DryRun) {
    $dry = Get-ElevatedRefreshSpec -Root (Join-Path $env:ProgramData $RootName) -PwshPath $pwsh
    $dry | Add-Member -NotePropertyName PwshIsAdminOnly -NotePropertyValue ([bool] $pwsh)
    $dry | ConvertTo-Json
    exit 0
}
if (-not $pwsh) {
    [Console]::WriteLine('FAIL: no admin-only pwsh.exe found (this shell''s copy, or C:\Program Files\PowerShell\7\pwsh.exe, must not be writable by non-admins). The elevated task would run user-writable code. Install the machine-wide PowerShell 7 (elevated): winget install --id Microsoft.PowerShell --installer-type wix --scope machine, then run this script again from it.')
    exit 1
}
$spec = Get-ElevatedRefreshSpec -Root (Join-Path $env:ProgramData $RootName) -PwshPath $pwsh
if (-not (Test-Elevated)) {
    [Console]::WriteLine('FAIL: this must run in an elevated PowerShell 7 shell (Run as administrator): pwsh -NoProfile -File "' + $PSCommandPath + '"')
    exit 1
}
$existing = Get-ScheduledTask -TaskName $spec.TaskName -ErrorAction SilentlyContinue
if ($existing -and [string]$existing.State -in 'Running', 'Queued') {
    [Console]::WriteLine("FAIL: '$($spec.TaskName)' is running a refresh now; registering again would delete its runner folder. Wait for it to finish.")
    exit 1
}
Install-RunnerFiles -Spec $spec -SourceDir $PSScriptRoot
Register-ElevatedRefreshTask -Spec $spec
$registered = Get-ScheduledTask -TaskName $spec.TaskName
[Console]::WriteLine("OK: task '$($spec.TaskName)' registered (state $($registered.State), run level $($registered.Principal.RunLevel)). Runner copy: $($spec.RunnerDir). Log folder: $($spec.LogDir)")
[Console]::WriteLine("The task launches $pwsh (baked in now): after a PowerShell update, run this script again.")
[Console]::WriteLine('Start it from a session with: pwsh -NoProfile -File "' + (Join-Path $PSScriptRoot 'Start-ElevatedRefresh.ps1') + '"')
