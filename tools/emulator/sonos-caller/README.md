# Sonos caller (test app)

Stands in for the Sonos app on an emulator (Slice 766 item 4). Its package, `com.sonos.dinotest`, starts with `com.sonos.`, so Dino takes it for a Sonos app.
It starts Dino's link for a result and writes to logcat what comes back: the result code, and the name and length of each extra, never a value.
It is in no solution file and in no shipped package. Never install it on a real phone. Hold the emulator's lease while you use it.

Run from the repo root, in Git Bash. `<serial>` is the emulator, for example `emulator-5554`; the Debug Dino (`uk.sirous.dinoreader.dbg`) is installed on it.

Build:

```
dotnet build tools/emulator/sonos-caller/SonosCaller.csproj -c Debug --disable-build-servers
```

Install:

```
adb -s <serial> install -r tools/emulator/sonos-caller/bin/Debug/net11.0-android/com.sonos.dinotest-Signed.apk
```

Run (the code is made up, so nothing real is linked):

```
adb -s <serial> logcat -c
adb -s <serial> shell am start -S -n com.sonos.dinotest/.CallerActivity --es link "dinoreader://sonos-link?code=00000000000000000000000000000000"
```

Dino's Link screen opens. Arm the test hand-back (no Worker, no store), then press Connect and pass the grown-up gate:

```
adb -s <serial> shell am broadcast -a uk.sirous.dino-test.TEST_HOOK --es cmd sonos-hand-back
```

Read the outcome:

```
adb -s <serial> logcat -d | grep -E "SonosCaller|\[SonosLink\]"
```

Expected: Dino logs `[SonosLink] result returned`, this app is in front again, and it logs

```
result code=-1 extras=3
extra com.sonos.MusicServicesWizard.extras.callbackPath length=11
extra com.sonos.MusicServicesWizard.extras.code length=32
extra com.sonos.MusicServicesWizard.extras.state length=40
```

in any order of the extras. One Back on the Link screen instead, before Connect, logs `[SonosLink] result cancelled` in Dino and `result code=0 extras=0` here, and this app is in front again (Slice 823).

Run the check twice: with Dino closed, and with Dino already open from the launcher. The Link screen must show at once both times. To close Dino before the "closed" run: `adb -s <serial> shell am force-stop uk.sirous.dinoreader.dbg` (the package `--es package` names, if you passed one), then check with `adb -s <serial> shell pidof uk.sirous.dinoreader.dbg` that it prints nothing.

`--es package <name>` starts another Dino package than the Debug one. Remove the app afterwards:

```
adb -s <serial> uninstall com.sonos.dinotest
```
