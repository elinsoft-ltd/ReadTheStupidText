<#
.SYNOPSIS
  Self-test for the Slice 206 helpers in common.ps1: the phone lease (take, held, expired, release), the dev-app allow-list, the lock-state and df parsers.
  Run it in both `powershell` (5.1) and `pwsh`. Needs no device; the lease files go to a temp folder.
#>
$ErrorActionPreference = 'Stop'
if (-not $env:ANDROID_HOME -and -not $env:ANDROID_SDK_ROOT) { $env:ANDROID_HOME = $env:TEMP }  # common.ps1 only needs the variable to exist
. (Join-Path $PSScriptRoot 'common.ps1')
$script:LeaseDir = Join-Path ([IO.Path]::GetTempPath()) ('rtst-lease-test-' + [guid]::NewGuid().ToString('N'))

$failed = 0
function Assert-Equal([string]$Name, $Expected, $Actual) {
    if ($Expected -ne $Actual) { $script:failed++; Write-Host "FAIL: $Name expected [$Expected] got [$Actual]" }
}

try {
    $serial = 'adb-TEST123-abc._adb-tls-connect._tcp'
    $now = 1000000
    Assert-Equal 'no lease is free' $null (Read-Lease $serial $now)
    Assert-Equal 'take' $true (Request-Lease $serial 'agent-a' 120 $now)
    Assert-Equal 'owner recorded' 'agent-a' (Read-Lease $serial ($now + 1)).Owner
    Assert-Equal 'expiry recorded' ($now + 7200) (Read-Lease $serial ($now + 1)).Expires
    Assert-Equal 'held: another owner cannot take' $false (Request-Lease $serial 'agent-b' 60 ($now + 10))
    Assert-Equal 'held: holder unchanged' 'agent-a' (Read-Lease $serial ($now + 10)).Owner
    Assert-Equal 'same owner renews' $true (Request-Lease $serial 'agent-a' 240 ($now + 20))
    Assert-Equal 'renewed expiry' ($now + 20 + 14400) (Read-Lease $serial ($now + 21)).Expires
    Assert-Equal 'other owner cannot release' $false (Remove-Lease $serial 'agent-b' ($now + 30))
    Assert-Equal 'still held after refused release' 'agent-a' (Read-Lease $serial ($now + 31)).Owner
    Assert-Equal 'expired lease is free' $null (Read-Lease $serial ($now + 20 + 14400))
    Assert-Equal 'expired: another owner takes it' $true (Request-Lease $serial 'agent-b' 60 ($now + 20 + 14400))
    Assert-Equal 'release by owner' $true (Remove-Lease $serial 'agent-b' ($now + 20 + 14401))
    Assert-Equal 'released is free' $null (Read-Lease $serial ($now + 20 + 14402))
    Assert-Equal 'lease file name is sanitised' $true ((Get-LeasePath 'a/b:c') -match 'lease-a_b_c\.json$')
    Set-Content (Get-LeasePath $serial) '{ not json'
    $corruptPath = Get-LeasePath $serial
    $written = [DateTimeOffset]::new((Get-Item $corruptPath).LastWriteTimeUtc).ToUnixTimeSeconds()
    $limit = $script:MaxLeaseMinutes * 60
    Assert-Equal 'corrupt lease is held (fail closed)' $script:CorruptLeaseOwner (Read-Lease $serial $written).Owner
    Assert-Equal 'corrupt lease: nobody can take it' $false (Request-Lease $serial 'agent-a' 60 $written)
    Assert-Equal 'corrupt lease expiry = file time + the longest lease' ($written + $limit) (Read-Lease $serial $written).Expires
    Assert-Equal 'corrupt lease older than the longest lease is free' $null (Read-Lease $serial ($written + $limit + 1))
    Assert-Equal 'corrupt lease just under the limit is still held' $script:CorruptLeaseOwner (Read-Lease $serial ($written + $limit - 1)).Owner
    Remove-Item $corruptPath -Force
    Assert-Equal 'corrupt lease removed by hand is free' $null (Read-Lease $serial $written)
    # Renewal: only the owner, only a live lease; scripts renew their own lease when under 15 minutes remain.
    Assert-Equal 'renew with no lease' 'NotHeld' (Update-Lease $serial 'agent-a' 60 $now)
    Request-Lease $serial 'agent-a' 20 $now | Out-Null
    Assert-Equal 'renew by another owner' 'Other' (Update-Lease $serial 'agent-b' 60 ($now + 5))
    Assert-Equal 'renew by the owner' 'Renewed' (Update-Lease $serial 'agent-a' 60 ($now + 5))
    Assert-Equal 'renewed expiry' ($now + 5 + 3600) (Read-Lease $serial ($now + 6)).Expires
    Remove-Lease $serial 'agent-a' ($now + 7) | Out-Null
    $soon = [pscustomobject]@{ Owner = 'agent-a'; Taken = $now; Expires = $now + 14 * 60 }
    $later = [pscustomobject]@{ Owner = 'agent-a'; Taken = $now; Expires = $now + 16 * 60 }
    Assert-Equal 'renewal needed under 15 min' $true (Test-LeaseNeedsRenewal $soon 'agent-a' $now)
    Assert-Equal 'no renewal at 16 min' $false (Test-LeaseNeedsRenewal $later 'agent-a' $now)
    Assert-Equal 'no renewal of another owner lease' $false (Test-LeaseNeedsRenewal $soon 'agent-b' $now)
    Assert-Equal 'no renewal without a lease' $false (Test-LeaseNeedsRenewal $null 'agent-a' $now)
    foreach ($bad in 0, -5, 1441) {
        $refused = $false
        try { Request-Lease $serial 'agent-a' $bad $now | Out-Null } catch { $refused = $true }
        Assert-Equal "lease minutes $bad refused" $true $refused
    }
    # A lease file that is held open (a sharing violation) is read as held, never as free.
    Assert-Equal 'take for the lock test' $true (Request-Lease $serial 'agent-a' 60 $now)
    $stream = [IO.File]::Open((Get-LeasePath $serial), 'Open', 'Write', 'None')
    try { Assert-Equal 'unreadable lease is held' $script:UnreadableLeaseOwner (Read-Lease $serial ($now + 1)).Owner } finally { $stream.Dispose() }
    # Two processes racing to take a free lease: exactly one wins.
    Remove-Lease $serial 'agent-a' $now | Out-Null
    $engine = (Get-Process -Id $PID).Path
    $race = 'a', 'b' | ForEach-Object {
        Start-Process $engine -ArgumentList '-NoProfile', '-Command', "`$env:ANDROID_HOME='$env:ANDROID_HOME'; . '$PSScriptRoot\common.ps1'; `$script:LeaseDir='$($script:LeaseDir)'; if (Request-Lease '$serial' 'racer-$_' 60) { exit 10 } else { exit 11 }" -PassThru -WindowStyle Hidden
    }
    $race | Wait-Process -Timeout 60
    Assert-Equal 'exactly one racer takes the lease' 1 @($race | Where-Object { $_.ExitCode -eq 10 }).Count
    Assert-Equal 'the other racer is refused' 1 @($race | Where-Object { $_.ExitCode -eq 11 }).Count
} finally {
    Remove-Item $script:LeaseDir -Recurse -Force -ErrorAction SilentlyContinue
}

# The reset allow-list: only the two .dbg dev packages; the store packages and look-alikes are refused.
foreach ($ok in 'uk.sirous.readthestupidtext.dbg', 'uk.sirous.dinoreader.dbg') {
    try { Assert-DevPackage $ok; Assert-Equal "allow $ok" 1 1 } catch { $failed++; Write-Host "FAIL: $ok was refused" }
}
foreach ($bad in 'uk.sirous.readthestupidtext', 'uk.sirous.dinoreader', 'uk.sirous.readthestupidtext.dbg2', 'UK.SIROUS.READTHESTUPIDTEXT.DBG', 'com.android.settings', '') {
    $refused = $false
    try { Assert-DevPackage $bad } catch { $refused = $true }
    Assert-Equal "refuse [$bad]" $true $refused
}
Assert-Equal 'rtst maps to the dev package' 'uk.sirous.readthestupidtext.dbg' (Get-DevPackage 'rtst')
Assert-Equal 'dino maps to the dev package' 'uk.sirous.dinoreader.dbg' (Get-DevPackage 'dino')

# Lock state: a secure keyguard wins over anything else; only an explicit false or a disabled lock is open; the rest is unknown.
Assert-Equal 'secure true' 'Secure' (Resolve-LockState "  isKeyguardSecure=true`n  mShowingLockscreen=false" 'false')
Assert-Equal 'contradictory reads are Secure (NO-GO)' 'Secure' (Resolve-LockState "isKeyguardSecure=false`nisKeyguardSecure=true" 'true')
Assert-Equal 'secure true beats a false' 'Secure' (Resolve-LockState "isKeyguardSecure=false`nKeyguardServiceDelegate: showing=false secure=true" '')
Assert-Equal 'secure false' 'Open' (Resolve-LockState 'isKeyguardSecure=false' 'false')
Assert-Equal 'cached delegate secure=false alone is not Open' 'Unknown' (Resolve-LockState 'KeyguardServiceDelegate: showing=true secure=false' '')
Assert-Equal 'delegate secure=true is Secure' 'Secure' (Resolve-LockState 'isKeyguardSecure=false KeyguardServiceDelegate: secure=true' '')
Assert-Equal 'empty reads are Unknown' 'Unknown' (Resolve-LockState '' '')
Assert-Equal 'lock disabled' 'Open' (Resolve-LockState 'nothing useful' 'true')
Assert-Equal 'nothing readable' 'Unknown' (Resolve-LockState 'nothing useful' 'Unknown command: get-disabled')

Assert-Equal 'df available KB' 41943040 (ConvertFrom-DfAvailableKb @('Filesystem 1K-blocks Used Available Use% Mounted on', '/dev/block/dm-9 113000000 71000000 41943040 63% /data'))
Assert-Equal 'df unreadable' -1 (ConvertFrom-DfAvailableKb @('df: /data: No such file'))

# Packs listing: a run-as failure is never "no packs".
Assert-Equal 'packs listed' 'Packs' (Resolve-PacksListing @('voice-a', 'voice-b') 0)
Assert-Equal 'no folder' 'None' (Resolve-PacksListing @('ls: files/packs: No such file or directory') 1)
Assert-Equal 'empty folder' 'None' (Resolve-PacksListing @() 0)
Assert-Equal 'run-as refused' 'Error' (Resolve-PacksListing @('run-as: package not debuggable: uk.sirous.x') 1)
Assert-Equal 'run-as no such file is still an error' 'Error' (Resolve-PacksListing @('run-as: couldn''t stat /data/user/0/x: No such file or directory') 1)
Assert-Equal 'unknown failure' 'Error' (Resolve-PacksListing @('error: closed') 1)
# Real S21 output of the pack probe for two packs that are not installed: the last `find` exits 1 but run-as worked.
Assert-Equal 'probe of absent packs, exit 1' 'Packs' (Resolve-PacksListing @('ACTIVE piper-fa', 'ACTIVE piper-nb') 1)
Assert-Equal 'tar file count ignores directories' 2 (Get-TarFileCount @('files/packs/', 'files/packs/a/', 'files/packs/a/m.onnx', 'files/packs/a/t.txt'))
Assert-Equal 'empty tar listing' 0 (Get-TarFileCount @())

# Stay-awake: the bit of the charger in use must be set (1 AC, 2 USB, 4 wireless).
Assert-Equal 'charger AC' 1 (Get-ChargerStayOnBit "Current Battery Service state:`n  AC powered: true`n  USB powered: false`n  Wireless powered: false")
Assert-Equal 'charger USB' 2 (Get-ChargerStayOnBit "  AC powered: false`n  USB powered: true`n  Wireless powered: false")
Assert-Equal 'charger wireless' 4 (Get-ChargerStayOnBit "  AC powered: false`n  USB powered: false`n  Wireless powered: true")
Assert-Equal 'on battery' 0 (Get-ChargerStayOnBit "  AC powered: false`n  USB powered: false`n  Wireless powered: false")
Assert-Equal 'value 1 on USB does not cover' $false (Test-StayOnCovers '1' 2)
Assert-Equal 'value 1 on AC covers' $true (Test-StayOnCovers '1' 1)
Assert-Equal 'value 7 covers wireless' $true (Test-StayOnCovers '7' 4)
Assert-Equal 'value 0 covers nothing' $false (Test-StayOnCovers '0' 1)
Assert-Equal 'unreadable value covers nothing' $false (Test-StayOnCovers 'null' 1)
Assert-Equal 'no charger covers nothing' $false (Test-StayOnCovers '7' 0)

# Markers: only "No such file" is absent; denied or garbage is neither yes nor no.
Assert-Equal 'marker present' $true (Resolve-MarkerListing '/sdcard/Android/data/x/files/throttle-pack-downloads' 'throttle-pack-downloads')
Assert-Equal 'marker absent' $false (Resolve-MarkerListing 'ls: /sdcard/Android/data/x/files/throttle-pack-downloads: No such file or directory' 'throttle-pack-downloads')
foreach ($unclear in 'ls: /sdcard/Android/data/x/files: Permission denied', '', 'error: closed') {
    $threw = $false
    try { Resolve-MarkerListing $unclear 'throttle-pack-downloads' | Out-Null } catch { $threw = $true }
    Assert-Equal "marker answer [$unclear] throws" $true $threw
}

# Aside archives: keep the newest 3, delete only files named like ours.
$names = 'packs-20261030-090000.tar', 'packs-20261030-100000.tar', 'packs-20261029-090000.tar', 'packs-20261031-080000.tar', 'packs-20261028-090000.tar', 'notes.tar', 'packs-x.tar', 'packs-20261030-090000.tar.part'
$prune = @(Get-ArchivesToPrune $names 3)
Assert-Equal 'prune count' 2 $prune.Count
Assert-Equal 'prune the older of the two' 'packs-20261029-090000.tar' $prune[0]
Assert-Equal 'prune the oldest' 'packs-20261028-090000.tar' $prune[1]
Assert-Equal 'nothing to prune at 3' 0 @(Get-ArchivesToPrune $names[0..2] 3).Count
Assert-Equal 'nothing to prune when empty' 0 @(Get-ArchivesToPrune @() 3).Count

# logcat headers do not count as log lines.
Assert-Equal 'headers only' 0 (Select-RealLogLines @('--------- beginning of main', '--------- beginning of system', '')).Count
Assert-Equal 'real line counts' 1 (Select-RealLogLines @('--------- beginning of main', '10-30 12:00:00.000 100 100 I App: hi')).Count

# Preferences: per-app keys, dots are literal.
$prefs = '<map><string name="Language">nb</string><string name="dino.ui.language">no</string></map>'
Assert-Equal 'RTST key' 'nb' (Get-PrefValue $prefs 'Language')
Assert-Equal 'Dino key' 'no' (Get-PrefValue $prefs 'dino.ui.language')
Assert-Equal 'missing key' $null (Get-PrefValue $prefs 'dinoXui.language')

# Prefs file is found by the language key, with <package>_preferences.xml as the fallback.
$pkg = 'uk.sirous.readthestupidtext.dbg'
$files = @('other.xml', "${pkg}_preferences.xml")
Assert-Equal 'file holding the key' "${pkg}_preferences.xml" (Select-PrefsFileByKey $files @{ 'other.xml' = '<map/>'; "${pkg}_preferences.xml" = $prefs } 'Language' $pkg)
Assert-Equal 'fallback when no key' "${pkg}_preferences.xml" (Select-PrefsFileByKey $files @{} 'Language' $pkg)
Assert-Equal 'no file' $null (Select-PrefsFileByKey @('other.xml') @{} 'Language' $pkg)

# ---- voice pack layout (Slice 213 redesign): files/packs/<id>/active names the version folder; that folder must hold pack.json
$idsAll = @('supertonic-3', 'kokoro-en')
$installed = @('ACTIVE supertonic-3 v4', 'files/packs/supertonic-3/v4/pack.json', 'ACTIVE kokoro-en')
Assert-Equal 'installed: active + pack.json in its folder' 'supertonic-3' (@(Resolve-InstalledPackIds $installed $idsAll) -join ',')
Assert-Equal 'Test-PackInstalled true when installed' $true (Test-PackInstalled $installed $idsAll)
Assert-Equal 'partial only: nothing installed' $false (Test-PackInstalled @('ACTIVE supertonic-3 ', 'ACTIVE kokoro-en ') $idsAll)
Assert-Equal 'active without pack.json: not installed' $false (Test-PackInstalled @('ACTIVE supertonic-3 v4') @('supertonic-3'))
Assert-Equal 'pack.json without active: not installed' $false (Test-PackInstalled @('ACTIVE supertonic-3', 'files/packs/supertonic-3/v4/pack.json') @('supertonic-3'))
$twoVersions = @('ACTIVE supertonic-3 v4', 'files/packs/supertonic-3/v3/pack.json', 'files/packs/supertonic-3/v4/pack.json')
Assert-Equal 'two versions: the active one has pack.json' $true (Test-PackInstalled $twoVersions @('supertonic-3'))
Assert-Equal 'two versions: active points at a folder without it' $false (Test-PackInstalled @('ACTIVE supertonic-3 v5', 'files/packs/supertonic-3/v4/pack.json') @('supertonic-3'))
Assert-Equal 'another pack''s pack.json does not count' $false (Test-PackInstalled @('ACTIVE supertonic-3 v4', 'files/packs/kokoro-en/v4/pack.json') @('supertonic-3'))
Assert-Equal 'a run-as error line is not a pack' $false (Test-PackInstalled @('run-as: package not debuggable: x') @('supertonic-3'))
$probe = New-PackProbeCommand 'uk.sirous.readthestupidtext.dbg' $idsAll
Assert-Equal 'probe names the package and ids' $true ($probe -like "run-as uk.sirous.readthestupidtext.dbg sh -c 'for p in supertonic-3 kokoro-en;*")
Assert-Equal 'probe reads the active file' $true ($probe -like '*cat files/packs/$p/active*')
Assert-Equal 'probe finds pack.json' $true ($probe -like '*find files/packs/$p -maxdepth 2 -name pack.json*')
Assert-Equal 'pack folders skip .zip.partial files' 'supertonic-3,kokoro-en' ((Get-PackFolderNames @('supertonic-3', 'supertonic-3-4.zip.partial', 'kokoro-en', 'x.zip')) -join ',')
$tar = @('files/packs/supertonic-3/', 'files/packs/supertonic-3/active', 'files/packs/supertonic-3/v4/', 'files/packs/supertonic-3/v4/pack.json', 'files/packs/kokoro-en/active', 'files/packs/kokoro-en/v1/model.onnx')
Assert-Equal 'archive packs: complete ones only' 'supertonic-3' ((Get-ArchivePackIds $tar) -join ',')
Assert-Equal 'a .partial in an archive is no pack' 0 @(Get-ArchivePackIds @('files/packs/supertonic-3-4.zip.partial')).Count

# Slice 208: a check never cuts the wireless link it is driven over (the S21 went offline 2026-10-31 when a check cut it).
# test-run-checks.ps1 fails any check that touches wifi, data or airplane mode (Test-CheckRestoresFirst).
$restore = Get-DeviceRestoreScript 'uk.sirous.rtst.dbg' 10234 240
Assert-Equal 'restore writes its pid first, then waits' $true ($restore -like 'echo $$ > /data/local/tmp/rtst-heal-uk.sirous.rtst.dbg.pid; sleep 240; *')
Assert-Equal 'restore removes its pid file when it has run' $true ($restore.EndsWith('; rm -f /data/local/tmp/rtst-heal-uk.sirous.rtst.dbg.pid'))
Assert-Equal 'restore lifts the app block' $true ($restore -like '*netpolicy remove restrict-background-blacklist 10234*')
Assert-Equal 'restore deletes the timeout' $true ($restore -like '*device_config delete activity_manager data_sync_fgs_timeout_duration*')
Assert-Equal 'restore resets the compat flag' $true ($restore -like '*am compat reset FGS_INTRODUCE_TIME_LIMITS uk.sirous.rtst.dbg*')
Assert-Equal 'paused check never calls svc' $false ((Get-Content (Join-Path $PSScriptRoot 'checks\paused-notification.ps1') -Raw) -match "'svc'")

# ---- Slice 308: run-checks.ps1 -Serial emulator-NNNN. The emulator is accepted only with -AllowEmulator (run-checks passes it) and only when named; every other script never takes an emulator.
$savedKnown = $env:RTST_PHONE_SERIAL
try {   # Slice 442: the variable is put back by the finally below even when a call in between throws
$env:RTST_PHONE_SERIAL = $null   # the known phone is the S21 constant in every block below
$emu = [pscustomobject]@{ Serial = 'emulator-5554'; State = 'device' }
$wifi = [pscustomobject]@{ Serial = '192.168.1.20:41234'; State = 'device' }
$usb = [pscustomobject]@{ Serial = 'R3CR30FQT0V'; State = 'device' }   # the known S21 over USB
$offlineEmu = [pscustomobject]@{ Serial = 'emulator-5556'; State = 'offline' }
Assert-Equal 'named emulator is accepted with -AllowEmulator' 'emulator-5554' (Select-ReadyPhoneSerial @($usb, $emu, $wifi) 'emulator-5554' $true)
Assert-Equal 'named emulator is refused without -AllowEmulator' $null (Select-ReadyPhoneSerial @($usb, $emu, $wifi) 'emulator-5554')
Assert-Equal 'no serial: the USB phone first, never the emulator' 'R3CR30FQT0V' (Select-ReadyPhoneSerial @($emu, $wifi, $usb) '' $true)
Assert-Equal 'USB only -> USB serial' 'R3CR30FQT0V' (Select-ReadyPhoneSerial @($usb))
Assert-Equal 'USB + wireless of the same phone -> USB' 'R3CR30FQT0V' (Select-ReadyPhoneSerial @($wifi, $usb))
$mdns = [pscustomobject]@{ Serial = 'adb-R3CR30FQT0V-xYz._adb-tls-connect._tcp'; State = 'device' }
Assert-Equal 'USB + mDNS wireless -> USB' 'R3CR30FQT0V' (Select-ReadyPhoneSerial @($mdns, $usb))
Assert-Equal 'wireless only -> wireless' '192.168.1.20:41234' (Select-ReadyPhoneSerial @($emu, $wifi))
Assert-Equal 'emulator only -> none' $null (Select-ReadyPhoneSerial @($emu))
Assert-Equal 'emulator only, allowed but not named -> none' $null (Select-ReadyPhoneSerial @($emu) '' $true)
Assert-Equal 'an offline USB phone is not ready' $null (Select-ReadyPhoneSerial @([pscustomobject]@{ Serial = 'R3CR30FQT0V'; State = 'offline' }))
Assert-Equal 'named wireless serial skips the USB phone' '192.168.1.20:41234' (Select-ReadyPhoneSerial @($usb, $wifi) '192.168.1.20:41234')
Assert-Equal 'kind: USB serial' 'Usb' (Get-DeviceKind 'R3CR30FQT0V')
Assert-Equal 'USB kind gets the phone gates' $true (Get-DeviceKindPlan 'Usb').ChargerGate
Assert-Equal 'no serial and only an emulator: nothing' $null (Select-ReadyPhoneSerial @($emu) '' $true)
Assert-Equal 'a named USB serial is accepted' 'R3CR30FQT0V' (Select-ReadyPhoneSerial @($usb, $wifi) 'R3CR30FQT0V' $true)
Assert-Equal 'a named emulator that is not connected is nothing' $null (Select-ReadyPhoneSerial @($wifi) 'emulator-5554' $true)
Assert-Equal 'an offline emulator is nothing' $null (Select-ReadyPhoneSerial @($offlineEmu) 'emulator-5556' $true)
Assert-Equal 'named wireless serial still works' '192.168.1.20:41234' (Select-ReadyPhoneSerial @($emu, $wifi) '192.168.1.20:41234' $true)
Assert-Equal 'a malformed emulator name is rejected' $null (Select-ReadyPhoneSerial @($emu) 'emulator-abc' $true)
Assert-Equal 'a malformed emulator serial is named invalid' $true ((Get-EmulatorProblemText 'emulator-abc' @($emu)) -match 'not a valid emulator serial')
Assert-Equal 'an offline emulator says its adb state' $true ((Get-EmulatorProblemText 'emulator-5556' @($offlineEmu)) -match 'is offline in adb')
Assert-Equal 'an absent emulator says not running' $true ((Get-EmulatorProblemText 'emulator-5554' @($wifi)) -match 'not running')
Assert-Equal 'a non-emulator serial gets no emulator text' $null (Get-EmulatorProblemText '192.168.1.20:41234' @($wifi))
Assert-Equal 'Test-EmulatorSerial: emulator' $true (Test-EmulatorSerial 'emulator-5554')
Assert-Equal 'Test-EmulatorSerial: wireless' $false (Test-EmulatorSerial '192.168.1.20:41234')

Assert-Equal 'a stuck USB phone is not named when -Serial names another device' $null (Get-UsbNotReadyText @([pscustomobject]@{ Serial = 'R3CR30FQT0V'; State = 'unauthorized' }) '192.168.1.20:41234')
$loop = [pscustomobject]@{ Serial = '127.0.0.1:58526'; State = 'device' }
Assert-Equal 'loopback + wireless S21: wireless, never the loopback' '192.168.1.20:41234' (Select-ReadyPhoneSerial @($loop, $wifi))
Assert-Equal 'loopback only: none' $null (Select-ReadyPhoneSerial @($loop))
$s21 = [pscustomobject]@{ Serial = 'R3CR30FQT0V'; State = 'device' }
$tablet = [pscustomobject]@{ Serial = 'R9TABLET001'; State = 'device' }
$watch = [pscustomobject]@{ Serial = 'R8WATCH0002'; State = 'device' }
Assert-Equal 'known USB listed among other USB devices: the known one' 'R3CR30FQT0V' (Select-ReadyPhoneSerial @($tablet, $s21, $watch))
Assert-Equal 'other USB devices only, wireless present: wireless' '192.168.1.20:41234' (Select-ReadyPhoneSerial @($tablet, $watch, $wifi))
Assert-Equal 'other USB devices only, no wireless: none' $null (Select-ReadyPhoneSerial @($tablet, $watch))
Assert-Equal 'a named USB serial wins even when it is not the known one' 'R8WATCH0002' (Select-ReadyPhoneSerial @($tablet, $watch, $s21) 'R8WATCH0002')
Assert-Equal 'a named wireless serial wins over the known USB phone' '192.168.1.20:41234' (Select-ReadyPhoneSerial @($s21, $wifi) '192.168.1.20:41234')
Assert-Equal 'localhost:5555 is never picked by discovery' $null (Select-ReadyPhoneSerial @([pscustomobject]@{ Serial = 'localhost:5555'; State = 'device' }))
Assert-Equal 'localhost:5555 is not the USB kind' 'Phone' (Get-DeviceKind 'localhost:5555')
Assert-Equal 'a USB-looking unknown serial is not the USB kind' 'Phone' (Get-DeviceKind 'R9TABLET001')
Assert-Equal 'the known serial is the USB kind' 'Usb' (Get-DeviceKind 'R3CR30FQT0V')
$env:RTST_PHONE_SERIAL = 'R9TABLET001'
Assert-Equal 'RTST_PHONE_SERIAL overrides the known phone' 'R9TABLET001' (Select-ReadyPhoneSerial @($s21, $tablet))
Assert-Equal 'with the override the S21 is no longer the USB kind' 'Phone' (Get-DeviceKind 'R3CR30FQT0V')
} finally { $env:RTST_PHONE_SERIAL = $savedKnown }
$mdnsName = 'adb-R3CR30FQT0V-xYz._adb-tls-connect._tcp'
Assert-Equal 'connect.ps1: the address itself when listed' '192.168.1.20:41234' (Select-ConnectedAddress @($wifi) '192.168.1.20:41234')
Assert-Equal 'connect.ps1: the mDNS name when adb lists the phone that way' $mdnsName (Select-ConnectedAddress @($s21, [pscustomobject]@{ Serial = $mdnsName; State = 'device' }) '192.168.1.20:41234')
Assert-Equal 'connect.ps1: never the USB phone' $null (Select-ConnectedAddress @($s21) '192.168.1.20:41234')
# Slice 442: with -Serial the mDNS fallback counts only for that phone; the shape check refuses loopback, localhost and free text.
$otherMdns = [pscustomobject]@{ Serial = 'adb-R9OTHER0001-abc._adb-tls-connect._tcp'; State = 'device' }
Assert-Equal 'connect.ps1 -Serial: another phone''s mDNS name is not this phone' $null (Select-ConnectedAddress @($otherMdns) '192.168.1.20:41234' 'R3CR30FQT0V')
Assert-Equal 'connect.ps1 -Serial ip:port: the filter is off, any mDNS name counts' @($otherMdns)[0].Serial (Select-ConnectedAddress @($otherMdns) '192.168.1.20:41234' '192.168.1.20:41234')
Assert-Equal 'connect.ps1 -Serial: this phone''s mDNS name is' $mdnsName (Select-ConnectedAddress @($otherMdns, [pscustomobject]@{ Serial = $mdnsName; State = 'device' }) '192.168.1.20:41234' 'R3CR30FQT0V')
foreach ($good in 'R3CR30FQT0V', 'ZY-22A3', 'ab_12', 'my-phone.local:5555','192.168.1.20:41234', 'emulator-5554', $mdnsName) { Assert-Equal "shape: '$good' is a phone serial" $true (Test-PhoneSerialShape $good) }
foreach ($bad in '127.0.0.1:5555', 'localhost:5555', 'not a serial', '192.168.1.20', '127.0.0.1') { Assert-Equal "shape: '$bad' is not a phone serial" $false (Test-PhoneSerialShape $bad) }
$stuckUsb = [pscustomobject]@{ Serial = 'R3CR30FQT0V'; State = 'unauthorized' }
Assert-Equal 'an unauthorized USB phone says unlock and accept' $true ((Get-UsbNotReadyText @($stuckUsb)) -match 'unauthorized: unlock it and accept the USB debugging prompt')
Assert-Equal 'no stuck USB phone: no text' $null (Get-UsbNotReadyText @($wifi, $s21))
Assert-Equal 'an unauthorized known USB phone falls back to ready wireless' '192.168.1.20:41234' (Select-ReadyPhoneSerial @($stuckUsb, $wifi))
Assert-Equal 'an unauthorized known USB phone and no wireless: none (the hint is printed)' $null (Select-ReadyPhoneSerial @($stuckUsb))
Assert-Equal 'an unauthorized other USB device gives no hint' $null (Get-UsbNotReadyText @([pscustomobject]@{ Serial = 'R9TABLET001'; State = 'unauthorized' }))

# ---- Slice 308 (two strikes): the device kind is decided once from the serial; which lease and gates apply is a pure function of it.
Assert-Equal 'kind: emulator serial' 'Emulator' (Get-DeviceKind 'emulator-5554')
Assert-Equal 'kind: wireless serial' 'Phone' (Get-DeviceKind '192.168.1.20:41234')
Assert-Equal 'kind: no serial is the phone' 'Phone' (Get-DeviceKind '')
Assert-Equal 'kind: a malformed emulator name is the phone (and then refused as a wireless serial)' 'Phone' (Get-DeviceKind 'emulator-abc')
$phonePlan = Get-DeviceKindPlan (Get-DeviceKind '192.168.1.20:41234')
$emulatorPlan = Get-DeviceKindPlan (Get-DeviceKind 'emulator-5554')
Assert-Equal 'phone plan: phone lease' 'phone' $phonePlan.LeaseKind
Assert-Equal 'phone plan: gates apply' $true ($phonePlan.ChargerGate -and $phonePlan.StayOn -and $phonePlan.Aot)
Assert-Equal 'emulator plan: emulator lease only' 'emulator' $emulatorPlan.LeaseKind
Assert-Equal 'emulator plan: no charger gate, stay-on or AOT' $false ($emulatorPlan.ChargerGate -or $emulatorPlan.StayOn -or $emulatorPlan.Aot)
Assert-Equal 'emulator lease key is the adb serial (no adb read)' 'emulator-5554' (Get-DeviceLeaseKey 'emulator-5554' 'Emulator')
Assert-Equal 'child scripts get -AllowEmulator for an emulator serial' '-AllowEmulator' ((Get-AllowEmulatorArguments 'emulator-5554') -join ' ')
Assert-Equal 'child scripts get nothing for a phone serial' 0 (@(Get-AllowEmulatorArguments '192.168.1.20:41234').Count)
Assert-Equal 'Assert-PhoneLease on an emulator serial returns without any adb or lease read' $null (Assert-PhoneLease 'emulator-5554')
Assert-Equal 'review 1: emulator + named -Variant aot is an error' $true ([bool](Get-VariantKindError 'Emulator' $true 'aot'))
Assert-Equal 'review 1: emulator + named -Variant debug is fine' $null (Get-VariantKindError 'Emulator' $true 'debug')
Assert-Equal 'review 1: emulator + no named variant is fine (the default value is not a pin)' $null (Get-VariantKindError 'Emulator' $false 'aot')
Assert-Equal 'review 1: phone + -Variant aot is fine' $null (Get-VariantKindError 'Phone' $true 'aot')
Assert-Equal 'review 1: run-checks applies it to every mode (before -Build/-Prepare branch)' $true ((Get-Content (Join-Path $PSScriptRoot 'run-checks.ps1') -Raw) -match 'Get-VariantKindError \$script:Kind \$PSBoundParameters\.ContainsKey')
Assert-Equal 'review 6: Start-KeepAwake in run-checks is gated by the plan StayOn' 0 ([regex]::Matches((Get-Content (Join-Path $PSScriptRoot 'run-checks.ps1') -Raw), '= Start-KeepAwake')).Count
Assert-Equal 'no ambient opt-in: an environment variable never admits an emulator' $null (Select-ReadyPhoneSerial @($emu) 'emulator-5554')
$ambient = ('RTST_PHONE_' + 'ALLOW_EMULATOR')
$withAmbient = @(Get-ChildItem $PSScriptRoot -Recurse -Include *.ps1 | Where-Object { $_.Name -notlike 'test-*' -and (Get-Content $_.FullName -Raw) -match $ambient })
Assert-Equal 'no tool reads the ambient emulator opt-in variable' 0 $withAmbient.Count

# ---- Slice 498 B2: the themed-icon check's pure helpers (checks/_themedicon.ps1), on small dump texts; no phone is touched.
. (Join-Path $PSScriptRoot 'checks\_themedicon.ps1')
function New-TestNodeXml([string]$Id, [string]$Text, [string]$Checked, [string]$Bounds, [string]$Desc = '', [string]$Clickable = 'false') {
    return "<node text=`"$Text`" resource-id=`"$Id`" package=`"com.samsung.android.app.dressroom`" content-desc=`"$Desc`" clickable=`"$Clickable`" checked=`"$Checked`" bounds=`"$Bounds`" />"
}
$dressroom = 'com.samsung.android.app.dressroom:id/'
$pageXml = '<hierarchy>' +
    (New-TestNodeXml "${dressroom}color_theme_switch_bar" '' 'false' '[0,300][1080,500]') +
    (New-TestNodeXml "${dressroom}switch_toggle" '' 'false' '[900,340][1040,460]') +
    (New-TestNodeXml "${dressroom}switch_app_icon" '' 'false' '[0,900][1080,1100]') +
    (New-TestNodeXml "${dressroom}switch_toggle" '' 'true' '[900,940][1040,1060]') + '</hierarchy>'
$pageNodes = @(Read-UiNodes $pageXml)
$masterState = Get-SwitchState $pageNodes 'color_theme_switch_bar'
$themedState = Get-SwitchState $pageNodes 'switch_app_icon'
Assert-Equal 'themed: master switch read from inside its row (off)' $false $masterState.Checked
Assert-Equal 'themed: themed switch read from inside its row (on), not the master toggle' $true $themedState.Checked
Assert-Equal 'themed: master switch centre' '970,400' "$($masterState.X),$($masterState.Y)"
Assert-Equal 'themed: a missing row gives null' $null (Get-SwitchState $pageNodes 'no_such_row')
Assert-Equal 'themed: a row without a switch inside gives null' $null (Get-SwitchState @(Read-UiNodes ('<hierarchy>' + (New-TestNodeXml "${dressroom}switch_app_icon" '' 'false' '[0,900][1080,1100]') + '</hierarchy>')) 'switch_app_icon')
Assert-Equal 'themed: tap plan taps only the off master' 'master' ((Get-SwitchTapPlan $masterState $themedState) -join ',')
Assert-Equal 'themed: tap plan with both off, master first' 'master,themed' ((Get-SwitchTapPlan ([pscustomobject]@{ Checked = $false }) ([pscustomobject]@{ Checked = $false })) -join ',')
Assert-Equal 'themed: tap plan with both on is empty' 0 @(Get-SwitchTapPlan ([pscustomobject]@{ Checked = $true }) ([pscustomobject]@{ Checked = $true })).Count
Assert-Equal 'themed: restore order is themed first, only what was turned on' 'themed,master' ((Get-SwitchRestoreOrder @('master', 'themed')) -join ',')
Assert-Equal 'themed: restore order of the master alone' 'master' ((Get-SwitchRestoreOrder @('master')) -join ',')
$firstSwitches = @{ master = [pscustomobject]@{ Checked = $false }; themed = [pscustomobject]@{ Checked = $false } }
Assert-Equal 'themed: restore problems empty when both are back' 0 @(Get-SwitchRestoreProblems $firstSwitches @{ master = [pscustomobject]@{ Checked = $false }; themed = [pscustomobject]@{ Checked = $false } }).Count
$stillOn = @(Get-SwitchRestoreProblems $firstSwitches @{ master = [pscustomobject]@{ Checked = $false }; themed = [pscustomobject]@{ Checked = $true } })
Assert-Equal 'themed: a switch still on is named' 'themed switch is on, it was off before the run' ($stillOn -join '|')
Assert-Equal 'themed: an unreadable switch is named' 'master switch not readable after the restore' (@(Get-SwitchRestoreProblems $firstSwitches @{ master = $null; themed = [pscustomobject]@{ Checked = $false } }) -join '|')
Assert-Equal 'themed: first-state line' 'master=off themed=on' (Format-SwitchStates @{ master = [pscustomobject]@{ Checked = $false }; themed = [pscustomobject]@{ Checked = $true } })
Assert-Equal 'themed: screen size reads the physical size' '1080x2400' ((Get-ScreenSize @('Physical size: 1080x2400')) | ForEach-Object { "$($_.Width)x$($_.Height)" })
Assert-Equal 'themed: screen size prefers the override' '720x1600' ((Get-ScreenSize @('Physical size: 1080x2400', 'Override size: 720x1600')) | ForEach-Object { "$($_.Width)x$($_.Height)" })
Assert-Equal 'themed: no size line gives null' $null (Get-ScreenSize @('error'))
$swipeUp = Get-SwipePoints ([pscustomobject]@{ Width = 1080; Height = 2400 }) 'Up'
Assert-Equal 'themed: the drawer swipe on the S21 is the one found by hand' '540 1680 540 600' "$($swipeUp.X1) $($swipeUp.Y1) $($swipeUp.X2) $($swipeUp.Y2)"
$swipeSmall = Get-SwipePoints ([pscustomobject]@{ Width = 720; Height = 1600 }) 'Up'
Assert-Equal 'themed: the swipe is scaled to a smaller screen' '360 1120 360 400' "$($swipeSmall.X1) $($swipeSmall.Y1) $($swipeSmall.X2) $($swipeSmall.Y2)"
Assert-Equal 'themed: an unknown swipe direction throws' $true $(try { Get-SwipePoints ([pscustomobject]@{ Width = 1080; Height = 2400 }) 'Sideways' | Out-Null; $false } catch { $true })
$swipeBack = Get-SwipePoints ([pscustomobject]@{ Width = 1080; Height = 2400 }) 'Right'
$swipeOn = Get-SwipePoints ([pscustomobject]@{ Width = 1080; Height = 2400 }) 'Left'
Assert-Equal 'themed: the swipe back a page mirrors the swipe on' "$($swipeOn.X2) $($swipeOn.Y2) $($swipeOn.X1) $($swipeOn.Y1)" "$($swipeBack.X1) $($swipeBack.Y1) $($swipeBack.X2) $($swipeBack.Y2)"
# The next drawer move (current page, pages, swipes so far, page 1 read, indicator ever read).
Assert-Equal 'themed move: the last page read after page 1 ends the search' 'Done' (Get-DrawerMove 7 7 6 $true $true)
Assert-Equal 'themed move: a lost swipe is sent again, though the swipes already equal the pages' 'Left' (Get-DrawerMove 6 7 6 $true $true)
Assert-Equal 'themed move: a drawer opened on a later page is paged back first' 'Right' (Get-DrawerMove 4 7 0 $false $true)
Assert-Equal 'themed move: opened on the last page is not the end' 'Right' (Get-DrawerMove 7 7 0 $false $true)
Assert-Equal 'themed move: page 1 read, on it goes' 'Left' (Get-DrawerMove 1 7 3 $true $true)
Assert-Equal 'themed move: one unreadable dump while paging back keeps the direction' 'Right' (Get-DrawerMove 0 7 2 $false $true)
Assert-Equal 'themed move: one unreadable dump after many swipes does not end the search' 'Left' (Get-DrawerMove 0 7 8 $true $true)
Assert-Equal 'themed move: a never readable indicator pages back first, whatever page the drawer opened on' 'Right' (Get-DrawerMove 0 10 0 $false $false)
Assert-Equal 'themed move: and keeps paging back for as many swipes as there are pages' 'Right' (Get-DrawerMove 0 10 9 $false $false)
Assert-Equal 'themed move: then forward' 'Left' (Get-DrawerMove 0 10 10 $false $false)
Assert-Equal 'themed move: forward through a lost swipe or two' 'Left' (Get-DrawerMove 0 10 22 $false $false)
Assert-Equal 'themed move: a hard cap ends it' 'GiveUp' (Get-DrawerMove 0 10 23 $false $false)
Assert-Equal 'themed move: one swipe under the cap goes on' 'Left' (Get-DrawerMove 3 7 16 $true $true)
Assert-Equal 'themed move: the cap ends it' 'GiveUp' (Get-DrawerMove 3 7 17 $true $true)
$scroll = Get-SwipePoints ([pscustomobject]@{ Width = 1080; Height = 2400 }) 'Scroll'
Assert-Equal 'themed: the Settings scroll is a slow drag of about a third of the screen, no fling' '540 1680 540 840 900' "$($scroll.X1) $($scroll.Y1) $($scroll.X2) $($scroll.Y2) $($scroll.Ms)"
$drawerXml = '<hierarchy><node text="Dino Reader" resource-id="" package="com.sec.android.app.launcher" content-desc="" clickable="true" checked="false" bounds="[40,500][240,640]" />' +
    '<node text="" resource-id="" package="com.sec.android.app.launcher" content-desc="Dino Reader Dev" clickable="true" checked="false" bounds="[300,500][500,640]" />' +
    '<node text="Camera" resource-id="" package="com.sec.android.app.launcher" content-desc="" clickable="true" checked="false" bounds="[560,500][760,640]" /></hierarchy>'
$drawerNodes = @(Read-UiNodes $drawerXml)
$dinoLabels = @(Get-DinoLabelNodes $drawerNodes)
Assert-Equal 'themed: both Dino labels are listed, no claim which is which' 2 $dinoLabels.Count
Assert-Equal 'themed: the label comes from the text or the description' 'Dino Reader|Dino Reader Dev' (($dinoLabels | ForEach-Object { $_.Label }) -join '|')
Assert-Equal 'themed: label bounds are quoted' "'Dino Reader' [40,500][240,640]; 'Dino Reader Dev' [300,500][500,640]" (Format-DinoLabels $dinoLabels)
Assert-Equal 'themed: no Dino label says so' 'no Dino label' (Format-DinoLabels @())
Assert-Equal 'themed: Dinosaur Park is not Dino' 0 @(Get-DinoLabelNodes @(Read-UiNodes '<hierarchy><node text="Dinosaurs" resource-id="" package="com.sec.android.app.launcher" content-desc="" clickable="true" checked="false" bounds="[0,0][10,10]" /></hierarchy>')).Count
Assert-Equal 'themed: a Dino notification in the status bar is not an icon' 0 @(Get-DinoLabelNodes @(Read-UiNodes '<hierarchy><node text="" resource-id="" package="com.android.systemui" content-desc="Dino Reader notification: " clickable="false" checked="false" bounds="[100,20][140,60]" /></hierarchy>')).Count
Assert-Equal 'themed: three labelled icons are not a drawer' $false (Test-DrawerOpen $drawerNodes)
$launcherId = 'com.sec.android.app.launcher:id/'
$appsView = '<node text="" resource-id="' + $launcherId + 'apps_view" package="com.sec.android.app.launcher" content-desc="" clickable="false" checked="false" bounds="[0,0][10,10]" />'
Assert-Equal 'themed: a drawer container id is a drawer' $true (Test-DrawerOpen @(Read-UiNodes "<hierarchy>$appsView</hierarchy>"))
Assert-Equal 'themed: another app with a drawer id is not the app drawer' $false (Test-DrawerOpen @(Read-UiNodes '<hierarchy><node text="" resource-id="p:id/drawer_layout" package="p" content-desc="" clickable="false" checked="false" bounds="[0,0][10,10]" /></hierarchy>'))
$iconPage = @(1..16 | ForEach-Object { [pscustomobject]@{ Package = 'com.sec.android.app.launcher'; Text = "App $_"; Desc = ''; Id = "${launcherId}icon"; Clickable = $true } })
Assert-Equal 'themed: a screenful of launcher icons without the dock is a drawer' $true (Test-DrawerOpen $iconPage)
$homeDock = [pscustomobject]@{ Package = 'com.sec.android.app.launcher'; Text = ''; Desc = ''; Id = "${launcherId}hotseat_container"; Clickable = $false }
Assert-Equal 'themed: the same icons with the dock are Home (the S21 Home of 2026-12-22 shows more than 12)' $false (Test-DrawerOpen ($iconPage + $homeDock))
Assert-Equal 'themed: the dock wins over a drawer container (half-open drawer)' $false (Test-DrawerOpen (@(Read-UiNodes "<hierarchy>$appsView</hierarchy>") + $homeDock))
Assert-Equal 'themed: 16 labelled nodes of another app are not a drawer' $false (Test-DrawerOpen @($iconPage | ForEach-Object { [pscustomobject]@{ Package = 'p'; Text = $_.Text; Desc = ''; Id = ''; Clickable = $true } }))
# Home and the drawer's page indicator, with the S21's ids (made-up labels): only the dots inside applist_page_indicator count.
function New-LauncherNodeXml([string]$IdName, [string]$Text, [string]$Desc, [string]$Bounds, [bool]$Selected = $false) {
    $resource = if ($IdName) { "com.sec.android.app.launcher:id/$IdName" } else { '' }
    return "<node text=`"$Text`" resource-id=`"$resource`" package=`"com.sec.android.app.launcher`" content-desc=`"$Desc`" clickable=`"true`" checked=`"false`" selected=`"$("$Selected".ToLower())`" bounds=`"$Bounds`" />"
}
function New-DrawerDotsXml([int]$Current, [int]$Pages) {
    $dots = @(1..$Pages | ForEach-Object { $left = 100 + 40 * ($_ - 1); New-LauncherNodeXml '' '' "Page $_ of $Pages." "[$left,1969][$($left + 40),2019]" ($_ -eq $Current) })
    return (New-LauncherNodeXml 'applist_page_indicator' '' '' '[0,1948][1080,2040]') + ($dots -join '')
}
$drawerDots = @(Read-UiNodes "<hierarchy>$(New-DrawerDotsXml 3 7)</hierarchy>")
Assert-Equal 'themed: the page indicator gives the current page and the count' '3 of 7' ((Get-DrawerPage $drawerDots) | ForEach-Object { "$($_.Current) of $($_.Count)" })
$homeXml = '<hierarchy>' + (New-LauncherNodeXml 'workspace_page_indicator' '' '' '[0,1884][1080,1976]') + (New-LauncherNodeXml '' '' 'Page 1 of 2., Default page' '[515,1905][565,1955]' $true) +
    (New-LauncherNodeXml 'hotseat_container' '' '' '[0,1976][1080,2400]') + '</hierarchy>'
$homeNodes = @(Read-UiNodes $homeXml)
Assert-Equal 'themed: the Home page indicator is not the drawer''s' $null (Get-DrawerPage $homeNodes)
Assert-Equal 'themed: a dot outside the drawer indicator does not count' '1 of 7' ((Get-DrawerPage (@(Read-UiNodes "<hierarchy>$(New-DrawerDotsXml 1 7)</hierarchy>") + $homeNodes)) | ForEach-Object { "$($_.Current) of $($_.Count)" })
Assert-Equal 'themed: an indicator without dots cannot be read' $null (Get-DrawerPage @(Read-UiNodes "<hierarchy>$(New-LauncherNodeXml 'applist_page_indicator' '' '' '[0,1948][1080,2040]')</hierarchy>"))
Assert-Equal 'themed: the hotseat means the home screen is seen' $true (Test-HomeSeen $homeNodes)
Assert-Equal 'themed: the open drawer is not the home screen' $false (Test-HomeSeen $drawerDots)
Assert-Equal 'themed: an empty dump is not the home screen' $false (Test-HomeSeen @())
# The failure message: what was on screen, without the status bar's notifications.
$statusBar = [pscustomobject]@{ Package = 'com.android.systemui'; Text = ''; Desc = 'Gmail notification: private'; Id = ''; Clickable = $false }
Assert-Equal 'themed: the screen summary names packages, counts and ids, not SystemUI' 'on screen: packages com.sec.android.app.launcher; 3 nodes, 2 labelled; looked-for labels none; ids icon, hotseat_container' (Format-ScreenSummary (@($statusBar) + $iconPage[0..1] + $homeDock))
Assert-Equal 'themed: the screen summary of an empty dump' 'on screen: nothing readable' (Format-ScreenSummary @())
# Settings shows the account name, a widget shows personal text: never quoted; only the labels the check looks for are named.
$personal = @([pscustomobject]@{ Package = 'com.android.settings'; Text = 'Alex Example alex@example.com'; Desc = ''; Id = "com.android.settings:id/account_name"; Clickable = $true },
    [pscustomobject]@{ Package = 'com.android.settings'; Text = 'Wallpaper and style'; Desc = ''; Id = ''; Clickable = $true },
    [pscustomobject]@{ Package = 'com.sec.android.app.launcher'; Text = 'Dino'; Desc = ''; Id = ''; Clickable = $true; Left = 0; Top = 0; Right = 10; Bottom = 10 },
    [pscustomobject]@{ Package = 'com.sec.android.app.launcher'; Text = 'Meeting with Sam at 9'; Desc = 'Lunch with the doctor'; Id = ''; Clickable = $true })
$summary = Format-ScreenSummary $personal
Assert-Equal 'themed: a failure message quotes no personal text' $false ($summary -match 'Alex|example|Sam|doctor|Meeting|Lunch')
Assert-Equal 'themed: but names the labels the check looks for and counts the rest' $true ($summary -match 'Wallpaper and style, Dino x1' -and $summary -match '4 nodes, 4 labelled')
# The crop: numbers of the S21 Home of 2026-12-22 (icon and label in one node, icon drawn at y 742 to 912, label from 930), then a label node of its own under the icon.
$iconNode = [pscustomobject]@{ Left = 41; Top = 707; Right = 290; Bottom = 996 }
$box = Get-IconCropBox $iconNode 1080 2400
Assert-Equal 'themed: a node holding icon and label is cropped to the middle of the icon inside it' '106,768 119x119' "$($box.Left),$($box.Top) $($box.Width)x$($box.Height)"
# The icon is drawn in x 80 to 250, y 742 to 912: the crop sits inside it with a margin, so the drawer background round its rounded corners is not counted (Slice 750 part B).
Assert-Equal 'themed: that crop lies inside the icon with a margin, and holds none of the label or the row above' $true ($box.Left -ge 80 + 20 -and ($box.Left + $box.Width) -le 250 - 20 -and $box.Top -ge 742 + 20 -and ($box.Top + $box.Height) -le 912 - 20)
$box = Get-IconCropBox ([pscustomobject]@{ Left = 40; Top = 900; Right = 240; Bottom = 950 }) 1080 2400
Assert-Equal 'themed: a flat label node is cropped to the middle of the square above it' '70,730 140x140' "$($box.Left),$($box.Top) $($box.Width)x$($box.Height)"
$box = Get-IconCropBox ([pscustomobject]@{ Left = 980; Top = 100; Right = 1180; Bottom = 150 }) 1080 2400
Assert-Equal 'themed: the crop stays on the screen' '1010,0 70x70' "$($box.Left),$($box.Top) $($box.Width)x$($box.Height)"
Assert-Equal 'themed: an icon off the screen has no crop' $null (Get-IconCropBox ([pscustomobject]@{ Left = 1100; Top = 700; Right = 1300; Bottom = 950 }) 1080 2400)
# Greyed controls: the themed row while the master is off, and Apply while nothing changed.
$greyXml = '<hierarchy>' + (New-TestNodeXml "${dressroom}switch_app_icon" '' 'false' '[30,1313][1049,1481]') +
    (New-TestNodeXml "${dressroom}switch_toggle" '' 'false' '[812,1313][995,1481]').Replace(' checked=', ' enabled="false" checked=') +
    (New-TestNodeXml "${dressroom}bottom_button" 'Apply' 'false' '[216,2040][864,2196]').Replace(' checked=', ' enabled="ENABLED" checked=') + '</hierarchy>'
$greyNodes = @(Read-NodesWithEnabled $greyXml.Replace('ENABLED', 'false'))
Assert-Equal 'themed: every node is read, with its enabled state' 'True,False,False' (($greyNodes | ForEach-Object { $_.Enabled }) -join ',')
Assert-Equal 'themed: a greyed switch says so' $false (Get-SwitchState $greyNodes 'switch_app_icon').Enabled
Assert-Equal 'themed: a switch without the attribute counts as enabled' $true $masterState.Enabled
Assert-Equal 'themed: Apply has finished when its button is greyed' $true (Test-ApplyFinished $greyNodes)
Assert-Equal 'themed: Apply has not finished while its button can be tapped' $false (Test-ApplyFinished @(Read-NodesWithEnabled $greyXml.Replace('ENABLED', 'true')))
Assert-Equal 'themed: Apply has finished when the page closed to Wallpaper and style (its Colour palette entry shows)' $true (Test-ApplyFinished @(Read-NodesWithEnabled ('<hierarchy>' + (New-TestNodeXml '' 'Colour palette' 'false' '[0,100][1080,200]') + '</hierarchy>')))
Assert-Equal 'themed: Apply has finished when the button is gone but the page shows its switches' $true (Test-ApplyFinished @(Read-NodesWithEnabled ('<hierarchy>' + (New-TestNodeXml "${dressroom}switch_app_icon" '' 'false' '[30,1313][1049,1481]') + '</hierarchy>')))
Assert-Equal 'themed: Apply has finished when the home screen shows' $true (Test-ApplyFinished @(Read-NodesWithEnabled ('<hierarchy>' + (New-LauncherNodeXml 'hotseat_container' '' '' '[0,1976][1080,2400]') + '</hierarchy>')))
Assert-Equal 'themed: an empty dump proves nothing about Apply' $false (Test-ApplyFinished @())
# Any other non-empty dump (an overlay, a redraw frame, the status bar alone, another page) is no evidence either (Slice 750 part B).
Assert-Equal 'themed: a status bar alone is not evidence that Apply finished' $false (Test-ApplyFinished @(Read-NodesWithEnabled '<hierarchy><node text="" resource-id="com.android.systemui:id/clock" package="com.android.systemui" content-desc="10:00" clickable="false" checked="false" bounds="[0,0][100,50]" /></hierarchy>'))
Assert-Equal 'themed: a screenful of other icons is not evidence that Apply finished' $false (Test-ApplyFinished $iconPage)
Assert-Equal 'themed: another Settings page is not evidence that Apply finished' $false (Test-ApplyFinished @(Read-NodesWithEnabled ('<hierarchy>' + (New-TestNodeXml '' 'Display' 'false' '[0,100][1080,200]') + '</hierarchy>')))
$tint = @(1..40 | ForEach-Object { , @(120, 60, 200) }) + @(1..40 | ForEach-Object { , @(110, 55, 190) }) + @(1..100 | ForEach-Object { , @(240, 240, 240) })
Assert-Equal 'themed: one tint on a white background is one hue' 1 (Get-HueCount $tint)
Assert-Equal 'themed: one tint is Themed' 'Themed' (Get-IconColourVerdict (Get-HueCount $tint))
$fullColour = @(1..30 | ForEach-Object { , @(40, 160, 60) }) + @(1..30 | ForEach-Object { , @(240, 200, 30) }) + @(1..30 | ForEach-Object { , @(150, 90, 40) }) + @(1..30 | ForEach-Object { , @(220, 40, 150) })
Assert-Equal 'themed: green, yellow, brown and magenta is four hues' 4 (Get-HueCount $fullColour)
Assert-Equal 'themed: four hues is FullColour' 'FullColour' (Get-IconColourVerdict (Get-HueCount $fullColour))
Assert-Equal 'themed: a grey crop has no coloured pixel' -1 (Get-HueCount @(1..20 | ForEach-Object { , @(128, 128, 128) }))
Assert-Equal 'themed: a blank or grey crop is Blank, not Themed' 'Blank' (Get-IconColourVerdict (Get-HueCount @(1..20 | ForEach-Object { , @(128, 128, 128) })))
# The result: MEASURED, never PASS; a failure when nothing proves the dev app's icon, or none reads themed.
$outcome = Get-ThemedIconOutcome @('Themed') 1
Assert-Equal 'themed outcome: one themed icon of one app passes (as MEASURED)' $true $outcome.Passed
Assert-Equal 'themed outcome: the dev app is alone: FullColour is not a pass' $false (Get-ThemedIconOutcome @('FullColour') 1).Passed
Assert-Equal 'themed outcome: the dev app is alone: Blank is not a pass' $false (Get-ThemedIconOutcome @('Blank') 1).Passed
Assert-Equal 'themed outcome: no crop is not a pass' $false (Get-ThemedIconOutcome @() 1).Passed
Assert-Equal 'themed outcome: one icon found for two installed Dino apps does not prove the dev icon' $true ((Get-ThemedIconOutcome @('Themed') 2).Detail -like '*1 Dino icon found*for 2 installed Dino apps*not proven')
Assert-Equal 'themed outcome: two icons, neither themed, is not a pass' $false (Get-ThemedIconOutcome @('FullColour', 'Blank') 2).Passed
Assert-Equal 'themed outcome: two icons, one themed, passes and says the store app shares the label' $true ((Get-ThemedIconOutcome @('FullColour', 'Themed') 2).Passed -and (Get-ThemedIconOutcome @('FullColour', 'Themed') 2).Detail -like '*store app shares the label*')
$themedSourceText = Get-Content (Join-Path $PSScriptRoot 'checks\themed-icon.ps1') -Raw
Assert-Equal 'themed: the check returns its result as MEASURED' $true ($themedSourceText -match 'New-CheckResult \$outcome\.Passed .* \$outcome\.Passed\)')
Assert-Equal 'themed: a stray hue under 5 percent does not count' 1 (Get-HueCount (@(1..100 | ForEach-Object { , @(120, 60, 200) }) + @(, @(40, 160, 60))))
Assert-Equal 'themed: version text' '1.2.3 (45)' (Get-InstalledVersionText @('    versionCode=45 minSdk=26', '    versionName=1.2.3'))
Assert-Equal 'themed: a missing package says so' 'not installed' (Get-InstalledVersionText @('Unable to find package'))
$themedCheckSource = Get-Content (Join-Path $PSScriptRoot 'checks\themed-icon.ps1') -Raw
Assert-Equal 'themed: the check restores in a finally and never touches the network' $true (($themedCheckSource -match '(?s)finally \{[^}]*Invoke-SwitchRestore \$size') -and -not ($themedCheckSource -match '(?i)svc\W+(wifi|data)|airplane'))
Assert-Equal 'themed: a switch is noted as turned on before it is tapped' $true ($themedCheckSource -match '(?s)\$turnedOn \+= \$name.*Set-PaletteSwitch \$name \$true')
Assert-Equal 'themed: the restore gets its own deadline, and the old one back' $true ($themedCheckSource -match '(?s)\$deadline = Get-ActiveDeadline.*Set-CheckDeadline \(Get-Date\)\.AddSeconds\(\$script:RestoreSeconds\).*Restore-Switches \$Size.*finally \{ Set-CheckDeadline \$deadline \}')

# The restore against a fake phone: the check's own functions and constants (read from the script, which needs a phone to run), with adb and the screen dump faked. Its own scope, so no fake leaks.
& {
    $themedAst = [System.Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot 'checks\themed-icon.ps1'), [ref]$null, [ref]$null)
    foreach ($statement in $themedAst.EndBlock.Statements) {
        $isFunction = $statement -is [System.Management.Automation.Language.FunctionDefinitionAst]
        $isConstant = $statement -is [System.Management.Automation.Language.AssignmentStatementAst] -and $statement.Left.Extent.Text.StartsWith('$script:')
        if ($isFunction -or $isConstant) { . ([scriptblock]::Create($statement.Extent.Text)) }
    }
    $Phone = 'fake'
    $script:StepWaitSeconds = 1
    function Start-Sleep { }
    function Assert-WithinBudget([string]$What) { if (Test-PastDeadline (Get-ActiveDeadline) (Get-Date)) { throw (New-BudgetExceededMessage $What) } }

    # The phone as the check leaves it (both switches on and applied). Taps are told apart by their height on the screen.
    function Reset-FakePhone {
        $script:Fake = @{
            Screen = 'home'; Master = $true; Themed = $true; AppliedMaster = $true; AppliedThemed = $true; Dumps = 0; Quicks = 0; ThemedTapsIgnored = 0; Taps = @(); Swipes = 0; NoWallpaper = $false
            FailDumps = @(); FailAll = $false; KeepUnapplied = $true; IgnoredApplies = 0; FailAllAfterApplyTap = $false
        }
    }
    function Invoke-Adb([string]$Serial, [string[]]$Arguments, [int]$TimeoutSeconds = 0) {
        $line = $Arguments -join ' '
        if ($line -like '*am start*') {
            $script:Fake.Screen = 'settings'
            if (-not $script:Fake.KeepUnapplied) { $script:Fake.Master = $script:Fake.AppliedMaster; $script:Fake.Themed = $script:Fake.AppliedThemed }
        }
        if ($line -like '*input swipe*') { $script:Fake.Swipes++ }
        if ($line -notlike '*input tap*') { return }
        $y = [int]$Arguments[-1]
        if ($script:Fake.Screen -eq 'settings') { $script:Fake.Screen = 'wallpaper' }
        elseif ($script:Fake.Screen -eq 'wallpaper') { $script:Fake.Screen = 'palette' }
        elseif ($y -lt 600) { $script:Fake.Taps += 'master'; $script:Fake.Master = -not $script:Fake.Master }
        elseif ($y -lt 1500) { $script:Fake.Taps += 'themed'; if ($script:Fake.ThemedTapsIgnored -gt 0) { $script:Fake.ThemedTapsIgnored-- } else { $script:Fake.Themed = -not $script:Fake.Themed } }   # a tap that does not register
        else {
            if ($script:Fake.FailAllAfterApplyTap) { $script:Fake.FailAll = $true }
            if ($script:Fake.IgnoredApplies -gt 0) { $script:Fake.IgnoredApplies-- } else { $script:Fake.AppliedMaster = $script:Fake.Master; $script:Fake.AppliedThemed = $script:Fake.Themed }
        }
    }
    $script:ProgressSeconds = 15   # _device.ps1's value (the check loads it; this test does not)
    function Get-PhoneDumpXml([string]$Phone, [switch]$Quick) {
        $script:Fake.Dumps++
        if ($Quick) { $script:Fake.Quicks++ }
        if ($script:Fake.FailAll -or $script:Fake.FailDumps -contains $script:Fake.Dumps) { throw 'UIDUMP-UNAVAILABLE: fake' }
        if ($script:Fake.Screen -eq 'settings' -and $script:Fake.NoWallpaper) { return '<hierarchy>' + (New-TestNodeXml '' 'Display' 'false' '[0,100][1080,200]') + '</hierarchy>' }
        if ($script:Fake.Screen -eq 'settings') { return '<hierarchy>' + (New-TestNodeXml '' $script:WallpaperText 'false' '[0,100][1080,200]') + '</hierarchy>' }
        if ($script:Fake.Screen -eq 'wallpaper') { return '<hierarchy>' + (New-TestNodeXml '' 'Colour palette' 'false' '[0,100][1080,200]') + '</hierarchy>' }
        $dirty = $script:Fake.Master -ne $script:Fake.AppliedMaster -or $script:Fake.Themed -ne $script:Fake.AppliedThemed
        $apply = (New-TestNodeXml "${dressroom}bottom_button" 'Apply' 'false' '[216,2040][864,2196]').Replace(' checked=', " enabled=`"$("$dirty".ToLower())`" checked=")
        return '<hierarchy>' + (New-TestNodeXml "${dressroom}color_theme_switch_bar" '' 'false' '[0,300][1080,500]') +
            (New-TestNodeXml "${dressroom}switch_toggle" '' "$($script:Fake.Master)".ToLower() '[900,340][1040,460]') +
            (New-TestNodeXml "${dressroom}switch_app_icon" '' 'false' '[0,900][1080,1100]') +
            (New-TestNodeXml "${dressroom}switch_toggle" '' "$($script:Fake.Themed)".ToLower() '[900,940][1040,1060]') + $apply + '</hierarchy>'
    }
    function Invoke-FakeRestore { return @(Invoke-SwitchRestore ([pscustomobject]@{ Width = 1080; Height = 2400 }) $firstSwitches @('master', 'themed')) }
    function Get-FakeState { return "$($script:Fake.AppliedMaster),$($script:Fake.AppliedThemed)" }

    $deadlineBefore = Get-ActiveDeadline
    Reset-FakePhone
    Assert-Equal 'themed restore: a fake phone with no failed dump is put back' 0 @(Invoke-FakeRestore).Count
    Assert-Equal 'themed restore: both switches are off and applied' 'False,False' (Get-FakeState)
    $cleanDumps = $script:Fake.Dumps
    $broken = @(1..$cleanDumps | Where-Object { Reset-FakePhone; $script:Fake.FailDumps = @($_); @(Invoke-FakeRestore).Count -gt 0 -or (Get-FakeState) -ne 'False,False' })
    Assert-Equal 'themed restore: one failed dump, wherever it falls, still puts both back with no problem' '' ($broken -join ',')
    Reset-FakePhone; $script:Fake.FailDumps = @(1..($script:MaxSettingsScrolls + 1))
    Assert-Equal 'themed restore: a whole try lost to failed dumps is tried again' 0 @(Invoke-FakeRestore).Count
    Assert-Equal 'themed restore: the second try put both back' 'False,False' (Get-FakeState)
    Reset-FakePhone; $script:Fake.IgnoredApplies = 1
    Assert-Equal 'themed restore: an Apply that did not land is pressed again though the switches already show off' 0 @(Invoke-FakeRestore).Count
    Assert-Equal 'themed restore: that second Apply is applied' 'False,False' (Get-FakeState)
    Reset-FakePhone; $script:Fake.IgnoredApplies = 1; $script:Fake.KeepUnapplied = $false
    Assert-Equal 'themed restore: a page that drops the unapplied change is tapped and applied again' 0 @(Invoke-FakeRestore).Count
    Assert-Equal 'themed restore: the tapped-again switches are applied' 'False,False' (Get-FakeState)

    $script:RestoreSeconds = 3
    $script:SettingsFindSeconds = 1   # the search for Wallpaper and style ends by its own time bound, naming the reason, before the restore's clock does
    Reset-FakePhone; $script:Fake.FailAll = $true
    $problems = @(Invoke-FakeRestore)
    Assert-Equal 'themed restore: every dump failing names both switches' $true (($problems -join '; ') -like '*may still be on: master and themed switch*UIDUMP-UNAVAILABLE*')
    Assert-Equal 'themed restore: every dump failing is tried more than once' $true ($script:Fake.Dumps -gt $script:MaxSettingsScrolls + 1)
    Assert-Equal 'themed restore: the check deadline is put back' "$deadlineBefore" "$(Get-ActiveDeadline)"
    Reset-FakePhone; $script:Fake.IgnoredApplies = 1; $script:Fake.FailAllAfterApplyTap = $true
    $problems = @(Invoke-FakeRestore) -join '; '
    Assert-Equal 'themed restore: a later failure keeps the earlier problem' $true ($problems -like '*restore not applied*' -and $problems -like '*restore failed*')

    # A themed tap that does not register on the first try: the master stays on (turning it off greys the themed row), the next try puts both back (Slice 750 part B).
    $script:RestoreSeconds = 150
    Reset-FakePhone; $script:Fake.ThemedTapsIgnored = 1
    Assert-Equal 'themed restore: a themed tap lost on the first try is put back by the next' 0 @(Invoke-FakeRestore).Count
    Assert-Equal 'themed restore: both switches end off and applied' 'False,False' (Get-FakeState)
    Assert-Equal 'themed restore: the master was not turned off while themed was still on' 'themed,themed,master' (($script:Fake.Taps | Select-Object -First 3) -join ',')
    # With no time for another try the master is turned off anyway, and the themed switch is reported as still on.
    $script:RestoreSeconds = 40
    Reset-FakePhone; $script:Fake.ThemedTapsIgnored = 99
    $problems = @(Invoke-FakeRestore) -join '; '
    Assert-Equal 'themed restore: the last try turns the master off too' 'False,True' (Get-FakeState)
    Assert-Equal 'themed restore: and the themed switch is reported' $true ($problems -like '*themed switch*')
    $script:RestoreSeconds = 3

    # Why a switch could not be read is kept (UIDUMP-UNAVAILABLE), also when every dump fails.
    $script:StepWaitSeconds = 1
    Reset-FakePhone; $script:Fake.FailAll = $true; $script:Fake.Screen = 'palette'
    $states = Read-Switches
    Assert-Equal 'themed switches: every dump failing says why in the state text' $true ((Format-SwitchStates $states) -like 'master=unknown themed=unknown (UIDUMP-UNAVAILABLE*')
    Reset-FakePhone; $script:Fake.Screen = 'palette'
    Assert-Equal 'themed switches: a read state has no reason text' 'master=on themed=on' (Format-SwitchStates (Read-Switches))

    # The Settings search counts swipes sent, not reads: failed dumps send none, and the message says so.
    $script:SettingsFindSeconds = 90
    Reset-FakePhone; $script:Fake.NoWallpaper = $true
    $message = try { Open-PalettePage ([pscustomobject]@{ Width = 1080; Height = 2400 }); 'ok' } catch { $_.Exception.Message }
    Assert-Equal 'themed settings: Wallpaper and style never shown ends after the swipes sent' $true ($message -like "*after $($script:MaxSettingsScrolls) swipes sent*" -and $script:Fake.Swipes -eq $script:MaxSettingsScrolls)
    Reset-FakePhone; $script:Fake.NoWallpaper = $true; $script:Fake.FailDumps = @(1..5)
    $message = try { Open-PalettePage ([pscustomobject]@{ Width = 1080; Height = 2400 }); 'ok' } catch { $_.Exception.Message }
    Assert-Equal 'themed settings: five failed dumps cost time, not swipes' $true ($message -like "*after $($script:MaxSettingsScrolls) swipes sent*" -and $script:Fake.Swipes -eq $script:MaxSettingsScrolls)
    $script:SettingsFindSeconds = 1
    Reset-FakePhone; $script:Fake.NoWallpaper = $true; $script:Fake.FailAll = $true
    $message = try { Open-PalettePage ([pscustomobject]@{ Width = 1080; Height = 2400 }); 'ok' } catch { $_.Exception.Message }
    Assert-Equal 'themed settings: dumps that always fail end by time, with no swipe sent and the reason' $true ($message -like '*after 0 swipes sent*UIDUMP-UNAVAILABLE*' -and $script:Fake.Swipes -eq 0)
    $script:SettingsFindSeconds = 90

    # The drawer against a fake launcher: it may lose swipes up, and Dino sits on one of its pages.
    function Reset-FakeDrawer([int]$Pages, [int]$DinoPage, [int]$LostSwipes = 0) {
        $script:Fake = @{ Screen = 'home'; Page = 1; Pages = $Pages; DinoPage = $DinoPage; LostSwipes = $LostSwipes; Ups = 0; Lefts = 0; Rights = 0; Dumps = 0; Quicks = 0; FailDumps = @(); LostSideways = @(); Indicator = $true; HomeSeen = $true; DinoPage2 = 0 }
    }
    function Invoke-Adb([string]$Serial, [string[]]$Arguments, [int]$TimeoutSeconds = 0) {
        $line = $Arguments -join ' '
        if ($line -like '*KEYCODE_HOME*') { $script:Fake.Screen = 'home'; return }
        if ($line -notlike '*input swipe*') { return }
        if ($Arguments[3] -eq $Arguments[5]) {   # up: x stays
            $script:Fake.Ups++
            if ($script:Fake.Ups -gt $script:Fake.LostSwipes) { $script:Fake.Screen = 'drawer' }
        } else {   # sideways: towards the left edge is the next page; the swipes numbered in LostSideways move nothing
            $step = if ([int]$Arguments[5] -lt [int]$Arguments[3]) { $script:Fake.Lefts++; 1 } else { $script:Fake.Rights++; -1 }
            if ($script:Fake.LostSideways -notcontains ($script:Fake.Lefts + $script:Fake.Rights)) { $script:Fake.Page = [Math]::Max(1, [Math]::Min($script:Fake.Pages, $script:Fake.Page + $step)) }
        }
    }
    function Get-PhoneDumpXml([string]$Phone, [switch]$Quick) {
        $script:Fake.Dumps++
        if ($Quick) { $script:Fake.Quicks++ }
        if ($script:Fake.FailDumps -contains $script:Fake.Dumps) { throw 'UIDUMP-UNAVAILABLE: fake' }
        if ($script:Fake.Screen -eq 'other') { return '<hierarchy><node text="" resource-id="com.android.systemui:id/clock" package="com.android.systemui" content-desc="10:00" clickable="false" checked="false" bounds="[0,0][100,50]" /></hierarchy>' }
        if ($script:Fake.Screen -eq 'home') {
            if (-not $script:Fake.HomeSeen) { return '<hierarchy></hierarchy>' }
            return '<hierarchy>' + (New-LauncherNodeXml 'hotseat_container' '' '' '[0,1976][1080,2400]') + '</hierarchy>'
        }
        $nodes = @(1..12 | ForEach-Object { New-LauncherNodeXml 'icon' "App $_" '' '[41,200][290,486]' })
        if ($script:Fake.Page -eq $script:Fake.DinoPage) { $nodes += New-LauncherNodeXml 'icon' 'Dino' '' '[788,517][1037,803]' }
        if ($script:Fake.Page -eq $script:Fake.DinoPage2) { $nodes += New-LauncherNodeXml 'icon' 'Dino' '' '[41,517][290,803]' }   # the store app: the same label
        if ($script:Fake.Indicator) { $nodes += New-DrawerDotsXml $script:Fake.Page $script:Fake.Pages }
        return '<hierarchy>' + ($nodes -join '') + '</hierarchy>'
    }
    $script:DrawerPollSeconds = 1
    $size = [pscustomobject]@{ Width = 1080; Height = 2400 }
    function Invoke-FakeDrawer([scriptblock]$Run) { try { & $Run | Out-Null; return 'ok' } catch { return $_.Exception.Message } }

    Reset-FakeDrawer 7 7 1
    Assert-Equal 'themed drawer: a lost first swipe is sent again from Home' 'ok' (Invoke-FakeDrawer { Get-DrawerReady $size })
    Assert-Equal 'themed drawer: two swipes for the second round' 2 $script:Fake.Ups
    Reset-FakeDrawer 7 7 99
    $message = Invoke-FakeDrawer { Get-DrawerReady $size }
    Assert-Equal 'themed drawer: never opening names the step, the swipes and the screen' $true ($message -like "step 'the app drawer is open'*4 rounds, 4 swipes sent*hotseat_container*")
    Reset-FakeDrawer 7 7; $script:Fake.HomeSeen = $false
    $message = Invoke-FakeDrawer { Get-DrawerReady $size }
    Assert-Equal 'themed drawer: no swipe without the home screen' $true ($script:Fake.Ups -eq 0 -and $message -like "*4 rounds, 0 swipes sent*nothing readable*")
    Reset-FakeDrawer 7 7; $script:Fake.FailDumps = @(1)
    Assert-Equal 'themed drawer: a failed dump is a poll without an answer' 'ok' (Invoke-FakeDrawer { Get-DrawerReady $size })
    Assert-Equal 'themed drawer: and costs no swipe' 1 $script:Fake.Ups

    Reset-FakeDrawer 9 9; $script:Fake.Screen = 'drawer'
    Assert-Equal 'themed pages: the indicator allows Dino on page 9' 'ok' (Invoke-FakeDrawer { if ((Find-DinoOnDrawer $size).Label -ne 'Dino') { throw 'no label' } })
    Assert-Equal 'themed pages: 8 sideways swipes to page 9' 8 $script:Fake.Lefts
    Reset-FakeDrawer 7 0; $script:Fake.Screen = 'drawer'
    $message = Invoke-FakeDrawer { Find-DinoOnDrawer $size }
    Assert-Equal 'themed pages: it stops at the last page of the indicator' $true ($script:Fake.Lefts -eq 6 -and $message -like "step 'find Dino in the drawer'*after 6 swipes sent (the drawer has 7 pages)*")
    Reset-FakeDrawer 20 0; $script:Fake.Screen = 'drawer'; $script:Fake.Indicator = $false
    $message = Invoke-FakeDrawer { Find-DinoOnDrawer $size }
    Assert-Equal 'themed pages: an unreadable indicator gives 10 pages: back 10, then forward up to the cap' $true ($script:Fake.Rights -eq 10 -and $script:Fake.Lefts -eq 13 -and $message -like '*after 23 swipes sent (the drawer has 10 pages)*')
    # With no page ever named, the page the drawer opened on is unknown: Dino on page 2 of a drawer opened on page 5, or after a lost swipe, is still reached (Slice 750 part B).
    Reset-FakeDrawer 7 2; $script:Fake.Screen = 'drawer'; $script:Fake.Indicator = $false; $script:Fake.Page = 5
    Assert-Equal 'themed pages: no indicator, opened on a later page: Dino on an earlier one is found by paging back' 'ok' (Invoke-FakeDrawer { if ((Find-DinoOnDrawer $size).Label -ne 'Dino') { throw 'no label' } })
    Reset-FakeDrawer 7 7; $script:Fake.Screen = 'drawer'; $script:Fake.Indicator = $false; $script:Fake.Page = 4; $script:Fake.LostSideways = @(2)
    Assert-Equal 'themed pages: no indicator, opened on page 4, one swipe lost: the last page is still reached' 'ok' (Invoke-FakeDrawer { if ((Find-DinoOnDrawer $size).Label -ne 'Dino') { throw 'no label' } })
    Reset-FakeDrawer 7 2; $script:Fake.Screen = 'drawer'; $script:Fake.FailDumps = @(2)
    Assert-Equal 'themed pages: a page whose dump failed is read again' 'ok' (Invoke-FakeDrawer { if ((Find-DinoOnDrawer $size).Label -ne 'Dino') { throw 'no label' } })
    Assert-Equal 'themed pages: not swiped past' 1 $script:Fake.Lefts
    $findDino = { if ((Find-DinoOnDrawer $size).Label -ne 'Dino') { throw 'no label' } }
    Reset-FakeDrawer 7 7; $script:Fake.Screen = 'drawer'; $script:Fake.LostSideways = @(3)
    Assert-Equal 'themed pages: a lost sideways swipe still reaches the last page' 'ok' (Invoke-FakeDrawer $findDino)
    Assert-Equal 'themed pages: the lost swipe is sent again' 7 $script:Fake.Lefts
    Reset-FakeDrawer 7 2; $script:Fake.Screen = 'drawer'; $script:Fake.Page = 5
    Assert-Equal 'themed pages: a drawer opened on a later page finds Dino on an earlier one' 'ok' (Invoke-FakeDrawer $findDino)
    Assert-Equal 'themed pages: by paging back' '3,0' "$($script:Fake.Rights),$($script:Fake.Lefts)"
    Reset-FakeDrawer 7 0; $script:Fake.Screen = 'drawer'; $script:Fake.Page = 7; $script:Fake.LostSideways = @(2)
    $message = Invoke-FakeDrawer { Find-DinoOnDrawer $size }
    Assert-Equal 'themed pages: from the last page it goes back to page 1, then to the end' '7,6' "$($script:Fake.Rights),$($script:Fake.Lefts)"
    Assert-Equal 'themed pages: and then says Dino is not there, counting swipes' $true ($message -like "step 'find Dino in the drawer'*after 13 swipes sent (the drawer has 7 pages)*" -and $message -notlike '*sideways*')
    Reset-FakeDrawer 7 7; $script:Fake.Screen = 'drawer'; $script:Fake.LostSideways = @(1..50)
    $message = Invoke-FakeDrawer { Find-DinoOnDrawer $size }
    Assert-Equal 'themed pages: a launcher that loses every swipe ends at the cap' $true ($script:Fake.Lefts -eq 17 -and $message -like '*after 17 swipes sent (the drawer has 7 pages)*')

    # Both apps carry the label "Dino": one icon each is wanted, found on any page, each with the screenshot of its own page (Slice 750 part B).
    $script:Shots = @()
    function Save-ScreenShot([string]$OutDir, [string]$Name = 'themed-icon-s21.png') { $script:Shots += $Name; return "$OutDir/$Name" }
    Reset-FakeDrawer 7 2; $script:Fake.Screen = 'drawer'; $script:Fake.DinoPage2 = 5
    $labels = @(Find-DinoOnDrawer $size 2 'out')
    Assert-Equal 'themed pages: two installed Dino apps are both found, on pages 2 and 5' 2 $labels.Count
    Assert-Equal 'themed pages: each label carries the screenshot of its own page' 'out/themed-icon-s21-1.png,out/themed-icon-s21-2.png' (($labels | ForEach-Object { $_.Shot }) -join ',')
    Reset-FakeDrawer 7 2; $script:Fake.Screen = 'drawer'; $script:Fake.DinoPage2 = 5; $script:Fake.LostSideways = @(2)
    Assert-Equal 'themed pages: a lost swipe does not make a page count twice' 2 @(Find-DinoOnDrawer $size 2 'out').Count
    Reset-FakeDrawer 7 2; $script:Fake.Screen = 'drawer'
    $labels = @(Find-DinoOnDrawer $size 2 'out')
    Assert-Equal 'themed pages: one icon for two installed apps is returned as found at the last page, for the caller to fail' 1 $labels.Count
    Reset-FakeDrawer 7 1; $script:Fake.Screen = 'drawer'
    Assert-Equal 'themed pages: with one app installed the first page with Dino ends the search' 0 ((@(Find-DinoOnDrawer $size) | Out-Null) + $script:Fake.Lefts)
    Remove-Item Function:\Save-ScreenShot

    # A dump that does not show the drawer (another window, a bare status bar) is not a read page: it is read again (Slice 750 part B).
    Reset-FakeDrawer 7 1; $script:Fake.Screen = 'other'
    $message = Invoke-FakeDrawer { Find-DinoOnDrawer $size }
    Assert-Equal 'themed pages: a screen that is not the drawer is never taken for a page' $true ($message -like "*the drawer could not be read for * s after 0 swipes sent*" -and $script:Fake.Lefts -eq 0)
    Reset-FakeDrawer 7 7; $script:Fake.Screen = 'drawer'
    $nodes = @(1..2 | ForEach-Object { New-LauncherNodeXml 'icon' "App $_" '' '[41,200][290,486]' }) + (New-DrawerDotsXml 7 7)
    Assert-Equal 'themed pages: a sparse last page still counts through its page indicator' 7 (Get-DrawerPage @(Read-UiNodes ('<hierarchy>' + ($nodes -join '') + '</hierarchy>'))).Current

    # Polls are quick dumps, the last round uses the full chain; a progress line comes at most every 15 s.
    Reset-FakeDrawer 7 7; $script:Fake.Screen = 'home'
    $null = Invoke-FakeDrawer { Get-DrawerReady $size }
    Assert-Equal 'themed drawer: the polls are quick dumps' $true ($script:Fake.Quicks -gt 0 -and $script:Fake.Quicks -eq $script:Fake.Dumps)
    Reset-FakeDrawer 7 7; $script:Fake.HomeSeen = $false
    $null = Invoke-FakeDrawer { Get-DrawerReady $size }
    Assert-Equal 'themed drawer: the last round uses the full dump chain' $true ($script:Fake.Quicks -gt 0 -and $script:Fake.Quicks -lt $script:Fake.Dumps)
    $script:NextProgress = [datetime]::MinValue
    $first = @(Write-StepProgress 'a step' 6>&1 | ForEach-Object { "$_" })
    $second = @(Write-StepProgress 'a step' 6>&1 | ForEach-Object { "$_" })
    Assert-Equal 'themed: a progress line is printed, then none until 15 s have passed' '1,0' "$($first.Count),$($second.Count)"
    $script:NextProgress = (Get-Date).AddSeconds(-1)
    Assert-Equal 'themed: and again once they have' 1 @(Write-StepProgress 'a step' 6>&1).Count
    $script:NextProgress = [datetime]::MinValue
    Reset-FakeDrawer 7 0; $script:Fake.Screen = 'other'
    $out = @(& { try { Wait-ForNode 'a node that never comes' { param($n) $null } 1 } catch { $null } } 6>&1 | ForEach-Object { "$_" })
    Assert-Equal 'themed: a wait prints its progress line' $true (@($out | Where-Object { $_ -like '*themed-icon: a node that never comes*' }).Count -ge 1)
}

# Slice 777 part B: the wait for the app's line after a phone restart. The first read right after the restart can hang, and that must not fail the check. Its own scope, so no fake leaks.
& {
    . (Join-Path $PSScriptRoot 'checks\_trial-reminder.ps1')
    $Phone = 'fake'
    $bootLine = '1.0 1 1 I RTST-TEST: [TrialReminder] plan Set why=New'
    $script:Boot = @{}
    function Start-Sleep { }
    function Assert-WithinBudget([string]$What) { if (Test-PastDeadline (Get-ActiveDeadline) (Get-Date)) { throw (New-BudgetExceededMessage $What) } }
    # Plays $script:Boot.Answers one by one, then repeats the last: hang, offline, nothing, or a log line.
    function Invoke-Adb([string]$Serial, [string[]]$Arguments, [int]$TimeoutSeconds = 0) {
        $answer = $script:Boot.Answers[[math]::Min($script:Boot.Reads, $script:Boot.Answers.Count - 1)]
        $script:Boot.Reads++; $script:Boot.Timeouts += $TimeoutSeconds
        $global:LASTEXITCODE = 0
        if ($answer -eq 'hang') { throw "Phone not responding over adb: 'adb logcat' did not finish in $TimeoutSeconds s." }
        if ($answer -eq 'offline') { $global:LASTEXITCODE = 1; return @('adb: device offline') }
        if ($answer -eq 'other') { throw 'another fault' }
        if ($answer -eq 'nothing') { return @() }
        return @($answer)
    }
    function Invoke-BootWait([string[]]$Answers, [int]$Seconds = 1) {
        $script:Boot = @{ Answers = $Answers; Reads = 0; Timeouts = @() }
        try { return (Wait-BootReminderLine '\[TrialReminder\] plan ' $Seconds 6>$null) } catch { return "threw: $($_.Exception.Message)" }
    }
    Assert-Equal 'boot line: a first read that hangs is tried again' $bootLine (Invoke-BootWait @('hang', $bootLine) 60)
    Assert-Equal 'boot line: one read gets a short time, not the whole wait' '10,10' ($script:Boot.Timeouts -join ',')
    Assert-Equal 'boot line: a phone that is still offline is tried again' $bootLine (Invoke-BootWait @('offline', $bootLine) 60)
    Assert-Equal 'boot line: a log that never answers is said to be unreadable' $true ((Invoke-BootWait @('hang')) -like "threw: The phone's log could not be read at all in 1 s*")
    Assert-Equal 'boot line: a read never asks for more time than the wait has left' 1 ($script:Boot.Timeouts | Measure-Object -Maximum).Maximum
    Assert-Equal 'boot line: a log that was read and holds no line gives nothing' $null (Invoke-BootWait @('hang', 'nothing'))
    Assert-Equal 'boot line: any other fault is not swallowed' 'threw: another fault' (Invoke-BootWait @('other'))
    $script:Boot = @{ Answers = @('hang'); Reads = 0; Timeouts = @() }
    Assert-Equal 'boot line: the text of a failure says the log could not be read' $true ((Format-ReminderLog) -like "the phone's log could not be read (*")
    $before = Get-ActiveDeadline
    try {
        Set-CheckDeadline (Get-Date).AddSeconds(-1)
        Assert-Equal 'boot line: the end of the budget is still a timeout' $true ((Invoke-BootWait @('hang') 60) -like 'threw: BUDGET: *')
    } finally { Set-CheckDeadline $before }
}

# Slice 777 part B: the wait for the first downloads, the log a check keeps, and the leftover driver. Its own scope, so no fake leaks.
& {
    . (Join-Path $PSScriptRoot 'checks\_lib.ps1')
    . (Join-Path $PSScriptRoot 'checks\_trial-reminder.ps1')
    $Phone = 'fake'; $package = 'fake.app'
    $script:Services = @{}
    function Start-Sleep { }
    function Assert-WithinBudget([string]$What) { }
    # Plays $script:Services.Answers one by one, then repeats the last: on, off, or failed.
    function Invoke-Adb([string]$Serial, [string[]]$Arguments, [int]$TimeoutSeconds = 0) {
        $script:Services.Calls += ($Arguments -join ' ')
        $answer = $script:Services.Answers[[math]::Min($script:Services.Reads, $script:Services.Answers.Count - 1)]
        $script:Services.Reads++
        $global:LASTEXITCODE = [int]($answer -eq 'failed')
        if ($answer -eq 'failed') { return @('adb: device offline') }
        if ($answer -eq 'on') { return @('ServiceRecord{1}', 'isForeground=true') }
        if ($answer -eq 'off') { return @('ACTIVITY MANAGER SERVICES', '(nothing)') }
        return @($answer)
    }
    function Invoke-ServiceWait([string[]]$Answers) {
        $script:Services = @{ Answers = $Answers; Reads = 0; Calls = @() }
        try { Wait-NoForegroundService; return $script:Services.Reads } catch { return "threw: $($_.Exception.Message)" }
    }
    Assert-Equal 'downloads: several clean reads in a row end the wait' $script:CleanReadsNeeded (Invoke-ServiceWait @('off'))
    Assert-Equal 'downloads: more than one clean read is asked for' $true ($script:CleanReadsNeeded -ge 3)
    Assert-Equal 'downloads: a service that comes back starts the count again' ($script:CleanReadsNeeded + 3) (Invoke-ServiceWait @('off', 'off', 'on', 'off'))
    Assert-Equal 'downloads: a read that failed is not a clean one' ($script:CleanReadsNeeded + 2) (Invoke-ServiceWait @('off', 'failed', 'off'))
    $script:DownloadSeconds = 1
    Assert-Equal 'downloads: a service that never stops fails the wait' $true ((Invoke-ServiceWait @('on')) -like "threw: The app's foreground service*")

    $script:Services = @{ Answers = @('  77 dev.mobile.maestro'); Reads = 0; Calls = @() }
    Clear-LeftoverDriver 6>$null
    Assert-Equal 'leftover driver: a running Maestro driver is stopped' 'shell am force-stop dev.mobile.maestro' ($script:Services.Calls | Select-Object -Last 1)
    $script:Services = @{ Answers = @('  77 com.example.other'); Reads = 0; Calls = @() }
    Clear-LeftoverDriver 6>$null
    Assert-Equal 'leftover driver: nothing else is stopped' 1 $script:Services.Calls.Count

    # A program that writes one line and then stays, as a log reader does.
    $keep = Join-Path ([IO.Path]::GetTempPath()) "phone-lib-log-$PID"
    try {
        $log = Start-SetPhaseLog (Get-Process -Id $PID).Path '-NoProfile -Command "[Console]::Out.WriteLine(''set phase''); [Console]::Out.Flush(); [Threading.Thread]::Sleep(60000)"'
        $until = (Get-Date).AddSeconds(4)
        while ((Get-Date) -lt $until) { [Threading.Thread]::Sleep(200) }
        $said = "$(Save-SetPhaseLog $log 'a check' $keep 6>&1)"
        $files = @(Get-ChildItem $keep -File -ErrorAction SilentlyContinue)
        Assert-Equal 'set-phase log: the file path is said' $true ($said -like '*log of this check: *fake.app-a_check-log*')
        Assert-Equal 'set-phase log: what was read is kept' 'set phase' "$(if ($files) { [IO.File]::ReadAllText($files[0].FullName).Trim() })"
        Assert-Equal 'set-phase log: the reader is ended' $true $log.Process.WaitForExit(5000)
    } finally { if (Test-Path $keep) { Remove-Item $keep -Recurse -Force } }
    Assert-Equal 'set-phase log: a reader that cannot start never fails the check' $true ("$(Start-SetPhaseLog 'no-such-program-777' '' 6>&1)" -like '*WARNING: the log of this check could not be started*')
    Assert-Equal 'set-phase log: with no reader there is nothing to save' '' "$(Save-SetPhaseLog $null 'x' $keep 6>&1)"
    $trialCheck = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'checks\trial-reminder-reboot-trial.ps1'))
    Assert-Equal 'set-phase log: nothing on the phone runs between the set line and the restart' $true ($trialCheck -match '(?s)\$beforeMs = Get-ReminderAtMs \$set\.Line\s+Restart-PhoneAndWait')
    foreach ($name in 'trial-reminder', 'trial-reminder-reboot', 'trial-reminder-reboot-trial', 'trial-reminder-tap-closed') {
        $text = [IO.File]::ReadAllText((Join-Path $PSScriptRoot "checks\$name.ps1"))
        Assert-Equal "set-phase log: $name saves it before the clean-up" $true ($text -match "finally \{ Save-SetPhaseLog \`$setLog '$name'; Clear-Reminder")
    }
    $tapped = '  100.000  1 1 I RTST-TEST: [TrialReminder] count shown', '  100.500  1 1 I RTST-TEST: [TrialReminder] shown while closed', '  101.000  1 1 I RTST-TEST: [TrialReminder] count opened'
    $again = '  102.000  1 1 I RTST-TEST: [TrialReminder] plan ShowLate why=Late at='
    Assert-Equal 'tap log: lines of earlier checks are left out' 2 @(Get-LinesSince $tapped 100500).Count
    Assert-Equal 'tap log: shown and opened once each is no fault' '' (Get-TapLogFault (Get-LinesSince $tapped 100000))
    Assert-Equal 'tap log: a second post is a fault' $true ((Get-TapLogFault ($tapped + $again)) -like 'the app posted the notice again:*')
    Assert-Equal 'tap log: a notice never counted as shown is a fault' "'count shown' is in the log 0 times, expected 1" (Get-TapLogFault (Get-LinesSince $tapped 100500))
    Assert-Equal 'tap log: a tap counted twice is a fault' "'count opened' is in the log 2 times, expected 1" (Get-TapLogFault ($tapped + $tapped[2]))
    Assert-Equal 'tap log: a later start that counts nothing is no fault' '' (Get-TapLogFault @() 0)
    Assert-Equal 'tap log: a later start that counts the notice again is a fault' "'count shown' is in the log 1 times, expected 0" (Get-TapLogFault $tapped 0)
}

if ($failed) { Write-Host "$failed phone-lib checks failed (PowerShell $($PSVersionTable.PSVersion))."; exit 1 }
Write-Host "All phone-lib checks pass (PowerShell $($PSVersionTable.PSVersion))."
exit 0
