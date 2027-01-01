<#
.SYNOPSIS
  Self-test for Slice 518 item 24: the `-App auto` list of run-flows.ps1 (auto-apps.ps1) drops RTST unless RTST_ALLOW_TESTS=1,
  keeps Dino, and an empty list stays empty (the "no app touched" skip). Pure logic, no device. Run in pwsh and powershell 5.1.
#>
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'auto-apps.ps1')
$script:failed = 0
function Assert-Equal([string]$Name, $Expected, $Actual) {
    if ("$Expected" -ne "$Actual") { $script:failed++; Write-Host "FAIL: $Name expected [$Expected] got [$Actual]" }
}

$saved = $env:RTST_ALLOW_TESTS
try {
    Remove-Item Env:RTST_ALLOW_TESTS -ErrorAction SilentlyContinue
    Assert-Equal 'default: both touched -> dino only' 'dino' ((Select-AutoApps @('rtst', 'dino')) -join ',')
    Assert-Equal 'default: rtst only -> nothing (a skip, not a failure)' 0 (@(Select-AutoApps @('rtst')).Count)
    Assert-Equal 'default: dino only stays' 'dino' ((Select-AutoApps @('dino')) -join ',')
    Assert-Equal 'default: nothing touched -> nothing' 0 (@(Select-AutoApps @()).Count)
    Assert-Equal 'default: null -> nothing' 0 (@(Select-AutoApps $null).Count)
    Assert-Equal 'default: blank lines are dropped' 'dino' ((Select-AutoApps @('', ' dino ', $null)) -join ',')
    $env:RTST_ALLOW_TESTS = '0'
    Assert-Equal 'RTST_ALLOW_TESTS=0 still drops rtst' 'dino' ((Select-AutoApps @('rtst', 'dino')) -join ',')
    $env:RTST_ALLOW_TESTS = '1'
    Assert-Equal 'RTST_ALLOW_TESTS=1: both kept, in order' 'rtst,dino' ((Select-AutoApps @('rtst', 'dino')) -join ',')
    Assert-Equal 'RTST_ALLOW_TESTS=1: rtst only stays' 'rtst' ((Select-AutoApps @('rtst')) -join ',')
} finally {
    if ($null -eq $saved) { Remove-Item Env:RTST_ALLOW_TESTS -ErrorAction SilentlyContinue } else { $env:RTST_ALLOW_TESTS = $saved }
}

# run-flows.ps1 must read the list through the function, not a private copy of the filter.
$source = Get-Content (Join-Path $PSScriptRoot 'run-flows.ps1') -Raw
Assert-Equal 'run-flows.ps1 dot-sources auto-apps.ps1' $true ($source -match "auto-apps\.ps1")
Assert-Equal 'run-flows.ps1 -App auto uses Select-AutoApps' $true ($source -match 'Select-AutoApps @\(')

# ClaudeSkills Slice 616: the run of each app gets every parameter the caller gave; a new parameter that is not passed on fails here.
$ast = [System.Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot 'run-flows.ps1'), [ref]$null, [ref]$null)
$calls = @($ast.FindAll({ param($node) $node -is [System.Management.Automation.Language.CommandAst] -and $node.CommandElements[0].Extent.Text -eq '$PSCommandPath' }, $true))
Assert-Equal 'run-flows.ps1 -App auto calls itself in one place' 1 $calls.Count
$passed = @($calls[0].CommandElements | Where-Object { $_ -is [System.Management.Automation.Language.CommandParameterAst] } | ForEach-Object { $_.ParameterName })
$notPassed = @($ast.ParamBlock.Parameters | ForEach-Object { $_.Name.VariablePath.UserPath } | Where-Object { $_ -notin $passed })
Assert-Equal '-App auto passes every parameter on (-Flow by splatting, -Budget through the shared clock)' 'Flow,Budget' ($notPassed -join ',')

if ($script:failed -gt 0) { Write-Host "$script:failed check(s) failed"; exit 1 }
Write-Host 'test-auto-apps: all checks passed'
exit 0
