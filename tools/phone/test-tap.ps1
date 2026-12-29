<#
.SYNOPSIS
  Self-test for the uiautomator dump parsing (common.ps1) and for tap.ps1 run against a saved dump (-XmlFile): node parse, entity decoding,
  exact-before-contains matching, -Index, bounds centre and the not-found exit code 3. Run it in both `powershell` (5.1) and `pwsh`. Needs no device.
#>
$ErrorActionPreference = 'Stop'
if (-not $env:ANDROID_HOME -and -not $env:ANDROID_SDK_ROOT) { $env:ANDROID_HOME = $env:TEMP }
. (Join-Path $PSScriptRoot 'common.ps1')

$xml = @'
<?xml version='1.0' encoding='UTF-8' standalone='yes' ?><hierarchy rotation="0">
<node index="0" package="uk.sirous.readthestupidtext.dbg" text="" resource-id="" class="android.widget.FrameLayout" clickable="false" bounds="[0,0][1080,2400]">
<node index="0" package="uk.sirous.readthestupidtext.dbg" text="Settings" resource-id="uk.sirous.readthestupidtext.dbg:id/title" class="android.widget.TextView" clickable="false" content-desc="" bounds="[40,100][400,180]" />
<node index="1" package="uk.sirous.readthestupidtext.dbg" text="Norsk" resource-id="uk.sirous.readthestupidtext.dbg:id/lang_row" class="android.widget.TextView" clickable="true" content-desc="" bounds="[0,400][1080,520]" />
<node index="2" package="uk.sirous.readthestupidtext.dbg" text="Norsk bokm&#229;l (more)" resource-id="" class="android.widget.TextView" clickable="true" content-desc="" bounds="[0,600][1080,720]" />
<node index="3" package="uk.sirous.readthestupidtext.dbg" text="Tom &amp; Jerry &quot;club&quot;" resource-id="" class="android.widget.TextView" clickable="true" content-desc="Open club" bounds="[100,800][300,900]" />
<node index="4" package="uk.sirous.readthestupidtext.dbg" text="norsk" resource-id="" class="android.widget.TextView" clickable="true" content-desc="" bounds="[0,1000][1080,1100]" />
<node index="5" package="uk.sirous.readthestupidtext.dbg" text="" resource-id="" class="android.view.View" clickable="false" content-desc="Back" bounds="[0,0][100,100]" />
<node index="6" package="uk.sirous.readthestupidtext.dbg" text="Sound" resource-id="id/sw" class="android.widget.Switch" clickable="true" checked="true" selected="false" bounds="[0,1200][1080,1300]" />
</node>
<node index="1" package="com.android.systemui" text="12:34" resource-id="com.android.systemui:id/clock" class="android.widget.TextView" clickable="false" content-desc="" bounds="[0,0][200,60]" />
</hierarchy>
'@

$failed = 0
function Assert-Equal([string]$Name, $Expected, $Actual) {
    if ($Expected -ne $Actual) { $script:failed++; Write-Host "FAIL: $Name expected [$Expected] got [$Actual]" }
}

$nodes = @(Read-UiNodes $xml)
Assert-Equal 'node count' 9 $nodes.Count
Assert-Equal 'package parsed' 'uk.sirous.readthestupidtext.dbg' $nodes[1].Package
Assert-Equal 'entities decoded' 'Tom & Jerry "club"' $nodes[4].Text
Assert-Equal 'clickable parsed' $true $nodes[2].Clickable
Assert-Equal 'content-desc parsed' 'Open club' $nodes[4].Desc

Assert-Equal 'checked parsed' $true $nodes[7].Checked
Assert-Equal 'unchecked parsed' $false $nodes[2].Checked

# Did the screen change: a switch flipping or a row going away counts, not only new texts.
$flipped = @(Read-UiNodes ($xml -replace 'checked="true"', 'checked="false"'))
Assert-Equal 'same screen: no change' $false (Compare-Screens $nodes $nodes).Changed
Assert-Equal 'toggle flip is a change' $true (Compare-Screens $nodes $flipped).Changed
# The status bar is not the app: a clock tick or a notification is no change.
$clockTick = @(Read-UiNodes ($xml -replace '12:34', '12:35'))
Assert-Equal 'status-bar clock tick is no change' $false (Compare-Screens $nodes $clockTick).Changed
Assert-Equal 'status-bar nodes are not in the signature' 0 @(Get-ScreenSignature $nodes | Where-Object { $_ -match '12:34' }).Count
$fewer = @($nodes | Select-Object -First 3)
$diff = Compare-Screens $nodes $fewer
Assert-Equal 'subset screen is a change (nodes removed)' $true $diff.Changed
Assert-Equal 'nothing added on a subset' 0 $diff.Added.Count
Assert-Equal 'dump ok' $true (Test-UiDumpOk @('UI hierarchy dumped to: /sdcard/window.xml'))
Assert-Equal 'dump failed' $false (Test-UiDumpOk @('ERROR: could not get idle state.'))

# Slice 548: the dump fallback chain against a fake adb (no device). The fake keeps a call log and fails the first $FailFirst dump calls like the S21 did (exit 137, no output).
function New-FakeAdb([int]$FailFirst, [string]$Samsung = 'UI hierchary dumped to: /sdcard/window.xml', [string]$FailOutput = '', [string[]]$Ps = $null, [string]$Xml = '<hierarchy/>', [int]$FailExit = 137, [scriptblock]$Before = $null) {
    if ($null -eq $Ps) { $Ps = @("  4242 app_process /system/bin $($script:AutomationProcessMarker).Launcher dump") }
    $state = @{ Dumps = 0; Calls = @(); Fail = $FailFirst; Ps = $Ps; Xml = $Xml }
    $adb = {
        param($a)
        $state.Calls += ,($a -join ' ')
        if ($Before) { & $Before $a $state }
        if ($a -contains 'uiautomator') {
            $state.Dumps++
            if ($state.Dumps -le $state.Fail) { if ($FailOutput) { $global:LASTEXITCODE = 1; return @($FailOutput) }; $global:LASTEXITCODE = $FailExit; return @() }
            $global:LASTEXITCODE = 0; return @($Samsung)
        }
        if ($a -contains 'ps') { return $state.Ps }
        if ($a -contains 'cat') { return @($state.Xml) }
        $global:LASTEXITCODE = 0; return @()
    }.GetNewClosure()
    return @{ Adb = $adb; State = $state }
}
$fake = New-FakeAdb 0
Assert-Equal 'chain: a working dump is read at once' '<hierarchy/>' (Get-PhoneDumpXml 'x' $fake.Adb)
Assert-Equal 'chain: one dump call when the first works' 1 $fake.State.Dumps
Assert-Equal 'chain: the Samsung "hierchary" typo still counts as success' $true (Test-UiDumpOk @('UI hierchary dumped to: /sdcard/window.xml'))
Assert-Equal 'chain: the old file is deleted before the dump' $true ($fake.State.Calls[0] -like 'shell rm -f /sdcard/window.xml')
$fake = New-FakeAdb 1
Assert-Equal 'chain: second attempt works' '<hierarchy/>' (Get-PhoneDumpXml 'x' $fake.Adb)
Assert-Equal 'chain: the slot is freed before the second attempt' 1 @($fake.State.Calls | Where-Object { $_ -like 'shell am force-stop dev.mobile.maestro.test' }).Count
Assert-Equal 'chain: a leftover uiautomator process is killed' 1 @($fake.State.Calls | Where-Object { $_ -eq 'shell kill 4242' }).Count
$fake = New-FakeAdb 2
Get-PhoneDumpXml 'x' $fake.Adb | Out-Null
Assert-Equal 'chain: third attempt is --compressed' 1 @($fake.State.Calls | Where-Object { $_ -like 'shell uiautomator dump --compressed*' }).Count
$fake = New-FakeAdb 3
Get-PhoneDumpXml 'x' $fake.Adb | Out-Null
Assert-Equal 'chain: fourth attempt uses /data/local/tmp' 1 @($fake.State.Calls | Where-Object { $_ -like 'shell uiautomator dump /data/local/tmp/window.xml' }).Count
$fake = New-FakeAdb 99
$message = ''; try { Get-PhoneDumpXml 'x' $fake.Adb | Out-Null } catch { $message = $_.Exception.Message }
Assert-Equal 'chain: every variant failing throws the distinct error' $true ($message.StartsWith($script:DumpUnavailablePrefix))
Assert-Equal 'chain: the error names the exit code and every variant tried' $true ($message -match 'exit 137' -and $message -match '--compressed' -and $message -match '/data/local/tmp' -and $message -match 'UiAutomation slot')
Assert-Equal 'chain: no cat after total failure (a stale file is never read)' 0 @($fake.State.Calls | Where-Object { $_ -like 'shell cat*' }).Count
Assert-Equal 'chain: four dump attempts and no more' 4 $fake.State.Dumps
# Finding 1: an error with text and no holder running (a transient idle error) must not kill anything; a running Maestro driver is stopped.
$fake = New-FakeAdb 1 -FailOutput 'ERROR: could not get idle state.' -Ps @('  99 sh')
Assert-Equal 'chain: transient error, no holder: the dump is retried' '<hierarchy/>' (Get-PhoneDumpXml 'x' $fake.Adb)
Assert-Equal 'chain: transient error, no holder: nothing is force-stopped' 0 @($fake.State.Calls | Where-Object { $_ -like 'shell am force-stop*' }).Count
$fake = New-FakeAdb 1 -FailOutput 'ERROR: could not get idle state.' -Ps @('  500 u0_a1 dev.mobile.maestro.test')
Get-PhoneDumpXml 'x' $fake.Adb | Out-Null
Assert-Equal 'chain: a running Maestro driver is force-stopped' 1 @($fake.State.Calls | Where-Object { $_ -eq 'shell am force-stop dev.mobile.maestro.test' }).Count
Assert-Equal 'chain: the Maestro package that is not running is left alone' 0 @($fake.State.Calls | Where-Object { $_ -eq 'shell am force-stop dev.mobile.maestro' }).Count
# Finding 2: a success line with an empty or garbage read-back is a failed variant, not the result.
$fake = New-FakeAdb 0 -Xml ''
$message = ''; try { Get-PhoneDumpXml 'x' $fake.Adb | Out-Null } catch { $message = $_.Exception.Message }
Assert-Equal 'chain: empty read-back ends in the distinct error' $true ($message.StartsWith($script:DumpUnavailablePrefix))
Assert-Equal 'chain: empty read-back is named in the detail' $true ($message -match 'no <hierarchy> \(empty\)')
Assert-Equal 'chain: empty read-back tries all four variants' 4 $fake.State.Dumps
$fake = New-FakeAdb 0 -Xml 'garbage'
$message = ''; try { Get-PhoneDumpXml 'x' $fake.Adb | Out-Null } catch { $message = $_.Exception.Message }
Assert-Equal 'chain: garbage read-back is named in the detail' $true ($message -match '\(garbage\)')
# Slice 548 check: a hung dump (Invoke-Adb throws "Phone not responding") is a failed variant; the chain frees the holder and goes on, and total failure keeps the distinct error.
function New-HungAdb([int]$HangFirst) {
    $state = @{ Dumps = 0; Calls = @() }
    $adb = {
        param($a)
        $state.Calls += ,($a -join ' ')
        if ($a -contains 'uiautomator') {
            $state.Dumps++
            if ($state.Dumps -le $HangFirst) { throw 'Phone not responding over adb: adb shell uiautomator dump did not finish in 30 s.' }
            $global:LASTEXITCODE = 0; return @('UI hierarchy dumped to: /sdcard/window.xml')
        }
        if ($a -contains 'ps') { return @('  500 u0_a1 dev.mobile.maestro.test') }
        if ($a -contains 'cat') { return @('<hierarchy/>') }
        $global:LASTEXITCODE = 0; return @()
    }.GetNewClosure()
    return @{ Adb = $adb; State = $state }
}
$hung = New-HungAdb 1
Assert-Equal 'chain: a hung first dump does not abort the chain' '<hierarchy/>' (Get-PhoneDumpXml 'x' $hung.Adb)
Assert-Equal 'chain: after a hung dump the holder is freed' 1 @($hung.State.Calls | Where-Object { $_ -eq 'shell am force-stop dev.mobile.maestro.test' }).Count
$hung = New-HungAdb 99
$message = ''; try { Get-PhoneDumpXml 'x' $hung.Adb | Out-Null } catch { $message = $_.Exception.Message }
Assert-Equal 'chain: every variant hanging ends in the distinct error (tap.ps1 exit 8)' $true ($message.StartsWith($script:DumpUnavailablePrefix))
Assert-Equal 'chain: the hang is in the per-variant detail' $true ($message -match 'hung' -and $message -match 'Phone not responding')
Assert-Equal 'chain: all four variants were tried after hangs' 4 $hung.State.Dumps
# Only exit 137 is the held-slot signal: an empty output with another exit code must not force-stop both Maestro packages.
$fake = New-FakeAdb 1 -FailOutput '' -Ps @('  99 sh') -FailExit 1
Assert-Equal 'chain: empty output with exit 1 still recovers' '<hierarchy/>' (Get-PhoneDumpXml 'x' $fake.Adb)
Assert-Equal 'chain: empty output with exit 1 is not a held slot (no blind force-stop)' 0 @($fake.State.Calls | Where-Object { $_ -like 'shell am force-stop*' }).Count
# Review follow-up 1: the run's budget ending (an Invoke-Adb "BUDGET:" throw) is rethrown, never swallowed into the generic DumpUnavailable, and the chain stops there.
$budget = New-FakeAdb 99 -Before { param($a, $s) if ($a -contains 'uiautomator') { throw (New-BudgetExceededMessage 'waiting for adb') } }
$message = ''; try { Get-PhoneDumpXml 'x' $budget.Adb | Out-Null } catch { $message = $_.Exception.Message }
Assert-Equal 'chain: a budget error is rethrown as-is' $true ($message.StartsWith($script:BudgetExceededPrefix))
Assert-Equal 'chain: the chain stops at the budget error (one dump call)' 1 @($budget.State.Calls | Where-Object { $_ -like 'shell uiautomator dump*' }).Count
$budget = New-FakeAdb 0 -Before { param($a, $s) if ($a -contains 'rm') { throw (New-BudgetExceededMessage 'waiting for adb') } }
$message = ''; try { Get-PhoneDumpXml 'x' $budget.Adb | Out-Null } catch { $message = $_.Exception.Message }
Assert-Equal 'chain: a budget error while preparing is rethrown too' $true ($message.StartsWith($script:BudgetExceededPrefix) -and @($budget.State.Calls | Where-Object { $_ -like 'shell uiautomator dump*' }).Count -eq 0)
# Review follow-up 3: a caught prep failure on the first variant must not hide exit 137 (held slot): the later blind force-stop still fires.
$prep = New-FakeAdb 1 -Ps @('  99 sh') -Before { param($a, $s) if ($a -contains 'rm' -and -not $s.PrepFailed) { $s.PrepFailed = $true; throw 'Phone not responding over adb: rm' } }
Assert-Equal 'chain: first-variant prep failure then exit 137 still recovers' '<hierarchy/>' (Get-PhoneDumpXml 'x' $prep.Adb)
Assert-Equal 'chain: first-variant prep failure does not stop the blind force-stop on exit 137' 2 @($prep.State.Calls | Where-Object { $_ -like 'shell am force-stop*' }).Count
$fake = New-FakeAdb 1
$message = ''; try { Get-PhoneDumpXml 'x' $fake.Adb -Quick | Out-Null } catch { $message = $_.Exception.Message }
Assert-Equal 'chain: -Quick makes one attempt and no slot freeing' $true ($fake.State.Dumps -eq 1 -and $message.StartsWith($script:DumpUnavailablePrefix) -and @($fake.State.Calls | Where-Object { $_ -like 'shell am force-stop*' }).Count -eq 0)
$script:SeenTimeouts = @()
function Invoke-Adb([string]$Serial, [string[]]$Arguments, [int]$TimeoutSeconds = 0) { $script:SeenTimeouts += $TimeoutSeconds; $global:LASTEXITCODE = 0; if ($Arguments -contains 'uiautomator') { return @('UI hierarchy dumped to: /sdcard/window.xml') }; if ($Arguments -contains 'cat') { return @('<hierarchy/>') }; return @() }
try { Get-PhoneDumpXml 'x' -Quick | Out-Null }
finally { Remove-Item Function:\Invoke-Adb -ErrorAction SilentlyContinue; . (Join-Path $PSScriptRoot 'common.ps1') }   # the stub never outlives this check; the real Invoke-Adb is back
Assert-Equal 'chain: -Quick without -Adb gives every adb call the 8 s timeout (closure keeps it)' $true ($script:SeenTimeouts.Count -ge 3 -and @($script:SeenTimeouts | Where-Object { $_ -ne 8 }).Count -eq 0)
Set-CheckDeadline (Get-Date).AddSeconds(-5)
$plain = New-FakeAdb 0 -Before { param($a, $s) if ($a -contains 'uiautomator') { throw 'Phone not responding over adb: dump' } }
$message = ''; try { Get-PhoneDumpXml 'x' $plain.Adb | Out-Null } catch { $message = $_.Exception.Message }
Set-CheckDeadline $null
Assert-Equal 'chain: a plain adb error after the deadline is rethrown as a BUDGET error (TIMEOUT, not FAIL)' $true ($message.StartsWith($script:BudgetExceededPrefix))
$catFail = New-FakeAdb 0 -Before { param($a, $s) if ($a -contains 'cat') { throw 'Phone not responding over adb: cat' } }
$message = ''; try { Get-PhoneDumpXml 'x' $catFail.Adb | Out-Null } catch { $message = $_.Exception.Message }
Assert-Equal 'chain: a failing read-back is a failed variant (UIDUMP-UNAVAILABLE after trying them all), not a raw adb error' $true ($message.StartsWith($script:DumpUnavailablePrefix) -and $message -like '*reading the file back failed*')
Set-CheckDeadline (Get-Date).AddSeconds(-5)
$message = ''; try { Get-PhoneDumpXml 'x' $catFail.Adb | Out-Null } catch { $message = $_.Exception.Message }
Set-CheckDeadline $null
Assert-Equal 'chain: a read-back error after the deadline is rethrown as a BUDGET error' $true ($message.StartsWith($script:BudgetExceededPrefix))
Assert-Equal 'leftover pids parsed' '4242,77' ((Get-LeftoverUiAutomatorPids @('  4242 app_process x com.android.commands.uiautomator.Launcher', '99 sh', " 77 app_process $($script:AutomationProcessMarker)")) -join ',')

$exact = @(Find-UiNodes $nodes 'Text' 'Norsk')
Assert-Equal 'exact match wins (contains is not used)' 1 $exact.Count
Assert-Equal 'exact match is the row' 'uk.sirous.readthestupidtext.dbg:id/lang_row' $exact[0].Id
$contains = @(Find-UiNodes $nodes 'Text' 'NORSK')
Assert-Equal 'case-insensitive contains finds three' 3 $contains.Count
Assert-Equal 'contains keeps screen order' 'Norsk' $contains[0].Text
Assert-Equal 'id exact' 1 @(Find-UiNodes $nodes 'Id' 'uk.sirous.readthestupidtext.dbg:id/title').Count
Assert-Equal 'desc contains' 1 @(Find-UiNodes $nodes 'Desc' 'club').Count
Assert-Equal 'not found' 0 @(Find-UiNodes $nodes 'Text' 'Svenska').Count

Assert-Equal 'match kind exact' 'Exact' (Resolve-UiMatch $nodes 'Text' 'Norsk').Kind
Assert-Equal 'match kind contains' 'Contains' (Resolve-UiMatch $nodes 'Text' 'NORSK').Kind
Assert-Equal 'match kind none' 'None' (Resolve-UiMatch $nodes 'Text' 'Svenska').Kind

# Foreground package: the expected app must be on screen (SystemUI ignored); someone else's app or an empty dump is not.
$dbg = 'uk.sirous.readthestupidtext.dbg'
Assert-Equal 'foreground match' 'Match' (Resolve-ForegroundPackage $nodes $dbg)
Assert-Equal 'foreground is another app' 'Mismatch' (Resolve-ForegroundPackage $nodes 'uk.sirous.dinoreader.dbg')
Assert-Equal 'foreground store app' 'Mismatch' (Resolve-ForegroundPackage @(Read-UiNodes ($xml -replace 'readthestupidtext\.dbg" text', 'readthestupidtext" text')) $dbg)
Assert-Equal 'foreground: only SystemUI is Unknown' 'Unknown' (Resolve-ForegroundPackage @($nodes | Where-Object { $_.Package -eq 'com.android.systemui' }) $dbg)
Assert-Equal 'foreground: no package in the dump is Unknown' 'Unknown' (Resolve-ForegroundPackage @(Read-UiNodes ($xml -replace ' package="[^"]*"', '')) $dbg)

$centre = Get-NodeCentre $exact[0]
Assert-Equal 'centre x' 540 $centre.X
Assert-Equal 'centre y' 460 $centre.Y

# tap.ps1 itself against the saved dump, in a child of the same PowerShell edition.
$dump = Join-Path ([IO.Path]::GetTempPath()) ('rtst-tap-test-' + [guid]::NewGuid().ToString('N') + '.xml')
$engine = (Get-Process -Id $PID).Path
$savedAllowTests = $env:RTST_ALLOW_TESTS; $env:RTST_ALLOW_TESTS = '1'   # Slice 510: the saved dump is an RTST screen and tap reads only the dump (no device), so the maintenance guard is lifted for this self-test only
try {
    Set-Content $dump $xml -Encoding UTF8
    $tap = Join-Path $PSScriptRoot 'tap.ps1'
    $out = & $engine -NoProfile -File $tap -Text 'Norsk' -App rtst -XmlFile $dump
    Assert-Equal 'tap finds the node: exit 0' 0 $LASTEXITCODE
    Assert-Equal 'tap prints the centre' $true (($out -join ' ') -match '\(540, 460\)')
    $out = & $engine -NoProfile -File $tap -Text 'NORSK' -Index 2 -App rtst -XmlFile $dump
    Assert-Equal 'tap -Index 2 of the contains list: exit 0' 0 $LASTEXITCODE
    $out = & $engine -NoProfile -File $tap -Text 'NORSK' -App rtst -XmlFile $dump
    Assert-Equal 'tap contains with several hits and no -Index: exit 3' 3 $LASTEXITCODE
    Assert-Equal 'tap lists the ambiguous hits' $true (($out -join ' ') -match '\[2\] norsk')
    $out = & $engine -NoProfile -File $tap -Text 'ound' -App rtst -XmlFile $dump
    Assert-Equal 'tap a single contains hit: exit 0' 0 $LASTEXITCODE
    $out = & $engine -NoProfile -File $tap -Text 'Norsk' -App dino -XmlFile $dump
    Assert-Equal 'tap with another app expected: exit 6' 6 $LASTEXITCODE
    $ErrorActionPreference = 'Continue'  # the refusal is written to stderr; Windows PowerShell 5.1 turns that into an error under Stop
    $out = & $engine -NoProfile -File $tap -Text 'Norsk' -Package 'com.android.settings' -XmlFile $dump 2>&1
    $ErrorActionPreference = 'Stop'
    Assert-Equal 'tap refuses a package outside the dev allow-list' $true ($LASTEXITCODE -ne 0 -and $LASTEXITCODE -ne 6)
    $out = & $engine -NoProfile -File $tap -Text 'Svenska' -App rtst -XmlFile $dump
    Assert-Equal 'tap not found: exit 3' 3 $LASTEXITCODE
    Assert-Equal 'tap lists the clickable texts' $true (($out -join ' ') -match 'Norsk bokm')
} finally {
    $env:RTST_ALLOW_TESTS = $savedAllowTests
    Remove-Item $dump -Force -ErrorAction SilentlyContinue
}

if ($failed) { Write-Host "$failed tap checks failed (PowerShell $($PSVersionTable.PSVersion))."; exit 1 }
Write-Host "All tap checks pass (PowerShell $($PSVersionTable.PSVersion))."
exit 0
# probe 761
