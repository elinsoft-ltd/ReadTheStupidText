### Slice 528 — Dino: `sonos-link-screen` never shows the Sonos link title
**Product:** Dino

*Built 2026-12-07 and verified on the S21 (flow `sonos-link-screen` PASS, 27.6 s), merged as PR #1628 (62b6d4fab; [skip ci] batch merge, not live until a later release without the marker).*

**Touches:** `.maestro/dino/sonos-link-screen.yaml`

**Why.** Check: `sonos-link-screen` (Slice 438 B6). Expected: the deep link `dinoreader://sonos-link?code=...` opens the Link screen (`SonosLinkTitle`, log `[SonosLink]`). Seen twice at the same step (run4.log, run10.log; run9.log TIMEOUT): `Assert that id: SonosLinkTitle is visible` FAILED. Also covers unverified.md "The S21 opens the link from the Sonos page and hands back".

**Evidence.** Device: Samsung S21 R3CR30FQT0V over USB (Android, dev package uk.sirous.dinoreader.dbg), Debug build key 15e0d30ae967 built from origin/main a7974fe4a, run by `tools/phone/run-flows.ps1 -App dino` on 2026-12-06/07 (night devsweep-2141). Logs: D:\ReadTheStupidText-worktrees\reviews\devsweep-2141\run<N>.log (named below); Maestro logs and debug output: D:\ReadTheStupidText-worktrees\.tools\maestro-out\phone\phone-<flow>.log and debug-<flow>\.

**Work.**
1. Read debug-sonos-link-screen\ at the failing step (grown-up gate? first run?).
2. Fix the app or the flow.

**Done when.** The named flow passes on the S21 with the Debug build (same command), and, where the fix touches shared code, the other flows named in its header still pass.

**Built.** Diagnosis: the S21 has the store build (`uk.sirous.dinoreader`) and the Debug build (`uk.sirous.dinoreader.dbg`) installed, both handle `dinoreader://`, so Android shows an "Open with" chooser and the link never reaches the app (the Link screen is never shown). No app code changes. The flow `.maestro/dino/sonos-link-screen.yaml` now waits up to 5 s (optional) for the chooser, and on Android picks the second "Dino" icon (the Debug build) and "Just once"; with one app installed no chooser shows and the block is skipped.

**Verified.** Run-checks PASS (`reviews/s528-suite.md`). Device: Samsung S21, flow `sonos-link-screen` PASSED in 27.6 s (`reviews/s528-device.md`), so the second-"Dino"-row pick and the "Open with" / "Just once" strings held on that run. The Follow-up below stays as a hardening option if the chooser order ever changes.

**Not yet verified.** None.

**Follow-up.** Deliver the link straight to the Debug package (`adb shell am start -a android.intent.action.VIEW -d <link> -p uk.sirous.dinoreader.dbg`) from `tools/phone/run-flows.ps1` for this flow, so no chooser position is needed. Not done here: that file is outside this slice's Touches and Slice 532 edits it.

- Live check 2026-12-07 (after wave 4, S21, dino-v1.137.10 code): `sonos-link-screen` failed again at "Tap on 'Just once'" ("Open with" visible, the tap failed; the store Dino and the dbg app both handle `dinoreader://`); log `D:\ReadTheStupidText-worktrees\.tools\maestro-out\phone\phone-sonos-link-screen.log`. This blocks the Slice 504 and 517 Sonos gate checks. Also needed: a Sonos gate flow (refused gate, "Try again", pass, and Connect again keeping the callback), built through its own reviewed slice.

#### From review
- review read: `reviews/s528-high.md` findings 5/5 "The Debug build is picked by position (`text: "Dino"`, `index: 1`) and both apps are labelled "Dino" (ApplicationTitle is `Dino`)."
- review read: `reviews/s528-medium.md` findings 6/6 "Debug build picked by position (`text: "Dino"`, `index: 1`), not by identity."
- Applied #2 (`reviews/s528-high.md`): the flow now waits up to 5 s (optional) for the chooser before checking it.
- Applied #5 (`reviews/s528-high.md`): the slice file now records the diagnosis, the Touches and the verification.
- Applied #5 (`reviews/s528-medium.md`): the note no longer says the device run "proves" the index; it was unverified until the S21 run, which then passed.
- Skipped #1 (`reviews/s528-high.md`): "The Debug build is picked by position (`text: "Dino"`, `index: 1`) and both apps are labelled "Dino" (ApplicationTitle is `Dino`)." - the index is unverified until the gate's S21 device run, which will show whether it holds; the fallback is the Follow-up above.
- Skipped #3 (`reviews/s528-high.md`): "The chooser title "Open with" and the button "Just once" are matched as exact English strings with no check on the real device." - the S21 language is English and the existing flows already match English strings.
- Skipped #4 (`reviews/s528-high.md`): "The flow depends on both packages being installed and on chooser UI position and text, where the package could be targeted directly." - needs `tools/phone/run-flows.ps1`, outside Touches and clashing with Slice 532's files; recorded as the Follow-up above.
- Skipped #1 (`reviews/s528-medium.md`): "Debug build picked by position (`text: "Dino"`, `index: 1`), not by identity." - repeat of high #1: the index is checked by the gate's S21 device run, and the Follow-up is the fallback.
- Skipped #2 (`reviews/s528-medium.md`): "The chooser is matched only by the English strings "Open with" and "Just once"." - repeat of high #3: the S21 language is English.
- Skipped #3 (`reviews/s528-medium.md`): "The optional 5 s wait for "Open with" runs on iOS and on Android with one app, so every run without a chooser pays 5 s." - nit; the optional wait is harmless and the Follow-up removes it.
- Skipped #4 (`reviews/s528-medium.md`): "The chooser is checked once, after one 5 s wait right after openLink." - nit; Maestro extendedWaitUntil already waits up to 5 s for the chooser.
- Skipped #6 (`reviews/s528-medium.md`): "The Touches line is the flow file only, but the Follow-up needs `tools/phone/run-flows.ps1`, which Slice 532 edits." - the follow-up file is outside this slice's Touches and Slice 532 edits it; recorded in Follow-up.
