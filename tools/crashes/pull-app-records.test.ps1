# Slice 636 check-pass #2: fixture test for pull-app-records.ps1 listing handling (no phone).
#   pwsh -NoProfile -File tools/crashes/pull-app-records.test.ps1
$ErrorActionPreference = 'Stop'
$script = Join-Path $PSScriptRoot 'pull-app-records.ps1'
$root = Join-Path (Split-Path -Parent (Split-Path -Parent $PSScriptRoot)) 'tmp/pull-app-records-test'
if (Test-Path $root) { [System.IO.Directory]::Delete($root, $true) }
New-Item -ItemType Directory -Force -Path $root | Out-Null
$failures = 0
function Check { param([string]$Name, [bool]$Ok) if ($Ok) { Write-Output "ok   $Name" } else { Write-Output "FAIL $Name"; $script:failures++ } }

function Run-Listing {
    param([string]$Name, [string[]]$Lines)
    $file = Join-Path $root "$Name.txt"
    Set-Content -LiteralPath $file -Value $Lines -Encoding UTF8
    $out = (& pwsh -NoProfile -File $script -ListingFile $file -OutDir (Join-Path $root "out-$Name")) -join "`n"
    return @{ Out = $out; Code = $LASTEXITCODE }
}

$denied = Run-Listing 'denied' @('find: files/crashes/sub: Permission denied')
Check 'a permission error is exit 4, not NOTHING UNSENT' ($denied.Code -eq 4 -and $denied.Out -match 'LISTING FAILED' -and $denied.Out -notmatch 'NOTHING UNSENT')
$exec = Run-Listing 'exec' @('run-as: exec failed for find: Permission denied')
Check 'a run-as failure is exit 4' ($exec.Code -eq 4)
$none = Run-Listing 'none' @('find: files/crashes: No such file or directory')
Check 'a missing records folder is NOTHING UNSENT, exit 0' ($none.Code -eq 0 -and $none.Out -match 'NOTHING UNSENT')
$notDebuggable = Run-Listing 'nd' @('run-as: package not debuggable: uk.sirous.dinoreader')
Check 'not debuggable is still exit 3' ($notDebuggable.Code -eq 3)

if ($failures -gt 0) { Write-Output "$failures check(s) failed"; exit 1 }
Write-Output 'all ok'
exit 0
