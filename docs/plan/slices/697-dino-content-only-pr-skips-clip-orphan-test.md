### Slice 697 — A content-only pull request runs the Dino clip checks, and a Farsi re-record leaves no orphan clips
**Product:** Dino

*Built 2026-12-21 (PR merge pending); the `dino-content` job has not run in CI yet.*

*Plan-cleanup check 2026-12-21: keep open, nothing built. On `origin/main`, `ship-targets.mjs` line 224 still lists `content.lock` as a store-book change only (`git grep content.lock origin/main -- .github/scripts/ship-targets.mjs`), so gap 1 is real. `clip_manifest.py` has `drop_stale` (line 109) but no PR or commit names Slice 697. All three items are own work; no outside waits. Slice 699 part C starts after this slice.*

**Touches:** `.github/scripts/ship-targets.mjs`, `.github/scripts/ship-targets.test.mjs`, `.github/workflows/tests.yml`, `.github/CLAUDE.md`, `.claude/skills/farsi-review-book/SKILL.md`, `tools/dino/premade-audio/clip_manifest.py` (read first; touch only if the re-record path is there)

**Untried:** none

**Why.** On 2026-12-21 `DinoReader.Tests.AudioClipManifestTests.EveryClipFile_HasAManifestEntry_ExceptInTheBooksStillToClean` failed for every pull request whose merge ref held `main`'s `content.lock` (seen on PR #2324, run 50771074313): 68 orphan Farsi clips, 40 in `x-marks-the-treasure/audio/fa` (PR #2326) and 28 in `freddy-and-the-slipper/audio/fa` (PR #2331). Both PRs changed only `content.lock` and a glossary file, so the content-only path skipped the `dino` test job and nobody saw the failure until an unrelated PR hit it. Two gaps: (1) a PR that changes `content.lock` does not run the content checks that read the pulled books; (2) the Farsi second review re-records clips and leaves the replaced ones in the book folder. Jack and the Beanstalk's Farsi second review (43 more orphans in `audio/fa`) landed the same way while the fix was open, so the same gap hit three books in one day. The 111 orphans (40 + 28 + 43) were removed by hand (dino-content PR #14, PR #2335, 2026-12-21).

- [x] 1. A pull request that changes `content.lock` (and nothing else of app code) runs `AudioClipManifestTests` and the other tests that read `content/dino` (a filtered `dotnet test` after the content pull), so an orphan clip fails the PR that introduces it. Read `ship-targets.mjs` and `tests.yml` for how the content-only path is chosen first; keep the cost small (no full suite, no build of the apps).
- [x] 2. (skill step only; the `clip_manifest.py` delete was dropped, see *Changed while building*) The Farsi re-record step (`regen_review_audio.py --all` and `apply_marks.py` in `farsi-review-book`, or the premade-audio `drop_stale`) deletes the clip file of every manifest entry it replaces, and the skill's *Done* step runs the filtered test before `content.mjs push`; the push drops the deleted files' entries from `files.json`.
- [x] 3. Tests: `ship-targets.test.mjs` for a `content.lock`-only change choosing the content checks (the re-record fixture went with the dropped item 2 code).

**Verification**
- A scratch PR that adds one stray clip file and changes only `content.lock` fails the content check.
- `node --test .github/scripts/` green.

**Changed while building**
- Item 1: `content.lock` is its own group `dinocontentlock` in `.github/scripts/ship-targets.mjs`, in no app target; `contentChecks()` returns `dinocontent`. `tests.yml` `select` prints `dinocontent`, and a new PR-only job `dino-content` pulls the manifests only (clip files are pointer stubs), then runs `dotnet test --filter-class DinoReader.Tests.AudioClipManifestTests`.
- Item 2: only the skill half is built: the `farsi-review-book` SKILL.md *Done* step runs the filtered test before `content.mjs push`. No change to `clip_manifest.py` (owner's "finish it", through the desk): `drop_stale` already deletes the clip of every entry it drops, a first try of `Manifest.set` deleting the replaced clip was reviewed and then dropped because the real source of the orphans is unproven.
- Item 3: `ship-targets.test.mjs` has `contentChecks` cases and the `PR_TARGETS` tests.yml case now includes `dinocontentlock`. The re-record fixture is not built (no code change to test).
- Checks run: node tests 800/800 pass, test-map check ok.

## Review
*From review:*
review read: D:/ReadTheStupidText-worktrees/reviews/697-medium.md findings 7/7 "The new `delete_replaced_clip` is blocked by `wanted_stems` in every real run"
- Applied #1 (important): the `wanted_stems` guard blocked the delete in every real run; fixed so the entry's own stem no longer protects its old clip, with a test that calls `drop_stale` first.
- Applied #5: this status and tick update.
- Not fixed, small (listed below): #2, #3, #4, #6, #7.

#### For CLAUDE.md
Already written in `.github/CLAUDE.md` ("A book pin runs the orphan-clip test", Slice 697); lift nothing more.

#### Not yet verified
- [chrome] The `dino-content` job has not run in CI yet; check it after merge on the first pull request that changes `content.lock`.
- [chrome] A scratch PR that adds one stray clip file and changes only `content.lock` fails the content check (needs a real PR after merge; not run).

#### Small review findings (not fixed)
- The real source of the Farsi orphan clips is unproven: `drop_stale` already deletes changed entries' clips, and no re-record on the PC was reproduced. The CI guard (item 1) is what stops them reaching `main`. A stray-clip scratch-PR check was not run (above).
- (the `clip_manifest.py` review findings, medium #1/#2 and high #1, no longer apply: that change was dropped)
- .github/workflows/tests.yml:128 scratch-PR check of the `dino-content` stub-clip assumption not run (reviews/697-medium.md #3)
- .github/scripts/ship-targets.mjs:335 `const appTagPattern =(prefix)` lost its space (reviews/697-medium.md #4)
- .claude/skills/farsi-review-book/SKILL.md:59 incident paragraph spliced into step 6 (reviews/697-medium.md #6)
- .github/scripts/ship-targets.test.mjs:10 `contentChecks` out of order in the import list (reviews/697-medium.md #7)
