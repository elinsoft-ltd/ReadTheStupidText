# cold-start
# Slice 789 A1: the book-list database works in a Release package on Windows. Opt-in, and only for a package built with the probe:
#   $env:DinoBookDatabaseProbe = 'true'; .\Build-TestPackage.ps1 -App dino -Rebuild     (MSBuild reads the variable as the property; clear it and rebuild afterwards)
# The app runs the probe once, 5 s after each start, and writes one `HOOK book-database ...` line to window-trace.log (Testing\DinoTestCommands.BookDatabase.cs).
# This check starts the app twice (a fresh install, then a warm start) and reports both lines; a `failed` line, or none within the limit, fails it.
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$ProcessName = 'DinoReader.App'
$LinePrefix = 'HOOK book-database '
$LineLimitSec = 90

function Get-ProbeLines {
    param($Pkg)
    $path = Join-Path $env:LOCALAPPDATA "Packages\$($Pkg.PackageFamilyName)\LocalState\window-trace.log"
    return @(Get-Content -Path $path -ErrorAction SilentlyContinue | Where-Object { $_ -like "*$LinePrefix*" })
}

function Invoke-ProbeStart {
    # One start; returns the line this start wrote.
    param($Pkg, [string] $Label)
    Get-Process -Name $ProcessName -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
    Wait-Until { -not (Get-Process -Name $ProcessName -ErrorAction SilentlyContinue) } 20 'Dino Reader did not end' | Out-Null
    $before = @(Get-ProbeLines $Pkg).Count
    Start-PackagedApp $Pkg
    Wait-Until { @(Get-ProbeLines $Pkg).Count -gt $before } $LineLimitSec "FAIL the $Label start wrote no '$LinePrefix' line: is the package built with DinoBookDatabaseProbe=true?" | Out-Null
    $line = @(Get-ProbeLines $Pkg)[-1]
    if ($line -notlike "*${LinePrefix}ok *") { throw "FAIL the $Label start: $line" }
    return "${Label}: $line"
}

Invoke-Check -ResultFile $ResultFile -Body {
    $pkg = Get-InstalledPackage $PackageName
    $first = Invoke-ProbeStart $pkg 'first'
    $second = Invoke-ProbeStart $pkg 'second'
    "$first; $second"
}
