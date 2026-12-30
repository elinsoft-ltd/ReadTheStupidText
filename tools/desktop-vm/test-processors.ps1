<#
.SYNOPSIS
  Self-test for the -Processors switch and the `# cold-start` header of the desktop test harness (Slice 764 item 5). Needs no VM and no Hyper-V: the functions are read out of _common.ps1 with the PowerShell parser.
  Run it in both `powershell` (5.1) and `pwsh`.
#>
$ErrorActionPreference = 'Stop'
$failed = 0
function Assert-Equal([string]$Name, $Expected, $Actual) {
    if ($Expected -ne $Actual) { $script:failed++; Write-Host "FAIL: $Name expected [$Expected] got [$Actual]" }
}

$commonPath = Join-Path $PSScriptRoot '_common.ps1'
$errors = $null
$ast = [System.Management.Automation.Language.Parser]::ParseFile($commonPath, [ref]$null, [ref]$errors)
if (@($errors).Count -gt 0) { Write-Host "FAIL: _common.ps1 does not parse: $($errors[0].Message)"; exit 1 }
foreach ($name in 'Get-ProcessorProblem', 'Test-CheckCold') {
    $definition = $ast.Find({ param($node) $node -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -eq $name }, $true)
    if (-not $definition) { Write-Host "FAIL: $name is not defined in _common.ps1"; exit 1 }
    . ([scriptblock]::Create($definition.Extent.Text))
}
$script:CheckpointName = 'clean'

Assert-Equal 'an Off VM and 2 processors: no problem' $null (Get-ProcessorProblem -State 'Off' -Count 2)
$saved = Get-ProcessorProblem -State 'Saved' -Count 2
Assert-Equal 'a saved state cannot change its count: a plain message' $true ($saved -like "*the VM is 'Saved' after the restore of 'clean', not Off*")
Assert-Equal 'a running VM cannot change its count' $true ([bool](Get-ProcessorProblem -State 'Running' -Count 2))
Assert-Equal 'zero processors is refused' $true ((Get-ProcessorProblem -State 'Off' -Count 0) -like '*not a processor count*')

$tmp = Join-Path ([IO.Path]::GetTempPath()) "test-processors-$PID"
New-Item -ItemType Directory -Force -Path $tmp | Out-Null
try {
    Set-Content -Path (Join-Path $tmp 'cold.ps1') -Value "# cold-start`n# other header`nparam()"
    Set-Content -Path (Join-Path $tmp 'warm.ps1') -Value "# after: dino-launch`nparam()"
    Assert-Equal 'a cold-start header is read' $true (Test-CheckCold (Join-Path $tmp 'cold.ps1'))
    Assert-Equal 'no header is not cold' $false (Test-CheckCold (Join-Path $tmp 'warm.ps1'))
} finally { Remove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue }

$invoke = Get-Content (Join-Path $PSScriptRoot 'Invoke-DesktopTest.ps1') -Raw
Assert-Equal 'the default is no change' $true ($invoke -match '\[ValidateRange\(0, 64\)\] \[int\] \$Processors = 0')
Assert-Equal 'the count is set between the restore and the start' $true ($invoke -match '(?s)Restore-CleanCheckpoint -Quiet; Set-VmProcessorCount -Count \$Processors')
Assert-Equal 'without -Processors the restore starts the VM as before' $true ($invoke -match 'else \{ Restore-CleanCheckpoint -Start -Quiet \}')
Assert-Equal 'the real check carries the cold-start header' $true (Test-CheckCold (Join-Path $PSScriptRoot 'checks\dino-start-time.ps1'))

if ($failed) { Write-Host "$failed processors checks failed (PowerShell $($PSVersionTable.PSVersion))."; exit 1 }
Write-Host 'processors self-test: all passed'
exit 0
