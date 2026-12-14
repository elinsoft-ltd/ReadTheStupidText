# Slice 644: fixture test for pull-android.ps1 (no phone, no adb).
#   pwsh -NoProfile -File tools/crashes/pull-android.test.ps1
# The S21 had no crash or ANR records when the parser was written (`dumpsys dropbox --print data_app_crash` printed "No entries found"),
# so the dropbox and logcat fixtures follow AOSP's DropBoxManagerService and AndroidRuntime formats, not a captured crash.
$ErrorActionPreference = 'Stop'
$script = Join-Path $PSScriptRoot 'pull-android.ps1'
$root = Join-Path (Split-Path -Parent (Split-Path -Parent $PSScriptRoot)) 'tmp/pull-android-test'
if (Test-Path $root) { [System.IO.Directory]::Delete($root, $true) }
New-Item -ItemType Directory -Force -Path $root | Out-Null
$failures = 0
function Check { param([string]$Name, [bool]$Ok) if ($Ok) { Write-Output "ok   $Name" } else { Write-Output "FAIL $Name"; $script:failures++ } }
function Save { param([string]$Folder, [string]$Name, [string]$Text) Set-Content -LiteralPath (Join-Path $Folder $Name) -Value $Text -Encoding UTF8 }

$full = Join-Path $root 'full'
New-Item -ItemType Directory -Force -Path $full | Out-Null
Save $full 'package-uk.sirous.dinoreader.txt' @'
Packages:
  Package [uk.sirous.dinoreader] (abc123):
    versionCode=1139008 minSdk=32 targetSdk=37
    versionName=1.139.8
    lastUpdateTime=2026-12-12 08:18:21
'@
Save $full 'package-uk.sirous.dinoreader.dbg.txt' 'Unable to find package: uk.sirous.dinoreader.dbg'
Save $full 'dropbox-data_app_crash.txt' @'
Drop box contents: 3 entries
Searching for: data_app_crash

2026-12-10 09:00:00 data_app_crash (text, 800 bytes)
    Process: uk.sirous.dinoreader
    PID: 111
    Package: uk.sirous.dinoreader v1139006 (1.139.6)
    Foreground: Yes

    java.lang.IllegalStateException: old one
    	at uk.sirous.Old.run(Old.java:1)
2026-12-13 10:30:15 data_app_crash (text, 900 bytes)
    Process: uk.sirous.dinoreader
    PID: 222
    Flags: 0x38e8bf46
    Package: uk.sirous.dinoreader v1139006 (1.139.6)
    Foreground: Yes
    Build: google/x/y

    java.lang.NullPointerException: Attempt to read from field on a null object
    	at uk.sirous.dinoreader.Player.next(Player.java:42)
    	at uk.sirous.dinoreader.Page.show(Page.java:7)
    	at a.b(c.java:1)
    	at a.b(c.java:2)
    	at a.b(c.java:3)
    	at a.b(c.java:4)
    	at a.b(c.java:5)
    	at a.b(c.java:6)
    	at a.b(c.java:7)
2026-12-14 08:00:00 data_app_crash (text, 400 bytes)
    Process: com.other.app
    PID: 333
    Package: com.other.app v1 (1.0)

    java.lang.RuntimeException: not ours
    	at other.App.run(App.java:1)
'@
Save $full 'dropbox-data_app_anr.txt' @'
Drop box contents: 1 entries
Searching for: data_app_anr

2026-12-14 07:00:00 data_app_anr (text, 3000 bytes)
    Process: uk.sirous.dinoreader
    PID: 444
    Package: uk.sirous.dinoreader v1139008 (1.139.8)
    Subject: Input dispatching timed out (Application does not have a focused window)

    "main" prio=5 tid=1 Blocked
    	at uk.sirous.dinoreader.Lock.take(Lock.java:9)
'@
Save $full 'dropbox-data_app_native_crash.txt' @'
Drop box contents: 2 entries
Searching for: data_app_native_crash

2026-12-11 09:00:00 data_app_native_crash (text, 4000 bytes)
    Cmdline: uk.sirous.dinoreader
    pid: 555, tid: 555, name: old  >>> uk.sirous.dinoreader <<<
    signal 6 (SIGABRT), code -1 (SI_QUEUE), fault addr --------
    backtrace:
      #00 pc 0000000000011111  /apex/com.android.runtime/lib64/bionic/libc.so (abort+168)
2026-12-13 11:45:30 data_app_native_crash (text, 4000 bytes)
    Build fingerprint: 'google/x/y:14/AP1/1:user/release-keys'
    ABI: 'arm64'
    Timestamp: 2026-12-13 11:45:30.123456789+0000
    Process uptime: 12s
    Cmdline: uk.sirous.dinoreader
    pid: 666, tid: 700, name: Thread-3  >>> uk.sirous.dinoreader <<<
    uid: 10123
    signal 11 (SIGSEGV), code 1 (SEGV_MAPERR), fault addr 0x0000000000000008
    Cause: null pointer dereference
    backtrace:
      #00 pc 000000000004a1b4  /data/app/~~x/uk.sirous.dinoreader-y/lib/arm64/libonnxruntime.so (OrtRun+52)
      #01 pc 0000000000012345  /data/app/~~x/uk.sirous.dinoreader-y/lib/arm64/libsherpa-onnx-jni.so (Java_run+20)
      #02 pc 0000000000000abc  /data/app/~~x/uk.sirous.dinoreader-y/oat/arm64/base.odex (art_jni_trampoline+1)
'@
Save $full 'logcat-crash.txt' ''

$out = (& pwsh -NoProfile -File $script -InputDir $full) -join "`n"
Check 'installed line has versionName and versionCode' ($out -match 'installed: uk\.sirous\.dinoreader 1\.139\.8 \(1139008\)')
Check 'missing dev package is said' ($out -match 'installed: uk\.sirous\.dinoreader\.dbg not installed')
Check 'newest crash for the package wins' ($out -match '2026-12-13 10:30:15' -and $out -notmatch 'old one')
Check 'another app''s crash is filtered out' ($out -notmatch 'not ours')
Check 'exception line and first frame printed' ($out -match 'NullPointerException' -and $out -match 'Player\.next\(Player\.java:42\)')
Check 'only the top 8 frames are printed' (($out -split "`n" | Where-Object { $_ -match 'a\.b\(c\.java:6\)' }).Count -eq 1 -and $out -notmatch 'c\.java:7')
Check 'crash older than the installed build is called out' ($out -match 'newest crash is from 1\.139\.6 \(1139006\), installed is 1\.139\.8 \(1139008\)')
Check 'ANR subject printed, same version needs no mismatch line' ($out -match 'Input dispatching timed out' -and ($out -split "`n" | Where-Object { $_ -match 'newest anr is from' }).Count -eq 0)

Check 'newest native crash: time, signal and first backtrace lines' ($out -match 'native crash: 2026-12-13 11:45:30' -and $out -match 'signal 11 \(SIGSEGV\)' -and $out -match 'libonnxruntime\.so \(OrtRun\+52\)' -and $out -notmatch 'SIGABRT')
Check 'a native crash is no longer "none recorded"' (($out -split "`n" | Where-Object { $_ -match 'native crash: none recorded' }).Count -eq 1)   # only the dev package has none

$native = Join-Path $root 'native'
New-Item -ItemType Directory -Force -Path $native | Out-Null
$nstamp = (Get-Date).AddMinutes(-5).ToString('MM-dd HH:mm:ss')
Save $native 'logcat-crash.txt' @"
$nstamp.100  900  900 F libc    : Fatal signal 11 (SIGSEGV), code 1 (SEGV_MAPERR), fault addr 0x0 in tid 4321 (Thread-3), pid 4321 (Thread-3)
$nstamp.200  950  950 F DEBUG   : *** *** *** *** *** *** *** *** *** *** *** *** *** *** *** ***
$nstamp.201  950  950 F DEBUG   : Build fingerprint: 'google/x/y:14/AP1/1:user/release-keys'
$nstamp.202  950  950 F DEBUG   : pid: 4321, tid: 4321, name: Thread-3  >>> uk.sirous.dinoreader <<<
$nstamp.203  950  950 F DEBUG   : signal 11 (SIGSEGV), code 1 (SEGV_MAPERR), fault addr 0x0
$nstamp.204  950  950 F DEBUG   : backtrace:
$nstamp.205  950  950 F DEBUG   :       #00 pc 000000000004a1b4  /data/app/x/lib/arm64/libonnxruntime.so (OrtRun+52)
"@
$nativeOut = (& pwsh -NoProfile -File $script -InputDir $native) -join "`n"
Check 'native tombstone in logcat is used when the dropbox has none' ($nativeOut -match 'native crash: .*\[logcat\]' -and $nativeOut -match 'signal 11 \(SIGSEGV\)' -and $nativeOut -match 'OrtRun\+52')

$leap = Join-Path $root 'leap'
New-Item -ItemType Directory -Force -Path $leap | Out-Null
Save $leap 'logcat-crash.txt' @"
02-30 10:00:00.123  1234  1234 E AndroidRuntime: FATAL EXCEPTION: main
02-30 10:00:00.124  1234  1234 E AndroidRuntime: Process: uk.sirous.dinoreader, PID: 1234
02-30 10:00:00.125  1234  1234 E AndroidRuntime: java.lang.IllegalStateException: impossible day
"@
$leapOut = (& pwsh -NoProfile -File $script -InputDir $leap) -join "`n"
Check 'a logcat date that does not exist keeps its raw text and does not throw' ($leapOut -match 'impossible day' -and $leapOut -match '02-30 10:00:00')

$logOnly = Join-Path $root 'logcat'
New-Item -ItemType Directory -Force -Path $logOnly | Out-Null
$stamp = (Get-Date).AddMinutes(-5).ToString('MM-dd HH:mm:ss')
Save $logOnly 'package-uk.sirous.dinoreader.txt' "    versionCode=1139008 minSdk=32`n    versionName=1.139.8"
Save $logOnly 'logcat-crash.txt' @"
$stamp.123  1234  1234 E AndroidRuntime: FATAL EXCEPTION: main
$stamp.124  1234  1234 E AndroidRuntime: Process: uk.sirous.dinoreader, PID: 1234
$stamp.125  1234  1234 E AndroidRuntime: java.lang.OutOfMemoryError: boom
$stamp.126  1234  1234 E AndroidRuntime: 	at uk.sirous.dinoreader.Big.alloc(Big.java:3)
"@
$log = (& pwsh -NoProfile -File $script -InputDir $logOnly) -join "`n"
Check 'logcat crash is used when the dropbox has none' ($log -match 'OutOfMemoryError: boom' -and $log -match '\[logcat\]' -and $log -match 'Big\.alloc')
Check 'no dropbox entries says none recorded for the ANR' ($log -match 'anr: none recorded')

$empty = Join-Path $root 'empty'
New-Item -ItemType Directory -Force -Path $empty | Out-Null
$none = (& pwsh -NoProfile -File $script -InputDir $empty) -join "`n"
Check 'empty folder: not installed and no records, no error' ($none -match 'not installed' -and $none -match 'crash: none recorded')

$nope = (& pwsh -NoProfile -File $script -InputDir (Join-Path $root 'does-not-exist')) -join "`n"
Check 'missing -InputDir gives a plain error and exit 4' (($LASTEXITCODE -eq 4) -and $nope -match 'is not a folder')

if ($failures -gt 0) { Write-Output "$failures check(s) failed"; exit 1 }
Write-Output 'all passed'
