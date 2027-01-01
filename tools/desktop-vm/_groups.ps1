# Slice 825 part B: the default Dino check list and its named groups for Invoke-DesktopTest.ps1 (-Group <name>). Needs no VM: the self-test test-check-groups.ps1 loads this file.
# The whole default list of 14 checks is longer than the 10 minute limit of one run (Slice 765: cut at 525 s). Each group below is run by its own command, with the VM start,
# and each repeats the chain dino-onboarding-keys, dino-onboarding, dino-launch first (every group starts on a restored 'clean' guest).

# The default Dino list (what `-App dino` runs). dino-icon-capture only takes pictures: it is not in it and runs only with -Check dino-icon-capture.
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
