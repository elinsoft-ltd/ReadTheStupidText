### Slice 697 — A content-only pull request runs the Dino clip checks, and a Farsi re-record leaves no orphan clips
**Product:** Dino

*Planned.*

*Plan-cleanup check 2026-12-21: keep open, nothing built. On `origin/main`, `ship-targets.mjs` line 224 still lists `content.lock` as a store-book change only (`git grep content.lock origin/main -- .github/scripts/ship-targets.mjs`), so gap 1 is real. `clip_manifest.py` has `drop_stale` (line 109) but no PR or commit names Slice 697. All three items are own work; no outside waits. Slice 699 part C starts after this slice.*

**Touches:** `.github/scripts/ship-targets.mjs`, `.github/scripts/ship-targets.test.mjs`, `.github/workflows/tests.yml`, `.github/CLAUDE.md`, `.claude/skills/farsi-review-book/SKILL.md`, `tools/dino/premade-audio/clip_manifest.py` (read first; touch only if the re-record path is there)

**Untried:** none

**Why.** On 2026-12-21 `DinoReader.Tests.AudioClipManifestTests.EveryClipFile_HasAManifestEntry_ExceptInTheBooksStillToClean` failed for every pull request whose merge ref held `main`'s `content.lock` (seen on PR #2324, run 50771074313): 68 orphan Farsi clips, 40 in `x-marks-the-treasure/audio/fa` (PR #2326) and 28 in `freddy-and-the-slipper/audio/fa` (PR #2331). Both PRs changed only `content.lock` and a glossary file, so the content-only path skipped the `dino` test job and nobody saw the failure until an unrelated PR hit it. Two gaps: (1) a PR that changes `content.lock` does not run the content checks that read the pulled books; (2) the Farsi second review re-records clips and leaves the replaced ones in the book folder. Jack and the Beanstalk's Farsi second review (43 more orphans in `audio/fa`) landed the same way while the fix was open, so the same gap hit three books in one day. The 111 orphans (40 + 28 + 43) were removed by hand (dino-content PR #14, PR #2335, 2026-12-21).

- [ ] 1. A pull request that changes `content.lock` (and nothing else of app code) runs `AudioClipManifestTests` and the other tests that read `content/dino` (a filtered `dotnet test` after the content pull), so an orphan clip fails the PR that introduces it. Read `ship-targets.mjs` and `tests.yml` for how the content-only path is chosen first; keep the cost small (no full suite, no build of the apps).
- [ ] 2. The Farsi re-record step (`regen_review_audio.py --all` and `apply_marks.py` in `farsi-review-book`, or the premade-audio `drop_stale`) deletes the clip file of every manifest entry it replaces, and the skill's *Done* step runs the filtered test before `content.mjs push`; the push drops the deleted files' entries from `files.json`.
- [ ] 3. Tests: `ship-targets.test.mjs` for a `content.lock`-only change choosing the content checks; a re-record fixture that leaves no orphan.

**Verification**
- A scratch PR that adds one stray clip file and changes only `content.lock` fails the content check.
- `node --test .github/scripts/` green.
