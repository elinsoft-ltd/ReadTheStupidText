<#
.SYNOPSIS
  Self-test for the -Processors switch and the `# cold-start` header of the desktop test harness (Slice 764 item 5), and that the two start checks know the start picture's names (item 6). Needs no VM and no Hyper-V: the functions are read out of _common.ps1 with the PowerShell parser.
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
foreach ($name in 'Get-ProcessorProblem', 'Test-CheckCold', 'Test-CheckRestart') {
    $definition = $ast.Find({ param($node) $node -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -eq $name }, $true)
    if (-not $definition) { Write-Host "FAIL: $name is not defined in _common.ps1"; exit 1 }
    . ([scriptblock]::Create($definition.Extent.Text))
}
$script:CheckpointName = 'clean'

Assert-Equal 'an Off VM and 2 processors: no problem' $null (Get-ProcessorProblem -State 'Off' -Count 2)
$saved = Get-ProcessorProblem -State 'Saved' -Count 2
Assert-Equal 'a state that is still saved cannot change its count: a plain message' $true ($saved -like "*the VM is 'Saved' after the restore of 'clean', not Off*")
Assert-Equal 'a running VM cannot change its count' $true ([bool](Get-ProcessorProblem -State 'Running' -Count 2))
Assert-Equal 'zero processors is refused' $true ((Get-ProcessorProblem -State 'Off' -Count 0) -like '*not a processor count*')

$tmp = Join-Path ([IO.Path]::GetTempPath()) "test-processors-$PID"
New-Item -ItemType Directory -Force -Path $tmp | Out-Null
try {
    Set-Content -Path (Join-Path $tmp 'cold.ps1') -Value "# cold-start`n# other header`nparam()"
    Set-Content -Path (Join-Path $tmp 'warm.ps1') -Value "# after: dino-launch`nparam()"
    Assert-Equal 'a cold-start header is read' $true (Test-CheckCold (Join-Path $tmp 'cold.ps1'))
    Assert-Equal 'no header is not cold' $false (Test-CheckCold (Join-Path $tmp 'warm.ps1'))
    # Slice 777 part B: the restart header.
    Set-Content -Path (Join-Path $tmp 'restart.ps1') -Value "# after: dino-launch`n# restart-before`nparam()"
    Assert-Equal 'a restart-before header is read' $true (Test-CheckRestart (Join-Path $tmp 'restart.ps1'))
    Assert-Equal 'no header means no restart' $false (Test-CheckRestart (Join-Path $tmp 'warm.ps1'))
} finally { Remove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue }

$invoke = Get-Content (Join-Path $PSScriptRoot 'Invoke-DesktopTest.ps1') -Raw
Assert-Equal 'the default is no change' $true ($invoke -match '\[ValidateRange\(0, 64\)\] \[int\] \$Processors = 0')
Assert-Equal 'the count is set between the restore and the start' $true ($invoke -match '(?s)Restore-CleanCheckpoint -Quiet; Set-VmProcessorCount -Count \$Processors')
$common = Get-Content $commonPath -Raw
Assert-Equal 'a saved state is dropped before the count is set' $true ($common -match '(?s)-eq .Saved.\) \{ Remove-VMSavedState -VMName \$script:VmName -Confirm:\$false \}.*Set-VMProcessor -VMName')
Assert-Equal 'a cold boot waits for the desktop' $true ($invoke -match 'if \(\$Processors -gt 0\) \{ Wait-GuestDesktop -Session \$session \}')
Assert-Equal 'the desktop wait stops on a paused VM' $true ($common -match '(?s)function Wait-GuestDesktop \{(?:(?!\nfunction ).)*?\bAssert-VmNotPaused\b')
Assert-Equal 'without -Processors the restore starts the VM as before' $true ($invoke -match 'else \{ Restore-CleanCheckpoint -Start -Quiet \}')
Assert-Equal 'the real check carries the cold-start header' $true (Test-CheckCold (Join-Path $PSScriptRoot 'checks\dino-start-time.ps1'))
Assert-Equal 'the trial notice restart check carries the restart header' $true (Test-CheckRestart (Join-Path $PSScriptRoot 'checks\dino-trial-reminder-restart.ps1'))
Assert-Equal 'a restart-before check runs in the session of the new boot' $true ($invoke -match 'if \(Test-CheckRestart [^\r\n]+\) \{ \$session = Restart-Guest -Session \$session -Credential \$credential \}')

# Item 6: the two checks look for the start picture by the names the app uses.
$repo = Split-Path (Split-Path $PSScriptRoot)
function Get-Literal([string]$File, [string]$Pattern) {
    if ((Get-Content (Join-Path $repo $File) -Raw) -match $Pattern) { return $Matches[1] }
    return "(no match in $File)"
}
$pictureClass = Get-Literal 'src\Dino\DinoReader.Core\StartPicturePlan.cs' 'WindowClass = "([^"]+)"'
$stepPrefix = Get-Literal 'src\Dino\DinoReader.App\Platforms\Windows\StartMarks.cs' 'Prefix = "([^"]+)"'
foreach ($check in 'dino-start-time', 'dino-start-twice') {
    Assert-Equal "$check looks for the app's picture class" $pictureClass (Get-Literal "tools\desktop-vm\checks\$check.ps1" "\`$PictureClass = '([^']+)'")
}
Assert-Equal 'dino-start-time reads the app''s step lines' $stepPrefix (Get-Literal 'tools\desktop-vm\checks\dino-start-time.ps1' "\`$StepPrefix = '([^']+)'")
$startTime = Get-Content (Join-Path $PSScriptRoot 'checks\dino-start-time.ps1') -Raw
Assert-Equal 'a cold start without the picture fails' $true ($startTime -match 'if \(\$cold\.PictureMs -lt 0\) \{ throw "FAIL ')
$startTwice = Get-Content (Join-Path $PSScriptRoot 'checks\dino-start-twice.ps1') -Raw
Assert-Equal 'no picture may be left once the window is up' $true ($startTwice -match '(?s)function Assert-OneOfEach \{(?:(?!\nfunction ).)*?if \(Test-PictureShown\) \{ Fail ')

if ($failed) { Write-Host "$failed processors checks failed (PowerShell $($PSVersionTable.PSVersion))."; exit 1 }
Write-Host 'processors self-test: all passed'
exit 0
