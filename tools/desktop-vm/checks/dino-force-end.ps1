# after: dino-launch
# Slice 720 part B: Dino Reader ended by force opens again, a test package keeps no crash report files, and a second copy leaves the first one working. Opt-in (-Check dino-force-end), not in the default Dino list.
# In order: end the app by force on the shelf and start it again; search the package's data for anything the crash reporter keeps; open a second copy, close it, the first still responds; close the last window, the process exits; start the app again for a later check.
# What it cannot prove: that a Store install records the forced end and sends a report. This package is side-loaded and the harness also sets READTHESTUPIDTEXT_NO_USAGE, so the reporter must keep nothing here (it does not say which of the two closed the gate).
# The one file it must leave is crashes\instance.lock: the reporter opens it before it reads the gate, on every build. The check deletes it after the forced end and fails unless the restart writes it again, so a run where the reporter never started, or a search of the wrong folder, does not pass.
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$TimeLimitSec = 115          # the whole check, whatever the single steps may still wait
$WindowTimeoutSec = 30
$ExitTimeoutSec = 30
$SteadySec = 5               # how long both copies must stay alive and responding
$DataFolders = @('LocalState', 'LocalCache')
# The reporter's own names: CrashReporter.cs (crashes, reported.txt), CrashPlatform.cs (instance.lock), PendingCrashStore.cs, RollingLogFile.cs, LaunchFacts.cs.
$CrashFolderName = 'crashes'
$InstanceLockName = 'instance.lock'
$KeptNames = @('running.marker', 'pending-*.json*', 'log-a.txt', 'log-b.txt', 'launch-facts*.json*', 'last-unclean-tail.txt', 'unclean-awaiting-exit-counts.txt', 'reported.txt')
$Clock = [System.Diagnostics.Stopwatch]::StartNew()

function Wait-Step {
    # Wait-Until, cut short when the whole check runs out of time.
    param([Parameter(Mandatory)] [scriptblock] $Condition, [int] $TimeoutSec, [string] $Failure)
    $left = [int]($TimeLimitSec - $Clock.Elapsed.TotalSeconds)
    if ($left -lt 1) { throw "FAIL the check ran over its $TimeLimitSec s before: $Failure" }
    return Wait-Until $Condition ([math]::Min($TimeoutSec, $left)) "FAIL $Failure"
}

function Get-DinoIds { return @(Get-Process -Name 'DinoReader.App' -ErrorAction SilentlyContinue | ForEach-Object Id) }

function Get-WindowOf {
    param([int] $ProcessId)
    return Get-AppWindows 'DinoReader.App' | Where-Object { $_.Current.ProcessId -eq $ProcessId } | Select-Object -First 1
}

function Test-ShelfShown {
    param([int] $ProcessId)
    try {
        $w = Get-WindowOf $ProcessId
        return [bool]($w -and (Find-UiaVisibleById $w 'GalleryTitle'))
    } catch { return $false }   # a window that opens or closes during the read: not shown yet, the caller polls again
}

function Test-Responding {
    # A fresh process object each time: Responding is cached on the object. A process with no window counts as responding for Windows, so the window is asked for too.
    param([int] $ProcessId)
    $p = Get-Process -Id $ProcessId -ErrorAction SilentlyContinue
    return [bool]($p -and $p.MainWindowHandle -ne [IntPtr]::Zero -and $p.Responding)
}

function Start-DinoCopy {
    # Starts the app and returns the id of the new process once its window shows the shelf. WinUI opens a new process and window on every launch.
    param($Package, [string] $What)
    $before = @(Get-DinoIds)
    Start-PackagedApp $Package
    return Wait-Step { Get-DinoIds | Where-Object { $before -notcontains $_ -and (Test-ShelfShown $_) } | Select-Object -First 1 } $WindowTimeoutSec "$What did not show the shelf"
}

function Stop-DinoByForce {
    param([int] $ProcessId)
    Stop-Process -Id $ProcessId -Force
    Wait-Step { @(Get-DinoIds).Count -eq 0 } 10 'Dino Reader was still running after it was ended by force' | Out-Null
}

function Close-DinoCopy {
    # An ordinary close of that copy's own window; the process must be gone after it.
    param([int] $ProcessId, [string] $What)
    $w = Get-WindowOf $ProcessId
    if (-not $w) { throw "FAIL $What has no window to close" }
    $w.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close()
    Wait-Step { (Get-DinoIds) -notcontains $ProcessId } $ExitTimeoutSec "$What did not exit after its window was closed" | Out-Null
}

function Get-PackageDataFiles {
    # Every file under the package's LocalState and LocalCache. A folder that cannot be read throws, since it could hide a file; one that vanished during the search does not.
    param($Package)
    $base = Join-Path $env:LOCALAPPDATA "Packages\$($Package.PackageFamilyName)"
    foreach ($name in $DataFolders) {
        $folder = Join-Path $base $name
        if (-not (Test-Path -LiteralPath $folder)) { throw "FAIL the package has no $folder to search" }
        $problems = @()
        Get-ChildItem -LiteralPath $folder -Recurse -Force -File -ErrorAction SilentlyContinue -ErrorVariable problems
        $unread = @($problems | Where-Object { $_.CategoryInfo.Category -ne 'ObjectNotFound' })
        if ($unread.Count) { throw "FAIL could not search all of ${folder}: $($unread[0])" }
    }
}

function Test-InstanceLock {
    param($File)
    return $File.Name -eq $InstanceLockName -and $File.Directory.Name -eq $CrashFolderName
}

function Remove-InstanceLock {
    # The lock stays on disk after a run; without this one left by an earlier start would pass for the next one's.
    param($Package)
    @(Get-PackageDataFiles $Package) | Where-Object { Test-InstanceLock $_ } | ForEach-Object { Remove-Item -LiteralPath $_.FullName -Force -ErrorAction Stop }
}

function Test-KeptFile {
    # True for one of the reporter's names anywhere, and for any file at all below its crashes folder except the instance lock.
    param($File)
    if (@($KeptNames | Where-Object { $File.Name -like $_ }).Count) { return $true }
    return $File.FullName -like "*\$CrashFolderName\*" -and $File.Name -ne $InstanceLockName
}

function Assert-NothingKept {
    # Returns what was searched, for the pass message.
    param($Package, [string] $When)
    $files = @(Get-PackageDataFiles $Package)
    $locks = @($files | Where-Object { Test-InstanceLock $_ })
    $searched = "$($files.Count) files under $($DataFolders -join ' and ') of $($Package.PackageFamilyName), for $($KeptNames -join ', ') and anything else in a $CrashFolderName folder"
    if (-not $locks.Count) { throw "FAIL ${When}: no $CrashFolderName\$InstanceLockName, so the crash reporter did not start or keeps its files elsewhere; searched $searched" }
    $kept = @($files | Where-Object { Test-KeptFile $_ } | ForEach-Object FullName)
    if ($kept.Count) { throw "FAIL ${When}: a test package kept crash report files: $($kept -join '; '); searched $searched" }
    return "$searched; reporter folder $($locks[0].DirectoryName)"
}

function Assert-BothSteady {
    param([int] $First, [int] $Second)
    Wait-Step { (Test-Responding $First) -and (Test-Responding $Second) } 15 'the two copies were not both alive and responding' | Out-Null
    $until = (Get-Date).AddSeconds($SteadySec)
    while ((Get-Date) -lt $until) {
        foreach ($id in $First, $Second) {
            if (-not (Test-Responding $id)) { throw "FAIL copy $id (first $First, second $Second) stopped or no longer responds while both were open" }
        }
        Start-Sleep -Milliseconds 500
    }
}

function Test-ForcedEnd {
    param($Package)
    $running = @(Get-DinoIds)
    if ($running.Count -ne 1) { throw "FAIL expected one running Dino Reader from dino-launch, found $($running.Count)" }
    Wait-Step { Test-ShelfShown $running[0] } 10 'the shelf was not showing before the forced end' | Out-Null

    Stop-DinoByForce $running[0]
    Assert-NothingKept $Package 'after the forced end' | Out-Null   # before the restart, which would clear what the ended run left
    Remove-InstanceLock $Package
    $from = $Clock.Elapsed.TotalSeconds
    $first = Start-DinoCopy $Package 'Dino Reader started after the forced end'
    $took = [int]($Clock.Elapsed.TotalSeconds - $from)
    Assert-NothingKept $Package 'after the restart' | Out-Null
    return @{ First = $first; Took = $took }
}

function Test-SecondCopy {
    param($Package, [int] $First)
    $second = Start-DinoCopy $Package 'the second copy'
    Assert-BothSteady $First $second
    Close-DinoCopy $second 'the second copy'
    # The shelf read asks the app's UI thread; Responding alone turns false only after about 5 s of hang and says nothing about a blank window.
    Wait-Step { (Test-Responding $First) -and (Test-ShelfShown $First) } 10 'the first copy stopped, no longer responds or no longer shows the shelf after the second one was closed' | Out-Null
    return $second
}

function Restore-OneCopy {
    # Whatever happened, later checks start from one running copy: end the extra ones, and start one when none runs. It never throws, so it cannot hide the error that got us here
    # nor fail a check that passed; a copy it cannot bring back is a warning, and the next check's own wait names it.
    param($Package)
    try {
        $ids = @(Get-DinoIds)
        $ids | Select-Object -Skip 1 | ForEach-Object { Stop-Process -Id $_ -Force -ErrorAction SilentlyContinue }
        if (-not $ids.Count) {
            Start-PackagedApp $Package
            Wait-Until { @(Get-DinoIds).Count -ge 1 } $WindowTimeoutSec 'no Dino Reader copy after the clean-up' | Out-Null
        }
    } catch {
        Write-Warning "dino-force-end clean-up could not leave one copy running: $($_.Exception.Message)"
    }
}

Invoke-Check -ResultFile $ResultFile -Body {
    $pkg = Get-InstalledPackage $PackageName
    try {
        $restart = Test-ForcedEnd $pkg
        $second = Test-SecondCopy $pkg $restart.First
        Close-DinoCopy $restart.First 'the last copy'
        $searched = Assert-NothingKept $pkg 'after the last window was closed'
        $last = Start-DinoCopy $pkg 'Dino Reader started for the later checks'
        "shelf back $($restart.Took) s after the forced end; second copy ($second) beside the first ($($restart.First)) for $SteadySec s, first still responding and showing the shelf after it closed; last window closed and the process exited; running again ($last); $([int]$Clock.Elapsed.TotalSeconds) s in all. Nothing kept; searched 3 times, last: $searched"
    } finally {
        Restore-OneCopy $pkg
    }
}
