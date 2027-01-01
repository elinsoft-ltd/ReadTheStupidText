<#
.SYNOPSIS
  Self-test for the VM check dry run (_dryrun.ps1, Slice 253 item 3). Needs no VM and no package. Run in pwsh and powershell 5.1.
#>
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_dryrun.ps1')
$script:failed = 0
function Assert-Equal([string]$Name, $Expected, $Actual) {
    if ("$Expected" -ne "$Actual") { $script:failed++; Write-Host "FAIL: $Name expected [$Expected] got [$Actual]" }
}
function Count-Severity($Findings, [string]$Severity) { return @($Findings | Where-Object { $_.Severity -eq $Severity }).Count }

# A deliberately wrong expected size (the guest screen is 1024 x 768) fails in the dry run.
$wrongSize = "`$OpenWidth = 1280`n`$OpenHeight = 720`n"
$f = @(Get-CheckSourceFindings 'dino-bad' $wrongSize)
Assert-Equal 'wrong width fails' 1 (Count-Severity $f 'FAIL')
Assert-Equal 'wrong width is named' $true ($f[0].Message -like '*OpenWidth = 1280*')
Assert-Equal 'a size that fits the guest passes' 0 (Count-Severity @(Get-CheckSourceFindings 'dino-ok' "`$OpenWidth = 1000`n`$OpenHeight = 650`n") 'FAIL')
Assert-Equal 'a size clamped to the work area passes' 0 (Count-Severity @(Get-CheckSourceFindings 'dino-clamped' "`$OpenWidth = 1100`n`$work = Get-WorkArea`n") 'FAIL')

# A raw name lookup (the tooltip trap) fails; the library helpers pass.
$raw = '$e = $root.FindFirst($scope, (New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::NameProperty, "Next")))'
Assert-Equal 'raw NameProperty lookup fails' 1 (Count-Severity @(Get-CheckSourceFindings 'dino-raw' $raw) 'FAIL')
Assert-Equal 'Find-UiaExact passes' 0 (Count-Severity @(Get-CheckSourceFindings 'dino-exact' '$b = Find-UiaExact -Name "Next"') 'FAIL')

# Fixed waits: 3 s or more warns unless explained; shorter ones are quiet.
Assert-Equal 'a 5 s wait warns' 1 (Count-Severity @(Get-CheckSourceFindings 'x' 'Start-Sleep -Seconds 5') 'WARN')
Assert-Equal 'a 3000 ms wait warns' 1 (Count-Severity @(Get-CheckSourceFindings 'x' 'Start-Sleep -Milliseconds 3000') 'WARN')
Assert-Equal 'an explained wait is quiet' 0 (Count-Severity @(Get-CheckSourceFindings 'x' 'Start-Sleep -Seconds 5   # fixed-wait: the app saves 500 ms after a resize') 'WARN')
Assert-Equal 'a 1 s wait is quiet' 0 (Count-Severity @(Get-CheckSourceFindings 'x' 'Start-Sleep -Seconds 1') 'WARN')

# A parse error fails.
Assert-Equal 'a parse error fails' $true ((Count-Severity @(Get-CheckSourceFindings 'x' 'function {') 'FAIL') -ge 1)

# The package manifest: the check must look for the package's own executable.
$work = Join-Path ([IO.Path]::GetTempPath()) ("rtst-dryrun-" + [guid]::NewGuid().ToString('N'))
try {
    $null = New-Item -ItemType Directory -Force "$work\src"
    Set-Content "$work\src\AppxManifest.xml" '<Package><Applications><Application Id="App" Executable="DinoReader.App.exe" EntryPoint="Windows.FullTrustApplication" /></Applications></Package>'
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [System.IO.Compression.ZipFile]::CreateFromDirectory("$work\src", "$work\app.msix")
    $exe = Get-MsixExecutableName "$work\app.msix"
    Assert-Equal 'manifest executable is read from the msix' 'DinoReader.App' $exe
    Assert-Equal 'unreadable package gives $null' $null (Get-MsixExecutableName "$work\missing.msix")
    Assert-Equal 'the right process name passes' 0 @(Get-WrongExecutableFindings 'dino-x' "Get-AppWindows 'DinoReader.App'" $exe).Count
    Assert-Equal 'a wrong process name fails' 1 @(Get-WrongExecutableFindings 'dino-x' "Get-AppWindows 'ReadTheStupidText.App'" $exe).Count
    Assert-Equal 'no manifest: nothing to compare' 0 @(Get-WrongExecutableFindings 'dino-x' "Get-AppWindows 'Whatever.App'" $null).Count

    # Invoke-CheckDryRun end to end on a folder of checks: one bad file makes the count 1.
    $null = New-Item -ItemType Directory -Force "$work\checks"
    Set-Content "$work\checks\dino-bad.ps1" "`$ExpectedWidth = 1400"
    Set-Content "$work\checks\dino-good.ps1" "`$ExpectedWidth = 800"
    Assert-Equal 'dry run: a good check has no failure' 0 (Invoke-CheckDryRun @('dino-good') "$work\checks" "$work\app.msix" 6>$null)
    Assert-Equal 'dry run: a bad check has one failure' 1 (Invoke-CheckDryRun @('dino-good', 'dino-bad') "$work\checks" "$work\app.msix" 6>$null)
} finally { Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue }

# Every check in the repo passes its own dry run (so the guard never blocks a run on the checks already there).
$checksDir = Join-Path $PSScriptRoot 'checks'
$names = @(Get-ChildItem $checksDir -Filter '*-*.ps1' | Where-Object { $_.Name -notlike '_*' } | ForEach-Object { $_.BaseName })
Assert-Equal 'the repo checks pass the dry run' 0 (Invoke-CheckDryRun $names $checksDir $null 6>$null)

# Slice 780: the shared UIA search retry of checks\_lib.ps1, loaded alone (the rest of _lib.ps1 loads the desktop's assemblies).
function Get-ScriptAst([string]$Path) { return [System.Management.Automation.Language.Parser]::ParseFile($Path, [ref]$null, [ref]$null) }
$helper = (Get-ScriptAst (Join-Path $checksDir '_lib.ps1')).Find({ param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq 'Invoke-UiaSearch' }, $true)
Assert-Equal 'checks\_lib.ps1 has the shared UIA search helper' $true ($null -ne $helper)
if ($helper) {
    . ([scriptblock]::Create($helper.Extent.Text))
    $script:UiaRetries = 0
    $script:UiaRetryGuard = $null

    $script:calls = 0
    $answer = @(Invoke-UiaSearch { $script:calls++; 'card'; if ($script:calls -eq 1) { throw 'the tree was rebuilt' } } -PauseMs 10 6>$null)
    Assert-Equal 'a search that throws once then answers: the answer, without the failed try''s part' 'card' ($answer -join ',')
    Assert-Equal 'a search that throws once: run twice' 2 $script:calls
    Assert-Equal 'a search that throws once: one retry counted' 1 $script:UiaRetries

    $script:calls = 0
    $thrown = $null
    try { Invoke-UiaSearch { $script:calls++; throw (New-Object System.Runtime.InteropServices.COMException('Unrecognized error.')) } -What 'the cards' -LimitMs 500 -PauseMs 10 6>$null }
    catch { $thrown = $_.Exception }
    Assert-Equal 'a search that always throws is tried again' $true ($script:calls -gt 1)
    Assert-Equal 'a search that always throws: the first error and how long it tried' $true ("$($thrown.Message)" -like 'Unrecognized error. (UI Automation search for the cards still failing after * s, tries: *)')
    Assert-Equal 'a search that always throws keeps the error as the inner exception' $true ($thrown.InnerException -is [System.Runtime.InteropServices.COMException])

    foreach ($empty in @({ $script:calls++ }, { $script:calls++; return $null }, { $script:calls++; @() })) {
        $script:calls = 0
        $script:UiaRetries = 0
        $answer = Invoke-UiaSearch $empty 6>$null
        Assert-Equal "an empty answer is not retried ($empty)" '1 0 True' "$script:calls $script:UiaRetries $(-not $answer)"
    }

    $script:calls = 0
    $script:UiaRetryGuard = { throw 'FAIL the app died' }
    $message = ''
    try { Invoke-UiaSearch { $script:calls++; throw 'element not available' } -PauseMs 10 6>$null } catch { $message = $_.Exception.Message }
    Assert-Equal 'the guard names a dead app at once, with no retry' '1 FAIL the app died' "$script:calls $message"
    $script:UiaRetryGuard = $null
}

# Slice 780: no tree search of the library or of dino-store runs outside the helper.
function Test-InsideUiaSearch($Node) {
    for ($n = $Node.Parent; $n; $n = $n.Parent) {
        if ($n -is [System.Management.Automation.Language.ScriptBlockExpressionAst] -and $n.Parent -is [System.Management.Automation.Language.CommandAst] -and $n.Parent.GetCommandName() -eq 'Invoke-UiaSearch') { return $true }
    }
    return $false
}
foreach ($file in '_lib.ps1', 'dino-store.ps1') {
    $searches = (Get-ScriptAst (Join-Path $checksDir $file)).FindAll({ param($n) $n -is [System.Management.Automation.Language.InvokeMemberExpressionAst] -and $n.Member.Extent.Text -in 'FindAll', 'FindFirst' }, $true)
    $loose = @($searches | Where-Object { -not (Test-InsideUiaSearch $_) } | ForEach-Object { $_.Extent.StartLineNumber })
    Assert-Equal "$file has UIA searches" $true (@($searches).Count -gt 0)
    Assert-Equal "$file runs every UIA search through Invoke-UiaSearch (loose lines)" '' ($loose -join ',')
}
$store = Get-ScriptAst (Join-Path $checksDir 'dino-store.ps1')
$guard = @($store.FindAll({ param($n) $n -is [System.Management.Automation.Language.AssignmentStatementAst] -and $n.Left.Extent.Text -eq '$script:UiaRetryGuard' }, $true))
Assert-Equal 'dino-store names a dead app before any search retry' $true ($guard.Count -eq 1 -and $guard[0].Right.Extent.Text -like '*Assert-AppAlive*')
$told = @($store.FindAll({ param($n) $n -is [System.Management.Automation.Language.CommandAst] -and $n.GetCommandName() -eq 'Get-LookCounts' }, $true))
Assert-Equal 'dino-store tells the looks and retries in the pass and the failure text' 2 $told.Count

# Slice 780: Assert-RowSelected polls a window fetched anew: a row drawn late passes, a missing or unselected one is named.
foreach ($name in 'Test-WaitMet', 'Assert-RowSelected') {
    $definition = $store.Find({ param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq $name }, $true)
    Assert-Equal "dino-store.ps1 has $name" $true ($null -ne $definition)
    if ($definition) { . ([scriptblock]::Create($definition.Extent.Text)) }
}
function Assert-AppAlive { }
function Get-DinoWindow { return 'window' }
function Find-UiaById($Root, [string]$Id) {
    $script:looks++
    if ($script:looks -le $script:emptyLooks -or $null -eq $script:rowText) { return $null }
    return [pscustomobject]@{ Current = [pscustomobject]@{ Name = $script:rowText } }
}
function Get-RowFailure([int]$TimeoutSec) {
    $script:looks = 0
    try { Assert-RowSelected 'GalleryStore' $true 'the rail' -TimeoutSec $TimeoutSec; return '' }
    catch { return $_.Exception.Message }
}
$script:emptyLooks = 1
$script:rowText = 'Store, selected'
Assert-Equal 'an empty first look, then the selected row: passes' '' (Get-RowFailure 3)
Assert-Equal 'an empty first look, then the selected row: looked twice' 2 $script:looks
$script:emptyLooks = 0
$script:rowText = $null
$message = Get-RowFailure 1
Assert-Equal "never a row: fails with no rail row ($message)" $true ($message -like '*no rail row GalleryStore*')
$script:rowText = 'Store'
$message = Get-RowFailure 1
Assert-Equal "a row never selected: fails with selected expected ($message)" $true ($message -like '*selected expected True*')

# Slice 269: a trace string a check waits for must exist in src\.
$trace = "Wait-TraceAfter `$Package 'Dino shelf: a book is hovered' `$before 3`nCount-Trace `$Package 'gone line|real line'`nCount-Trace `$Package `"Dino keyboard: `$Key used`""
$traceFindings = @(Get-TraceStringFindings 'dino-x' $trace 'x Dino shelf: a book is hovered y REAL LINE z')
Assert-Equal 'a trace string present in src passes; one alternative is enough; a variable pattern is not read' 0 $traceFindings.Count
Assert-Equal 'a source interpolation stands for a word of the trace text' 0 @(Get-TraceStringFindings 'dino-x' "Count-Trace `$Package 'Dino keyboard: Space used'" 'W($"Dino keyboard: {e.Key} {(used ? "used" : "not used")} ({x})");').Count
Assert-Equal 'an interpolation does not make a different text match' 1 @(Get-TraceStringFindings 'dino-x' "Count-Trace `$Package 'Other thing: Space used'" 'W($"Dino keyboard: {e.Key} used");').Count
$regexFindings = @(Get-TraceStringFindings 'dino-x' "Count-Trace `$Package 'Dino shelf: \d+ books'" 'some source text')
Assert-Equal 'a regex pattern is warned about, never a false FAIL' 0 (Count-Severity $regexFindings 'FAIL')
Assert-Equal 'a regex pattern gives a WARN note' 1 (Count-Severity $regexFindings 'WARN')
Assert-Equal 'a doubled quote is read as one quote' 0 @(Get-TraceStringFindings 'dino-x' "Count-Trace `$Package 'it''s here'" "x it's here y").Count
$missing = @(Get-TraceStringFindings 'dino-x' "Count-Trace `$Package 'never written anywhere'" 'some source text')
Assert-Equal 'a trace string absent from src fails' 1 (Count-Severity $missing 'FAIL')
Assert-Equal 'the finding names the line' 1 $missing[0].Line

# Slice 269: the `# after:` header names checks that must run first; a missing file throws.
. (Join-Path $PSScriptRoot '_common.ps1')
$afterWork = Join-Path ([IO.Path]::GetTempPath()) ('rtst-after-' + [guid]::NewGuid().ToString('N'))
try {
    $null = New-Item -ItemType Directory -Force $afterWork
    Set-Content "$afterWork\dino-a.ps1" '# no header'
    Set-Content "$afterWork\dino-b.ps1" "# after: dino-a`n# body"
    Assert-Equal 'a check with no after header has no prerequisites' 0 @(Get-CheckAfter "$afterWork\dino-a.ps1" $afterWork).Count
    Assert-Equal 'an after header lists the named check' 'dino-a' (@(Get-CheckAfter "$afterWork\dino-b.ps1" $afterWork) -join ',')
    Set-Content "$afterWork\dino-c.ps1" '# after: dino-missing'
    $threw = $false
    try { Get-CheckAfter "$afterWork\dino-c.ps1" $afterWork | Out-Null } catch { $threw = $true }
    Assert-Equal 'an after header naming no check file throws' $true $threw
    Set-Content "$afterWork\dino-d.ps1" "# after: dino-b`n# body"
    Assert-Equal 'an after chain lists every prerequisite, first one first' 'dino-a,dino-b' (@(Get-CheckAfter "$afterWork\dino-d.ps1" $afterWork) -join ',')
    Set-Content "$afterWork\dino-g.ps1" "# after: dino-a, dino-b`n# body"   # diamond: dino-b also needs dino-a
    Assert-Equal 'a diamond lists each prerequisite once, in first-seen order' 'dino-a,dino-b' (@(Get-CheckAfter "$afterWork\dino-g.ps1" $afterWork) -join ',')
    Set-Content "$afterWork\dino-h.ps1" "# after: dino-b, dino-a`n# body"
    Assert-Equal 'a diamond keeps prerequisites before their dependants' 'dino-a,dino-b' (@(Get-CheckAfter "$afterWork\dino-h.ps1" $afterWork) -join ',')
    Set-Content "$afterWork\dino-e.ps1" "# after: dino-f`n# body"
    Set-Content "$afterWork\dino-f.ps1" "# after: dino-e`n# body"
    $threw = $false
    try { Get-CheckAfter "$afterWork\dino-e.ps1" $afterWork | Out-Null } catch { $threw = $true }
    Assert-Equal 'an after loop throws' $true $threw
} finally { Remove-Item $afterWork -Recurse -Force -ErrorAction SilentlyContinue }
Assert-Equal 'dino-reorder runs the whole first-run chain before it' 'dino-onboarding-keys,dino-onboarding,dino-launch' (@(Get-CheckAfter (Join-Path $checksDir 'dino-reorder.ps1') $checksDir) -join ',')
Assert-Equal 'the trial notice restart check sets the notice first' 'dino-onboarding-keys,dino-onboarding,dino-launch,dino-trial-reminder-set' (@(Get-CheckAfter (Join-Path $checksDir 'dino-trial-reminder-restart.ps1') $checksDir) -join ',')

if ($script:failed -gt 0) { Write-Host "$($script:failed) check(s) failed."; exit 1 }
Write-Host 'test-check-dryrun: all passed.'
exit 0
