# Slice 312: fixture test for pull-iphone.ps1 (no phone, no libimobiledevice).
#   pwsh -NoProfile -File tools/crashes/pull-iphone.test.ps1
$ErrorActionPreference = 'Stop'
$script = Join-Path $PSScriptRoot 'pull-iphone.ps1'
$root = Join-Path (Split-Path -Parent (Split-Path -Parent $PSScriptRoot)) 'tmp/pull-iphone-test'
if (Test-Path $root) { [System.IO.Directory]::Delete($root, $true) }
New-Item -ItemType Directory -Force -Path $root | Out-Null
$failures = 0
function Check { param([string]$Name, [bool]$Ok) if ($Ok) { Write-Output "ok   $Name" } else { Write-Output "FAIL $Name"; $script:failures++ } }

function New-Ips {
    param([string]$Name, [string]$Bundle, [string]$Time, [string]$Type, [string]$Symbol)
    $header = @{ app_name = 'App'; bundleID = $Bundle; timestamp = $Time } | ConvertTo-Json -Compress
    $body = @{
        bundleID = $Bundle; captureTime = $Time; bundleInfo = @{ CFBundleShortVersionString = '1.2.3' }
        exception = @{ type = $Type; signal = 'SIGSEGV' }; faultingThread = 1
        usedImages = @(@{ name = 'dyld' }, @{ name = 'DinoReader' })
        threads = @(@{ frames = @() }, @{ frames = @(@{ imageIndex = 1; imageOffset = 4096; symbol = $Symbol }, @{ imageIndex = 1; imageOffset = 255 }) })
    } | ConvertTo-Json -Depth 8 -Compress
    Set-Content -LiteralPath (Join-Path $root $Name) -Value @($header, $body) -Encoding UTF8
}

New-Ips 'old.ips' 'uk.sirous.dinoreader' '2026-11-01 10:00:00.00 +0000' 'EXC_OLD' 'OldFrame'
New-Ips 'new.ips' 'uk.sirous.dinoreader' '2026-11-02 11:30:00.00 +0000' 'EXC_BAD_ACCESS' 'NewFrame'
New-Ips 'other.ips' 'com.apple.other' '2026-11-03 09:00:00.00 +0000' 'EXC_OTHER' 'Other'

$out = (& pwsh -NoProfile -File $script -InputDir $root) -join "`n"
Check 'reads all three files' ($out -match '3 report\(s\)')
Check 'newest Dino crash wins' ($out -match 'EXC_BAD_ACCESS' -and $out -notmatch 'EXC_OLD')
Check 'other apps filtered out' ($out -notmatch 'EXC_OTHER')
Check 'top frames printed with image and symbol' ($out -match 'DinoReader NewFrame' -and $out -match 'DinoReader 0xff')
Check 'RTST with no report says so' ($out -match 'RTST: no crash report')
Check 'missing dSYM is said' ($out -match 'not symbolicated')

$hangDir = Join-Path $root 'hang'
New-Item -ItemType Directory -Force -Path $hangDir | Out-Null
$hangHeader = @{ bug_type = '298'; bundleID = 'uk.sirous.dinoreader'; timestamp = '2026-11-09 10:00:00.00 +0000' } | ConvertTo-Json -Compress
$hangBody = @{ bundleID = 'uk.sirous.dinoreader'; captureTime = '2026-11-09 10:00:00.00 +0000' } | ConvertTo-Json -Compress
Set-Content -LiteralPath (Join-Path $hangDir 'hang.ips') -Value @($hangHeader, $hangBody) -Encoding UTF8
Copy-Item -LiteralPath (Join-Path $root 'new.ips') -Destination $hangDir
$hang = (& pwsh -NoProfile -File $script -InputDir $hangDir) -join "`n"
Check 'a newer non-crash report does not hide the real crash' ($hang -match 'EXC_BAD_ACCESS')

$emptyDir = Join-Path $root 'empty'
New-Item -ItemType Directory -Force -Path $emptyDir | Out-Null
$empty = (& pwsh -NoProfile -File $script -InputDir $emptyDir 3>&1) -join "`n"
Check 'zero .ips files is warned about' ($empty -match 'no \.ips files found')

$nope = (& pwsh -NoProfile -File $script -InputDir (Join-Path $root 'does-not-exist')) -join "`n"
Check 'missing -InputDir gives a plain error and exit 4' (($LASTEXITCODE -eq 4) -and $nope -match 'is not a folder')

$missing = (& pwsh -NoProfile -File $script -ToolPath (Join-Path $root 'nothing-here') -NoPathFallback -ToolsRoot (Join-Path $root 'no-tools')) -join "`n"
Check 'missing tool exits 2 with install steps' (($LASTEXITCODE -eq 2) -and ($missing -match 'Apple Devices' -and $missing -match 'libimobiledevice'))
Check 'missing tool names setup-imd.ps1' ($missing -match 'setup-imd\.ps1')

$tzDir = Join-Path $root 'tz'
New-Item -ItemType Directory -Force -Path $tzDir | Out-Null
$rootSaved = $root; $root = $tzDir
New-Ips 'a.ips' 'uk.sirous.dinoreader' '2026-11-01 01:30:00.00 +0100' 'EXC_EARLIER' 'A'
New-Ips 'b.ips' 'uk.sirous.dinoreader' '2026-11-01 01:10:00.00 +0000' 'EXC_LATER' 'B'
$root = $rootSaved
$tz = (& pwsh -NoProfile -File $script -InputDir $tzDir) -join "`n"
Check 'newest crash accounts for the time zone offset' ($tz -match 'EXC_LATER' -and $tz -notmatch 'EXC_EARLIER')

$badDir = Join-Path $root 'bad'
New-Item -ItemType Directory -Force -Path $badDir | Out-Null
Set-Content -LiteralPath (Join-Path $badDir 'broken.ips') -Value 'not json' -Encoding UTF8
$bad = (& pwsh -NoProfile -File $script -InputDir $badDir 3>&1) -join "`n"
Check 'unreadable .ips is warned about and counted' ($bad -match 'broken\.ips' -and $bad -match '1 \.ips file\(s\) could not be read')

$dsym = (& pwsh -NoProfile -File $script -InputDir $root -DsymDir $root) -join "`n"
Check '-DsymDir keeps the not symbolicated warning' ($dsym -match 'not symbolicated' -and $dsym -match 'is ignored')

# Pull path: a stub tool (given as a file via -ToolPath) that records its arguments, writes a report and exits with a chosen code.
$stub = Join-Path $root 'stub-idevicecrashreport.ps1'
$stubText = @'
param([Parameter(ValueFromRemainingArguments)]$All)
Write-Output 'stub: copying crash logs'
$target = $All[-1]
Set-Content -LiteralPath (Join-Path $target 'args.txt') -Value ($All -join ' ')
if ($env:STUB_EXIT -eq '0') { Copy-Item -LiteralPath (Join-Path $env:STUB_SRC 'new.ips') -Destination $target }
exit ([int]$env:STUB_EXIT)
'@
Set-Content -LiteralPath $stub -Value $stubText -Encoding UTF8
$env:STUB_SRC = $root

$env:STUB_EXIT = '0'
$pullOut = Join-Path $root 'pull-ok'
$ok = (& pwsh -NoProfile -File $script -ToolPath $stub -OutDir $pullOut -Udid U123 -Network) -join "`n"
Check 'pull success: exit 0 and the pulled crash is shown' (($LASTEXITCODE -eq 0) -and $ok -match 'EXC_BAD_ACCESS' -and $ok -notmatch 'failed')
$runDir = @(Get-ChildItem -LiteralPath $pullOut -Directory)
Check 'each pull goes into a fresh timestamped subfolder' ($runDir.Count -eq 1 -and $runDir[0].Name -match '^\d{8}-\d{6}$')
Check 'pull passes -k, -u, -n and the target folder last' ($runDir.Count -eq 1 -and (Get-Content (Join-Path $runDir[0].FullName 'args.txt') -Raw).Trim() -eq "-k -u U123 -n $($runDir[0].FullName)")

$env:STUB_EXIT = '3'
$fail = (& pwsh -NoProfile -File $script -ToolPath $stub -OutDir (Join-Path $root 'pull-fail')) -join "`n"
Check 'pull failure: exit 3 with the trust hint' (($LASTEXITCODE -eq 3) -and $fail -match 'failed \(exit 3\)')
Remove-Item Env:STUB_EXIT, Env:STUB_SRC
Check 'no installer next to the tool says NOT RUN and still reads crashes' ($ok -match 'NOT RUN: installed versions')

# Slice 644 (b): installed version and build from a saved `ideviceinstaller -l -o xml`, and the crash-versus-installed line.
$plist = @'
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><array>
<dict><key>CFBundleIdentifier</key><string>com.apple.TestFlight</string><key>CFBundleShortVersionString</key><string>3.0</string><key>CFBundleVersion</key><string>697.1</string></dict>
<dict><key>Entitlements</key><dict><key>x</key><string>y</string></dict><key>CFBundleIdentifier</key><string>uk.sirous.dinoreader</string><key>CFBundleShortVersionString</key><string>1.139.8</string><key>CFBundleVersion</key><string>20261214.144504</string></dict>
</array></plist>
'@
$plistFile = Join-Path $root 'installed.xml'
Set-Content -LiteralPath $plistFile -Value $plist -Encoding UTF8
$inst = (& pwsh -NoProfile -File $script -InputDir $root -InstalledXml $plistFile) -join "`n"
Check 'installed line for Dino has version and build' ($inst -match 'installed: uk\.sirous\.dinoreader 1\.139\.8 \(20261214\.144504\)')
Check 'RTST not installed is said' ($inst -match 'installed: uk\.sirous\.readthestupidtext not installed')
Check 'crash older than the installed build is called out, no empty build in brackets' ($inst -match 'newest crash is from 1\.2\.3, installed is 1\.139\.8 \(20261214\.144504\)' -and $inst -notmatch '\(\)')
$samePlistFile = Join-Path $root 'installed-same.xml'
Set-Content -LiteralPath $samePlistFile -Value $plist.Replace('1.139.8', '1.2.3') -Encoding UTF8
$sameInst = (& pwsh -NoProfile -File $script -InputDir $root -InstalledXml $samePlistFile) -join "`n"
Check 'a report with no build is compared by the short version alone' ($sameInst -match 'newest crash is from the installed build')
Check 'newest crash line prints the full path of the report' ($inst -match [regex]::Escape((Join-Path $root 'new.ips')))

# Slice 644 (c): a hang report has a JSON header and a plain-text body; it is listed with its header fields, never skipped.
$hangRoot = Join-Path $root 'hangs'
New-Item -ItemType Directory -Force -Path $hangRoot | Out-Null
foreach ($spec in @(@('2026-12-10-200447', '2026-12-10 20:04:47.00 +0000', '1.138.3', '20261210.163807'), @('2026-12-10-200824', '2026-12-10 20:08:24.00 +0000', '1.138.4', '20261210.170000'))) {
    $h = @{ bug_type = '228'; app_name = 'DinoReader.App'; name = 'DinoReader.App'; bundleID = 'uk.sirous.dinoreader'; app_version = $spec[2]; build_version = $spec[3]; timestamp = $spec[1] } | ConvertTo-Json -Compress
    Set-Content -LiteralPath (Join-Path $hangRoot "UIKit-runloop-DinoReader.App-$($spec[0]).ips") -Value @($h, 'Date/Time:        2026-12-10 20:04:21.228 +0000', 'Event:            hang') -Encoding UTF8
}
$hangOut = (& pwsh -NoProfile -File $script -InputDir $hangRoot 3>&1) -join "`n"
Check 'text-body hang reports are read, not skipped' ($hangOut -match '2 report\(s\)' -and $hangOut -notmatch 'could not be read')
Check 'hang line has count, newest time and version' ($hangOut -match 'hangs: 2, newest 2026-12-10 20:08:24 1\.138\.4')
Check 'newest hang lists its full path and header fields' ($hangOut -match [regex]::Escape((Join-Path $hangRoot 'UIKit-runloop-DinoReader.App-2026-12-10-200824.ips')) -and $hangOut -match 'UIKit-runloop-DinoReader\.App-2026-12-10-200824\.ips \(name DinoReader\.App, v1\.138\.4, build 20261210\.170000, bug_type 228\)')
Check 'a hang is not a crash' ($hangOut -match 'Dino: no crash report')

# Slice 644 (d): reports under Retired/ (where idevicecrashreport moves them) count.
$retired = Join-Path $root 'retired-case/Retired'
New-Item -ItemType Directory -Force -Path $retired | Out-Null
Copy-Item -LiteralPath (Join-Path $root 'new.ips') -Destination $retired
$retOut = (& pwsh -NoProfile -File $script -InputDir (Join-Path $root 'retired-case')) -join "`n"
Check 'a crash under Retired/ is found' ($retOut -match 'EXC_BAD_ACCESS')

# Slice 644 (a): lookup order -ToolPath, then PATH, then the shared .tools folder.
$lookup = & {
    . $script -NoPathFallback
    $dirs = 'given', 'onpath', 'tools' | ForEach-Object { New-Item -ItemType Directory -Force -Path (Join-Path $root "lookup-$_") }
    foreach ($d in $dirs) { Set-Content -LiteralPath (Join-Path $d.FullName "$ToolName.exe") -Value '' }
    $ToolsRoot = Join-Path $root 'lookup-toolsroot'
    $imd = Get-ImdFolder $ToolsRoot
    New-Item -ItemType Directory -Force -Path $imd | Out-Null
    Set-Content -LiteralPath (Join-Path $imd "$ToolName.exe") -Value ''
    $savedPath = $env:PATH
    $env:PATH = "$($dirs[1].FullName);$savedPath"
    try {
        $NoPathFallback = [switch]::new($false)
        [pscustomobject]@{
            Given = Find-CrashTool $dirs[0].FullName
            OnPath = Find-CrashTool $null
            ToolsOnly = (& { $env:PATH = $savedPath; Find-CrashTool $null })
        }
    } finally { $env:PATH = $savedPath }
}
Check 'lookup: -ToolPath wins' ($lookup.Given -like '*lookup-given*')
Check 'lookup: PATH is second' ($lookup.OnPath -like '*lookup-onpath*')
Check 'lookup: the shared .tools folder is last' ($lookup.ToolsOnly -like '*lookup-toolsroot*libimobiledevice-*')

if ($failures -gt 0) { Write-Output "$failures check(s) failed"; exit 1 }
Write-Output 'all passed'
