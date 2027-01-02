# Slice 825 part B: the default Dino check list and its named groups for Invoke-DesktopTest.ps1 (-Group <name>). Needs no VM: the self-test test-check-groups.ps1 loads this file.
# The whole default list of 14 checks is longer than the 10 minute limit of one run (Slice 765: cut at 525 s), so `-App dino` with no -Group and no -Check never runs it in one VM session:
# it runs each group below one after another through the same script, each with its own VM start (Resolve-DinoRunGroups says which; Get-CombinedExitCode combines the exits).
# Each group repeats the chain dino-onboarding-keys, dino-onboarding, dino-launch first (every group starts on a restored 'clean' guest).

# The default Dino list: the checks of all the groups together (`-App dino` runs them group by group). dino-icon-capture only takes pictures: it is not in it and runs only with -Check dino-icon-capture.
$script:DinoDefaultChecks = @('dino-onboarding-keys', 'dino-onboarding', 'dino-launch', 'dino-open-book', 'dino-page-turn', 'dino-settings', 'dino-keyboard', 'dino-gate', 'dino-record', 'dino-window', 'dino-desktop-polish', 'dino-reorder', 'dino-playlists', 'dino-lock-touch')

# The checks every group starts with, in order (dino-page-turn and others declare no `# after:` of their own, so the chain is written here).
$script:DinoGroupBase = @('dino-onboarding-keys', 'dino-onboarding', 'dino-launch')

# Group name -> the checks it runs after the base chain, in run order. dino-window runs last because it closes and restarts the app.
$script:DinoCheckGroups = [ordered]@{
    reading = @('dino-open-book', 'dino-page-turn', 'dino-settings', 'dino-keyboard', 'dino-gate', 'dino-desktop-polish')
    shelf   = @('dino-record', 'dino-reorder', 'dino-playlists', 'dino-lock-touch')
    window  = @('dino-window')
}

function Get-DinoGroupNames {
    return @($script:DinoCheckGroups.Keys)
}

function Resolve-DinoGroup {
    # The ordered check list of one group: the base chain, then each member with the checks it needs first (`# after:` headers, followed by Get-CheckAfter), every check once.
    # An unknown name throws a plain message naming the groups.
    param([Parameter(Mandatory)] [string] $Name, [Parameter(Mandatory)] [string] $ChecksDir)
    if (-not $script:DinoCheckGroups.Contains($Name)) { throw "-Group ${Name}: no such group. The groups are: $((Get-DinoGroupNames) -join ', ')." }
    $list = @($script:DinoGroupBase)
    foreach ($member in $script:DinoCheckGroups[$Name]) {
        $needs = @(Get-CheckAfter (Join-Path $ChecksDir "$member.ps1") $ChecksDir)
        foreach ($check in (@($needs) + @($member))) { if ($list -notcontains $check) { $list += $check } }
    }
    return @($list)
}

function Resolve-DinoRunGroups {
    # The groups one `-App dino` run has to run one after another: every group when neither -Group nor -Check is given, else none (a single session, as asked).
    # Any other app gets none (RTST has no groups).
    param([string] $App, [string] $Group, [string] $Check)
    if ($App -ne 'dino' -or $Group -or $Check) { return @() }
    return @(Get-DinoGroupNames)
}

function New-GroupRunArguments {
    # The parameters of one group's own run, from the caller's ($Given, e.g. $PSBoundParameters): every option the caller gave goes on unchanged (-Sabotage, -Processors, -SkipPreflight, the -With... ones, -VmRoot, -MinFreeMemoryGB),
    # with these changes: -Group is the group; -Package is the one package found or built once; -KeepRunning reaches only the last group (every group's start restores 'clean', so a VM left on between groups would only be shut down by the next one);
    # -CopyOut gets a sub-folder per group, so the base checks all groups repeat and each group's crash evidence never overwrite one another.
    param([Parameter(Mandatory)] [hashtable] $Given, [Parameter(Mandatory)] [string] $Name, [Parameter(Mandatory)] [string] $Package, [bool] $IsLast)
    $run = @{} + $Given
    $run['App'] = 'dino'
    $run['Group'] = $Name
    $run['Package'] = $Package
    if (-not $IsLast) { $run.Remove('KeepRunning') }
    if ($run.ContainsKey('CopyOut')) { $run['CopyOut'] = ($run['CopyOut'].TrimEnd('\', '/')) + '\' + $Name }   # a plain join: the folder need not exist, and the self-test runs without Windows drives
    return $run
}

function Get-CombinedExitCode {
    # One exit code for several runs: a real failure (any code other than 0 and the preflight NO-GO) gives 1 and outranks a NO-GO, which gives the NO-GO code; else 0.
    # A caller that reads the NO-GO code as "environment, ask" never misses a failure behind it, whatever the order.
    param([int[]] $Codes, [int] $NoGoCode = 3)
    $worst = 0
    foreach ($code in $Codes) {
        if ($code -eq $NoGoCode) { if ($worst -eq 0) { $worst = $NoGoCode } }
        elseif ($code -ne 0) { $worst = 1 }
    }
    return $worst
}
