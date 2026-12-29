### Slice 760: Dino: leftovers from night 2026-12-26-1223

**Product:** Dino

*In progress (claimed).*

*Planned by the feedback loop, 2026-12-27. Entry and line numbers are in [the note](../notes/2026-12-26-1223-feedback-loop.md). Items marked (check first) come from the audit and were not re-read by the loop: confirm, then fix or tick with the reason.*

**Untried:** none

**Analytics:** none: fixes to checks, records, tooling notes and layout of existing screens; no new screen, button or choice

**Migrations:** none

**Touches:** `tools/**`, `docs/plan/**`, `.github/**`, `site/dino/index.html`, `src/Dino/DinoReader.App/**`, `src/Dino/DinoReader.Core/**` (item 16, small), `tests/Dino/DinoReader.Tests/**` (item 16, small), `.maestro/dino/**` (items 2, 3 and 16, small), `docs/analytics/**` (item 16, small), `worker/sonos-fault-usage.ts` (item 16, small), `worker/sonos-fault-usage.test.mjs` (item 16, small), `.claude/test-map.json` (small)

## Work

- [ ] 1. (check first) The iOS simulator step "Cold-start the app without Maestro" hit its 6-minute limit in three runs on different branches. Find the cause; the only record is one line in the Slice 741 file.
- [ ] 2. (check first) The "open book" test link reached the app 41 s late; only a retry was added. Find why.
- [ ] 3. (check first) iOS "Open in Dino?" sheet failed the Slice 757 and Slice 596 iPad checks: apply the iPhone Duo suppression to every simulator run.
- [ ] 4. (check first) The book page "Languages" heading differs from design board 5. The mock wins: build it as drawn.
- [ ] 5. (check first) The Slice 704a testing found three Windows large-text layout faults and one test-script fault. Confirm each is recorded, then fix.
- [ ] 6. `site/dino/index.html:161` says the Books tab is behind the grown-ups' gate (it is not), and lines 163, 169 and 173 say fifteen languages (there are 22). Correct all of them.
- [ ] 21. Two tests in `.github/scripts/ios-sim-duo-replace.test.mjs` fail on every Windows checkout (CRLF); noted only as a small finding in the Slice 750 file.
- [ ] 7. `src/Dino/DinoReader.App/CLAUDE.md` has no Android Debug build command (no `install-debug` or `BuildOnly` line, read 2026-12-27).
- [ ] 8. (check first) Editing `src/Dino/DinoReader.App/Testing/CLAUDE.md` changed the device build key, so a device run was refused as stale. Leave `.md` files out of the key.
- [ ] 9. Write in the emulator tool notes that `emu network speed` answers OK and does nothing; slowing the network needs `tc`.
- [ ] 10. (check first) GitHub checkout steps hung or hit job limits (28 min once; the 5-minute `scope` job; the 10-minute `shared-debug-hooks` job twice).
- [ ] 11. An Android emulator left running (6 GB) held night slots idle for hours, and a second time kept the Windows VM checks from running. Stop an emulator that no lease holds.
- [ ] 12. (check first) Device helpers ignored a refused lease: one cleared app data on the shared emulator, another sent input into another run. Make raw `adb` writes respect the lease.
- [ ] 13. A 14 s check waited about 2 h in the PC test queue although short runs should skip the line, and one run ended with no result. Find why, and do not queue again what GitHub already passed.
- [ ] 14. Night fact still unchecked: the animal sounds on Windows were claimed before the report was read and never checked on real Windows. Play one on the Windows build and record the result.
- [ ] 15. (check first) Read the Microsoft Store state in Partner Center (read only): a submit conflict and a 1.150.8 publish that the session said nothing had asked for (`release-dino.yml`'s `store-submit-dino` submits on release by the owner's rule, so that alone explains a publish).
- [ ] 22. Check whether the Play change for Slice 480 still waits for the owner to send it: the owner's last words the loop read (26th 23:00) were "no. instead, cancel...", while `plan.md` and the Slice 480 file say the owner sends it. Read the Play Console and the later session, then reword.
- [ ] 24. `release-dino` run 52134094237 ended in failure: the `testflight-submit-dino` job was cancelled because no hosted macOS runner took it. Confirm a later release sent the build to the testers.
- [ ] 23. Slice 596 and Slice 750 part D merged a minute apart without being tested together: run their checks on current `main`.
- [ ] 17. (check first) About 40 `ios-sim-shots` draft releases have piled up, some noted as empty or finished with: delete those and add the cleanup to the job.
- [ ] 18. (check first) The iOS queue runner has no remove command, so two entries were left "waiting", and one `run` call also started another branch's entry.
- [ ] 19. (check first) The `device-test-running-*` marker is empty and names no owner; a coordinator searched session logs to find who held it.
- [ ] 20. (check first) Ending the tour through the test hook (`Testing/TourHook.cs`) asks for no layout pass and leaves a narrow rail (a "Known" note in the Slice 757 file).
- [ ] 16. Sort the open lines of `docs/plan/small-findings.md` written since Slice 750's triage (the Slice 704, 633, 596, 741, 757, 752, 756, 751, 748, 747, 736, 480 and 749 sections) into this slice: fix, or drop with the reason, and remove the line.
