<#
.SYNOPSIS
  Runs the Maestro flows of one app (.maestro/<app>/*.yaml) on the warm emulator and prints pass/fail only (Slice 162).
.DESCRIPTION
  Maestro is found in $env:MAESTRO_HOME, else <worktrees folder>\.tools\maestro (shared by all worktrees).
  A flow may start with comment lines `# expect-log: <text>`: after the flow ends, each text must appear in the
  RTST-TEST logcat lines (the Debug-only markers) within -LogTimeoutSeconds. Failures print the last lines of Maestro's output.
  Slice 595: `# expect-no-log: <text>` must not appear in the flow's RTST-TEST lines; `# expect-log-once: <text>` appears, and never twice from one app start.
  `# expect-crash: <why>` = the flow kills the app once on purpose: that one death is no failure (a second one, or an ANR, still is).
  The debug app must already be installed (install-debug.ps1 -App rtst|dino); -Install does that first.
  Slice 180: -App auto runs only the apps the change touches (tools/test-targets.ps1) and prints the ones it skipped and why;
  -Instance 1|2|3|tablet picks the emulator (default 1; start it with start-warm.ps1 -Instance n; 3 or tablet is the tablet AVD RTST_Tablet).
  Slice 242: -NoBuild (or RTST_NO_BUILD=1) starts no build anywhere in the run: a cache miss prints the "cache missed" line and exits 6 (with -App auto: 6 unless a run really failed, then 1).
  Slice 212: before every flow the emulator is woken and its keyguard dismissed; a flow whose header says `# needs: cellular-only` runs with Wi-Fi off (mobile data
  on) and Wi-Fi is switched back on after it, also when it fails.
  Slice 530: a flow whose header says `# needs: unmetered` runs with the emulator Wi-Fi connected (`cmd wifi connect-network AndroidWifi open`, checked in `dumpsys connectivity`, the flow fails if it does not join within 15 s) and mobile data off (so the app reads an Unmetered link), and after it, also when it fails, mobile data is switched back on and the saved AndroidWifi network is forgotten (a warning prints for each step that fails); the lint rejects it together with `cellular-only`, and the phone runner refuses it.
  Slice 532: a flow whose header says `# needs: slow-link` runs with its DOWNLOAD held, not the link: `adb root`, then a `tc` ingress police on wlan0 starts when logcat shows
  `[Prefetch] downloading` and is removed after -HoldSeconds (default 20) and after the flow, also when it fails (`DOWNLOAD HOLD:` lines say which path ran). The link itself is throttled
  (-NetSpeed kbit/s, -NetDelay) only when you pass one, and reset to full/none after the flow; Wi-Fi is not changed. The phone runner skips such flows.
  No flow has this header since Slice 701 part A, which also removed the line `[Prefetch] downloading` from the app: see $script:DownloadHoldMarker in common.ps1 before writing a new one.
  Slice 207: lint-flows.ps1 runs first and stops the run when it finds a problem. A lease on the emulator (tools/lease-common.ps1, owner from
  $env:RTST_DEVICE_OWNER, else $env:RTST_PHONE_OWNER, else run-flows-<pid>) keeps two runs off one serial: the second prints `LEASE waiting on <owner>`
  once a minute for up to -LeaseWaitMinutes (default 15), then exits 4 naming the holder.
  Slice 215: before every flow, and after a failed one, `pm path android` must answer and sys.boot_completed must be 1. If not, it prints `EMULATOR UNHEALTHY: <what>`, saves
  evidence (crash log, dumpsys meminfo, host free RAM and the qemu working set) under maestro-out\i<n>\unhealthy-*, restarts the emulator from a neutral folder and runs the flow once more.
  The second unhealthy check of a run exits 5 naming it.
  Slice 389: Maestro needs a JDK (17 or newer); the preflight keeps a valid JAVA_HOME, else picks an installed one for this process, else accepts `java` on PATH, else prints `JDK not found` and exits 7
  (a host tooling problem: install a JDK, do not restart the emulator).
  Slice 225: -Flow takes a flow name (`-Flow record-page-shows-words`); a path to the yaml is reduced to its name. It also finds a flow under .maestro/<app>/needs-file/ (run by name only; push its file first).
  The install check reads `pm list packages` one line per package; a stale Maestro driver is force-stopped before the ANR-dialog UI dump.
  Slice 241: (1) when a failed flow shows the app crashed or hit an ANR (crash buffer / ActivityManager), the remaining flows are NOT RUN (reported with the crash lines) instead of each waiting out
  its timeouts. (2) The emulator boots from its clean snapshot (start-warm.ps1; -ColdBoot skips it). (3) On a build cache miss the emulator boots while the APK builds. (4) One call runs every requested
  flow (-Flow takes a comma list); with -Split (or RTST_SPLIT=1) and 4 or more flows the second half runs at the same time on emulator 2 (booted and installed then, stopped after). The split is opt-in
  (default: one emulator, Slice 207's limit); emulator 2 gets 180 s to boot, then its flows run on emulator 1 instead.
  ClaudeSkills Slice 111: -Budget <minutes> (1 to 120) is a hard end for the whole run, counted from the start of this script: the lint, the lease wait, the install, the emulator start, the preflight,
  reruns and saving evidence all count; only building the APK does not (its time is added to the end). At the end the flow that runs is stopped with its Maestro processes, the cleanup runs, the summary
  lists the cut flow as TIMEOUT (budget) and the flows that never started as NOTRUN (budget), and the run exits 9 (also when a flow failed before the cut: the summary says so). A running emulator stays up; a cut during its boot or restart can leave it stopped, and the next run boots it.
  -App auto and the -Split run on emulator 2 get the time left (run-budget.ps1, budget-watchdog.ps1). Without -Budget there is no overall limit, unless a run that started this one has a deadline.
#>
param(
    [Parameter(Mandatory)][ValidateSet('rtst', 'dino', 'auto')][string]$App,
    [ValidateSet('1', '2', '3', 'tablet')][string]$Instance = '1',   # Slice 242: 3 or 'tablet' is the tablet AVD RTST_Tablet (new-avd.ps1 -Tablet)
    [switch]$NoBuild,   # Slice 242: start no build; on a cache miss print `cache missed for <app>, key <k>: run install-debug.ps1 -BuildOnly first` and exit 6 (also RTST_NO_BUILD=1)
    [string[]]$Flow,   # one flow name or path, or a comma list (Slice 241)
    [switch]$Split,   # Slice 241: opt in to the second emulator for 4+ flows (default one emulator; RTST_SPLIT=1 does the same)
    [switch]$ColdBoot,   # Slice 241: boot without the clean snapshot
    [switch]$Install,
    [int]$LogTimeoutSeconds = 40,
    # Slice 207: how long to wait for another run on the same emulator to end before giving up (exit 4, naming the holder).
    [int]$LeaseWaitMinutes = 15,
    # Slice 532: the throttle a flow with `# needs: slow-link` runs under (emulator console presets or numbers, speeds in kbit/s). Optional: the default is no throttle (the download is held instead, -HoldSeconds). Set before that flow, reset to full/none after it.
    [string]$NetSpeed = '',
    [string]$NetDelay = '',
    [int]$HoldSeconds = 20,   # Slice 532: how long a `# needs: slow-link` flow's download is held (tc police on wlan0) once `[Prefetch] downloading` shows; released after that and after the flow
    [ValidateRange(1, 120)][int]$Budget   # ClaudeSkills Slice 111: minutes from the start of this script after which the run is ended (exit 9); not given = no limit
)
$runStart = Get-Date
$ErrorActionPreference = 'Stop'
# A script error ends the run with exit 1 (after the finally blocks), so a run that errored never looks green to a caller that reads the exit code.
# Past the budget every error is the budget's: the watchdog has ended the child process that failed.
trap {
    Write-Host "run-flows.ps1: $($_.Exception.Message)"
    if (-not (Test-RunBudgetOver $_.Exception.Message)) { exit 1 }
    Write-BudgetSummary
    exit $script:ExitBudgetEnded
}
# What the summary of a cut run reads; set here because -App auto runs this script inside itself, where an unset name would show the outer run's value.
$files = @(); $results = $null; $secondRun = $null; $secondExit = $null
$budgetNames = $null   # the flows of this emulator, once a -Split is decided
$budgetFlow = $null    # the flow that runs now
. (Join-Path $PSScriptRoot 'run-budget.ps1')
. (Join-Path $PSScriptRoot '..\rtst-maintenance.ps1'); Assert-RtstTestsAllowed $App   # Slice 510
. (Join-Path $PSScriptRoot 'common.ps1')
. (Join-Path $PSScriptRoot 'auto-apps.ps1')
. (Join-Path $PSScriptRoot 'build-cache.ps1')
. (Join-Path $PSScriptRoot 'need-stubs.ps1')   # Slice 320 item 5: the host stubs a flow's `# needs: report-stub|crash-stub` asks for
. (Join-Path $PSScriptRoot 'layout-check.lib.ps1')   # Slice 267: Get-LayoutProblems for the `# layout-check` flows (Slice 297: the param-less library, not the CLI wrapper)
$Instance = Resolve-EmulatorInstance $Instance   # 'tablet' -> '3'
Set-EmulatorInstance $Instance
# Slice 612i: another emulator instance running flows is refused now, before the lint, build, lease wait or boot (a -Split run sets RTST_ALLOW_TWO_EMULATORS itself).
$splitPlanned = ($Split.IsPresent -or $env:RTST_SPLIT -eq '1') -and $Instance -eq '1' -and (-not $Flow -or @(Split-FlowList $Flow).Count -ge $script:SplitMinimumFlows)   # the variable is set only when 4 or more flows split
if (-not $splitPlanned) {
    $refusal = Get-OtherInstanceRefusal "flows-$App-i$Instance"
    if ($refusal) { Write-Host $refusal; exit 1 }
}

# The summary of a run its budget ended. The flow list may not be known yet (the lint or the lease wait took all the time): then it is read here.
function Write-BudgetSummary {
    $names = $budgetNames
    if (-not $names) { $names = @($files | ForEach-Object { $_.BaseName }) }
    if (-not $names -and $Flow) { $names = @(Split-FlowList $Flow) }
    if (-not $names -and $App -ne 'auto') { $names = @(Find-FlowFiles (Join-Path $script:RepoRoot ".maestro\$App") '' | ForEach-Object { $_.BaseName }) }
    $ended = if ($results) { $results.ToArray() } else { @() }
    Format-BudgetSummary $App $names $ended $budgetFlow ((Get-Date) - $runStart).TotalSeconds | ForEach-Object { Write-Host $_ }
}

$budgetRun = Start-RunBudget $Budget $runStart $script:StateDir   # $null without a limit; also $null inside an -App auto run, whose budget covers this one
# Everything below runs in this block (not re-indented, to keep the diff small): its finally ends the watchdog, whatever ended the run.
try {
# Slice 207: a flow with a wrong command name, a bad escape or an unexplained clearState fails here, before any build or device time is spent.
& (Join-Path $PSScriptRoot 'lint-flows.ps1')
Assert-RunBudget 'the flows were linted'
if ($LASTEXITCODE -ne 0) { Write-Host 'The flow lint failed (see above): fix the flows first. Nothing was built or run.'; exit 1 }

# Slice 284 item 3: this run marks its worktree as busy with its own uniquely named file in the git dir (the agents' `device-test-running*` marks), removed in the outer finally
# below; two runs on one worktree each remove only their own. Same two functions in tools/desktop-vm/Invoke-DesktopTest.ps1 (checked by tools/emulator/test-worktree-mark.ps1).
function New-WorktreeRunMark([string]$Owner, [string]$Root) {
    try {
        $gitDir = (& git -C $Root rev-parse --absolute-git-dir 2>$null)
        if ($LASTEXITCODE -ne 0 -or -not $gitDir) { return $null }
        # Slice 284 design (two strikes): a mark is stale only if its pid is dead, or its StartTime is readable and later than the mark's write time (a reused pid).
        # An unreadable StartTime (access denied) counts as live. Each mark is judged in its own try, and our own mark never depends on reading other processes.
        foreach ($old in @(Get-ChildItem -LiteralPath $gitDir -Filter 'device-test-running-*-*-*' -File -ErrorAction SilentlyContinue)) {
            try {
                if ($old.Name -notmatch '^device-test-running-.+-(\d+)-[0-9a-f]{8}$') { continue }
                $markOwner = Get-Process -Id ([int]$Matches[1]) -ErrorAction SilentlyContinue
                $stale = -not $markOwner
                if ($markOwner) { try { $stale = $markOwner.StartTime -gt $old.LastWriteTime } catch { $stale = $false } }
                if ($stale) { Remove-Item -LiteralPath $old.FullName -Force -ErrorAction SilentlyContinue }
            } catch { continue }
        }
    } catch { return $null }
    $path = Join-Path $gitDir ("device-test-running-$Owner-$PID-" + [guid]::NewGuid().ToString('N').Substring(0, 8))
    # Slice 760 item 19: the file names who holds the worktree (owner, pid, worktree, command line, start time) as one JSON line, so nobody searches session logs for it; a reader that only looks for the file is unaffected.
    $info = [ordered]@{ owner = $Owner; pid = $PID; worktree = "$Root"; command = [Environment]::CommandLine; started = (Get-Date).ToString('o') }
    try { Set-Content -LiteralPath $path -Value ($info | ConvertTo-Json -Compress) } catch { Write-Warning "Run mark not written ($($_.Exception.Message)); the run goes on without one."; return $null }
    return $path
}
function Remove-WorktreeRunMark([string]$Path) {
    if ($Path) { Remove-Item -LiteralPath $Path -Force -ErrorAction SilentlyContinue }
}
$runMark = $null
# Slice 242: the switch must reach every nested install-debug.ps1 call (restart, stale-build install) and every child run: the variable carries it.
$priorNoBuild = $env:RTST_NO_BUILD
if ($NoBuild.IsPresent) { $env:RTST_NO_BUILD = '1' }
# The variable is restored when the script ends (also on exit), so it never leaks into the calling session. The block below is not re-indented, to keep the diff small.
try {
$runMark = New-WorktreeRunMark 'run-flows' $PSScriptRoot

# -App auto: one run per touched app, each through this same script, so a failing app does not hide the next one.
if ($App -eq 'auto') {
    $touched = Select-AutoApps @(& (Join-Path $PSScriptRoot '..\test-targets.ps1') -Platform android -Raw)   # Slice 510: RTST is skipped, not failed (auto-apps.ps1, Slice 518 item 24)
    Assert-RunBudget 'the touched apps were looked up'   # a cut git call must not read as "nothing touched"
    if ($touched.Count -eq 0) { Write-Host 'NO ANDROID APP IS TOUCHED BY THIS CHANGE: no flows ran. That is a skip, not a test pass.'; exit 0 }
    $worst = 0
    foreach ($name in $touched) {
        $flowArgs = if ($Flow) { @('-Flow', ((Split-FlowList $Flow) -join ',')) } else { @() }
        & $PSCommandPath -App $name -Instance $Instance -Install:$Install -NoBuild:$NoBuild -Split:$Split -ColdBoot:$ColdBoot -LogTimeoutSeconds $LogTimeoutSeconds -LeaseWaitMinutes $LeaseWaitMinutes -NetSpeed $NetSpeed -NetDelay $NetDelay -HoldSeconds $HoldSeconds @flowArgs   # every parameter but -Budget, whose clock this process already runs
        $code = $LASTEXITCODE
        $worst = Join-AutoExitCode $worst $code   # "build first" (6) and "budget over" (9) stay distinct from a failure, but a real failure of any app wins
        if ($code -eq $script:ExitBudgetEnded) {
            foreach ($rest in @($touched | Select-Object -Skip ([array]::IndexOf(@($touched), $name) + 1))) { Write-Host "NOTRUN all flows of $rest (budget)" }
            break
        }
    }
    exit $worst
}

$packages = $script:EmulatorPackages
$logTag = 'RTST-TEST'

function Find-Maestro {
    $candidates = @()
    if ($env:MAESTRO_HOME) { $candidates += Join-Path $env:MAESTRO_HOME 'bin\maestro.bat' }
    $candidates += Join-Path (Split-Path $script:StateDir -Parent) '.tools\maestro\bin\maestro.bat'
    $found = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $found) { throw "Maestro not found. Unzip maestro.zip (github.com/mobile-dev-inc/maestro/releases) to $($candidates[-1] -replace '\\bin\\maestro.bat$') or set MAESTRO_HOME." }
    return $found
}

function Get-ExpectedLogs([string]$FlowFile) {
    Get-Content $FlowFile | Where-Object { $_ -match '^#\s*expect-log:\s*(.+)$' } | ForEach-Object { $Matches[1].Trim() }
}

# Slice 595 item 7: the flow crashes the app once on purpose.
function Test-FlowExpectsCrash([string]$FlowFile) {
    return [bool]@(Get-Content $FlowFile | Where-Object { $_ -match '^#\s*expect-crash:\s*\S' }).Count
}

function Get-TestLog {
    $ErrorActionPreference = 'Continue'
    return (& $script:Adb -s $script:Serial logcat -d -s $logTag 2>&1 | Out-String)
}

# Slice 269: the flow's RTST-TEST lines are kept in a file per flow before the next flow clears logcat, so a measurement trace is not lost.
function Save-FlowLogcat([string]$FlowName) {
    try {
        $dir = Join-Path $script:StateDir "logcat-i$Instance"
        $null = New-Item -ItemType Directory -Force $dir
        $path = Join-Path $dir "$App-$FlowName.log"   # Slice 275 item 5: the RTST and Dino flows share names (usage-fallback-swallowed), so the app is in the file name
        Set-Content -Path $path -Value (Get-TestLog) -Encoding UTF8   # explicit: Windows PowerShell 5.1 would write the ANSI page and garble Farsi / Norwegian trace text
        Write-Host "LOGCAT kept for ${FlowName}: $path"
    } catch { Write-Host "LOGCAT could not be kept for ${FlowName}: $($_.Exception.Message)" }
}

# Slice 317 item 3: a failed Maestro run keeps its whole stderr and stdout next to the flow's logcat. The failure line quotes only the last 5 lines of each stream, so a Maestro
# Kotlin error (Slice 316's pack-failure-network, whose text was lost) can be read in full afterwards.
function Save-MaestroOutput([string]$FlowName, $Run) {
    try {
        $dir = Join-Path $script:StateDir "logcat-i$Instance"
        $null = New-Item -ItemType Directory -Force $dir
        $path = Join-Path $dir "$App-$FlowName.maestro.log"
        Set-Content -Path $path -Value ("--- stderr ---`n$($Run.Stderr)`n--- stdout ---`n$($Run.Stdout)") -Encoding UTF8
        Write-Host "MAESTRO output kept for ${FlowName}: $path"
    } catch { Write-Host "MAESTRO output could not be kept for ${FlowName}: $($_.Exception.Message)" }
}

# Returns the expected texts still missing from the marker log after the timeout.
function Wait-LogMarkers([string[]]$Expected) {
    $deadline = (Get-Date).AddSeconds($LogTimeoutSeconds)
    do {
        $log = Get-TestLog
        $missing = @($Expected | Where-Object { -not (Test-LogMarker $log $_) })
        if ($missing.Count -eq 0) { return @() }
        Assert-RunBudget 'waiting for the log markers of a flow'
        Start-Sleep -Milliseconds 700
    } while ((Get-Date) -lt $deadline)
    return $missing
}

# "<app> isn't responding" dialogs (System UI ANR after a CPU-starved boot) block every later flow until the emulator restarts.
# Returns the dialog's title text when one is on screen, else $null.
function Get-AnrDialogXml {
    $ErrorActionPreference = 'Continue'
    $xml = Get-UiDumpXml   # Slice 225 item 12: force-stops a stale Maestro driver first (its "Killed" breaks the dump)
    if ($xml -match "isn't responding|aerr_wait|aerr_close") { return $xml }
    return $null
}

function Get-NodeCenter([string]$Xml, [string]$ResourceId) {
    $m = [regex]::Match($Xml, 'resource-id="' + [regex]::Escape($ResourceId) + '"[^>]*?bounds="\[(\d+),(\d+)\]\[(\d+),(\d+)\]"')
    if (-not $m.Success) { return $null }
    $g = $m.Groups
    return @([int](([int]$g[1].Value + [int]$g[3].Value) / 2), [int](([int]$g[2].Value + [int]$g[4].Value) / 2))
}

# Taps "Wait" (else "Close app") on an ANR dialog and says so; throws, naming the dialog, when it cannot clear it.
function Clear-AnrDialog([string]$When) {
    $ErrorActionPreference = 'Continue'
    for ($try = 1; $try -le 3; $try++) {
        $xml = Get-AnrDialogXml
        if (-not $xml) { return }
        $point = (Get-NodeCenter $xml 'android:id/aerr_wait'), (Get-NodeCenter $xml 'android:id/aerr_close') | Where-Object { $_ } | Select-Object -First 1
        if ($point) { & $script:Adb -s $script:Serial shell input tap $point[0] $point[1] | Out-Null }
        else { & $script:Adb -s $script:Serial shell input keyevent KEYCODE_BACK | Out-Null }
        Write-Host "Dismissed an 'isn't responding' (ANR) dialog $When on $($script:Serial)."
        Start-Sleep -Seconds 2
    }
    if (Get-AnrDialogXml) { throw "An 'isn't responding' (ANR) dialog is on screen on $($script:Serial) $When and could not be dismissed; restart the emulator (stop.ps1 -Instance $Instance, then start-warm.ps1)." }
}

# Slice 212: the values a flow's `# needs:` header line may carry (lint-flows.ps1 rejects any other); a flow with one runs under that network state.
function Get-FlowNeeds([string]$FlowFile) {
    $lines = @(Get-Content $FlowFile | Where-Object { $_ -match '^#\s*needs:\s*(.+)$' })   # every `# needs:` line counts, as lint-flows reads them
    return @($lines | ForEach-Object { ($_ -replace '^#\s*needs:\s*', '') -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
}

# Slice 212: after start-warm the emulator sits on the lock screen and the first flow would fail at its first assert; wake it and dismiss the keyguard before every flow.
function Wake-Emulator {
    & $script:Adb -s $script:Serial shell input keyevent KEYCODE_WAKEUP | Out-Null
    & $script:Adb -s $script:Serial shell wm dismiss-keyguard | Out-Null
    Close-SystemDialogs   # Slice 253 item 1: a System UI "isn't responding" dialog that is already up is closed before the flow, not after it fails
}

# Slice 212: `# needs: cellular-only` = Wi-Fi off and mobile data on, so the Wi-Fi-only download card shows "Download now" instead of starting the download.
function Set-CellularOnly {
    & $script:Adb -s $script:Serial shell svc wifi disable | Out-Null
    $data = (& $script:Adb -s $script:Serial shell settings get global mobile_data | Out-String).Trim()
    if ($data -ne '1') { & $script:Adb -s $script:Serial shell svc data enable | Out-Null }
}

function Restore-Wifi { & $script:Adb -s $script:Serial shell svc wifi enable | Out-Null }

# Slice 530: `# needs: unmetered` = Wi-Fi CONNECTED and mobile data off. PictureSizeSource reads Unmetered only when no active connection is Cellular (PackUpdatePolicy.AllowsAutomaticUpdate). The emulator's Wi-Fi radio never joins AndroidWifi by itself (data off alone leaves no network at all, app network=None; data on beside Wi-Fi reads Limited), so the link is joined with `cmd wifi connect-network` first (probe reviews/s530-probe-3.md).
$script:UnmeteredSsid = 'AndroidWifi'
function Get-WifiConnectCommand { return "cmd wifi connect-network $($script:UnmeteredSsid) open" }
function Test-WifiNetworkConnected([string]$Dumpsys) { return [bool]($Dumpsys -match 'Transports:\s*WIFI[^\r\n]*VALIDATED') }
function Test-CellularNetworkPresent([string]$Dumpsys) { return [bool]($Dumpsys -match '(?m)^\s*NetworkAgentInfo\{[^\r\n]*(ni\{MOBILE|nc\{\[ Transports: CELLULAR)') }   # check5 #2; only a registered network agent counts, never a NetworkRequest LISTEN line that names CELLULAR (device run 5)

function Wait-WifiConnected {
    $deadline = (Get-Date).AddSeconds(15)
    do {
        $dump = (& $script:Adb -s $script:Serial shell dumpsys connectivity | Out-String)
        if (Test-WifiNetworkConnected $dump) { return }
        Start-Sleep -Seconds 1
    } while ((Get-Date) -lt $deadline)
    $lines = @($dump -split "`r?`n" | Where-Object { $_ -match 'WIFI|mDefaultNetwork|Active default' } | Select-Object -First 4) -join ' | '
    throw "Slice 530: the emulator Wi-Fi did not connect to $($script:UnmeteredSsid) within 15 s (dumpsys connectivity: $lines)."
}

# check5 #2: `svc data disable` returns at once and the cellular network goes away later; wait until no CELLULAR network is registered, else the app can still read Limited.
function Wait-CellularGone {
    $deadline = (Get-Date).AddSeconds(15)
    do {
        $dump = (& $script:Adb -s $script:Serial shell dumpsys connectivity | Out-String)
        if (-not (Test-CellularNetworkPresent $dump)) { return }
        Start-Sleep -Seconds 1
    } while ((Get-Date) -lt $deadline)
    throw "Slice 530: a Cellular network was still registered 15 s after 'svc data disable' on $($script:Serial)."
}

function Set-UnmeteredLink {
    & $script:Adb -s $script:Serial shell svc wifi enable | Out-Null
    & $script:Adb -s $script:Serial shell (Get-WifiConnectCommand) | Out-Null
    Wait-WifiConnected
    & $script:Adb -s $script:Serial shell svc data disable | Out-Null
    Wait-CellularGone
}

function Restore-MobileData {
    try {
        & $script:Adb -s $script:Serial shell svc data enable | Out-Null
        $data = (& $script:Adb -s $script:Serial shell settings get global mobile_data | Out-String).Trim()
        if ($data -ne '1') { Write-Warning "Slice 530: mobile data is still off after an 'unmetered' flow (settings get global mobile_data = '$data'); turn it on with 'adb -s $script:Serial shell svc data enable' or the next flow runs without a cellular link." }
    } catch { Write-Warning "Slice 530: could not turn mobile data back on after an 'unmetered' flow: $($_.Exception.Message)" }
    # check5 #1: the saved AndroidWifi network is kept (never forgotten), so the emulator can rejoin it by itself in later flows.
}

# Slice 322: `# needs: screen-cycle` = while the flow runs, a background job, once the reading page has shown its first silent piece (setup keeps the display on), puts the screen to sleep for 4 s every 12 s and wakes it (Get-ScreenCycleCommands). Returns the job; Stop-ScreenCycle ends it and wakes the screen.
function Start-ScreenCycle {
    $cmds = @(Get-ScreenCycleCommands)
    return Start-Job -ArgumentList $script:Adb, $script:Serial, $cmds -ScriptBlock {
        param($Adb, $Serial, $Cmds)
        # The setup (clearState, first-run language, library) needs the display on: the cycle starts only once the reading page showed its first silent piece, or after 150 s at the latest.
        $deadline = (Get-Date).AddSeconds(150)
        Start-Sleep -Seconds 3
        while ((Get-Date) -lt $deadline -and -not ((& $Adb -s $Serial logcat -d -s RTST-TEST 2>&1 | Out-String) -match 'silent piece shown')) { Start-Sleep -Seconds 2 }
        if ((Get-Date) -ge $deadline) { Write-Output 'screen-cycle: no "silent piece shown" within 150 s, cycling anyway' }
        while ($true) {
            Start-Sleep -Seconds 8
            & $Adb -s $Serial shell $Cmds[0] | Out-Null
            Start-Sleep -Seconds 4
            & $Adb -s $Serial shell $Cmds[1] | Out-Null
            & $Adb -s $Serial shell $Cmds[2] | Out-Null
        }
    }
}

function Stop-ScreenCycle($Job) {
    if ($Job) { Receive-Job $Job -ErrorAction SilentlyContinue | ForEach-Object { Write-Host $_ }; Stop-Job $Job -ErrorAction SilentlyContinue; Remove-Job $Job -Force -ErrorAction SilentlyContinue }
    Wake-Emulator   # a flow never leaves the screen asleep for the next one
}

# Slice 215: restarts the emulator from a neutral folder (never from inside a worktree, so the emulator process never holds one open) and reinstalls
# the app when the restart lost it. Returns after the boot; the caller re-checks the health.
function Restart-Emulator {
    $null = New-Item -ItemType Directory -Force $script:StateDir
    Push-Location $script:StateDir
    try {
        Write-Host "EMULATOR RESTART: stopping and starting $($script:Serial) from $($script:StateDir)."
        & (Join-Path $PSScriptRoot 'stop.ps1') -Instance $Instance | Out-Null
        Assert-RunBudget 'the emulator restarted'
        & (Join-Path $PSScriptRoot 'start-warm.ps1') -Instance $Instance -ColdBoot | Out-Null   # a dead system_server: not from a snapshot taken on the same image
        Assert-RunBudget 'the emulator restarted'
    } finally { Pop-Location }
    $installed = & $script:Adb -s $script:Serial shell pm list packages $packages[$App] 2>&1 | Out-String
    $stale = (Get-InstalledKey $App) -ne (Get-BuildKey)  # a restart on a different baseline: the installed build is not the current one
    if ($stale -or -not ($installed -match [regex]::Escape($packages[$App]))) {
        $null = & (Join-Path $PSScriptRoot 'install-debug.ps1') -App $App -Instance $Instance
        Exit-OnNoBuildMiss
        Assert-RunBudget 'the app was installed after the restart'
    }
}

# Slice 242: with -NoBuild a nested install-debug.ps1 that missed the cache exits 6; the run stops with that code instead of carrying on with a stale or missing app.
function Exit-OnNoBuildMiss {
    if ($LASTEXITCODE -eq $script:EmulatorExitCacheMissed) { exit $script:EmulatorExitCacheMissed }
}

# Slice 752: the refusal text when the app on the device is no longer the build under test (the record's key, or what the device shows now, differs); $null when it is.
function Get-RunBuildProblem {
    $identity = Get-DeviceBuildIdentity $packages[$App]
    if (-not $identity) {   # an unreadable answer may be a dead emulator: let the health guard restart it, then read once more; still unreadable is a mismatch
        $null = Confirm-EmulatorHealthy 'before the build check'
        $identity = Get-DeviceBuildIdentity $packages[$App]
    }
    return (Get-InstalledBuildProblem (Read-InstalledRecord $App) $script:UnderTestKey $script:RepoRoot $identity)
}

# Slice 752: the NOT-RUN result of a flow whose build check failed. It is neither PASS nor FAIL, and the run exits non-zero (a NotRun that is not a skip).
# $Previous is the flow's own result when the change was found after it ran: its problem and crash line stay in the text.
function New-BuildMismatchResult([System.IO.FileInfo]$File, [string]$Problem, $Previous = $null) {
    $evidence = ''
    if ($Previous -and $Previous.Problem) { $evidence = " The flow itself reported: $((("$($Previous.Problem)" -split '\r?\n')[0]).Trim())" }
    elseif ($Previous) {
        $crash = @(@($Previous.Crash) | Where-Object { $_ })   # a result with no Crash property gives one null entry: not a crash
        if ($crash.Count -gt 0) { $evidence = " The flow itself crashed: $(Get-FirstCrashLine $crash)" }
    }
    return [pscustomobject]@{ Name = $File.BaseName; Seconds = 0.0; Problem = $null; Crash = @(); CrashLog = ''; NotRun = "$Problem$evidence"; BuildMismatch = $true; Phases = ''; Retried = $null; FirstRunSeconds = 0.0; RunnerStuck = $false; StuckPid = 0; RetryLogs = @() }
}

# Slice 752: checks the build before and after one flow and returns that flow's result; a mismatch never reinstalls, it stops the run (the caller sets the stop line).
function Invoke-FlowOnBuildUnderTest([System.IO.FileInfo]$File, [scriptblock]$Run) {
    $before = Get-RunBuildProblem
    if ($before) { return (New-BuildMismatchResult $File $before) }
    $r = & $Run
    $after = Get-RunBuildProblem
    if ($after -and -not (Test-RunnerStuck $r)) { return (New-BuildMismatchResult $File $after $r) }
    return $r
}

# Slice 215: the health check before a flow and after a failed one. Returns $true when the emulator is healthy now (after one restart when it was not).
# The second consecutive unhealthy check (the count resets when a flow ends on a healthy emulator) stops it (exit 5) naming the problem: the emulator keeps dying, and a flow result on it means nothing.
function Confirm-EmulatorHealthy([string]$When) {
    Assert-RunBudget "the emulator was checked ($When)"
    $problem = Get-EmulatorHealthProblem
    if (-not $problem) { return $true }
    Assert-RunBudget "the emulator was checked ($When)"   # an adb call the budget ended is no unhealthy emulator
    $script:UnhealthyCount++
    Write-Host "EMULATOR UNHEALTHY ($When): $problem"
    Save-EmulatorEvidence (Join-Path $script:MaestroOut ("unhealthy-{0}-{1}" -f (Get-Date -Format 'yyyyMMdd-HHmmss'), $script:UnhealthyCount))
    if ($script:UnhealthyCount -ge 2) { Write-Host "EMULATOR UNHEALTHY twice in this run (last: $problem). Stopping: restart it by hand and look at the evidence folder under $($script:MaestroOut)."; exit $script:ExitEmulatorUnhealthy }
    Restart-Emulator
    $again = Get-EmulatorHealthProblem
    Assert-RunBudget 'the emulator was checked after the restart'
    if ($again) { $script:UnhealthyCount++; Write-Host "EMULATOR UNHEALTHY after the restart: $again. Stopping."; exit $script:ExitEmulatorUnhealthy }
    Write-Host "Emulator healthy again after the restart; the flow runs once more."
    return [bool]$false
}

# One flow with the health guard: checked before it; when that check restarted the emulator the flow still runs once. A failed flow is checked again, so an
# emulator death is reported as that (and the flow rerun once on the restarted emulator), never as a flow failure.
function Invoke-GuardedFlow([string]$Maestro, [System.IO.FileInfo]$File) {
    $null = Confirm-EmulatorHealthy "before $($File.BaseName)"
    $r = Invoke-Flow $Maestro $File
    if (Test-RunnerStuck $r) { return $r }   # Slice 301: the one predicate before every launch; a stuck Maestro tree is never joined by a second one
    if (-not $r.Problem) { $script:UnhealthyCount = 0; return $r }  # a flow that passed: the emulator is fine, so only consecutive deaths count
    if (Confirm-EmulatorHealthy "after the failed flow $($File.BaseName)") { $script:UnhealthyCount = 0; return $r }
    Write-Host "The failure of $($File.BaseName) came with a dead emulator, so it says nothing about the app; running the flow again."
    $rerun = Invoke-Flow $Maestro $File
    if (-not (Get-EmulatorHealthProblem)) { $script:UnhealthyCount = 0 }  # the rerun ended on a healthy emulator: this death is over, so a later separate one is the first again
    return $rerun
}

# Slice 269: one known-good flow (preflight.yaml: Android's Settings) before the real ones. A 5-hour-old emulator cost 48 minutes and 7 diagnosis runs once, and the Maestro driver died right
# after a snapshot boot twice; a restart fixed both in seconds. A failed or hung preflight cold-boots the emulator (Restart-Emulator) and tries once more; a second failure stops the run (exit 5).
$script:PreflightFlow = Join-Path $PSScriptRoot 'preflight.yaml'
$script:PreflightTimeoutSeconds = 120
$script:PreflightFirstTimeoutSeconds = 300   # the first attempt may be the one that installs the Maestro driver (see Invoke-FlowBody), which takes longer than a plain flow

function Test-MaestroPreflight([string]$Maestro, [int]$TimeoutSeconds = $script:PreflightTimeoutSeconds) {
    $ErrorActionPreference = 'Continue'
    $env:JAVA_TOOL_OPTIONS = "-Duser.home=$($script:MaestroHome)"
    $p = $null
    try {
        $argLine = "--device $($script:Serial) test --no-reinstall-driver `"$($script:PreflightFlow)`""
        $p = Start-Process -FilePath $Maestro -ArgumentList $argLine -NoNewWindow -PassThru -RedirectStandardOutput (Join-Path $script:StateDir "preflight-i$Instance.out") -RedirectStandardError (Join-Path $script:StateDir "preflight-i$Instance.err")
        $null = $p.Handle
        if (-not $p.WaitForExit($TimeoutSeconds * 1000)) {
            & taskkill.exe /T /F /PID $p.Id 2>&1 | Out-Null
            Write-Host "PREFLIGHT timed out after $TimeoutSeconds s (the Maestro driver or the emulator hangs)."
            return $false
        }
        # A null ExitCode (a .bat wrapper whose handle was not cached) is a failure, never a pass.
        return ($null -ne $p.ExitCode -and $p.ExitCode -eq 0)
    } finally {
        # Whatever ended the try (timeout, a thrown wait), the Maestro tree this call started must not outlive it.
        if ($p -and -not $p.HasExited) { & taskkill.exe /T /F /PID $p.Id 2>&1 | Out-Null }
        Remove-Item Env:JAVA_TOOL_OPTIONS -ErrorAction SilentlyContinue
    }
}

function Confirm-EmulatorPreflight([string]$Maestro) {
    Assert-RunBudget 'the preflight started'
    if (-not (Set-ProcessJavaHome)) { exit $script:ExitJdkNotFound }   # Slice 389: a dead JAVA_HOME is replaced for this process; no JDK at all stops here with one line (exit 7, not the emulator's 5)
    if (Test-MaestroPreflight $Maestro $script:PreflightFirstTimeoutSeconds) { Write-Host 'PREFLIGHT passed: the emulator and the Maestro driver answer.'; return }
    Assert-RunBudget 'the preflight ran'
    Write-Host 'PREFLIGHT failed: cold-booting the emulator and trying once more.'
    Restart-Emulator
    if (Test-MaestroPreflight $Maestro $script:PreflightFirstTimeoutSeconds) { Write-Host 'PREFLIGHT passed after the cold boot.'; return }
    Assert-RunBudget 'the preflight ran'
    Write-Host "PREFLIGHT failed again after a cold boot. Stopping: no flow result on this emulator would mean anything (output: $(Join-Path $script:StateDir "preflight-i$Instance.err"))."
    exit $script:ExitEmulatorUnhealthy
}

# Slice 267: a flow header `# layout-check` asks for the overlap / cut-off check on the screen the flow ends on; `# font-scale: 1.3` runs the flow at that system font scale (restored after it).
function Test-FlowWantsLayoutCheck([string]$FlowFile) { return [bool](Get-Content $FlowFile | Where-Object { $_ -match '^#\s*layout-check\s*$' } | Select-Object -First 1) }

function Get-FlowFontScale([string]$FlowFile) {
    $line = Get-Content $FlowFile | Where-Object { $_ -match '^#\s*font-scale:\s*([0-9.]+)\s*$' } | Select-Object -First 1
    if ($line -and $line -match '([0-9.]+)\s*$') { return $Matches[1] }
    return $null
}

function Set-FontScale([string]$Scale) { & $script:Adb -s $script:Serial shell settings put system font_scale $Scale | Out-Null }

# The scale the device had before a flow changed it ('null' = never set), so the flow's end puts that back and not a fixed 1.0.
function Get-FontScale { return ("$(& $script:Adb -s $script:Serial shell settings get system font_scale)").Trim() }

function Restore-FontScale([string]$Previous) {
    if ($Previous -and $Previous -ne 'null') { Set-FontScale $Previous; return }
    & $script:Adb -s $script:Serial shell settings delete system font_scale | Out-Null
}

# Slice 769 A3: every flow's end puts the emulator's rotation settings back to what they were at its start (a `setOrientation` step changes them for good). One read per key before, one after;
# a restore command that fails or throws is a warning and never stops the run's other cleanups.
function Read-RotationSettings {
    $readings = @{}
    foreach ($key in $script:RotationSettingKeys) {
        try { $readings[$key] = ConvertTo-RotationReading ((& $script:Adb -s $script:Serial shell settings get system $key 2>$null) -join "`n") }
        catch { $readings[$key] = $null }
    }
    return $readings
}

# Slice 780: true when the flow, or a flow file it runs (to four levels), holds a `setOrientation` step; only those flows need their rotation settings read and restored.
# A sub-flow is followed down to $Depth levels (Slice 794: one level missed a helper that runs another helper).
function Test-FlowRotates([System.IO.FileInfo]$File, [int]$Depth = 4) {
    $text = Get-Content -LiteralPath $File.FullName -Raw
    if ($text -match 'setOrientation') { return $true }
    if ($Depth -le 0) { return $false }
    foreach ($ref in [regex]::Matches($text, '(?m)^\s*-?\s*(?:runFlow:|file:)\s*["'']?([\w./-]+\.yaml)')) {
        $sub = Join-Path $File.DirectoryName $ref.Groups[1].Value
        if ((Test-Path -LiteralPath $sub) -and (Test-FlowRotates (Get-Item -LiteralPath $sub) ($Depth - 1))) { return $true }
    }
    return $false
}

function Restore-RotationSettings($Before) {
    if (-not $Before) { return }
    foreach ($command in @(Get-RotationRestoreArguments $Before (Read-RotationSettings))) {
        try { & $script:Adb -s $script:Serial @command | Out-Null; if ($LASTEXITCODE -ne 0) { Write-Host "ROTATION: warning, restore failed: settings $($command[2..($command.Count - 1)] -join ' ')" } }   # Slice 780: the whole command ('delete system <key>' or 'put system <key> <value>'), not its last two words
        catch { Write-Host "ROTATION: warning, restore threw: $($_.Exception.Message)" }
    }
}

# Slice 317 item 4: the result of a `# needs: voice` flow skipped on an emulator with no TTS engine; NotRun, so it is never counted as PASS.
function New-NoVoiceSkipResult([System.IO.FileInfo]$File) {
    return [pscustomobject]@{ Name = $File.BaseName; Seconds = 0.0; Problem = $null; Crash = @(); CrashLog = ''; NotRun = (Format-NoVoiceSkipLine $File.BaseName); SkipReason = $script:SkipReasonNoVoice; Phases = ''; Retried = $null; FirstRunSeconds = 0.0; RunnerStuck = $false; StuckPid = 0; RetryLogs = @() }
}

# Slice 530: a flow with `# needs: tablet` only passes on the tablet emulator (instance 3; a phone takes the standard pack). Pure: $Needs from Get-FlowNeeds, $InstanceNumber the resolved instance.
function Test-TabletSkip([string[]]$Needs, [string]$InstanceNumber) {
    return (@($Needs) -contains 'tablet') -and $InstanceNumber -ne '3'
}

# The NotRun result of a tablet-only flow on another instance: a SKIP (Test-FlowSkipped), so it never counts as PASS and never fails the run.
function New-TabletSkipResult([System.IO.FileInfo]$File, [string]$InstanceNumber) {
    $line = "SKIP $($File.BaseName): needs the tablet emulator (-Instance tablet); this is instance $InstanceNumber, a phone takes the standard pack, so the flow cannot pass here; this is not a failure of the feature it checks."
    return [pscustomobject]@{ Name = $File.BaseName; Seconds = 0.0; Problem = $null; Crash = @(); CrashLog = ''; NotRun = $line; SkipReason = $script:SkipReasonNeedsTablet; Phases = ''; Retried = $null; FirstRunSeconds = 0.0; RunnerStuck = $false; StuckPid = 0; RetryLogs = @() }
}

# The result of a flow whose setup failed before Maestro ran: the same shape Invoke-FlowBody returns, with the setup error as its problem.
function New-FlowSetupFailure([System.IO.FileInfo]$File, [string]$Message) {
    return [pscustomobject]@{ Name = $File.BaseName; Seconds = 0.0; Problem = "Setup failed before the flow ran: $Message"; Crash = @(); CrashLog = ''; NotRun = $null; Phases = ''; Retried = $null; FirstRunSeconds = 0.0; RunnerStuck = $false; StuckPid = 0; RetryLogs = @() }
}

# Slice 532: a reset to full/none that failed twice after a slow-link flow is remembered here; only the next slow-link flow of this run checks it (a flow that needs no throttle is never failed by it).
$script:NetResetFailed = $false
$script:DownloadHoldWanted = $false
$script:HoldJob = $null

function Invoke-Flow([string]$Maestro, [System.IO.FileInfo]$File) {
    $ErrorActionPreference = 'Continue'
    Assert-RunBudget "$($File.BaseName) started"
    $needs = @(Get-FlowNeeds $File.FullName)   # read once: every check below derives from this one list (Slice 532 review #6)
    $cellular = $needs -contains 'cellular-only'   # Slice 532 review #1: slow-link never changes Wi-Fi; a flow runs on the link its header names
    $cycle = $needs -contains 'screen-cycle'
    $fontScale = Get-FlowFontScale $File.FullName
    Wake-Emulator
    $stubs = New-Object System.Collections.Generic.List[object]
    $previousScale = $null
    $scaleSaved = $false    # restore only what was saved: a setup step that threw first changed nothing to put back
    $cellularSet = $false
    $unmetered = $needs -contains 'unmetered'
    $unmeteredSet = $false
    $slowLink = $needs -contains 'slow-link'
    $throttleSet = $false
    $holdSet = $false
    $rotationBefore = $null
    try {
        if (Test-FlowRotates $File) { try { $rotationBefore = Read-RotationSettings } catch { $rotationBefore = $null } }   # Slice 769 A3: read before anything runs, only for a flow that rotates (Slice 780); restored in the finally
        if ($slowLink) {   # review: root first, before any stub: `adb root` restarts adbd and would drop a stub's `adb reverse`
            $holdSet = $true
            try { Enable-EmulatorRoot } catch { return New-FlowSetupFailure $File $_.Exception.Message }
        }
        try { foreach ($need in @(Get-StubNeeds $needs)) { $stubs.Add((Start-NeedStub $need $script:RepoRoot)) } }   # Slice 320 item 5
        catch { return New-FlowSetupFailure $File $_.Exception.Message }   # a stub that cannot start fails this flow only; the run goes on (the finally stops any stub already started)
        if ($cellular) { $cellularSet = $true; Set-CellularOnly }   # flagged first: a half-done switch is still undone
        if ($unmetered) {   # Slice 530: flagged first, like cellular: a half-done switch is still undone
            $unmeteredSet = $true
            try { Set-UnmeteredLink } catch { return New-FlowSetupFailure $File $_.Exception.Message }   # the Wi-Fi did not join: this flow fails visibly, the run goes on
        }
        if ($slowLink) {   # Slice 532: flagged first, like cellular: a half-done throttle is still undone
            # resume pass: the download is held (tc police once `[Prefetch] downloading` shows), the link stays as it is unless -NetSpeed/-NetDelay is passed; root was taken above, before the stubs
            $null = Stop-DownloadHold $null   # review: a police left by a killed run (or a failed release) is removed before this hold starts; prints a warning when it cannot
            $script:DownloadHoldWanted = $true
            $speed = if ($NetSpeed) { $NetSpeed } else { $script:SlowLinkDefaultSpeed }
            $delay = if ($NetDelay) { $NetDelay } else { $script:SlowLinkDefaultDelay }
            if ($speed -or $delay) {
                $throttleSet = $true
                if ($script:NetResetFailed -and -not (Reset-NetThrottle)) { return New-FlowSetupFailure $File 'the emulator link could not be reset to full/none after an earlier slow-link flow, so this slow-link flow would start from an unknown link' }
                $script:NetResetFailed = $false
                try { Set-NetThrottle $speed $delay }
                catch { return New-FlowSetupFailure $File $_.Exception.Message }
            }
        }
        if ($fontScale) { $previousScale = Get-FontScale; $scaleSaved = $true; Set-FontScale $fontScale }
        return Invoke-FlowBody $Maestro $File $cycle
    } finally {
        # review: the hold comes off first (it needs root), then root is given back; each cleanup has its own try/catch so one that throws never skips the rest
        if ($holdSet) {
            $script:DownloadHoldWanted = $false
            try { $null = Stop-DownloadHold $script:HoldJob } catch { Write-Host "DOWNLOAD HOLD: warning, release threw: $($_.Exception.Message)" }   # the police never outlives the flow
            $script:HoldJob = $null
            try { $null = Disable-EmulatorRoot } catch { Write-Host "DOWNLOAD HOLD: warning, unroot threw: $($_.Exception.Message)" }   # root is not left on for the next flows
        }
        if ($throttleSet) { try { if (-not (Reset-NetThrottle)) { $script:NetResetFailed = $true } } catch { $script:NetResetFailed = $true } }  # a flow never leaves the link slow for the next one; a failed reset is a warning (logged by Reset-NetThrottle), retried by the next slow-link flow
        foreach ($stub in $stubs) { try { Stop-NeedStub $stub } catch { Write-Host "STUB: warning, stop failed: $($_.Exception.Message)" } }   # only a stub this run started; a failed flow never leaves one listening
        if ($unmeteredSet) { try { Restore-MobileData } catch { Write-Host "MOBILE DATA: warning, restore failed: $($_.Exception.Message)" } }  # Slice 530: mobile data back on for the next flow (the emulator's default)
        if ($cellularSet) { try { Restore-Wifi } catch { Write-Host "WIFI: warning, restore failed: $($_.Exception.Message)" } }  # a failed flow never leaves Wi-Fi off for the next one
        try { Restore-RotationSettings $rotationBefore } catch { Write-Host "ROTATION: warning, restore threw: $($_.Exception.Message)" }   # Slice 769 A3: a setOrientation flow never leaves the next one sideways
        if ($scaleSaved) { try { Restore-FontScale $previousScale } catch { Write-Host "FONT SCALE: warning, restore failed: $($_.Exception.Message)" } }  # ...nor a font scale on; the device's own value comes back
    }
}

# Slice 267: the screen the flow ended on, read from a uiautomator dump; returns the problem lines (empty = fine).
function Get-FlowLayoutProblems([string]$FlowName) {
    $dump = Get-UiDumpXml
    return @(Get-LayoutProblems $dump $FlowName)
}

function Invoke-FlowBody([string]$Maestro, [System.IO.FileInfo]$File, [bool]$Cycle = $false) {
    $ErrorActionPreference = 'Continue'
    & $script:Adb -s $script:Serial logcat -b all -c   # every buffer: the crash/events buffers must not carry an earlier flow's ANR into this flow's verdict
    if ($script:DownloadHoldWanted) { $script:HoldJob = Start-DownloadHold $HoldSeconds }   # Slice 532: after the logcat clear above, so an earlier flow's "downloading" line cannot start it
    $sw = [Diagnostics.Stopwatch]::StartNew()
    # Applied to the Maestro call only (a JVM reads JAVA_TOOL_OPTIONS whatever the launcher does with MAESTRO_OPTS); the Android build's Java must keep the real user.home.
    $env:JAVA_TOOL_OPTIONS = "-Duser.home=$($script:MaestroHome)"
    # --no-reinstall-driver only skips a reinstall: Maestro still installs its driver when it is missing, which is how the first flow of a run (and the rerun after a restart) gets it.
    $startedAt = Get-Date
    $cycleJob = $null
    try {
        if ($Cycle) { $cycleJob = Start-ScreenCycle }   # after the logcat clear above: a stale "silent piece shown" from an earlier flow cannot start it
        $run = Invoke-MaestroWatched $Maestro $File
    }
    finally {
        if ($Cycle) { Stop-ScreenCycle $cycleJob }
        Remove-Item Env:JAVA_TOOL_OPTIONS -ErrorAction SilentlyContinue
    }
    $exit = $run.ExitCode
    $phasesLine = Get-FlowPhasesLine $File.BaseName $startedAt $sw.Elapsed.TotalSeconds
    $problem = $null
    try {   # the finally keeps the logcat of a flow the budget cuts here too
    if ($exit -ne 0) { $problem = Format-MaestroFailure $run.Stderr $run.Stdout; Save-MaestroOutput $File.BaseName $run; Assert-RunBudget "$($File.BaseName) ran" }
    else {
        $missing = Wait-LogMarkers @(Get-ExpectedLogs $File.FullName)
        $forbidden = @(Get-LogAssertionProblems (Get-TestLog) (Get-Content $File.FullName -Raw))   # Slice 595 item 21: after the positive markers, so the run is complete
        if ($missing.Count -gt 0) { $problem = "Missing log marker(s) under tag ${logTag}: " + ($missing -join '; ') }
        elseif ($forbidden.Count -gt 0) { $problem = "Log assertion(s) under tag ${logTag} failed: " + ($forbidden -join '; ') }
        elseif (Test-FlowWantsLayoutCheck $File.FullName) {
            $layout = @(Get-FlowLayoutProblems $File.BaseName)
            if ($layout.Count -gt 0) { $problem = "Layout check failed:`n" + (($layout | ForEach-Object { "  $_" }) -join "`n") }
        }
    }
    } finally { Save-FlowLogcat $File.BaseName }
    # Slice 241 item 1: a failed flow is checked for an app crash / ANR, so the caller can stop instead of running the rest into the same dead app.
    $crash = @()
    $crashLog = ''
    if ($problem) {
        $logs = Get-FlowCrashLogs
        $crashLog = if ($logs.Crash.Trim()) { $logs.Crash } else { $run.CrashLog }   # a failed adb read after the kill must not hide the crash the watch saw
        $crash = @(Find-UnexpectedCrashLines $crashLog $logs.Anr $packages[$App] (Test-FlowExpectsCrash $File.FullName))
    }
    $notRun = $null   # a no-voice skip never reaches here: such a flow is skipped before it runs (New-NoVoiceSkipResult, Slice 317 item 4)
    if ($run.TimedOut) { $problem += "`nrunner stuck: Maestro ran past $($run.TimeoutSeconds) s without ending or crashing the app; its process tree was killed and the run stops (Slice 513)." }
    elseif ($run.Killed) { $problem += "`nMaestro was killed by the crash watch as soon as the app crashed (Slice 247)." }
    if ($run.TreeStuck) { $problem += "`n" + (Format-RunnerStuckLine $run.StuckPid $script:CrashKillWaitSeconds) }
    if ($crash.Count -gt 0) { $problem += "`nAPP CRASH/ANR during the flow:`n" + (($crash | ForEach-Object { "  $_" }) -join "`n") }
    return [pscustomobject]@{ Name = $File.BaseName; Seconds = $sw.Elapsed.TotalSeconds; Problem = $problem; Crash = $crash; CrashLog = $crashLog; NotRun = $notRun; Phases = $phasesLine; Retried = $null; FirstRunSeconds = 0.0; RunnerStuck = [bool]$run.RunnerStuck; StuckPid = [int]$run.StuckPid; RetryLogs = @() }
}

# Slice 247 item e: Maestro runs as a child process; every 2 s the crash buffer is read for this app, and a crash kills the whole Maestro tree (maestro.bat, cmd, java), so a launch
# crash ends the flow within seconds instead of after its 30-60 s timeouts. Output goes to files (read back after), the exit code of a killed run is -1.
function Invoke-MaestroWatched([string]$Maestro, [System.IO.FileInfo]$File) {
    $outFile = Join-Path $script:StateDir "maestro-i$Instance.out"
    $errFile = Join-Path $script:StateDir "maestro-i$Instance.err"
    $null = New-Item -ItemType Directory -Force $script:StateDir
    $argLine = "--device $($script:Serial) test --no-reinstall-driver --debug-output `"$($script:MaestroOut)`" `"$($File.FullName)`""
    $p = Start-Process -FilePath $Maestro -ArgumentList $argLine -NoNewWindow -PassThru -RedirectStandardOutput $outFile -RedirectStandardError $errFile
    $null = $p.Handle
    $seen = @{ CrashLog = '' }
    $expectCrash = Test-FlowExpectsCrash $File.FullName
    if ($expectCrash) { Write-Host "EXPECT-CRASH $($File.BaseName): one app death is not a failure; a second one, or an ANR, is." }
    $probe = New-AppCrashProbe $script:Serial $packages[$App] $seen -ExpectCrash $expectCrash
    $limit = Get-MaestroMaxSeconds (Get-Content $File.FullName -Raw) $script:MaestroMaxRunSeconds $File.DirectoryName   # Slice 513 item 3: base limit plus the waits of the flow and its runFlow sub-flows
    Write-Host "LIMIT $($File.BaseName): Maestro may run at most $limit s (base $($script:MaestroMaxRunSeconds) s plus the flow's waits, loops counted; RTST_MAESTRO_MAX_SECONDS overrides)."   # Slice 513 item 3: the computed limit is visible at flow start
    $watch = Wait-ProcessWithCrashWatch $p $probe $script:CrashWatchPollSeconds $limit
    $killed = $watch.Killed
    $timedOut = $watch.TimedOut   # Slice 513 item 1: a timeout kill is reported as runner stuck, not as a crash kill
    $end = Resolve-MaestroEnd $p $killed  # Slice 301: every exit path ends in the same bounded wait-and-rekill; a tree still alive after it is RunnerStuck (common.ps1)
    # The two streams stay apart: the "Maestro failed:" text quotes the last lines of each, labelled, so neither stream's failure line is pushed out by the other's noise.
    $stdout = "$(Get-Content $outFile -Raw -ErrorAction SilentlyContinue)"
    $stderr = "$(Get-Content $errFile -Raw -ErrorAction SilentlyContinue)"
    return [pscustomobject]@{ Stdout = $stdout; Stderr = $stderr; ExitCode = $end.ExitCode; Killed = $killed; TimedOut = $timedOut; TimeoutSeconds = $limit; TreeStuck = $end.RunnerStuck; RunnerStuck = ($end.RunnerStuck -or $timedOut); StuckPid = $(if ($end.RunnerStuck) { $end.StuckPid } else { [int]$p.Id }); CrashLog = $seen.CrashLog }
}

# Slice 247 item a: the PHASES line of the flow just run (from Maestro's commands.json), printed after the PASS/FAIL line; $null when Maestro wrote none.
function Get-FlowPhasesLine([string]$FlowName, [datetime]$Since, [double]$TotalSeconds) {
    $file = Find-FlowCommandsFile $script:MaestroOut $Since
    if (-not $file) { return $null }
    return (Format-FlowPhases $FlowName (Get-FlowPhaseTimes (Get-Content $file -Raw)) $TotalSeconds)
}

# Slice 247 item c: a flow whose app died with a Mono SIGSEGV within 20 s of its start runs once more (the first run is reported as crash-retried); any other crash, or a second one, fails as before.
function Invoke-FlowCrashRetry([string]$Maestro, [System.IO.FileInfo]$File) {
    $runFlow = New-GuardedFlowRunBlock ${function:Invoke-GuardedFlow} $Maestro $File   # Slice 301 review: a closure cannot see this script's functions, so the function itself is passed in
    $isRetryable = { param($CrashLog) Test-RetryableMonoCrash $CrashLog $packages[$App] $script:MonoRetryMaxUptimeSeconds }
    return Invoke-CrashRetryFlow $File.BaseName (Join-Path $script:StateDir "logcat-i$Instance") $App $runFlow $isRetryable   # logic and tests: common.ps1 / test-speed.ps1
}

# Slice 207: the APK is built (or found in the cache) before the emulator lease is taken, so a cold build never holds the emulator or runs a waiter's wait out.
# Nothing is built when the installed app already matches the current inputs and -Install is not asked for.
# Slice 241 item 3: on a cache miss the emulator boots (detached, in the background) while the APK builds, and both are waited for before the install.
function Build-BeforeLease {
    $key = Get-BuildKey
    $record = Read-InstalledRecord $App
    $needed = $Install -or ((Get-InstalledKey $App) -ne $key) -or -not ($record -and $record.Identity)   # Slice 752: an old record with no identity is reinstalled too, so the cache check and exit 6 come before the lease and boot
    # A split's emulator 2 installs from the cache: a missing APK is built here, where the build's time is taken out of the -Budget, not in emulator 2's run, where it would count. Not with -NoBuild: emulator 2 may have the app installed already.
    $needed = $needed -or ($splitPlanned -and -not (Test-NoBuildRequested $NoBuild))
    if ($needed -and -not (Find-CachedBuild (Get-NoBuildLookupDir (Get-BuildDir $App (Get-EmulatorBuildPlatform $App) $key)) '*-Signed.apk')) {
        if (Test-NoBuildRequested $NoBuild) { Write-EmulatorNoBuildMiss $App $key; exit $script:EmulatorExitCacheMissed }
        Assert-RunBudget 'the build was looked up'
        $boot = if (Test-EmulatorPresent) { $null } else { Start-EmulatorBootInBackground $Instance -ColdBoot:$ColdBoot }
        if ($boot) { Write-Host "Cache miss: building the $App APK while $($script:Serial) boots." }
        $built = $false
        # install-debug.ps1 itself takes the build's time out of a -Budget, after its wait to start the build.
        try { & (Join-Path $PSScriptRoot 'install-debug.ps1') -App $App -Instance $Instance -BuildOnly; $built = $true }
        finally {
            # A failed build shows its own error: the boot is not waited for and its failure never replaces the build's, but the boot this call started is stopped.
            if ($boot -and $built) { Wait-EmulatorBoot $boot }
            elseif ($boot) { Stop-BackgroundBoot $boot $Instance }
        }
    }
}

function Find-RequestedFlows([string]$FlowDir) {
    if (-not $Flow) { return @(Find-FlowFiles $FlowDir '') }
    $found = @()
    $missing = @()
    foreach ($name in (Split-FlowList $Flow)) {
        $hit = @(Find-FlowFiles $FlowDir $name)
        if ($hit.Count -eq 0) { $missing += $name }
        $found += $hit
    }
    if ($missing.Count -gt 0) { throw "No flow named $($missing -join ', ') in $FlowDir (-Flow takes flow names, e.g. record-page-shows-words, or paths). Nothing was run." }
    return $found
}

# Slice 241: stops a detached emulator boot this run started (the start-warm wrapper first, so it cannot start the emulator after stop.ps1 ran, then the emulator).
function Stop-BackgroundBoot($Boot, [int]$InstanceNumber) {
    if (-not $Boot.HasExited) { & taskkill.exe /T /F /PID $Boot.Id 2>&1 | Out-Null }
    Set-RunBudgetCleaningUp $true   # also past the budget: an emulator this run booted for nothing does not stay
    try { & (Join-Path $PSScriptRoot 'stop.ps1') -Instance $InstanceNumber | Out-Null } finally { Set-RunBudgetCleaningUp $false }
}

# Slice 241 item 4: the second half of the flows on emulator 2, as a detached run-flows call (output to a file). Returns the process, or $null when nothing goes there.
function Start-SecondHalf($Names, $Boot) {
    if ($Names.Count -eq 0) { return $null }
    if (-not $Boot) { $null = & (Join-Path $PSScriptRoot 'new-avd.ps1'); $Boot = Start-EmulatorBootInBackground 2 }
    # Never start a flows run while the other emulator is still booting (Maestro: device not connected). The wait is bounded: a boot that hangs or fails sends these
    # flows to emulator 1 (a $null return), and the caller releases emulator 2.
    try { $booted = Wait-EmulatorBoot $Boot $script:SplitBootSeconds } catch { $booted = $false; Write-Host "SPLIT: emulator 2 failed to boot ($($_.Exception.Message))." }
    if (-not $booted) {
        Write-Host "SPLIT: emulator 2 was not ready in $($script:SplitBootSeconds) s; these flows run on this emulator instead: $($Names -join ', ')."
        Stop-BackgroundBoot $Boot 2
        return $null
    }
    $log = Join-Path $script:StateDir 'split-i2.log'
    # This detached call is a whole run-flows run on emulator-5556: it takes its own lease and runs Enable-DialogGuard / Restore-DialogGuard on that serial itself.
    $arguments = "-NoProfile -File `"$PSCommandPath`" -App $App -Instance 2 -Flow `"$($Names -join ',')`" -LogTimeoutSeconds $LogTimeoutSeconds"
    if ($NetSpeed) { $arguments += " -NetSpeed `"$NetSpeed`"" }   # Slice 532: the slow-link throttle follows the flows to emulator 2
    if ($NetDelay) { $arguments += " -NetDelay `"$NetDelay`"" }
    $arguments += " -HoldSeconds $HoldSeconds"
    Write-Host "SPLIT: $($Names.Count) flow(s) run on emulator-5556 at the same time: $($Names -join ', ') (output $log)."
    return Start-DetachedProcess (Get-Process -Id $PID).Path $arguments $log "$log.err"
}

function Wait-SecondHalf($Process) {
    if ($global:RtstRunBudget) {   # emulator 2's run has the same end and stops itself; it gets a minute more for its own cleanup, and one that still hangs is ended here
        $left = [math]::Max(0, ($global:RtstRunBudget.Deadline - (Get-Date)).TotalSeconds) + $script:SecondHalfCleanupSeconds
        if (-not $Process.WaitForExit([int](1000 * $left))) { Write-Host 'SPLIT: the run on emulator 2 did not end after its budget; ending it.'; Stop-ProcessTree $Process.Id }
    }
    $Process.WaitForExit()
    $null = $Process.Handle
    $log = Join-Path $script:StateDir 'split-i2.log'
    Write-Host '--- emulator 2 ---'
    Get-Content $log -ErrorAction SilentlyContinue | ForEach-Object { Write-Host "[i2] $_" }
    Get-Content "$log.err" -ErrorAction SilentlyContinue | ForEach-Object { Write-Host "[i2 err] $_" }
    return [int]$Process.ExitCode
}

# Renews the lease; stops the run (exit 4) when another run has taken the emulator since, because two runs on one serial is what the lease prevents.
# Takes the activity slot, but in short waits with the lease renewed between them: the wait for a free slot can outlast the lease (30 min).
function Start-FlowsActivity([string]$Kind, [string]$Owner) {
    $deadline = (Get-Date).AddMinutes($script:ActivityWaitMinutes)
    while ($true) {
        try { return (Start-Activity $Kind $script:ActivityWaitSliceMinutes) }
        catch {
            if ((Get-Date) -ge $deadline -or "$($_.Exception.Message)" -notmatch '^Not starting ') { throw }
            Assert-LeaseHeld $Owner 'while this run waited for a free slot'
        }
    }
}

function Assert-LeaseHeld([string]$Owner, [string]$When) {
    if (-not (Confirm-DeviceLease $script:Serial $Owner $script:EmulatorLeaseMinutes 'emulator')) {
        Write-Host "LEASE lost: another run took $($script:Serial) $When. Stopping so two runs never share one emulator."
        $script:DialogGuardLeaseLost = $true   # Restore-DialogGuard (in the finally) then leaves the setting to the run that holds the lease
        exit $script:ExitLeaseHeld
    }
}

$script:UnhealthyCount = 0  # Slice 215: emulator deaths seen in this run; the second one stops it (exit 5)
$script:SecondHalfCleanupSeconds = 90
$script:ActivityWaitMinutes = 90
$script:ActivityWaitSliceMinutes = 10
Build-BeforeLease
# One run on an emulator at a time. A second run waits for the first (a clearState in one would wipe the other's book); taken right before the install
# and released in the finally below (only when this run took it: a waiter that gave up must not remove the holder's lease).
$leaseOwner = Get-DeviceLeaseOwner 'run-flows'
$leaseTaken = $false
try {
    $heldBy = Wait-ForLease $script:Serial $leaseOwner $script:EmulatorLeaseMinutes (Limit-MinutesToRunBudget $LeaseWaitMinutes) 'emulator'
    if ($heldBy) { Assert-RunBudget "waiting for $($script:Serial), used by $heldBy" }
    if ($heldBy) { Write-Host "LEASE held: $($script:Serial) is used by $heldBy; waited $LeaseWaitMinutes min. Not running flows."; exit $script:ExitLeaseHeld }
    $leaseTaken = $true
    $maestro = Find-Maestro
    $env:MAESTRO_CLI_NO_ANALYTICS = '1'
    # Maestro keeps its state and logs under the Java user.home: put them in the shared tools folder, not the user profile.
    $toolsDir = Split-Path (Split-Path (Split-Path $maestro -Parent) -Parent) -Parent
    $script:MaestroOut = Join-Path $toolsDir "maestro-out\i$Instance"
    # One Java user.home per emulator instance, so two flows runs at once never share Maestro's port forwarding or state.
    $script:MaestroHome = Join-Path $toolsDir "maestro-home\i$Instance"
    $null = New-Item -ItemType Directory -Force $script:MaestroOut, $script:MaestroHome
    Write-Host "Instance ${Instance}: Maestro home $($script:MaestroHome)"
    $removedStale = Remove-StaleMaestroTempDirs $toolsDir   # Slice 315 item 1: folders of dead runs; a live pid's folder stays
    if ($removedStale -gt 0) { Write-Host "MAESTRO-TEMP-APK swept $removedStale stale run folder$(if ($removedStale -eq 1) { '' } else { 's' })." }
    $script:MaestroTempDir = Get-MaestroTempDir $toolsDir $Instance   # Slice 315 items 1-3: this run's own java.io.tmpdir, deleted in the outer finally below
    $null = New-Item -ItemType Directory -Force $script:MaestroTempDir
    $env:MAESTRO_OPTS = "-Duser.home=$(Get-SpaceFreePath $script:MaestroHome) $(Get-MaestroTempOption (Get-SpaceFreePath $script:MaestroTempDir))"   # throws before Maestro starts when a path has a space and no short name
    $env:MAESTRO_CLI_NO_ANALYTICS_NOTIFICATION = '1'
    # Slice 241 item 4: the flows are known now, so a split's second emulator boots while this one installs.
    $flowDir = Join-Path $script:RepoRoot ".maestro\$App"
    $files = @(Find-RequestedFlows $flowDir)   # Slice 225: -Flow also finds a flow under needs-file/ and accepts a path
    if (-not $files) { throw "No flows found in $flowDir$(if ($Flow) { " named $((Split-FlowList $Flow) -join ', ')" }) (-Flow takes flow names, e.g. record-page-shows-words, or paths)." }
    $splitAsked = ($Split.IsPresent -or $env:RTST_SPLIT -eq '1') -and $Instance -eq 1
    $splitPlan = Split-FlowNames @($files | ForEach-Object { $_.BaseName }) $splitAsked
    $boot2 = $null
    if ($splitPlan.Second.Count -gt 0) { $null = & (Join-Path $PSScriptRoot 'new-avd.ps1'); $boot2 = Start-EmulatorBootInBackground 2; $priorTwoEmulators = $env:RTST_ALLOW_TWO_EMULATORS; $env:RTST_ALLOW_TWO_EMULATORS = '1' }
    if ($Install) { & (Join-Path $PSScriptRoot 'install-debug.ps1') -App $App -Instance $Instance }
    else { & (Join-Path $PSScriptRoot 'start-warm.ps1') -Instance $Instance -ColdBoot:$ColdBoot | Out-Null }
    Assert-RunBudget 'the emulator started'

    # Slice 215: health first. A dead system_server must be reported and restarted here, not surface below as "not installed" (2026-10-31 kill test).
    $null = Confirm-EmulatorHealthy 'before the install check'

    # Without -Install the installed app must be the build for the current inputs; a stale one is replaced (from the cache when it exists).
    if (-not $Install) {
        $currentKey = Get-BuildKey
        $script:UnderTestKey = $currentKey
        $identityProblem = Get-InstalledBuildProblem (Read-InstalledRecord $App) $currentKey $script:RepoRoot (Get-DeviceBuildIdentity $packages[$App])   # Slice 752: another key, another identity or an old record all reinstall here, before the first flow
        if ((Get-InstalledKey $App) -ne $currentKey -or $identityProblem) {
            Write-Host "The installed $App build is not known to be the one under test (key $currentKey); installing it first."
            if ($identityProblem) { Write-Host $identityProblem }
            & (Join-Path $PSScriptRoot 'install-debug.ps1') -App $App -Instance $Instance
            Exit-OnNoBuildMiss
            Assert-RunBudget 'the app was installed'
        }
    }

    $ErrorActionPreference = 'Continue'
    $installed = & $script:Adb -s $script:Serial shell pm list packages $packages[$App]
    $ErrorActionPreference = 'Stop'
    $installProblem = Resolve-InstallProblem (Join-PmLines $installed) $packages[$App]   # Slice 225 item 4: one line per package, so two matching packages are both seen
    if ($installProblem -and $installProblem -like 'EMULATOR UNHEALTHY*') { Write-Host $installProblem; $null = Confirm-EmulatorHealthy 'at the install check'; $installed = & $script:Adb -s $script:Serial shell pm list packages $packages[$App]; $installProblem = Resolve-InstallProblem (Join-PmLines $installed) $packages[$App] }
    if ($installProblem) { throw "$installProblem; run install-debug.ps1 -App $App (or pass -Install)." }

    if (-not $script:UnderTestKey) { $script:UnderTestKey = Get-BuildKey }   # with -Install the key is taken here; the record install-debug just wrote is the baseline
    $total = [Diagnostics.Stopwatch]::StartNew()
    $stuckPid = 0
    $activity = Start-FlowsActivity "flows-$App-i$Instance" $leaseOwner
    try {
        Assert-LeaseHeld $leaseOwner 'while this run waited for a free slot'  # the wait for the quiet machine can be long
        Clear-AnrDialog 'before the flows'
        Confirm-EmulatorPreflight $maestro   # Slice 269
        Enable-DialogGuard   # Slice 253 item 1: every AVD; put back in the finally below (a leftover 1 from a killed run is cleared)
        $secondRun = Start-SecondHalf @($splitPlan.Second) $boot2
        $myNames = @($splitPlan.First)
        if (@($splitPlan.Second).Count -gt 0 -and -not $secondRun) { $myNames += @($splitPlan.Second) }   # emulator 2 did not come up: its flows run here
        $budgetNames = $myNames
        $results = New-Object System.Collections.Generic.List[object]
        $noTtsEngine = Test-NoTtsEngineConfirmed { Get-EmulatorTtsServices }   # Slice 317 item 4: two probes a few seconds apart; a `# needs: voice` flow is skipped before it runs only when both say no engine
        $crashedIn = $null
        $stopLine = ''
        foreach ($file in @($files | Where-Object { $myNames -contains $_.BaseName })) {
            if ($crashedIn) {   # Slice 241 item 1: the app is dead (or, Slice 301, the Maestro tree is stuck); running on only waits out each flow's timeouts
                Write-Host ("{0,-5} {1} ({2})" -f 'NOTRUN', $file.BaseName, $stopLine)
                $results.Add([pscustomobject]@{ Name = $file.BaseName; Seconds = 0; Problem = $null; Crash = @(); NotRun = $stopLine })
                continue
            }
            Assert-RunBudget "$($file.BaseName) was next"
            Assert-LeaseHeld $leaseOwner 'during the flows'  # renewed between flows
            $budgetFlow = $file.BaseName
            $fileNeeds = @(Get-FlowNeeds $file.FullName)
            $r = Invoke-FlowOnBuildUnderTest $file { if (Test-TabletSkip $fileNeeds $Instance) { New-TabletSkipResult $file $Instance } elseif (Test-NoVoiceSkip $fileNeeds $noTtsEngine) { New-NoVoiceSkipResult $file } else { Invoke-FlowCrashRetry $maestro $file } }
            if ($r.Problem -or $r.NotRun) { Assert-RunBudget "$($file.BaseName) ran" }   # a flow the budget cut is a timeout, not a failure of the app
            $buildStop = [bool]$r.PSObject.Properties['BuildMismatch']   # Slice 752: the build changed under the run; the flow is reported neither PASS nor FAIL
            Write-Host ("{0,-5} {1} ({2:n1} s){3}" -f $(if ($buildStop) { 'NOTRUN' } elseif ($r.Problem) { 'FAIL' } elseif ($r.NotRun) { 'SKIP' } else { 'PASS' }), $r.Name, $r.Seconds, $(if ($r.Retried) { ' [crash-retried]' } else { '' }))
            if ($r.Phases) { Write-Host $r.Phases }
            if ($r.Problem) { Write-Host ($r.Problem -replace '(?m)^', '      ') }
            $reason = Get-RunStopReason $r   # Slice 301: a stuck Maestro tree (it may still hold the device) or a crash ends the run; the stuck one is named as that, never as an app crash
            if ($buildStop) { $crashedIn = $r.Name; $stopLine = $r.NotRun; Write-Host $stopLine; Write-Host 'The remaining flows on this emulator are not run.' }
            elseif ($reason) { $crashedIn = $r.Name; $stopLine = Format-RunStopLine $r.Name $reason; Write-Host $stopLine; Write-Host 'The remaining flows on this emulator are not run.' }
            if (Test-RunnerStuck $r) { $stuckPid = $r.StuckPid }
            $results.Add($r)
            $budgetFlow = $null
        }
        if (-not $stuckPid) { Clear-AnrDialog 'after the flows' }
    } finally {
        if ($stuckPid) { Stop-ProcessTree $stuckPid }   # Slice 301: one last kill of the tree that would not exit
        Restore-DialogGuard; Stop-Activity $activity
    }
    $failed = @($results | Where-Object { $_.Problem }).Count
    $notRun = @($results | Where-Object { $_.NotRun -and -not (Test-FlowSkipped $_) }).Count   # a no-voice skip does not fail the run; any other not-run flow does (the same Test-FlowSkipped the summary uses)
    Write-Host (Format-FlowsSummary $App $results.ToArray() $total.Elapsed.TotalSeconds)
    if (Test-AnySkipReason $results.ToArray() $script:SkipReasonNoVoice) { Write-Host (Format-NoVoiceProbeLine) }
    foreach ($crashSummary in @(Format-CrashSummary $results.ToArray())) { Write-Host $crashSummary }
    foreach ($retrySummary in @(Format-RetrySummary $results.ToArray())) { Write-Host $retrySummary }
    foreach ($logLine in @(Format-RetryLogLines $results.ToArray())) { Write-Host $logLine }
    foreach ($stuckSummary in @(Format-RunnerStuckSummary $results.ToArray())) { Write-Host $stuckSummary }
    $secondExit = if ($secondRun) { Wait-SecondHalf $secondRun } else { 0 }
    if ($secondExit -eq $script:ExitBudgetEnded -and $failed -eq 0 -and $notRun -eq 0) { exit $script:ExitBudgetEnded }   # only emulator 2's flows were cut (its summary is above)
    if ($failed -gt 0 -or $notRun -gt 0 -or $secondExit -ne 0) { exit 1 }
} finally {
    $cut = $global:RtstRunBudget -and (Test-RunBudgetOver '')
    Set-RunBudgetCleaningUp $true   # from here on nothing throws because of the budget: the cleanup below always runs to its end
    if ($cut -and $secondRun -and $null -eq $secondExit) { $null = Wait-SecondHalf $secondRun }   # it reports its own flows, and emulator 2 must not be stopped under it
    if ($cut -and $leaseTaken -and -not $script:DialogGuardLeaseLost) { try { $null = Invoke-AdbBounded @('-s', $script:Serial, 'shell', 'am', 'force-stop', $script:MaestroDriverPackage) } catch { Write-Host "BUDGET: warning, the Maestro driver could not be stopped: $($_.Exception.Message)" } }   # its host side was ended; a driver left on the emulator breaks the next run's first flow
    try { $null = Remove-MaestroTempDir $script:MaestroTempDir } catch { Write-Warning "Maestro temp APK cleanup failed: $($_.Exception.Message)" }   # Slice 315 item 2: also when discovery, install or boot threw
    if ($leaseTaken) { Remove-Lease $script:Serial $leaseOwner 0 'emulator' | Out-Null }
    if ($boot2) { if ($null -eq $priorTwoEmulators) { Remove-Item Env:RTST_ALLOW_TWO_EMULATORS -ErrorAction SilentlyContinue } else { $env:RTST_ALLOW_TWO_EMULATORS = $priorTwoEmulators }; & (Join-Path $PSScriptRoot 'stop.ps1') -Instance 2 | Out-Null }   # only a split boots emulator 2, so only a split stops it
    Set-RunBudgetCleaningUp $false   # an -App auto run goes on with its next app
}
} finally {
    try { Remove-WorktreeRunMark $runMark } catch { Write-Warning "Run mark removal failed: $($_.Exception.Message)" }
    try { if ($null -eq $priorNoBuild) { Remove-Item Env:RTST_NO_BUILD -ErrorAction SilentlyContinue } else { $env:RTST_NO_BUILD = $priorNoBuild } } catch { Write-Warning "Restoring RTST_NO_BUILD failed: $($_.Exception.Message)" }
}
} finally { Stop-RunBudget $budgetRun }
