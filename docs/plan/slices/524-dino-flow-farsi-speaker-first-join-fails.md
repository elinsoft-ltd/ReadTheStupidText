### Slice 524 — Dino: flow `farsi-speaker-first-join` fails on the S21
**Product:** Dino

*In progress (wave 2026-12-07), draft PR.*

**Touches:** `.maestro/dino/farsi-speaker-first-join.yaml`, the Farsi reading page, `StoryVoicing`, `src/Dino/DinoReader.App/AudioPackStore.cs`, `src/Dino/DinoReader.App/Testing/DinoTestCommands*`

**Why.** Check: `farsi-speaker-first-join`. Steps: `run-flows.ps1 -App dino -Flow farsi-speaker-first-join -Install`. Expected: the Farsi page shows the speaker-first line and the read starts (`ReadingSurface`). Seen: run1.log, step `Assert that ".*پیم گفت: “.*" is visible` FAILED (the earlier stop on onboarding, listed in unverified.md, is gone: onboarding now passes); run10.log (rerun): `Assert that id: ReadingSurface is visible` FAILED, so the two runs failed at different steps (the book page is not reached or not stable).

**Evidence.** Device: Samsung S21 R3CR30FQT0V over USB (Android, dev package uk.sirous.dinoreader.dbg), Debug build key 15e0d30ae967 built from origin/main a7974fe4a, run by `tools/phone/run-flows.ps1 -App dino` on 2026-12-06/07 (night devsweep-2141). Logs: D:\ReadTheStupidText-worktrees\reviews\devsweep-2141\run<N>.log (named below); Maestro logs and debug output: D:\ReadTheStupidText-worktrees\.tools\maestro-out\phone\phone-<flow>.log and debug-<flow>\.

**Work.**
1. Run the flow once with `maestro` debug output, read the UI hierarchy in debug-farsi-speaker-first-join\ at the failing step.
2. Find whether the book never opens (fa pack, `lang=fa` first-run hook) or the line text changed; fix the app or the flow.

**Done when.** The named flow passes on the S21 with the Debug build (same command), and, where the fix touches shared code, the other flows named in its header still pass.

**Passes recorded by the same sweep (devsweep-2141, 2026-12-06/07).** Windows VM, `Invoke-DesktopTest.ps1 -App dino` (vm1.log): `dino-onboarding-keys`, `dino-onboarding`, `dino-launch`, `dino-open-book`, `dino-page-turn`, `dino-settings`, `dino-gate`, `dino-record`, `dino-window`, `dino-desktop-polish`, `dino-reorder` PASS (reorder inset 30 px, 0 layout-cycle lines). Ticked out of `unverified.md`: Slice 391 (`dino-reorder` not reached), Slice 382 (VM `dino-reorder`), Slice 362 (VM `dino-onboarding`, `dino-launch`). S21 flows that passed and stay listed where they have other open work: `premade-audio-past-roar`, `onboarding-skip`, `first-run`, `first-run-to-settings`, `premade-audio-plays`, `back-cover*`, `store-tags`, `grown-ups-button`, language flows. `farsi-speaker-first-join` still fails, so its line 32 stays.
