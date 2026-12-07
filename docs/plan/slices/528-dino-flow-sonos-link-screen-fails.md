### Slice 528 — Dino: `sonos-link-screen` never shows the Sonos link title
**Product:** Dino

*In progress (wave 2026-12-07), draft PR.*

**Touches:** `.maestro/dino/sonos-link-screen.yaml`, `src/Dino/DinoReader.App/SonosLinkPage.xaml`, `src/Dino/DinoReader.App/SonosLinkPage.xaml.cs`, `src/Dino/DinoReader.App/Platforms/Android/MainActivity.cs`, `src/Dino/DinoReader.App/Platforms/Android/AndroidManifest.xml`, `src/Dino/DinoReader.App/App.xaml.cs`, `src/Dino/DinoReader.App/Platforms/iOS/Info.plist`, `src/Dino/DinoReader.App/MauiProgram.cs`

**Why.** Check: `sonos-link-screen` (Slice 438 B6). Expected: the deep link `dinoreader://sonos-link?code=...` opens the Link screen (`SonosLinkTitle`, log `[SonosLink]`). Seen twice at the same step (run4.log, run10.log; run9.log TIMEOUT): `Assert that id: SonosLinkTitle is visible` FAILED. Also covers unverified.md "The S21 opens the link from the Sonos page and hands back".

**Evidence.** Device: Samsung S21 R3CR30FQT0V over USB (Android, dev package uk.sirous.dinoreader.dbg), Debug build key 15e0d30ae967 built from origin/main a7974fe4a, run by `tools/phone/run-flows.ps1 -App dino` on 2026-12-06/07 (night devsweep-2141). Logs: D:\ReadTheStupidText-worktrees\reviews\devsweep-2141\run<N>.log (named below); Maestro logs and debug output: D:\ReadTheStupidText-worktrees\.tools\maestro-out\phone\phone-<flow>.log and debug-<flow>\.

**Work.**
1. Read debug-sonos-link-screen\ at the failing step (grown-up gate? first run?).
2. Fix the app or the flow.

**Done when.** The named flow passes on the S21 with the Debug build (same command), and, where the fix touches shared code, the other flows named in its header still pass.
