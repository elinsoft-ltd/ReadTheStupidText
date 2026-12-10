# Slice 595 — Feedback loop 2026-12-09-0923: repo tooling and test leftovers
**Product:** Shared

*Plan-cleanup check 2026-12-10 (origin/main 43f46991f): keep open. Not started (plan row `planned`, no PR). Items 3, 5, 6, 7, 8, 9, 12, 13, 14 and 16 read as still open on main (no `expect-crash`, no `background_failed`, `tests/CLAUDE.md` has no Shared.Tests-plus-Release-build rule, `activity.ps1` has no `[long]0`; Slice 480 claim PR #1759 is still OPEN). Item 11 and the Dino half of item 10 look built, see the notes on those lines.*

*Planned 2026-12-09 by the feedback loop of night 2026-12-09-0923 ([note](../notes/2026-12-09-0923-feedback-loop.md)). Each item names the session it came from and how to check it.*

**Touches:** `.github/workflows/tools-selftests.yml`, `tools/dino/` (Python accent tests), `.maestro/dino/lock.yaml`, `tools/emulator/` (`activity.ps1`, `speed.ps1`, `run-flows.ps1`, lint-flows), `tools/phone/` (lease), `tests/CLAUDE.md`, `docs/plan/unverified.md`, `docs/plan/slices/546-*.md`, `docs/plan/slices/461-*.md`, `docs/plan/slices/543-*.md`

## Items

- [x] 1. Moved: same work as Slice 576 item 12 (dedup 2026-12-09).
- [x] 2. Moved: same work as Slice 594 item 2 (dedup 2026-12-09).
- [ ] 3. Maestro `.maestro/dino/lock.yaml` flakes at an `extendedWaitUntil` step (seen on nights 2026-12-08-2040 and 2026-12-09-0923). Steady the wait. Check: three emulator runs pass.
- [x] 4. Moved: same work as Slice 594 item 1 (dedup 2026-12-09).
- [ ] 5. lint-flows does not fail an `expect-log` marker that is followed by a word character (the marker never matches); 62 markers are unchecked. Make lint fail on it and fix the hits. Check: lint run on `main` is clean.
- [ ] 6. Slice 480: an uncommitted fix (`[long]0` instead of an Int32 in `tools/emulator/activity.ps1`) lives only in worktree `s480-2` (draft #1759). Land it with Slice 480 or here. Check: the line on `main`.
- [ ] 7. The emulator harness cannot run a flow that crashes on purpose: `Find-AppCrashLines` (`tools/emulator/speed.ps1`, `run-flows.ps1`) kills `crash-report-reaches-stub` at its deliberate crash (Slice 554, failed twice). Add a per-flow `# expect-crash:` marker. Check: the flow passes on `main`.
- [ ] 8. Fast checks for a Dino or Shared change must include `Shared.Tests` and a Release Windows build: `AsyncGuardTests` and a CS0234 error broke CI after merges twice (Slices 470, 482). Write the rule in `tests/CLAUDE.md`. Check: the line on `main`.
- [ ] 9. Slice 444: the `test-store-screenshots` emulator step was never run ("no avd"). Add an `[agent]` line to `docs/plan/unverified.md` and run it on the emulator (AVD `RTST_Test`). Check: the step's output.
- [ ] 10. (2026-12-10 check: the Dino build line already carries `-p:ApplicationDisplayVersion=99.0.0`, `tools/phone/test-phone-leftovers.ps1:94-98`; only the lease restoring `stay_on_while_plugged_in` stays open.) Slice 522: the Release smoke build needs `-p:ApplicationDisplayVersion=99.0.0` (write it in the build line), and the phone lease does not restore `stay_on_while_plugged_in` after the run. Check: `adb shell settings get global stay_on_while_plugged_in` reads its old value after a lease ends.
- [x] 11. (2026-12-10 check: on main `upload.mjs:292` logs `PLAYLIST FAILED` and goes on with the next language, `apiErrorDetail` (`lib/youtube.mjs:292`) formats the error and `youtube.test.mjs` imports it; the builder confirms the two unit tests exist, else tick back.) Slice 543: an important review finding was skipped: a playlist-only failure aborts the later languages, and `UPDATE FAILED` prints `[object Object]`. Fix both. Check: a unit test for each.
- [ ] 12. Slice 461: the round 12-13 review findings (queued price refresh up to 120 s behind an exclusive read, `StorePriceCoordinator.cs:41`; a 120 s timeout during the store sign-in sheet shows offline and allows a second Restore, `StorePage.xaml.cs:1450`; static `OnboardingShelfHighlight.Ended` leak) have no recorded outcome. Read `reviews/s461-medium-13.md` against merge `ab702cfa9`; fix or record each.
- [ ] 13. Slice 554 follow-up: a dedicated `FallbackArea` reason (`background_failed`) for background failures, with the Worker's `FALLBACK_REASONS`, exists only in the finished slice's *Outstanding work*. Build it. Check: unit test plus Worker test.
- [ ] 14. Slice 562: no check forces the Supertonic neural read path in Dino; the changed reader code never ran on a device and the iOS edits were never compiled. Add a Debug hook or flow that forces it. Check: the flow passes on the emulator.
- [x] 15. Moved: same work as Slice 592 item 2 (dedup 2026-12-09).
- [ ] 16. `docs/plan/unverified.md` ~line 1000 (Slice 469 item 14) still says the Worker change is not deployed; the key is set and the Worker deployed 2026-12-09 22:50Z. Retag the line; the security review of Slices 439, 466 and 424 is still not run: run it (`security-review` agent).
