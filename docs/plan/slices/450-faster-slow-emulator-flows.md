# Slice 450 — Faster slow emulator flows (re-plan of Slice 301 item 3)
**Product:** Shared
**Touches:** `.maestro/dino/**`, `tools/emulator/**`

*Built (wave 2026-12-06), merged as PR #1604 (0c30d62b4; [skip ci] batch merge, not live until a release without the marker).*

*Plan-cleanup check 2026-12-05 (night run): keep open, not started. All three items are own work; no outside wait. Checked on origin/main: `PHASES` is still printed in `tools/emulator/run-flows.ps1:449` and `speed.ps1:250`; no commit in `tools/emulator` or `.maestro/dino` shortens waits, so item 2 still picks from a fresh run. Slice is Shared and Dino-relevant (RTST maintenance mode does not park it).*

*Planned 2026-11-25 (plan-cleanup of that day; moved out of Slice 301; not built).*

*Plan-cleanup check 2026-11-28: keep open, not started; all three items are own work and nothing waits on an outside event. Checked on origin/main: `PHASES` is still printed by `tools/emulator/run-flows.ps1` and `speed.ps1`. The Android `dino/read-back-reread-background` flow was deleted (`.maestro/README.md` line 36, Slice 278 part B), so item 2's named example no longer exists; only the iOS simulator variants (`ios-read-back-reread-background`, `ios-read-audio`) remain, and the emulator runner does not run them. Item 2 therefore picks the largest Wait phases from item 1's fresh run, not from that flow.*

Why: Slice 301 item 3 asked to shorten the waits the `PHASES` lines name, but 3 of its 5 flows were deleted by Slice 278, so the premise is wrong.

Run 2026-12-06 (AVD RTST_Test, headless, key 457d8a575ea2, built in `s450-flows`): first PHASES (flow total, wait): premade-audio-past-roar 68.0 s / 44.1 s, premade-audio-starter 44.4 s / 26.0 s, premade-audio-three-clips 63.4 s / 40.3 s, premade-audio-plays 50.2 s / 33.3 s, spkfirst-play 47.7 s / 21.7 s, shelf-audio-on-start FAIL 100 s (missing `[AudioPack] shelf audio fa: finished`; not changed by this slice, cause not yet known). Each of past-roar, starter, plays and book-text-and-sound-in-step ended with an optional `extendedWaitUntil` on `PremadeAudioNeverShown`, an element that never appears, so it always waited its full timeout (15 s); the "Pause" wait is also met by the device voice, so it did not prove a clip. Replaced it in all four with a positive wait (up to 120 s) for `ReadingAudioStatus` to be notVisible, the same proof `ios-read-audio.yaml` uses (the sound pill shows only while the piece has no clip); the `# expect-log:` markers stay. Re-run after the change: past-roar 43.5 s (wait 25.3 s), starter 30.3 s (wait 15.4 s), plays 31.8 s (wait 17.4 s), book-text-and-sound-in-step 49.7 s (wait 33.3 s), all PASS (one run each; the first 3 s cut had measured 32.5 / 27.3 / 34.9 s but proved nothing about the clip). `premade-audio-three-clips` (40.3 s wait) and `spkfirst-play` (21.7 s wait) were measured and left (not examined further). Medium review pass: each of the four now first gives the pill an optional 3 s to be drawn (so the notVisible wait is not vacuous), and past-roar keeps a 15 s dwell after the pill goes, because only a log line (`(sentence 16)`, piece 19) proves the read is past the roar. Re-run: past-roar 49.8 s (wait 30.4 s), then 39.8 s and 39.6 s on two repeats; starter 29.7 s (wait 14.5 s); plays 35.4 s (wait 19.5 s); book-text-and-sound-in-step 51.9 s (wait 34.7 s); all PASS.

Work:
- [x] 1. Run the emulator runner and read a fresh `PHASES` summary for the flows that exist on origin/main.
- [x] 2. Pick the largest Wait phases (previously `read-back-reread-background`'s single `repeat` action, 82 s) and shorten each without losing the check.
- [x] 3. Re-run those flows and compare phase times.

*Changed while building:* the first cut (optional 15 s wait shortened to 3 s) was replaced by a positive wait on `ReadingAudioStatus` notVisible, preceded by an optional 3 s visible wait; `book-text-and-sound-in-step` got the same change; past-roar keeps a 15 s dwell for the `(sentence 16)` log.

#### From review
review read: reviews/s450-flows-high.md findings 5/5 "The preceding `Pause|توقف` wait is also satisfied by the device voice"
review read: reviews/s450-flows-medium.md findings 5/5 "`notVisible` passes at once if the pill has not been drawn yet, so the wait can be vacuous."
review read: reviews/s450-flows-check.md findings 0/0 "Fix 3 (vacuous notVisible): confirmed in all four flows"
- High pass applied: findings 1, 2, 3 and 5 (positive wait, updated comments, same fix in book-text-and-sound-in-step, record of the unexamined flows); the rest is below.
- Medium pass applied: findings 1 (past-roar 15 s dwell), 2 (stale header) and 3 (optional visible wait first); the rest is below.
- Check pass (`reviews/s450-flows-check.md`): no findings.
- Skipped #4 (`reviews/s450-flows-medium.md`): "`.maestro/dino/book-text-and-sound-in-step.yaml:68, nit. The flow's purpose is text and sound staying in step after an update; the wait proves only that some clip plays, and the 15 s dwell for later pieces is gone." - the flow's purpose is the sound starting in step with the text only as far as its existing expect-log lines prove; this slice did not change its meaning.
- Skipped #5 (`reviews/s450-flows-medium.md`): "docs/plan/slices/450-faster-slow-emulator-flows.md:15, nit. The speed-up is recorded from one run per flow and items 1-3 are all ticked; most of the saving is the removed 15 s dead wait; `premade-audio-three-clips` (40.3 s wait) and `spkfirst-play` were left unexamined ("not examined further")." - the slice record already states one run per flow and names the two unexamined flows; an unexamined flow is a note, not a defect.
- Skipped #4 (`reviews/s450-flows-high.md`): "The run record notes `shelf-audio-on-start` FAILS (100 s, missing `[AudioPack] shelf audio fa: finished`) and calls it "a separate problem, likely the live pack download"." - a live pack download issue outside this slice; its cause is not known, so it is a finding for a new plan line, not guessed here.

#### Outstanding work
- `shelf-audio-on-start` failed once in the 2026-12-06 run (100 s, missing `[AudioPack] shelf audio fa: finished`); the cause is not known. It needs its own plan line (not written here; `plan.md` is not edited in slice mode). `premade-audio-three-clips` (40.3 s wait) and `spkfirst-play` (21.7 s wait) were measured but not examined.

#### Not yet verified
- [session] The next full emulator run of the four changed flows (premade-audio-past-roar, -starter, -plays, book-text-and-sound-in-step) on a build with the pack installed.
