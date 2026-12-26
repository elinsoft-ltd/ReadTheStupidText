### Slice 713 — The VM, emulator, phone and recording locks ask the PC lock first
**Product:** Shared

*Plan cleanup check 2026-12-23: keep open, not started (items 0-5 open; no `PcLock` or `pc-lock` code under `tools/` or `.claude/` on `origin/main`). Start condition met: ClaudeSkills Slice 572 part D is built and merged (PR 933 of ashkansirous/ClaudeSkills, 2026-12-23) and `~/.claude/skills/pc-lock/` is on this PC.*

*Plan cleanup check 2026-12-25: keep open. Item 0 is built (`test-map-copy.test.mjs` passes, and the copy on `origin/main` reads the PC lock); items 1-5 are open: `tools/pc-lock-check.ps1` and its test are not on `origin/main`, and no lock script under `tools/` calls `pc-lock.mjs`. No record shows item 0's live check (a test run that prints it waits while the lock is `locked`); see it during item 5.*

*In progress (claimed).*

**Untried:** none

**Touches:** `tools/desktop-vm/_common.ps1` (under 20 lines), `tools/lease-common.ps1` (under 20 lines), `tools/emulator/common.ps1` (under 20 lines), `tools/emulator/activity.ps1` (over 20 lines), `tools/recording-lock.ps1` (under 20 lines), `tools/pc-lock-check.ps1` (new) (over 20 lines), `tools/test-pc-lock-check.ps1` (new) (over 20 lines), `tools/test-recording-lock.ps1` (under 20 lines), `tools/emulator/test-activity.ps1` (under 20 lines), `.github/workflows/tools-selftests.yml` (under 20 lines), `.github/scripts/test-map-selftests.test.mjs` (under 20 lines), `.claude/test-map.json` (under 20 lines), `tools/emulator/start-warm.ps1` (under 20 lines), `tools/test-test-targets.ps1` (under 20 lines), `.github/scripts/test-map.mjs` (under 20 lines)

**Migrations:** none

*2026-12-26, before the review: `.github/scripts/test-map.mjs` is copied from the owner's original again (byte copy, as item 0 says). The original changed since (its Slice 604: fewer test files at once, lower priority), so `test-map-copy.test.mjs` failed here and on `origin/main`.*

*2026-12-26, at the claim: `.github/scripts/test-map.mjs` left the Touches line (item 0 is merged, PR 2431); the recording-lock and activity self-tests (item 3 changes what they assert), the self-test workflow, and the test that checks its map were added.*

*2026-12-25: the wait on ClaudeSkills Slice 572 part D (it built `pc-lock.mjs`, which this slice calls) is over, merged as PR 933 of ashkansirous/ClaudeSkills, 2026-12-23. The old start-condition line was removed: the slice picker could not parse it.*

**Why.** Owner, 2026-12-23: a step that needs the whole PC (a timing measurement, a screen recording) takes a PC lock with three states: free, pending, locked. While it is pending or locked, other work goes on, but "running tests on machine, or VM or android emulator should not be accuired anymore"; a session that already holds one finishes and releases, and cannot take it again until the lock is free. The lock binds every session on the PC, not only the night (owner, same day: "agree with all 4"). The lock itself is ClaudeSkills Slice 572; this slice makes this repo's own locks ask it.

Today the nearest thing is `Enter-QuietMachine` (`tools/emulator/activity.ps1`) and the recording lock: they wait for the registered activities of this repo, and the recording lock also for busy MSBuild, emulator (qemu) and node processes of any origin (`Get-BusyForeignProcess`, `tools/recording-lock.ps1`; corrected 2026-12-23), but neither can hold off a test run of another repo or of a session that does not use these scripts. `tools/test-recording-lock.ps1` asserts that foreign-process wait, so a change to it under item 3 changes that test too.

**Decisions**

- One helper, `tools/pc-lock-check.ps1`, asks `pc-lock.mjs status` (the installed copy under `~/.claude/skills/pc-lock/`). A missing script, as in CI or a cloud session, means no lock and never blocks (decided by the planning session).
- Asked at four points: `Enter-VmLock`, `Request-Lease` (phone and emulator leases), `Lock-Emulator`, and `Start-Activity`. The holder of the PC lock itself passes each of them.
- A holder that is already inside finishes; only a new request waits. The wait prints who holds the PC lock and the latest time it ends, then goes on by itself.
- `Enter-QuietMachine` and the recording lock take the PC lock through the same helper instead of their own wait, so a recording or a timing step is one lock on the whole PC. The lock's limits apply: 30 minutes pending, 60 minutes locked.
- (Item 3, settled at the build, 2026-12-26) `pc-lock.mjs` sees only the host test run as heavy work, not this repo's VM runs, emulator flows or builds. So `Enter-QuietMachine` and `Enter-RecordingLock` take the PC lock first, which replaces their own hold-off of new work, and then, under it, still wait with the existing deadline for work that was already running (registered activities of other processes; for a recording also busy MSBuild, qemu and node). With no lock script the quiet mutex keeps two recordings apart and holds new activities off as before. Both `Exit-` functions release both locks, also after a failure.
- The heavy activity kinds are `vm-*` and `flows-*`, listed once in `$script:PcLockHeavyKinds` (`tools/emulator/activity.ps1`). Builds do not ask the PC lock; the quiet mutex still holds them.
- A process that holds a VM lock, a lease or a live activity is marked as inside (`RTST_PC_LOCK_INSIDE`, inherited by its children) and is not made to wait at its next lock. `Lock-Emulator` is not asked when the emulator already runs, so stopping one never waits. `start-warm.ps1 -Instance any` asks before it takes the mutex under which an instance is picked, and not again while it holds it.
- The admin-only copy of `_common.ps1` that the elevated VM refresh runs has no `pc-lock-check.ps1` beside it and does not ask: an elevated run must not start a script a normal session can edit.
- Self-tests (`test-*.ps1`) never ask the PC lock of the machine they run on (`RTST_PC_LOCK_OFF`, set by the helper when a test loads it).

**Work items**

- [x] **0.** *(copied 2026-12-24 from ClaudeSkills c4a33c8, which also brings its Slice 582: a test group GitHub runs waits for the push instead of running on the PC)* Copy ClaudeSkills' `skills/test-map/test-map.mjs` over `.github/scripts/test-map.mjs` again, the way `.github/CLAUDE.md` says (a byte copy, no script): `cp ~/.claude/skills/test-map/test-map.mjs .github/scripts/test-map.mjs` in the worktree, so local test runs here wait while the PC lock is pending or locked. Verify: `node --test .github/scripts/test-map-copy.test.mjs` passes, and a test run (`node .github/scripts/test-map.mjs run`) started while `node ~/.claude/skills/pc-lock/pc-lock.mjs status` shows `locked` prints that it waits.
- [x] **1.** `tools/pc-lock-check.ps1`: `Wait-PcLockFree` (returns at once when the lock is free, held by this session, or the script is missing; else waits and prints the holder and the latest end time) and `Request-PcLock` / `Release-PcLock` for a step that needs the whole PC.
- [x] **2.** `Enter-VmLock`, `Request-Lease` and `Lock-Emulator` call `Wait-PcLockFree` before they take their own lock; a caller that already holds it is not asked again.
- [x] **3.** `Start-Activity` calls it for the heavy kinds (builds on the VM, flows, emulator and phone runs); `Enter-QuietMachine` and `Enter-RecordingLock` take and release the PC lock, and their own wait for other activities goes.
- [x] **4.** `tools/test-pc-lock-check.ps1` with a fake `pc-lock.mjs`: free passes; pending and locked for someone else wait; the holder passes; a missing script passes; a lease held before pending is kept until released and refused on the next request.
- [ ] **5.** Verified live (PC lock): with the lock taken by one session, a second session's VM run and emulator lease wait and then run when it is freed; the times are written here.

**Verification.** `tools/test-pc-lock-check.ps1` and `tools/test-recording-lock.ps1` green; item 5 on this PC.

**For CLAUDE.md** (`tools/CLAUDE.md`)

- Every VM lock, phone or emulator lease, `Lock-Emulator` and heavy activity asks the PC lock first through `tools/pc-lock-check.ps1`; a new lock or heavy step calls `Wait-PcLockFree` before it takes its own mutex or lock file, never while holding one. A step that needs the whole PC uses `Enter-QuietMachine` or `Enter-RecordingLock`.
- A new activity kind that runs the VM, an emulator or a phone is named `vm-*` or `flows-*`, or is added to `$script:PcLockHeavyKinds` in `tools/emulator/activity.ps1`.

#### From review

- Skipped #2 (`reviews/s713-high.md`): "small tools/lease-common.ps1:127: the PC-lock wait has no deadline, so the callers' own time limits do not bound it." - small, listed and not fixed in this PR: the slice's Decision says the wait prints the holder and goes on by itself (`Start-Activity` does keep its deadline).
- Skipped #3 (`reviews/s713-high.md`): "marker is checked only for a live PID, so it can outlive the lease it stood for." - small, listed and not fixed in this PR: only the owner's interactive terminal reaches it, agent tool calls start new processes.
- Skipped #4 (`reviews/s713-high.md`): "small tools/emulator/activity.ps1:144: the PC lock is taken before the wait for work already running, so that wait counts against the 60-minute locked limit." - small, listed and not fixed in this PR: the order and the limits are the slice's own Decisions, and it needs a near-hour overlap.
- Skipped #5 (`reviews/s713-high.md`): "small tools/pc-lock-check.ps1:78: any lock of the same session passes, including a `tools: ` one taken by a sibling process." - small, listed and not fixed in this PR: work item 1 says "held by this session" passes, and leases were not held for a recording before this change.
- Skipped #6 (`reviews/s713-high.md`): "small tools/pc-lock-check.ps1:120: a same-session lock that is not yet `locked`, or belongs to another agent's step, yields a no-op handle." - small, listed and not fixed in this PR: it needs two agents of one session both wanting the whole PC.
- Skipped #7 (`reviews/s713-high.md`): "small tools/pc-lock-check.ps1:13: after a self-test runs in-process in a terminal, processes started from that terminal skip the PC lock silently." - small, listed and not fixed in this PR: the owner's terminal only.
- Skipped #8 (`reviews/s713-high.md`): "small tools/emulator/common.ps1:75: `stop.ps1` waits for the PC lock when adb shows no emulator." - small, listed and not fixed in this PR: uncommon, and it goes on once the lock is free.
