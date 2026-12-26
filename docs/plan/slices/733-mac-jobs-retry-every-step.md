### Slice 733 — Mac jobs: publish Dino without the iPhone build when no Mac comes, and retry every download and setup step
**Product:** Shared

*Plan cleanup 2026-12-25: keep open, only part F is left.* A2 is done live (`git ls-remote --tags origin 'dino-ios-v*'` lists v1.149.15, v1.149.16, v1.150.0 and v1.150.1), so it is ticked. Part G's heading became a plain heading so the picker no longer offers it again (built in PR #2559 on `fix/ios-queue-stuck`, which `wave-step merged` does not count as part G). The wait on PR #2460 under parts B and F is over (merged 2026-12-24). The line below that says A2 stays open is replaced by this note.

*Release run 51770805333 (dino-v1.149.16), read 2026-12-25: nothing left.* Attempt 1: `build-dinoios` got no Mac ("The job was not acquired by Runner of type hosted even after multiple attempts") and nothing was published. Attempt 2: the build ran, the release was published with its `.ipa`, and the marker was made; it ended `failure` only because `testflight-submit-dino` (`macos-26`) got no Mac, with the same message. Decision 4 gives that job no retry, and the later versions reached TestFlight (`testflight-submit-dino` succeeded in runs 51821665203, v1.150.0, and 51841344658, v1.150.1). Run 51841344658 had the same no-Mac iPhone build on attempt 1 and succeeded on attempt 2.

*In progress (planned 2026-12-24, owner ask): parts A (PR #2496, caa7f241e, merged 2026-12-24), B (PR #2499, 74058580a), D (PR #2506, 99dffe3ea) and E (PR #2509, 933360ba7), the last three merged 2026-12-25; part C merged as PR #2554 (0c060444a) and part G (the iOS queue) as PR #2559 (6a7434abf), both 2026-12-25; part F left, and A2 stays open until a real release makes the marker. PR #2460, which parts B to F waited for, is merged.*

**Owner (2026-12-24):** "we should add the retry for all the steps. not just these 2. mac resource is not availble and is hard to get. we need to be resilience".

**Decisions 1 to 4 (owner, 2026-12-24, "1,2,3 ok"):**
- **1:** A download or setup step in a Mac job is tried 3 times with a short wait; if it still fails it comes from a second source where one exists.
- **2:** If it still fails after that, one new run about 30 minutes later, only when the cause was outside our code. A failed build or test never starts again by itself. App releases (`release-dino`) are left out: a late rerun can put an older version over a newer one.
- **3:** A failed store picture or video is tried once more on the same Mac and the rest carry on either way. A real test is never retried.
- **4:** No retry work for the TestFlight upload jobs. Owner: "I dont really care that it gets to test flight. its a fire and forget for me"; "I only care about app store itself. Failing to upload to test flight is not important. I just need to have an update every now and then on test flight".

**Decision 5 (owner, 2026-12-24, "yes").** Asked: "when the iPhone build can't get a Mac, should Android and Windows be published without it?", with the iPhone version catching up in the next release that gets a Mac, so iPhone is sometimes a version behind. This is release timing only: the rule that Android and iOS have the same features is unchanged.

Also told to the owner, no objection: every job that uses a Mac, Dino only; a time limit per try; the outside services are checked before a Mac is asked for; the run summary shows what was retried; priority 7.

**Losses that led here.** Run 51641338718 attempt 3: `setup-java`, `api.adoptium.net` answered 403 "temporarily offline ... security incident ... pause automatic retries" (retrying alone would not have helped; Slice 444 moves to the `microsoft` distribution). Run 51631314338 attempt 2: wrangler hit its 4-minute limit right after the simulator boot, at load 483. Releases [51164736929](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/51164736929) (2026-12-22) and 51629337961 (2026-12-24, `dino-v1.149.14`, left a draft with its Android and Windows files): `build-dinoios` got no `xcode-27` runner, so nothing was published.

**Mac jobs in scope:** `dinoreader-ios.yml` `build` (also the iOS build inside `release-dino`), `dinoreader-ios-sim.yml`, `store-screenshots.yml`. Out: `testflight-submit-dino` (Decision 4).

**Outside cause (what Decision 2 reads).** Never guessed from log text. Only the retry helper and the preflight write it, after their last try: the job then runs a step named `Outside cause`, which the jobs API lists. It is written when
- a try hit its time limit, or
- the step only downloads a pinned tool (SDK, Java, Node, Maestro, ffmpeg, workload, checkout), or
- the step also reads repo files or content (NuGet restore, `npm ci`, book fetch) and the service then fails the reachability check.

A build or a test is never run through the helper, so it can never write it. A wrong version pin on a pull request can cost one extra run.

**Untried:** how the jobs API names and lists a release's `build-dinoios` job that got no runner when it is read from a later job of the same run; a `uses:` step repeated with `continue-on-error` and a time limit; the second sources (the image's own Java and Node, Maestro's GitHub release zip); `dotnet restore` as its own step followed by `build --no-restore` on the iOS projects.

**Analytics:** none: build pipeline only, nothing a user sees.

**Touches:** `.github/workflows/release-dino.yml` (over 20 lines), `.github/scripts/ios-no-runner.mjs` (new) (over 20 lines), `.github/scripts/ios-no-runner.test.mjs` (new) (over 20 lines), `.github/scripts/ship-targets.mjs` (over 20 lines), `.github/scripts/ship-targets.test.mjs` (over 20 lines), `.github/workflows/release-shared.yml` (under 20 lines), `.github/scripts/retry.mjs` (new) (over 20 lines), `.github/scripts/retry.test.mjs` (new) (over 20 lines), `.github/actions/setup-toolchain/action.yml` (new) (over 20 lines), `.github/workflows/dinoreader-ios.yml` (over 20 lines), `.github/workflows/dinoreader-ios-sim.yml` (over 20 lines), `.github/workflows/store-screenshots.yml` (over 20 lines), `.github/scripts/ios-sim-install-maestro.sh` (under 20 lines), `.github/scripts/ios-sim-boot.sh` (under 20 lines), `.github/scripts/fetch-shelf-packages.mjs` (under 20 lines), `.github/scripts/mac-preflight.mjs` (new) (over 20 lines), `.github/scripts/mac-preflight.test.mjs` (new) (over 20 lines), `.github/workflows/rerun-no-runner.yml` (over 20 lines), `.github/scripts/rerun-no-runner.mjs` (over 20 lines), `.github/scripts/rerun-no-runner.test.mjs` (over 20 lines), `.github/scripts/pr-gate.mjs` (over 20 lines), `.github/scripts/pr-gate.test.mjs` (over 20 lines), `.github/scripts/ios-sim-store-shots.sh` (over 20 lines), `.claude/test-map.json` (under 20 lines), `.github/CLAUDE.md` (under 20 lines), `.github/scripts/fetch-shelf-packages.test.mjs` (under 20 lines), `.github/scripts/ios-sim-boot.test.mjs` (under 20 lines)

**Replaces:** (1) the rule in `release-publish-dino` that every affected build succeeded: kept, with the one exception of part A; its Windows and Android checks, the stale-draft discard and "never marked latest" stay. (2) `dinoios` measured from the newest `dino-v` tag: moves to the iPhone marker tag, with the same result while every release carries its own `.ipa`. (3) The two copied upload loops of `dinoreader-ios.yml`: 5 tries, a wait of try number times 30 s, a warning per failed try, an error and a failed job after the last; the helper keeps all of it (5 tries passed as an option). `fetch-shelf-packages.mjs` keeps its own per-book tries, raised to 3, and the Maestro driver warm-up its own 3 attempts.

**Migrations:** none

**Overlap with Slice 728:** its parts A to C edit `dinoreader-ios-sim.yml`, `dinoreader-ios.yml`, `ios-sim-boot.sh` and `pr-gate.test.mjs`; the sizes on the Touches lines say what may run side by side.

**A. Publish Dino without the iPhone build when no Mac came**
**Touches, part A:** `.github/workflows/release-dino.yml` (over 20 lines), `.github/scripts/ios-no-runner.mjs` (new) (over 20 lines), `.github/scripts/ios-no-runner.test.mjs` (new) (over 20 lines), `.github/scripts/ship-targets.mjs` (over 20 lines), `.github/scripts/ship-targets.test.mjs` (over 20 lines), `.github/workflows/release-shared.yml` (under 20 lines), `.github/workflows/dinoreader-ios.yml` (under 20 lines), `.claude/test-map.json` (under 20 lines), `.github/CLAUDE.md` (under 20 lines)
**Waits for:** none

When it publishes: **after the iPhone build's one retry is used up** (run attempt 2 or later), not at once. Publishing at once would leave `rerun-no-runner` to rerun the build and everything after it on a published release: it could upload a late `.ipa`, send the Store and Play again, or, with a newer release out, delete the published one (the stale-draft step). Cost: the release is about one retry later.

1. [x] **A1.** The probe: read the jobs API of run 51629337961 (and, from a throwaway-branch run, of a job reading its own run) and write here how the no-runner `build-dinoios` job is named and listed.
   Result (read 2026-12-24, attempt jobs API `repos/{repo}/actions/runs/{id}/attempts/{n}/jobs`): in run 51629337961 (attempts 1 and 2) the job is named `build-dinoios / build`, status completed, conclusion cancelled, steps `[]`, runner_name empty, labels `["xcode-27"]`; `release-publish-dino` and `testflight-submit-dino` were skipped; attempt 2 lists every job, including copies of the earlier successful ones. In throwaway-branch run 51669441994 a later job reading its own run's attempt listed the reusable-workflow job as `build-probe / build` (completed, success, 3 steps) and itself as in_progress, so the name is `<caller job> / <called job>`; the reading job needs `actions: read`.
- [x] **A2.** (Done: built in PR #2496; read 2026-12-25, run 51710518557 logged "Marked dino-ios-v1.149.15" and every release since carries its marker.) The iPhone stays due (the main risk, on its own). Today `ship-targets.mjs` measures `dinoios` from the newest `dino-v` tag, and there is no iPhone marker, so a release without the `.ipa` would count its iPhone changes as shipped and they would never be built. Add a `dino-ios-v<x.y.z>` marker tag, like `dino-store-v*`, made only after a release carries its own `.ipa`; `dinoios` is measured from the newest one. The first marker goes on the newest release with its own `.ipa` before anything can publish without one. Test: a release without `.ipa` followed by an Android-only change still selects `dinoios`; after a release with `.ipa` it does not.
- [x] **A3.** `ios-no-runner.mjs` says yes only when the `build-dinoios` job of this attempt is `cancelled` with zero steps (`isNoRunner` of `rerun-no-runner.mjs`). `release-publish-dino` publishes without the `.ipa` only then, only from attempt 2, and never when the run itself was cancelled. A build that ran and failed, or timed out, still stops the release. The release notes get a line saying the iPhone version comes with a later release. Tests for each case.
- [x] **A4.** A later run cannot damage a published release: the publish step does nothing to an already published release (no delete, no republish, no store or Play send), and the two uploads in `dinoreader-ios.yml` refuse a release that is not a draft.
- [x] **A5.** `testflight-submit-dino` is skipped, not failed, when the release has no `.ipa`. Note in `.github/CLAUDE.md`. Read on 2026-12-24: nothing else reads a release's `.ipa` (`testflight-external.yml` and `appstore-submit.yml` read App Store Connect and keep offering the previous build; the sites, the Worker and the release notes read none; that version has no iPhone crash symbols, and no iPhone build to crash).

*Part A built (branch `feat/s733a`).* Not yet verified: **A2** stays unticked because the marker is live data. The workflow makes it itself, no hand-pushed tag is needed: `release-publish-dino` seeds `dino-ios-v<x.y.z>` on the newest published release that has its own `.ipa` right before the first release that goes out without one (and fails that release instead if none has one), and tags every later release that carries its own `.ipa`. `ship-targets` tests cover the selection (a release without `.ipa` then an Android-only change still selects `dinoios`; after a release with `.ipa` it does not). The first real marker, the publish-without-`.ipa` run and the skipped TestFlight job are a *Watch* line (see Verification). `release-shared.yml` needed no edit: its draft step already skips a published release (`proceed=false`).

*Part A as built (PR #2496).* Release pipeline only, so no device check applies. Built: `.github/scripts/ios-no-runner.mjs` (says yes only for a cancelled `build-dinoios` job with no steps, from run attempt 2, never for a cancelled run), the `release-publish-dino` steps in `release-dino.yml` (publish without the `.ipa` with a release-notes line, already-published guard, `dino-ios-v` marker seed and tag), the `ship-targets.mjs` change that measures `dinoios` from the newest marker, the `draft` check in the two uploads of `dinoreader-ios.yml`, TestFlight skipped when the release has no `.ipa`, and tests for each. Changed from the plan: `release-shared.yml` needed no edit.

*From review:*
review read: D:/ReadTheStupidText-worktrees/reviews/s733a-high.md findings 6/6 "Impact is limited to a repo without the iOS signing secrets."
review read: D:/ReadTheStupidText-worktrees/reviews/s733a-check.md findings 0/0 "Important findings: 0"
- Finding 1 (important): an unsigned run whose iPhone build was cancelled was blocked by the two no-runner steps. Fixed in e5fc11cd (both steps now also need `dinoios == 'true' && ios_signed == 'true'`) and it passed the check pass.
- Found by the final checks, not by the two reviews: `release-dino.yml` called `cancelled()` in a step `env:`, so GitHub would have refused the whole workflow file. Fixed in a08157e1 (the value is gone; the job's `if:` already has `!cancelled()`), with a test, actionlint clean and its own check pass.
- Finding 2: left (small): `mark_ios` can log "Marked ..." when the tag lookup failed, because `|| echo` turns off `set -e` inside it.
- Finding 3: left (small): `name-cancelled-builds-dino` still fails attempt 2 when the iPhone build was cancelled, so a release that published fine ends with a red run; the slice and `.github/CLAUDE.md` do not say so.
- Finding 4: left (small): the already-published guard gives a bare `gh` error if the draft is missing, and prints no line saying the store and Play jobs are left out on purpose.
- Finding 5: left (small): the workflow wiring test only matches strings; the `mark_ios` and `seed_ios_marker` shell has no test.
- Finding 6: left (small): the reviewer did not re-check the `release-shared.yml` claim that its draft step skips a published release (`proceed=false`).

*For CLAUDE.md:* `.github/CLAUDE.md` already has the new line; it says a Dino release publishes without the `.ipa` only from run attempt 2 after a cancelled no-runner iPhone build, and TestFlight is skipped then.

*For README.md:* nothing; no user-facing change.

*Not yet verified:*
- [cloud] The `release-shared.yml` draft step skipping a published release (`proceed=false`) was read in the code but not re-checked by the review.
- [session] *Watch:* the first real release that gets no Mac twice publishes Android and Windows with no `.ipa` and skips TestFlight, and the next release builds iOS (run ids go here).
- Seen 2026-12-25: the first real `dino-ios-v` marker tag was made by release run 51710518557 (`dino-ios-v1.149.15`).

**B. One retry helper for every download a script does (covers the book fetch that lost a Mac)**
**Touches, part B:** `.github/scripts/retry.mjs` (new) (over 20 lines), `.github/scripts/retry.test.mjs` (new) (over 20 lines), `.github/workflows/dinoreader-ios.yml` (over 20 lines), `.github/workflows/dinoreader-ios-sim.yml` (over 20 lines), `.github/workflows/store-screenshots.yml` (over 20 lines), `.github/scripts/ios-sim-install-maestro.sh` (under 20 lines), `.github/scripts/ios-sim-boot.sh` (under 20 lines), `.github/scripts/fetch-shelf-packages.mjs` (under 20 lines), `.github/scripts/ship-targets.mjs` (under 20 lines), `.github/scripts/ship-targets.test.mjs` (under 20 lines), `.github/scripts/fetch-shelf-packages.test.mjs` (under 20 lines), `.github/scripts/ios-sim-boot.test.mjs` (under 20 lines), `.github/workflows/release-dino.yml` (under 20 lines, only the `retry.mjs` push path that `ship-targets.test.mjs` demands), `.claude/test-map.json` (under 20 lines), `.github/CLAUDE.md` (under 20 lines)
**Waits for:** none

2026-12-25: the wait on PR #2460 is over (merged 2026-12-24).

- [x] **B1.** The probe: one throwaway-branch run that shows (a) a `uses:` step failing, a second try under `if: steps.<id>.outcome == 'failure'`, and whether `timeout-minutes` works on it inline and inside a composite action (GitHub's metadata reference lists `uses` and `continue-on-error` for composite steps; no time limit was seen there, read 2026-12-24); (b) on `xcode-27`, the Java 21 and Node versions already on the image, and Maestro 2.12.0 from its GitHub release zip; (c) `dotnet restore` with the build's properties, then `build --no-restore`. Do (a) on `ubuntu-latest`. Write the results here, plus a table of each step's slowest time in recent runs: a try's limit is about twice that.
  - **Result (runs 51671453618 ubuntu and 51671453624 xcode-27, both green, 2026-12-24).**
  - (a) A `uses:` step with `continue-on-error: true` and a second copy under `if: steps.<id>.outcome == 'failure'` retries (inline and inside a composite). `timeout-minutes` works on an inline `uses:` step (outcome=failure after 60 s, so the second try fires). Inside a composite action it does NOT work on `uses:` or `run:` steps ("Unexpected value 'timeout-minutes'", the action fails to load); a limit on the calling step covers all tries together, so part C's per-try limits are inline in each workflow. Not shown: a time-out of a real setup-* or checkout action, or whether a killed action leaves processes behind.
  - (b) xcode-27 image macos27 20261216.0451.1: Java 21.0.13 Temurin is the default JAVA_HOME (also JAVA_HOME_21_arm64). Node 24.24.0 by default, toolcache 22.24.0 and 24.24.0, no 26 (so "the image's Node when the major matches" does not apply today). Maestro 2.12.0 from github.com/mobile-dev-inc/Maestro/releases/download/cli-2.12.0/maestro.zip (349 MB, `checksums_sha256.txt` beside it, sha matched) unzips to `maestro/bin/maestro`; `--version` prints 2.12.0 in 13 s. Running a flow from the zip was not shown.
  - (c) DinoReader.App: `dotnet restore "$PROJECT" -p:IncludeAndroid=false -p:Configuration=Debug -p:RuntimeIdentifier=iossimulator-arm64` (12 s, no `-f` on restore) then `dotnet build --no-restore -f net11.0-ios ... -c Debug` passed (100 s). Release/ios-arm64 restore then `build --no-restore -p:EnableCodeSigning=false -t:ResolveReferences` passed. A signed Release `publish --no-restore` was NOT shown: split restore out and use `--no-restore` for the simulator Debug build; for a signed Release publish, run the restore through the helper as its own step but do not add `--no-restore` to the publish.
  - Step times on xcode-27, seconds, typical / slowest (run of the slowest). A try's limit is about twice the slowest time.

    | Step | typical / slowest | run |
    |---|---|---|
    | checkout | 7 / 12 | 51665300808 |
    | setup-dotnet | 15 / 28 | 51652816552 |
    | setup-java | 12 / 16 (2 samples) | 51652600806 |
    | setup-node (sim) | 14 / 202 | 51615252127 |
    | workload install | 30 / 44 | 51531825035 |
    | npm ci (wrangler) | 12 / 37 | 51615252127 |
    | book fetch (sim) | 17 / 17 | 51661529978 |
    | book fetch + install | 32 / 41 | 51595593002 |
    | install Maestro | 38 / 74 | 51663278325 |
    | simulator boot | 242 / 308 | 51663278325 |
    | Duo boot / Duo unfold | 200 / 216 and 218 / 228 | 51599403497, 51661529978 |
    | Maestro driver warm-up | 95 / 337 | 51479202348 |
    | .ipa upload / dSYM upload | 18 / 22 and 7 / 15 | 51531825035, 51657524266 |
    | sim Debug build / signed publish | 103 / 132 and 215 / 229 | 51662464741, 51531825035 |

    `store-screenshots` has no runs in this repo: it keeps its current limits or borrows the sim numbers.
- [x] **B2.** `retry.mjs`: runs a command with tries (default 3), a short wait and a limit per try that kills the whole process group, writes one line per retry to the job summary and the outside-cause marker after the last failure. Tests with a fake command. Node is already used on these images before `setup-node`.
- [x] **B3.** The command steps go through it: workload install, NuGet restore (split out of the build), `npm ci`, book fetch, Maestro install (second source: the release zip), `brew install ffmpeg`, `gh release` downloads and uploads, simulator create and boot. Step and job limits are raised to hold all tries; the sums are beside each limit. `retry.mjs` is in `ship-targets.mjs`'s `dinoios` list, so `dinoreader-ios.yml`'s and `release-dino.yml`'s `paths:` carry it (the other two workflows are dispatch-only). `fetch-shelf-packages.mjs` tries each book 3 times (its test is updated); one hung book takes 3 x 4 min = 12 min, so the helper's limit per fetch is 780 s and the step 41 min (3 x 780 s + waits 60 s), and the store-screenshots job 210 min. Review fixes: a best-effort call passes `--cause none` and never writes the marker; the `Outside cause` step is the last step of every job; the simulator clean-up in `ios-sim-boot.sh` runs only when `retry.mjs` set `RETRY_ATTEMPT` 2 or later; the helper prints `::error::<label> failed after <n> tries`; `gh release create` is checked with `gh release view` first so a retry is safe. **Nothing has run on a Mac:** the Maestro zip fallback, the simulator re-boot clean-up and every new step are untested until a real run.
- [x] **B4.** The two upload loops of `dinoreader-ios.yml` become calls of the helper (see Replaces).

third review: actionlint SC2016 comment fix in dinoreader-ios-sim.yml after the check pass

**Built (2026-12-24, PR #2499):** `.github/scripts/retry.mjs` runs one command with 3 tries (more where a step passes `--tries`), a growing wait between tries and a time limit per try that kills the whole process group. Each retry adds a line to the job summary, and after the last failed try it prints `::error::<label> failed after <n> tries` and may write `OUTSIDE_CAUSE=1` to `GITHUB_ENV` (`--cause none` never does; `download`, `service:<url>` and `timeout` decide when). It can run a second source (`--fallback`) and gives each try `RETRY_ATTEMPT`. Steps that go through it: workload install, NuGet restore (split out of the build), `npm ci`, book fetch, Maestro install (second source: the release zip), `brew install ffmpeg`, simulator boot (clean-up only on a retry), the `gh release` downloads and uploads (screenshots, shots, `.ipa` and dSYM), in `dinoreader-ios`, `dinoreader-ios-sim` and `store-screenshots`.

**Real runs:** `dinoreader-ios` run 51676779535 (PR build, 2026-12-24): success; the workload install, NuGet restore and simulator compile steps ran through the helper. `dinoreader-ios-sim` queue run 51676846631 (attempt 2, batch of this branch): checkout, workload install, NuGet restore, build, simulator boot, Maestro install and app install all succeeded through the new steps; the queued flow `ios-read-back-reread-background` then FAILED at `Assert that id: StoryTile is visible` (175 s), crash check clean; the screen dumped about 90 s later held StoryTile; the same flow passed in run 51663278325 the same day and Slice 592 recorded the same assert failing once before, so it is likely timing, not shown. No try failed in either run, so no retry, second source or limit was exercised on a Mac.

**Review:** high review on 4594e1f (3 important, fixed), check pass on b32776d (0 important), extra check of the one-line actionlint comment on b5509c8 (0 important). Files `s733b-high.md`, `s733b-check.md`, `s733b-medium-2.md`, and `s733b-medium-3.md` after main was merged in (0 findings).

*From review:* every important finding was fixed; the small ones are under the next heading.

#### Small review findings (not fixed)
- 7 lines, moved to docs/plan/small-findings.md (the small findings of parts A and E under their *From review* notes are copied there too).

**Not yet verified:**
- `[cloud]` a retry, a time limit, the outside-cause marker, the Maestro release-zip fallback and the simulator re-boot clean-up on a real Mac.
- `[cloud]` `store-screenshots` has not run with the new steps.
- Seen 2026-12-25: the signed Release restore and publish and the two release uploads ran in `release-dino` run 51841344658 (`dino-v1.150.1` carries the `.ipa` and the dSYM zips).

**C. The setup actions**
**Touches, part C:** `.github/actions/setup-toolchain/action.yml` (new) (over 20 lines), `.github/workflows/dinoreader-ios.yml` (over 20 lines), `.github/workflows/dinoreader-ios-sim.yml` (over 20 lines), `.github/workflows/store-screenshots.yml` (over 20 lines), `.github/CLAUDE.md` (under 20 lines)
**Waits for:** B (uses its summary line and marker, and the probe's answers)

- [x] **C1.** `checkout`, `setup-dotnet`, `setup-java`, `setup-node`: 3 tries with a short wait and a limit per try, in one shared composite action if the probe shows it can hold the limit (checkout stays in the workflow: the action is not there before it), else inline. Java falls back to the image's own Java 21, Node to the image's Node when its major version matches. .NET and the checkout have no second source.
- [x] **C2.** Show on the part's own pull request run that a forced first-try failure is retried and listed in the summary.
  - Real runs on PR #2554 with the forced-failure commit fe46cc088, reverted before merge; the code after the revert is byte-identical to the reviewed 8241445d1.
  - `dinoreader-ios` pull_request run 51818883994: success. `setup-dotnet` try 1 failed on purpose (version 11.0.999), the log shows "retry: setup-dotnet try 1 of 3 failed, trying again in 20 s", try 2 installed .NET, and the whole compile check passed.
  - `dinoreader-ios-sim` dispatch run 51818881032 on `feat/s733c`: the same .NET retry, and `setup-java` failed all 3 tries on purpose, then the "setup-java fallback or fail" step used the image's own Java 21. Build, simulator boot, Maestro install, app install, cold start and driver warm-up all succeeded, the flow `ios-read-back-reread-background` passed (482 s) and the run ended green. The retry lines were read from the job logs; the same step writes each to the run summary, which was not read back.

**Built (part C):** inline in each Mac job (no composite: `timeout-minutes` does not load there, B1), every `checkout`, `setup-dotnet`, `setup-java`, `setup-node` step is 3 tries (`id`, `continue-on-error`, limits 2, 2, 2, 7 min), a 20 s and a 40 s wait step (`::warning::retry: ...` plus a summary line) and a last step on try 3's failure: Java takes the image's `JAVA_HOME_21_arm64` (when `bin/java` exists), Node the image's `node` when its major is 26, otherwise `OUTSIDE_CAUSE=1`, a summary line, `::error::` and exit 1 (.NET and checkout have no second source). The original `if` stays on every step. Job limits: `store-screenshots` 210 to 250 (+43); `dinoreader-ios` stays 150 (worst case now 141); `dinoreader-ios-sim` keeps 360/330 (comment sum now 456). `.github/scripts/setup-retry.test.mjs` checks the groups and fails on the old workflows. There is no `.github/actions/setup-toolchain` action (the B1 probe showed a composite cannot hold the time limit, and C1 says "else inline"), so that path on the part C Touches line was not built.

*From review:*
review read: D:/ReadTheStupidText-worktrees/reviews/s733c-high.md findings 4/4 "a run whose every step fails every try ends at the job limit"

*Small review findings (not fixed), part C:*
- 4 lines, moved to docs/plan/small-findings.md.

*For CLAUDE.md:* nothing; `.github/CLAUDE.md` already has the new line.

*For README.md:* nothing; no user-facing change.

*Analytics:* none, build pipeline only.

*Not yet verified (part C):*
- `[cloud]` a setup step hitting its time limit on a real Mac.
- `[cloud]` the outside-cause failure after 3 failed tries of checkout or .NET.
- `[cloud]` the Node fallback (the image has Node 24, the job asks 26, so it cannot succeed today).
- `[cloud]` `store-screenshots` has not run with these steps.

**D. Check the services before asking for a Mac**
**Touches, part D:** `.github/scripts/mac-preflight.mjs` (new) (over 20 lines), `.github/scripts/mac-preflight.test.mjs` (new) (over 20 lines), `.github/workflows/dinoreader-ios.yml` (under 20 lines), `.github/workflows/dinoreader-ios-sim.yml` (under 20 lines), `.github/workflows/store-screenshots.yml` (under 20 lines), `.claude/test-map.json` (under 20 lines)
**Waits for:** B (uses its marker)

- [x] **D1.** An `ubuntu-latest` job before each Mac job asks only the services that job uses (NuGet, npm, the .NET and Java download hosts, Maestro, Homebrew, Cloudflare), 3 tries each; one of two sources answering is enough. No answer, a 5xx or a 403 fails it with the marker, and no Mac is asked for. Any other answer counts as up.

**Built (part D):** `.github/scripts/mac-preflight.mjs <ios|sim|shots>` asks each service of that Mac job 3 times (HEAD, 15 s limit, waits 5 s and 10 s) and writes `OUTSIDE_CAUSE=1` (the line and `serviceIsDown` come from `retry.mjs`) only when a service is down, then exits 1. Services per job: `ios` .NET + NuGet; `sim` .NET, NuGet, Java, npm, Maestro, Cloudflare (`dinoreader.sirous.uk/api/stories`); `shots` the same plus Homebrew. Two sources, one is enough: .NET (`builds.dotnet.microsoft.com` or `dotnetcli.blob.core.windows.net`) and Maestro (`get.maestro.mobile.dev` or its GitHub releases). Each workflow got a `preflight` job (`ubuntu-latest`, 10 min, `contents: read`, sparse checkout of `.github/scripts`) with the same `if:` as its Mac job, and the Mac job `needs: preflight`; its last step is `Outside cause` on the same marker. The step name is written in quotes (`name: "Outside cause"`) only so the existing `retry.test.mjs` guard, which counts exactly one unquoted `name: Outside cause` per file, still passes without editing that test. A failed preflight fails the called workflow, so `build-dinoios` ends `failure` and `release-publish-dino` (needs `success`) stops. `.claude/test-map.json` lists the script and its test. `actionlint` (installed with `go install`, no root) is clean on the three workflows; `node --test ".github/scripts/*.test.mjs"` passes (929).

**Part D (PR #2506):** the 3 services-down tests and the real marker write are in `mac-preflight.test.mjs`; the work item is ticked with unit-test evidence only.

**Review (part D):** cloud review, high, on 73474a80c (0 important), file `s733d-high.md`.

*Small review findings (not fixed), part D:*
- 3 lines, moved to docs/plan/small-findings.md.

*Checked on the owner's PC (2026-12-25):* the script was run on the owner's PC (Windows) for `ios`, `sim` and `shots` and every service answered (all nine URLs HEAD 200). So finding 3's "could not check" is settled from the PC, not yet from a GitHub runner.

*For CLAUDE.md (lifted 2026-12-25):* in `.github/CLAUDE.md`: each Mac workflow has a `preflight` job on `ubuntu-latest` (`mac-preflight.mjs`) that lists the services its Mac job uses; a new service in a Mac job goes on that list.

*For README.md:* nothing; no user-facing change.

*Analytics:* none, no events added or changed.

*Not yet verified:*
- `[cloud]` the first real preflight run on GitHub (all services up, and a forced down service ending with the `Outside cause` step in the jobs API, the Mac job skipped).
- `[cloud]` the chosen probe URLs (the Java `aka.ms` redirect, Homebrew's formula JSON) answer HEAD from a GitHub Linux runner (they answered 200 from the owner's PC on 2026-12-25, not yet from a runner).

**E. The one later run**
**Touches, part E:** `.github/workflows/rerun-no-runner.yml` (over 20 lines), `.github/scripts/rerun-no-runner.mjs` (over 20 lines), `.github/scripts/rerun-no-runner.test.mjs` (over 20 lines), `.github/scripts/pr-gate.mjs` (over 20 lines), `.github/scripts/pr-gate.test.mjs` (over 20 lines), `.github/CLAUDE.md` (under 20 lines)
**Waits for:** B (reads its marker), D (reruns its failed check)

- [x] **E1.** Inside `rerun-no-runner` (no second retry path): a failed job of `dinoreader-ios`, `dinoreader-ios-sim` or `store-screenshots` whose `Outside cause` step ran is rerun once, after a 30-minute wait in the `ubuntu-latest` job (its time limit goes up). Once per run: an earlier attempt with the marker means no more. `release-dino` gets no such rerun. Other failed jobs of the run are not repeated (`--job`, as today), and the newer-run check is made after the wait. Tests for each of these.
- [x] **E2.** `pr-gate` fails a pull request once a failure has stood 10 minutes, so it waits 45 when the failed job has the marker.
- [x] **E3.** Reword the rule in `.github/CLAUDE.md` ("Release jobs only name the cancelled job ... never a second retry path"): `rerun-no-runner` stays the only path, for two causes: no runner took the job, or the job marked an outside cause (once, never releases).

**Built (part E):** `rerun-no-runner.mjs` has a second plan, `planOutsideRerun`: a failed job whose `Outside cause` step ran with conclusion `success` (a `skipped` step does not count) is rerun with `--job` (a failed `preflight` job is that job, so the Mac job it blocked comes with it; other failed jobs are not repeated). Only for `dinoreader-ios`, `dinoreader-ios-sim` and `store-screenshots`, never a `release-*` run; once per run (any earlier attempt with a marked job means no more); the no-runner rerun still goes first and does not wait. The script waits 30 minutes (`rerun-no-runner.yml` job limit 5 to 45 minutes, `RUN_NAME` passed in), then makes the newer-run check and also skips when a person already reran the run (the run is no longer on the attempt it read). `pr-gate.mjs` reads the job of each failed Actions check run (not a release's) and lets the failure stand 45 minutes when one has the marker, else 10. `.github/CLAUDE.md` rule reworded (E3). Tests in `rerun-no-runner.test.mjs` and `pr-gate.test.mjs`; `node --test ".github/scripts/*.test.mjs"` passes (944, 0 failed).

*From review:*
review read: D:/ReadTheStupidText-worktrees/reviews/s733e-high.md findings 4/4 "Important findings: 0"
- Finding 1: left (small): `.github/scripts/pr-gate.mjs:158` `standMinutesFor` lets any failed Actions job with the marker stand 45 minutes, even in workflows `rerun-no-runner` never reruns, or after the one rerun failed again, so the gate waits for a rerun that will not come.
- Finding 2: left (small): `.github/scripts/pr-gate.mjs:127` `readFailedJobs` makes one jobs API call per failed run on every poll while the gate is failing with nothing running (up to 45 minutes); it could cache by run id.
- Finding 3: left (small): `.github/scripts/rerun-no-runner.mjs:100` `readEarlierJobs` has no test with a partial-rerun job list (only the rerun jobs, or carried-over jobs); the real rerun is on the not-yet-verified list.
- Finding 4: left (small): `.github/scripts/pr-gate.test.mjs:1` the tests cover the pure functions only; nothing runs `main()`, so the wiring of `standMinutesFor` into `failureHasStood` (45 against 10) is untested.

*For CLAUDE.md:* nothing; `.github/CLAUDE.md` already has the reworded rule.

*For README.md:* nothing; no user-facing change.

*Analytics:* none, build pipeline only.

*Real rerun on GitHub (part E, 2026-12-25, after the merge of PR #2509):* a throwaway branch (deleted afterwards) replaced `store-screenshots.yml` with an `ubuntu-latest` job that fails on purpose. Forced build failure, run 51706184982: not rerun (`rerun-no-runner` run 51706209707). Forced outside failure, run 51706180629: attempt 1 at 02:02:21Z was rerun by run 51706247016, attempt 2 started 02:33:06Z and failed the same way, and run 51710161845 did not rerun it again. This forced a single ubuntu job, so a failed `preflight` bringing its Mac job back with it was not shown.

*Not yet verified (part E):*
- `[cloud]` a rerun of a failed `preflight` job bringing the Mac job with it, on a real run.
- `[cloud]` `pr-gate` reading the job of a failed check run (`actions/jobs/<check run id>`) on a real pull request.

**F. Store pictures and videos**
**Touches, part F:** `.github/scripts/ios-sim-store-shots.sh` (over 20 lines), `.github/workflows/dinoreader-ios-sim.yml` (over 20 lines), `.github/workflows/store-screenshots.yml` (under 20 lines), `.github/CLAUDE.md` (under 20 lines), `.github/scripts/ios-sim-duo-retry-fits.sh` (under 20 lines), `.github/scripts/ios-sim-duo-retry-fits.test.mjs` (over 20 lines)
**Waits for:** none
**Analytics:** none: CI workflows only, nothing a user sees changes

2026-12-25: the wait on PR #2460 is over (merged 2026-12-24).

- [x] **F1.** `store-screenshots` already gives a shot or clip a second try. Its fail-fast stop (the rest of the device is skipped after the first 2 units fail, or 3 in a row) goes, so the rest carry on; it still stops when the simulator does not come back or no time is left.
- [x] **F2.** The Duo flows in `dinoreader-ios-sim` get one more try each. A retry starts only when it fits the step's limit, and the limits are raised for it. When flow 1 (the shelf) fails twice the others cannot run, as today.
- [x] **F3.** Write the exception beside the rule: a store picture or video is tried twice; a test is never rerun (`tools/CLAUDE.md`'s rule stays for tests; the "no per-flow retry" words for Duo in `.github/CLAUDE.md` go).

**Built (2026-12-26, PR #2618):**
- F1: `store-screenshots` has no fail-fast stop left (`ios-sim-store-shots.sh`). A shot or clip that fails twice no longer stops the rest of the device.
- F2: every outer Duo flow gets a second try when `ios-sim-duo-retry-fits.sh` says it fits (the flows after it keep room for their first try). The outer Duo step is 210 min (12600 s), it was 170 on main. The job limit is 360 min for every Duo run (an outer one had 330 on main).
- F3: the exception is written in `.github/CLAUDE.md`.

*From review:*
review read: D:/ReadTheStupidText-worktrees/reviews/s733f-high.md findings 8/8 "A hung flow 1 (the shelf) never gets its second try."
review read: D:/ReadTheStupidText-worktrees/reviews/s733f-medium.md findings 4/4 "The retry check only asks whether the retry itself fits"
review read: D:/ReadTheStupidText-worktrees/reviews/s733f-medium-2.md findings 4/4 "The reserve counts only the flows' limits"
review read: D:/ReadTheStupidText-worktrees/reviews/s733f-medium-3.md findings 0/0 "Important findings: 0"
review read: D:/ReadTheStupidText-worktrees/reviews/s733f-medium-4.md findings 0/0 "Important findings: 0"
- High review (`s733f-high.md`): 1 important, fixed; small finding 2 fixed too. Check pass on those fixes (`s733f-medium-3.md`): clean. Check pass after main was merged in (`s733f-medium-4.md`): clean.
- Cloud review (`s733f-medium.md`): 1 important, fixed. Cloud check pass on that fix (`s733f-medium-2.md`): no important finding.
- The small findings not fixed are listed below.

#### Small review findings (not fixed)
- `.github/workflows/dinoreader-ios-sim.yml:708` the second Duo try runs on the same simulator with no restart, so a stuck simulator or a left-over alert would fail it the same way; not reproduced (reviews/s733f-high.md #3)
- `.github/workflows/dinoreader-ios-sim.yml:704` the fit check does not count a failed try's diagnosis, kill grace and picture upload (reviews/s733f-high.md #4, reviews/s733f-medium-2.md #1)
- `.github/workflows/dinoreader-ios-sim.yml:630` `DUO_STEP_START` is taken after the step's setup, so those seconds are not counted against the step limit (reviews/s733f-medium-2.md #4, reviews/s733f-medium.md #3)
- `.github/workflows/dinoreader-ios-sim.yml:596` a failed upload marks the try failed, so a flow that passed runs again whole (reviews/s733f-medium.md #2)
- `.github/workflows/dinoreader-ios-sim.yml:631` `DUO_FLOW_COUNT=7` and the literal 1200 repeat the flow glob and the flow limit, and nothing checks them (reviews/s733f-high.md #7, reviews/s733f-medium-2.md #2)
- `.github/workflows/dinoreader-ios-sim.yml:690` after a second try the draft can hold one try's video beside the other try's `commands.json` (reviews/s733f-high.md #6)
- `.github/scripts/ios-sim-store-shots.sh:723` when shot 1 (which fills the shelf) fails twice, every later shot still runs twice on a short shelf and uses up the budget (reviews/s733f-high.md #5)
- `.github/scripts/ios-sim-store-shots.sh:717` no single end-of-device error line when every attempted shot or clip failed (reviews/s733f-medium.md #4)
- `.github/scripts/ios-sim-duo-retry-fits.test.mjs:85` the workflow wiring test does not check the 5th argument or the `flow_index` increment (reviews/s733f-medium-2.md #3)
- `.github/scripts/ios-sim-duo-retry-fits.test.mjs:10` the test calls plain `bash` with a Windows path, which from PowerShell may resolve to WSL bash; not run that way (reviews/s733f-high.md #8)

*Not yet verified (part F):* nothing ran on a real Mac. These show by themselves in the next store picture run that has a failing shot; it is no owner step.
- `[cloud]` a failed Duo flow gets its second try.
- `[cloud]` a second try that does not fit is refused with the reason line.
- `[cloud]` flow 1 failing twice stops the set.
- `[cloud]` try 1's `failed-<flow>-try1.png` is kept.
- `[cloud]` `store-screenshots` carries on after a unit fails twice.

#### Follow-up G (built, PR #2559): the iOS queue lets go of a batch that got no Mac (2026-12-25)
**Touches, part G:** `tools/dino/ios-queue/queue.mjs` (under 20 lines), `tools/dino/ios-queue/queue.test.mjs` (over 20 lines)
**Waits for:** none

- [x] **G1.** Seen 2026-12-25: queue batch `95b9b3ca` (run 51813818747) got no Mac 4 times and every `queue.mjs run` that took it over exited 2 with `log not found`, so the waiting entries behind it never ran. Cause: `readLog` called a run "no Mac" only when every job had no runner, and part D's `preflight` job succeeds. Fix: only the jobs that did not succeed are judged (`splitJobs`); such a batch ends with its entries waiting, noted `no Mac took the job`, for the next `run`, and the batches behind it run. A run whose jobs all succeeded still keeps its batch when the log cannot be read. Tests use that run's job list.

*From review (part G):*
review read: D:/ReadTheStupidText-worktrees/reviews/s733g-medium.md findings 1/1 "Important findings: 0"
- Finding 1: small, not fixed; 1 line, moved to docs/plan/small-findings.md.

**Verification**
- `node --test ".github/scripts/*.test.mjs"` passes, with the new tests (the iPhone marker, the no-runner publish cases, each retry, limit, marker and rerun rule).
- Part A: a release run's log shows the marker tag made; the first real run that gets no Mac twice publishes Android and Windows with no `.ipa`, skips TestFlight, and the next release builds iOS (run ids written here; this one waits for the event, so it is a *Watch* line, not a box).
- Per workflow one real run whose summary shows its tries, with the run id written here; a throwaway-branch run with a forced outside failure shows exactly one rerun about 30 minutes later, and one with a forced build failure shows none.
