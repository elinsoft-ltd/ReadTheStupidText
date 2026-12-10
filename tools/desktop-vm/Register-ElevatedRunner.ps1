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
$ExecutionLimitHours = 8   # Start-ElevatedRefresh.ps1 waits this long by default (480 min): above update + merge + shrink + reboot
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
try {
    if ((Get-Item -LiteralPath $logDir -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Refusing to write through the link $logDir." }
    foreach ($file in $log, $result) {
        if (Test-Path -LiteralPath $file) {
            if ((Get-Item -LiteralPath $file -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Refusing to write through the link $file." }
            Remove-Item -LiteralPath $file -Force
        }
    }
    $child = Join-Path $PSHOME 'pwsh.exe'
    & $child -NoProfile -NonInteractive -File (Join-Path $PSScriptRoot 'New-TestVm.ps1') -UpdateOnly *>&1 | Out-File -LiteralPath $log -Encoding utf8
    $code = $LASTEXITCODE
}
catch {
    "WRAPPER ERROR: $($_ | Out-String)" | Out-File -LiteralPath $log -Encoding utf8 -Append
    $code = 1
}
finally {
    $tmp = Join-Path $logDir 'result.tmp'
    Set-Content -LiteralPath $tmp -Value ('EXIT ' + $code)
    Move-Item -LiteralPath $tmp -Destination $result -Force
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

$pwsh = (Get-Process -Id $PID).Path
$spec = Get-ElevatedRefreshSpec -Root (Join-Path $env:ProgramData $RootName) -PwshPath $pwsh
if ($DryRun) {
    $spec | ConvertTo-Json
    exit 0
}
if (-not (Test-Elevated)) {
    [Console]::WriteLine('FAIL: this must run in an elevated PowerShell 7 shell (Run as administrator): pwsh -NoProfile -File "' + $PSCommandPath + '"')
    exit 1
}
$existing = Get-ScheduledTask -TaskName $spec.TaskName -ErrorAction SilentlyContinue
if ($existing -and $existing.State -eq 'Running') {
    [Console]::WriteLine("FAIL: '$($spec.TaskName)' is running a refresh now; registering again would delete its runner folder. Wait for it to finish.")
    exit 1
}
Install-RunnerFiles -Spec $spec -SourceDir $PSScriptRoot
Register-ElevatedRefreshTask -Spec $spec
$registered = Get-ScheduledTask -TaskName $spec.TaskName
[Console]::WriteLine("OK: task '$($spec.TaskName)' registered (state $($registered.State), run level $($registered.Principal.RunLevel)). Runner copy: $($spec.RunnerDir). Log folder: $($spec.LogDir)")
[Console]::WriteLine("The task launches $pwsh (baked in now): after a PowerShell update, run this script again.")
[Console]::WriteLine('Start it from a session with: pwsh -NoProfile -File "' + (Join-Path $PSScriptRoot 'Start-ElevatedRefresh.ps1') + '"')
