# Slice 694 — Dino: marketing material, store pictures and picture logs move out of the public repo (no history rewrite)
**Product:** Dino

*In progress (wave 2026-12-20), draft PR.* Part A merged (#2302); part B merged (#2304; B5 open: its youtube half waits for PRs #2291-#2293); part C merged (#2303); part D merged (#2307); all merged 2026-12-20. Slice stays in progress for B5 only.

**Touches:** see each part.

**Why.** Owner, 2026-12-20: "We moved the book content out of this repo, but we still have the other marketing and other shit in this repo. we should move those out as well, but we dont need to remove them from history." And: "also the skill for making marketing material and probably some others should be moved to the new repo."

**Facts read on 2026-12-20 (`origin/main`):**
- `docs/marketing/packs`: 162.6 MB, 94 files (flyers as pdf and jpg, reel and TikTok mp4s; the biggest is 26.8 MB).
- `tools/dino/promo`: 56.8 MB, 395 files (reel kit, 3 music mp3s, screen recordings).
- `docs/store-listings/screenshots`: 140.3 MB, 85 files. `docs/store-listings/creative`: 7.0 MB. `docs/store-listings/dino` (listing text): 0.2 MB.
- `unused/`: 18.7 MB of old store art. `docs/design/marketing`: 3.3 MB. `docs/books/*` (picture logs): about 2.5 MB.
- App code is far smaller: `src/Dino` is 31.3 MB.
- Readers to change:
  - `docs/marketing`: `site-checks.yml`, `ad-builder` (and `campaign-link.test.mjs`), `dino-reel`, `summary-of-the-day` and `tools/dino/promo/reels/videos.test.mjs`.
  - `docs/store-listings`: `store-submit.yml`, `public-name.yml` with `tools/dino/public-name.test.mjs`, `tools/test-test-targets.ps1`, `tools/emulator/store-captions.ps1`, `tools/emulator/store-screenshots.ps1` and the `store-listing` and `ad-builder` skills.
  - `tools/dino/promo`: `tools/dino/icon/make-icons.mjs` (with `icon-files.json` and `expected-sizes.txt`), `dino-reel`, `ad-builder` and `tools/CLAUDE.md`.
  - `docs/books`: `tools/dino/picture-log.ps1`, `tools/dino/picture-lessons/collect.mjs`, `tools/dino/book-preview/model.mjs`, the `create-dino-story` files, the story agents and `.claude/merge-gate.json`.
- `.github/scripts/check-no-tracked-books.mjs` already fails a pull request that tracks `content/dino`.
- Open draft PR #2293 (Slice 664 part F, Romanian) changes `docs/store-listings/dino/ro.md` and `docs/store-listings/screenshots/captions.json`.

**Decisions (owner, 2026-12-20, RefineScope):**
1. The material goes into a new private GitHub repo with plain files, checked out on this PC next to the app repo. No download script or bucket is needed; the biggest file is 27 MB. (Agreed.)
2. These move:
   - the ad packs
   - the reel kit with its music and recordings
   - the marketing design mocks
   - `unused/`
   - the store screenshots and header art

   These stay: the store listing text, `site/`, the app's design mocks. The book picture logs move to the private book repo (`elinsoft-ltd/dino-content`), not to the marketing repo. (Agreed.)
3. The ad maker, the reel maker and the daily users summary move to the marketing repo. The book skills, store listing, offer codes and crash logs stay. The ChatGPT drawer, the Gemini drawer and the one-picture drawer become global tools in ClaudeSkills (ClaudeSkills Slice 557). The Gemini drawer is kept and sits next to the ChatGPT one. (Owner: "the gemini should be the same place as chatgpt one"; "I want the flexibility of changing it when the time comes".)
4. The reel maker records the app by running the recording script from the app repo's folder on this PC, then copies the recordings into the marketing repo. There is one copy of the script. (Agreed.)
5. No history rewrite. The old copies stay in this repo's history. (Owner's ask.)
6. Decided by this planning session:
   - The repo is `elinsoft-ltd/dino-marketing` (private), checked out at `D:\DinoMarketing`.
   - Its trunk is `main`, with the usual ruleset (no deletion, no force push).
   - Its `CLAUDE.md` names the app repo's folder and what it reads there.
   - Each move is done by copying the files from `origin/main`, committing them in the new repo, then deleting them here in the same part.
   - The guard script learns each moved path, so a later pull request that adds one back fails.

**A. Marketing repo, ad packs, reel kit, marketing skills**
**Starts after:** ClaudeSkills Slice 557 merged and installed (the ad maker draws through the global one-picture drawer).
**Touches, part A:** `docs/marketing/**` (removed), `tools/dino/promo/**`, `docs/design/marketing/**` (removed), `unused/**`, `.claude/skills/ad-builder/**` (removed), `.claude/skills/dino-reel/**` (removed), `.claude/skills/summary-of-the-day/**` (removed), `.github/workflows/site-checks.yml`, `.github/scripts/check-no-tracked-books.mjs`, `.github/scripts/check-no-tracked-books.test.mjs`, `tools/dino/icon/make-icons.mjs`, `tools/dino/icon/icon-files.json`, `tools/dino/icon/expected-sizes.txt`, `tools/CLAUDE.md`, `CLAUDE.md`, `.github/scripts/site-checks-needed.mjs`, `.github/scripts/site-checks-needed.test.mjs`, `.claude/merge-gate.json`, `.gitignore`, `tools/emulator/record-reel.ps1`, `worker/CLAUDE.md`, `docs/DEPLOYING.md`, `docs/analytics/ninjalog-queries.md`
**Waits for:** none

*Part A scope, decided by the coordinator at claim time (2026-12-20 19:58Z), from the premise check and A2's rule (keep what the icon tools, store tools and store listing skill read):*
- Moves: `docs/marketing/**`, `docs/design/marketing/**`, `unused/**`, and from `tools/dino/promo/`: `reels/`, the music, `recordings/` and `linkedin/` (ad material).
- Stays here, with its reader:
  - `tools/dino/promo/store/**` is read by `store-screenshots.yml:189`, `.github/scripts/ios-sim-store-shots.sh:815`, the icon tools and the `store-listing` skill (line 147).
  - `tools/dino/promo/linkedin/{a-deleted-feature,b-bedtime,c-five-weeks}/assets/images/dino-icon.png` (3 files) are read by `make-icons.mjs:52-54`, `icon-files.json`, `expected-sizes.txt`, `DinoIconFilesTests.cs:56`, `ship-targets.mjs:236`, `dinoreader.yml:38-39` and `release-dino.yml:90-91`. The rest of `linkedin/` moves.
  - `tools/dino/promo/youtube/**` stays for now. Draft PRs #2291, #2292 and #2293 (Slice 664 parts D-F) edit `youtube/lib/strings.mjs`, and `tools-selftests.yml:403` runs it. It moves in B5.
  - `tools/dino/promo/store-landscape/**` stays for now. It is store art, so it moves with the store pictures in part B (B5).
- Touches gained from the premise check: `site-checks-needed.mjs` and its test (they skip `docs/marketing/`), `.claude/merge-gate.json` (its `docs/marketing/**` and `ad-builder` globs), `.gitignore` (`linkedin` lines), the comment in `record-reel.ps1`, and prose lines in `worker/CLAUDE.md`, `docs/DEPLOYING.md` and `docs/analytics/ninjalog-queries.md`.
- [x] **A1.** Create the private repo `elinsoft-ltd/dino-marketing` with `main` as trunk and its ruleset. Clone it to `D:\DinoMarketing`. Give it a `CLAUDE.md` that says what it holds and where the app repo is. *Built: repo https://github.com/elinsoft-ltd/dino-marketing (private, `main`) at `D:/DinoMarketing`, commit 5654b2b. The `main` ruleset was NOT made: GitHub refused rulesets and branch protection with 403 (organisation plan free, private repo); `dino-content` has the same limit. Decided by the run-wave session 2026-12-20: leave it without protection, like `dino-content` (not an owner decision).*
- [x] **A2.** Copy `docs/marketing/**`, `docs/design/marketing/**` and `unused/**` into it. Copy the parts of `tools/dino/promo/**` that only marketing uses (reels kit, music, recordings, YouTube helper). Commit and push there. Leave in this repo any `tools/dino/promo` file the icon tools or the store listing skill still read; list each such file in this slice with its reader.
- [x] **A3.** Move the `ad-builder`, `dino-reel` and `summary-of-the-day` skills and their tests to the new repo's `.claude/skills/`. Fix their paths. The reel maker calls `D:\ReadTheStupidText\tools\emulator\record-reel.ps1` (decision 4). The ad maker reads the listing text from `D:\ReadTheStupidText\docs\store-listings\dino`.
- [x] **A4.** Delete the moved files here. Fix `site-checks.yml`, the icon tools and the `CLAUDE.md` lines that name the moved skills.
- [x] **A5.** Extend `check-no-tracked-books.mjs` (and its test) with the moved paths, so re-adding one fails a pull request.

*Changed while building (part A):*
- 363 files deleted here: `docs/marketing` 95, `docs/design/marketing` 1, `unused` 10, `tools/dino/promo/reels` 117, `tools/dino/promo/recordings` 9, `tools/dino/promo/linkedin` 121 less the 3 `dino-icon.png` files that stay, `ad-builder` 8, `dino-reel` 1, `summary-of-the-day` 1.
- `tools/dino/promo/youtube/` was copied to the new repo and is also kept here until B5: the ad and reel scripts import its `lib/pages.mjs` and `qrcode`.
- The stays-here list with each reader is in the scope note above.
- Fixes in the new repo: `make-video.mjs` reads book audio via `DINO_APP_REPO` (default `D:/ReadTheStupidText`); `recordings.test.mjs` reads `record-reel.ps1` from the app repo; each moved `SKILL.md` has a "where paths live" note.
- The root `CLAUDE.md` lines for `ad-builder`, `dino-reel` and `summary-of-the-day` now point at the dino-marketing repo (edited on this branch; the index pass lifts nothing more).

*From review (part A):*
- review read: D:/ReadTheStupidText-worktrees/reviews/694a-high.md findings 6/6 "stale pointer to the moved recordings"
- 0 important findings; the 6 small ones are listed under *Small review findings (not fixed)* below. No finding skipped.
- Suite (`D:/ReadTheStupidText-worktrees/reviews/694a-suite.md`): suite run; `.github/scripts` tests 789 pass, tools-selftests legs and `DinoIconFiles` tests pass. The guard exits 1 on the unstaged tree only (deletions not yet in the index); the review saw exit 0 on the staged tree.

**B. Store screenshots and header art**
**Touches, part B:** `docs/store-listings/screenshots/**`, `docs/store-listings/creative/**` (removed), `.github/workflows/store-submit.yml`, `.github/workflows/store-screenshots.yml`, `tools/emulator/store-screenshots.ps1`, `tools/emulator/store-captions.ps1`, `tools/emulator/store-size-check.ps1`, `tools/test-test-targets.ps1`, `.claude/skills/store-listing/**`, `.github/scripts/check-no-tracked-books.mjs`, `.github/scripts/check-no-tracked-books.test.mjs`, `tools/dino/promo/store-landscape/**` (removed), `tools/dino/promo/store/flatten-still.ps1`
**Waits for:** A

**Premise check, 2026-12-20 (decided by the run-wave session, not owner decisions):**
- Three files stay here: `docs/store-listings/screenshots/dino/play-feature-graphic.png` (the release pipeline reads it: `.github/scripts/ship-targets.mjs`, `dinoreader.yml`, `release-dino.yml`; `DinoIconFilesTests` and `old-icon-hashes.txt` check it), and the text files `captions.json` and both `frame-info.json`. Every other picture under `screenshots/**` and `creative/**` moves.
- No workflow reads a moved picture: `store-submit.yml` checks out only listing text, and `store-screenshots.yml` hands its PNGs over as draft releases. So B3 needs no deploy key; it becomes a check that nothing in CI reads the moved paths.
- `tools/dino/promo/store/flatten-still.ps1` writes into `screenshots/`, so it joins the Touches and writes into `D:\DinoMarketing` too.
- The youtube half of B5 is not built in this part: draft PR #2293 still edits `tools/dino/promo/youtube/**`. It stays an open item and moves once #2291-#2293 have merged or closed; `tools-selftests.yml` and `tools/CLAUDE.md` join the Touches then.
- [x] **B1.** Copy the picture files of `docs/store-listings/screenshots/**` and `docs/store-listings/creative/**` into the marketing repo. `captions.json` and other text stay here. *Built: 94 files (pictures, `creative/`, and the whole `store-landscape` project) under `store-listings/screenshots/`, `store-listings/creative/`, `tools/dino/promo/store-landscape/` in https://github.com/elinsoft-ltd/dino-marketing/pull/1 (open: its merge gate asks for a `## Review` section).*
- [x] **B2.** The screenshot and caption tools write into `D:\DinoMarketing` (or a path set in the environment in CI). The store listing skill points there. *Built: env `DINO_MARKETING_REPO`, default `D:\DinoMarketing`, in `store-screenshots.ps1` and `store-captions.ps1`; `captions.json` is still read from this repo; `flatten-still.ps1` example and the skill updated.*
- [x] **B3.** *(checked: `store-submit.yml`, `store-screenshots.yml`, `dinoreader.yml` and `release-dino.yml` read no moved path, so no deploy key.)* `store-submit.yml` (and any other workflow that reads the pictures) checks out the marketing repo with a read-only deploy key, stored as an Actions secret and in `D:\secrets`.
- [x] **B4.** Delete the moved pictures here and add the paths to the guard. *Built: 94 files deleted; guard learns `screenshots`, `creative`, `store-landscape`, keeps the feature graphic, `captions.json` and both `frame-info.json`; test case added.*
- [ ] **B5.** *(part B built the `store-landscape` half only; the `youtube` half waits for PRs #2291-#2293, and `youtube` is not yet in the guard.)* Move `tools/dino/promo/store-landscape/**` and, once draft PRs #2291-#2293 have merged or closed, `tools/dino/promo/youtube/**` into the marketing repo. Drop or repoint the `tools-selftests.yml` youtube job (`tools-selftests.yml` and `tools/dino/promo/youtube/**` join part B's Touches). Then add both paths to the guard.

*From review (part B):*
- review read: D:/ReadTheStupidText-worktrees/reviews/694b-review-1-2.md findings 4/4 "frame-info.json is read from the marketing repo, which does not hold it"
- review read: D:/ReadTheStupidText-worktrees/reviews/694b-review-2.md findings 3/3 "a custom -OutRoot run still overwrites the tracked repo frame-info.json."
- Finding 1 of the first review (important): `store-captions.ps1` read `frame-info.json` from the marketing repo, which does not hold it. Fixed by reading it from `docs/store-listings/screenshots/<app>/<form>` in this repo (the two files stay here and the guard allows them); the check pass confirmed it. Every important finding was applied; none skipped.
- The check pass (`694b-review-2.md`) found 0 important and 3 small; all small ones are listed below.
- review read: D:/ReadTheStupidText-worktrees/reviews/694b-high.md findings 7/7 "merge order: dino-marketing PR #1 is still open"
- The high review (`694b-high.md`, run because the merge gate counts the 250 deleted lines of the moved store-landscape project) found 0 important; its small findings 1-5 repeat the ones listed below, 6 (CLAUDE.md still says store-landscape stays) goes to the index pass, 7 is the merge order.
- Suite (`D:/ReadTheStupidText-worktrees/reviews/694b-suite.md`): suite run, pass; the `test-no-build.ps1` timing check flaked once under PowerShell 5.1 and passed on rerun.

**C. Book picture logs into the private book repo**
**Touches, part C:** `docs/books/**` (removed), `tools/dino/picture-log.ps1`, `tools/dino/picture-lessons/**`, `tools/dino/book-preview/model.mjs`, `tools/dino/book-preview/build-preview.mjs`, `content.lock`, `.claude/skills/create-dino-story/**`, `.claude/skills/picture-lessons/**`, `.claude/skills/dino-storytelling/SKILL.md`, `.claude/skills/farsi-review-book/SKILL.md`, `.claude/agents/dino-story-writer.md`, `.claude/agents/dino-story-reviewer.md`, `.claude/agents/picture-lessons.md`, `.claude/merge-gate.json`, `tools/CLAUDE.md`, `.github/scripts/check-no-tracked-books.mjs`, `.github/scripts/check-no-tracked-books.test.mjs`, `tools/dino/content/layout.mjs`, `tools/dino/content/push.mjs`, `tools/dino/content/*.test.mjs`, `.github/workflows/site-checks.yml`
**Waits for:** A

**Premise check, 2026-12-20 (decided by the run-wave session, not owner decisions):**
- `docs/books/` holds 34 files: 20 `picture-log.jsonl`, 8 `original.md`, `ali-baba/cover-pure.jpg`, `destination-seagull-island/owner-read-notes.md`, `goldilocks/second-review.md`, and the two Farsi rule files `fa-glossary.md` and `fa-squawk-rule.md`. Every stem already has a folder in the private book repo.
- `content.mjs push` refuses `.jsonl` today (`layout.mjs` text types, `push.mjs` binary types), so C1 first adds `.jsonl` as a text type, with a test.
- Each book's files (the log, `original.md`, the notes and `cover-pure.jpg`) go into that book's folder under `content/dino/<stem>/`. The two Farsi rule files are not book files: they move to `.claude/skills/create-dino-story/` (the writer, `create-dino-story` and `farsi-review-book` read them), and every line naming them is repointed.
- `book-plan.md` and `old-books-second-review.md` also name `docs/books/` paths. This part does not edit them (only the `create-dino-story` coordinator edits book files, repo `CLAUDE.md`); their lines are listed for that coordinator in the built notes.
- `site-checks.yml` has a `docs/books/**` path trigger; it is dropped.
- [x] **C1.** Move each book's picture log from `docs/books/<stem>/` into its own book folder under `content/dino/<stem>/` and push it with `content.mjs push`. Text goes to the private repo and any picture goes to the bucket. *Built 2026-12-20: `layout.mjs` takes `.jsonl` as a text type (test added); the logs, `original.md` files, notes and `cover-pure.jpg` went to the private repo (`elinsoft-ltd/dino-content` PR #8, merges with this part); its `.gitignore` gained `!*.jsonl`; `content.lock` pins its head commit.*
- [x] **C2.** Point the picture log writer, the picture lessons collector, the book preview and every skill and agent line at the new place. Then delete `docs/books/` here and add it to the guard. *Built 2026-12-20: `picture-log.ps1`, `collect.mjs`, `run.ps1`, `model.mjs`, `build-preview.mjs`, the `create-dino-story`, `picture-lessons`, `dino-storytelling` and `farsi-review-book` skills, the three agents, `merge-gate.json` and `tools/CLAUDE.md` repointed; the two Farsi rule files moved to `.claude/skills/create-dino-story/`; `docs/books/` deleted (staged); `check-no-tracked-books.mjs` and its test now fail a PR that re-adds it; the `docs/books/**` trigger left `site-checks.yml`.*

*Changed while building (part C):* the scheduled picture-lessons run now pulls the logs into its fresh worktree first (`run.ps1`), and `collect.mjs` fails loudly when they are missing (the worktree has no `content/dino`, which is gitignored). `build-preview.mjs` and `content.lock` joined the Touches.

*From review (part C):*
- review read: `D:/ReadTheStupidText-worktrees/reviews/694c-review-1.md` findings 4/4 "the scheduled run reads logs from a folder its worktree never has". Finding 1 (important) applied: `run.ps1` pulls first, `collect.mjs` fails loudly. Finding 4 (small, promoted by the orchestrator) applied: the docs say the content push carries the log. Finding 3 (small) applied: `picture-log-and-preview.md` no longer says the log is committed with the book's PR. Finding 2 (small) not fixed, listed below.
- review read: `D:/ReadTheStupidText-worktrees/reviews/694c-review-2.md` findings 3/3 "the pull has no `--include`, so it downloads every binary of every book". Finding 1 (important) applied: the pull uses `--include "*/picture-log.jsonl"`. Findings 2 and 3 (small) not fixed, listed below.
- review read: `D:/ReadTheStupidText-worktrees/reviews/694c-review-3.md` findings 1/1 "without the include; following them by hand pulls every binary". Clean apart from that one small finding, listed below.
- review read: `D:/ReadTheStupidText-worktrees/reviews/694c-high.md` findings 5/5 "the log writer refuses every write once content/dino is pulled". The high review the merge gate needs (part C moves over 100 lines). Finding 1 (important) applied: `Test-InPrimaryCheckout` in `picture-log.ps1` skips the pulled `content/dino/.git`, a primary checkout is still refused, and `picture-log.test.mjs` covers both. Findings 2-4 (small) not fixed, listed below; finding 5 goes to the `create-dino-story` coordinator (below).
- review read: `D:/ReadTheStupidText-worktrees/reviews/694c-content-high.md` findings 5/5 "Three private-repo PRs are open together". The high review of dino-content PR #8; 0 important. Findings 3 and 4 are acted on at the merge: `content.mjs verify --deep` before merging #8, and the private PRs merge one at a time with `content.lock` taken from the last merged commit. Findings 1 and 2 (small) not fixed, listed below; finding 5 is the same book-plan lines as above.
- review read: `D:/ReadTheStupidText-worktrees/reviews/694c-check.md` check pass on the fix for `694c-high.md` finding 1: 0 important findings.
- Suite run: `694c-suite.md`. Known failure, not caused here: `tools/dino/book-preview/build-preview.test.mjs` "$-patterns" fails the same on `origin/main` (CRLF template under autocrlf).
- review read: `D:/ReadTheStupidText-worktrees/reviews/694c-check2.md` findings 6/6 "The log pull sits outside any try and runs with `2>&1` under ErrorActionPreference Stop". Check pass on the merge with part B (resolution survived, fine). Finding 1 (important) applied: the pull is wrapped so the cleanup always runs. Findings 2-6 (small) not fixed, listed below.
- review read: `D:/ReadTheStupidText-worktrees/reviews/694c-check3.md` findings 4/4 "a successful pull is treated as a failure". Check pass on that fix; findings 1 and 2 (important) applied: Windows PowerShell 5.1 stderr no longer aborts a good pull (judged by the exit code only), and the lock file is passed with `--lock` from the worktree, not found from the working folder. Findings 3 and 4 (small) not fixed, listed below.
- review read: `D:/ReadTheStupidText-worktrees/reviews/694c-check4.md` Run 2 findings 6/6 "pull needs tools/dino/content/node_modules". Findings 1 and 2 (important): a fresh worktree has no `node_modules` and the scheduled task has no working folder. Two failed fixes in one area, so the step was redesigned as `Invoke-ContentPull` in `run.ps1`: `npm ci` then the pull, both run inside the worktree, the exit codes decide. Run 1 of that file: 0 findings. Findings 3-6 (small) not fixed, listed below.
- review read: `D:/ReadTheStupidText-worktrees/reviews/694c-check5.md` findings 2/2 "npm ci runs without --ignore-scripts". Check pass on `Invoke-ContentPull`: 0 important; both findings small, not fixed, listed below.
- Proof of the redesigned step: run for real on Windows PowerShell 5.1 from `C:\` into a fresh worktree with no `node_modules`: 23 picture logs pulled. It needs part C's `content.lock`; main's older lock has no picture logs.
- Runtime note: the scheduled picture-lessons run now needs network and npm (`npm ci` in the new worktree).
- Every important finding was applied; none skipped.

*Left for the `create-dino-story` coordinator (`book-plan.md` is theirs, not edited):* `book-plan.md` lines 38, 45, 48, 83 and `old-books-second-review.md` lines 11, 15 still name `docs/books/` paths.

**D. The book kit uses the global drawers**
**Starts after:** ClaudeSkills Slice 557 merged and installed.
**Touches, part D:** `.claude/agents/chatgpt-draw.md`, `.claude/agents/gemini-draw.md`, `.claude/agents/dino-story-illustrator.md`, `.claude/skills/chatgpt-picture/**` (deleted), `.claude/skills/create-dino-story/**`, `.claude/skills/dino-cover/SKILL.md`, `.claude/skills/store-listing/SKILL.md`, `.claude/skills/picture-lessons/SKILL.md`, `tools/CLAUDE.md`, `tools/dino/book-preview/build-preview.mjs`, `CLAUDE.md`
**Waits for:** C

*Premise check (2026-12-20 23:10Z, read-only on origin/main of both repos), decided by the coordinator:*
- Delete (copies of what ClaudeSkills Slice 557 moved to `~/.claude/skills/picture-draw/`, `~/.claude/skills/chatgpt-picture/` and `~/.claude/agents/`): `.claude/agents/chatgpt-draw.md`, `.claude/agents/gemini-draw.md`, `.claude/skills/chatgpt-picture/SKILL.md`, and in `.claude/skills/create-dino-story/`: `chatgpt-accounts.mjs` (+test), `chatgpt-grab.js` (+test), `chatgpt-inflight.ps1` (+test), `chatgpt-png-to-jpg.ps1` (+test), `check-chatgpt-brief.mjs` (+test), `gemini-clipboard.ps1`, `gemini-grab.js` (+test), `gemini-keep-awake.ps1`, `gemini-lock.ps1` (+test), `gemini-step.ps1`, `gemini-take-download.ps1`, `reference-sheet.ps1` (+test), `manifest.json`. A project agent of the same name beats the global one, so until this part merges the old repo copies still run.
- Keep (book-only): `accepted-pages.ps1`, `line70.ps1`, `picture-files.ps1` (+test), `picture-log.test.mjs`, `contact-sheet.ps1`, `true-size-lineup.py`, `illustrator-usage.mjs` (+test), `SKILL.md`, `prompts.md`, `picture-log-and-preview.md`, the Farsi rule files, `gemini-lessons.md`, `store-products-by-hand.md`.
- **Gap filled (the global save step no longer does the book steps):** Slice 557 took the small copy, the line-70 overlay, the accepted-page guard and `picture-files` out of the global save. A new book-only script `.claude/skills/create-dino-story/after-save.ps1` (new) does them: the illustrator briefs the drawer with a staging `out` path, and after `SAVED` runs `after-save.ps1`, which refuses to replace an accepted page (unless the brief was a redo), moves the picture into place, writes the small copy (`tools/dino/picture-review-copy.ps1`) and the line-70 overlay and prints the same `SAVED <path> <WxH> <bytes> | small <path> | line70 <overlay>` line the illustrator reads today. `save-guard-and-lineup.test.mjs` tests it instead of `gemini-take-download.ps1`.

- [x] **D1.** Delete the files listed above and repoint every remaining reference to the global copies (`~/.claude/skills/picture-draw/...`, the global agents): `dino-story-illustrator.md`, `create-dino-story/SKILL.md` (helper scripts and the Chrome helper's folder, now `D:\ClaudeSkills\skills\picture-draw`), `prompts.md`, `picture-log-and-preview.md`, `dino-cover/SKILL.md`, `store-listing/SKILL.md`, `picture-lessons/SKILL.md`, `CLAUDE.md`, `tools/CLAUDE.md`, and `build-preview.mjs`'s preview lock (it calls `gemini-lock.ps1`). Add `after-save.ps1` and move its test.
- [x] **D2.** The illustrator's drawer briefs carry `log folder: content/dino/<stem>` plus `stem`, `page` and `group`, so the global drawers add their line to the book's own log; they drop `account` and `avoid account`, which the global brief check refuses. Update `dino-cover`, `store-listing` and `CLAUDE.md` to name the global tools.

*Changed while building (part D):* `after-save.ps1` does more than the premise check planned. It has the accepted-page guard and redo, a backup of the replaced file, the move from staging, the small copy, the line-70 overlay and `-Copy` (installs an accepted earlier try from `tries/`). It also rewrites the drawer's `saved` row in the book's `picture-log.jsonl` to the final file and adds `kept` = `tries/<page>-try<n>`, because the global save writes no per-try copy. The brief's `log folder:` is absolute: `after-save.ps1 -LogFolder` refuses a relative one and any path in the primary checkout. Exit 1 = nothing replaced; exit 2 = saved, but the small copy or the overlay failed (the SAVED line is still printed). Test count drop: create-dino-story-skill 263 -> 78: the missing cases tested the deleted drawer scripts, which now live with their tests in D:\ClaudeSkills\skills\picture-draw (ClaudeSkills Slice 557).

*From review (part D):*
- review read: D:/ReadTheStupidText-worktrees/reviews/694d-high.md findings 6/6 "a failing line-70 step throws after the picture was already moved"
- review read: D:/ReadTheStupidText-worktrees/reviews/694d-medium.md findings 7/7 "a failed small copy exits 2 before Update-SavedRow runs"
- review read: D:/ReadTheStupidText-worktrees/reviews/694d-check2.md findings 5/5 "a failed small copy leaves the previous picture's stale"
- 694d-high.md: #1 and #2 (important) fixed; #6 was promoted and fixed (absolute log folder); 5 small findings were fixed in passing (the brief gives the count, not which); #3 and #4 are left, listed below.
- 694d-medium.md: #1 (important) fixed (the row update runs before the small-copy exit); #2-#7 left, listed below.
- Skipped #1 (`reviews/694d-check2.md`): "a failed small copy leaves the previous picture's stale `<final>.small.jpg` beside the target" - it came after the second check pass, when only crash, data-loss, security, privacy, twin-platform or loading-state findings may reopen the code (run-wave build.md); it touches only a preview thumbnail on a rare failure path and the full picture is kept.
- 694d-check2.md #2-#5 left, listed below.

**Verification:**
- After A: `git ls-files docs/marketing tools/dino/promo/reels unused docs/design/marketing` prints nothing here. The guard test fails a sample pull request that adds `docs/marketing/x.png`. In `D:\DinoMarketing` the ad maker makes one test flyer pack and the reel maker renders one short reel from a fresh recording.
- After B: the checkout-and-read steps of `store-submit.yml` find every screenshot in the marketing checkout. They are tested by a run that stops before any store write, because a store write needs the owner's ask that turn. `store-screenshots.ps1` writes one shot into `D:\DinoMarketing`.
- After C: `content.mjs verify` passes. `picture-lessons/collect.mjs` reads the logs from the new place and gives the same counts as before.
- After D: one book picture drawn by the illustrator through the global ChatGPT drawer answers `SAVED` and its log line lands in the book's log.
- The summed blob size of `git ls-tree -r -l origin/main` drops by about 380 MB after all parts.

**Watch:** draft PR #2293 (Slice 664 part F) adds Romanian screenshots under `docs/store-listings/screenshots/`. If it is still open when part B starts, part B copies its screenshots too once it merges, or it rebases onto part B and writes to the marketing repo.

**E. Fix the small findings left by parts A-D**
**Touches, part E:** `tools/dino/picture-lessons/run.ps1`, `tools/dino/picture-lessons/collect.mjs`, `tools/dino/picture-lessons/*.test.mjs`, `tools/dino/picture-log.ps1`, `tools/dino/content/layout.mjs`, `tools/dino/content/*.test.mjs`, `.claude/skills/create-dino-story/**`, `.claude/skills/store-listing/SKILL.md`, `tools/dino/promo/store/README.md`, `.github/scripts/check-no-tracked-books.mjs`, `.github/scripts/check-no-tracked-books.test.mjs`, `.github/scripts/site-checks-needed.test.mjs`, `.github/workflows/pr-gate.yml`, `.github/workflows/dino-store.yml`, `.github/workflows/tools-selftests.yml`, `tests/Dino/DinoReader.Tests/DinoIconFilesTests.cs`, `tools/emulator/store-screenshots.ps1`, `tools/emulator/store-captions.ps1`, `tools/dino/book-preview/**`
**Waits for:** D

*Asked by the owner on 2026-12-21 ("why the items that are listed as still open are not fixed?"); planned by the coordinator.*
- [ ] **E1.** `tools/dino/picture-lessons/run.ps1` and `collect.mjs`: every Part C finding in *Small review findings* below (pull inside try with the cleanup always run, `$LASTEXITCODE` reset, node missing is a stop, `npm ci --ignore-scripts`, failure text says which step failed and shows only the useful lines, cleanup and `worktree remove` results checked, error text names the `--include` pull). `picture-log.ps1:67`: skip only a folder that is a pulled clone (has its own `.git`). `layout.mjs:22`: decide in the code whether `.jsonl` stays text; a picture-log push must not need a new `content.lock` pin for the app.
- [ ] **E2.** `after-save.ps1` and its tests: every Part D finding below, plus the skipped thumbnail one (a failed small copy removes the stale `<final>.small.jpg`, reviews/694d-check2.md #1). `illustrator-usage.mjs` and `SKILL.md`: drop the text naming the deleted Gemini scripts; `SKILL.md:40` series voices path fixed.
- [ ] **E3.** Parts A and B findings below: store-listing and `promo/store/README.md` pointers, the guard's header, step names and test covering all 9 moved paths, `DinoIconFilesTests` dead `unused` entry, `site-checks-needed.test.mjs`, `tools-selftests.yml` excluding the moved logs and notes, `store-screenshots.ps1` / `store-captions.ps1` (marketing root existence check, `-ShotsRoot`, no overwrite of the tracked `frame-info.json` on a custom `-OutRoot`, header text).
- [ ] **E4.** `tools/dino/book-preview/build-preview.test.mjs` "$-patterns" test passes on main (TypeError at :139).
- [ ] **E5.** Verify: one real picture through the global ChatGPT drawer into a scratch folder answers `SAVED` and `after-save.ps1 -Copy` installs it there (no book page changed).

Not in this part: the YouTube half of B5 (waits for PRs #2291-#2293); the CRLF endings and the old log with an e-mail address in the private book repo (dino-content, private; no history rewrite); `book-plan.md` lines (the `create-dino-story` coordinator).

#### For CLAUDE.md (lifted 2026-12-21)
- Part A: the root `CLAUDE.md` lines for `ad-builder`, `dino-reel` and `summary-of-the-day` point at the `elinsoft-ltd/dino-marketing` repo (`D:\DinoMarketing`); already edited on this branch, nothing more to lift. (Slice 694: docs/plan/slices/694-marketing-out-of-public-repo.md)
- Part C: the repo `CLAUDE.md` marketing/content line may say that book picture logs, originals and notes now live in `content/dino/<stem>/` (private store, pushed with `content.mjs push`) and that `docs/books/` is gone and guarded; the two Farsi rule files are in `.claude/skills/create-dino-story/`; `tools/CLAUDE.md` already repointed on this branch, lift only if it still names `docs/books`. The private repo's `.gitignore` carries `!*.jsonl`. (Slice 694: docs/plan/slices/694-marketing-out-of-public-repo.md)
- Part B (index pass): the repo `CLAUDE.md` line about the marketing repo says `store-landscape/` stays until part B; it has moved now, so only `youtube/` and `store/` remain (youtube moves in B5). (Slice 694: docs/plan/slices/694-marketing-out-of-public-repo.md)

- Part D: root `CLAUDE.md` (the `create-dino-story` line and the "Drawing a picture is a global tool" line) and `tools/CLAUDE.md` (the picture-log and preview-lock lines) are already edited on this branch; nothing stale remains about the drawers, so nothing more to lift. A rule worth keeping from this part: the book's own `after-save.ps1` (not the global save) installs a drawn picture (accepted-page guard, small copy, line-70 overlay, the row's `kept` copy), and its `-LogFolder` must be absolute. (Slice 694: docs/plan/slices/694-marketing-out-of-public-repo.md)

#### Not yet verified
- [session] A test flyer pack made in `D:\DinoMarketing` with `ad-builder` (needs ChatGPT in Chrome).
- [session] A short reel rendered with `dino-reel` from a fresh emulator recording.
- [session] The guard failing a sample PR that adds `docs/marketing/x.png`, run in CI.
- [chrome] Part D: one real book picture drawn by the illustrator through the global ChatGPT drawer answers `SAVED`, `after-save.ps1` installs it and its row lands in `content/dino/<stem>/picture-log.jsonl` with `kept` (needs Chrome and the owner's ChatGPT session; restart Claude Code first so the global agents load).

#### Small review findings (not fixed)
- .claude/skills/store-listing/SKILL.md:152 stale pointer to the moved recordings (same in tools/dino/promo/store/README.md:5 and store-landscape/README.md:10) (reviews/694a-high.md #1)
- .claude/skills/chatgpt-picture/SKILL.md:51 still names `ad-builder` as a caller in this repo; part D may own the file (reviews/694a-high.md #2)
- .github/scripts/check-no-tracked-books.test.mjs:54 the new test names only 3 of the 9 moved marketing paths (reviews/694a-high.md #3)
- .github/scripts/check-no-tracked-books.mjs:1 header comment and step names in pr-gate.yml:39 and dino-store.yml:55 still say content/dino only (reviews/694a-high.md #4)
- tests/Dino/DinoReader.Tests/DinoIconFilesTests.cs:152 `unused` in PictureFolders is dead, and the old-icon scan no longer covers the moved pictures (reviews/694a-high.md #5)
- Part C: dino-content PR #8 `content/dino/*/picture-log.jsonl` has CRLF where origin/main had LF (23 of 31 text files) (reviews/694c-review-1.md #2)
- Part C: tools/dino/picture-lessons/run.ps1:106 `$LASTEXITCODE` not reset before the pull and the pull is outside try, so a `node` launch failure skips the cleanup (reviews/694c-review-2.md #2)
- Part C: tools/dino/picture-lessons/collect.mjs:235 error text only says "pull the logs first" even when the pull already ran (reviews/694c-review-2.md #3)
- Part C: tools/dino/picture-lessons/collect.mjs:228 and :235 error messages name the pull without the `--include` (reviews/694c-review-3.md #1)
- Part C: tools/dino/picture-lessons/run.ps1:106 the pull's `2>&1` runs under `$ErrorActionPreference = 'Stop'` (reviews/694c-high.md #2)
- Part C: .claude/skills/create-dino-story/SKILL.md:40 puts series voices in `content/dino/series/`, which is not a book folder (reviews/694c-high.md #3)
- Part C: tools/dino/content/layout.mjs:22 `.jsonl` as a text extension makes each picture-log push a new `content.lock` pin (reviews/694c-high.md #4)
- Part C: .github/workflows/tools-selftests.yml:91 does not exclude the moved logs and notes, so a picture approval starts the audio-alignment job (reviews/694c-content-high.md #1)
- Part C: an old picture log in dino-content carries a Gmail address and user-folder paths that were already public (reviews/694c-content-high.md #2)
- Part C: tools/dino/picture-lessons/collect.mjs:228 error text names a full pull, not the `--include` form (reviews/694c-check2.md #3)
- Part C: tools/dino/picture-log.ps1:67 the skip rule matches any folder ending `/content/dino`, not only a pulled clone (reviews/694c-check2.md #5)
- Part C: tools/dino/picture-lessons/run.ps1:106 the pull uses the `content.lock` pin, so rows pushed later arrive on the next run (reviews/694c-check2.md #2)
- Part C: book-plan.md (lines 38, 45, 48, 83) and old-books-second-review.md (lines 11, 15) still point at `docs/books/...`; only the `create-dino-story` coordinator edits them (reviews/694c-check2.md #6)
- Part C: tools/dino/picture-lessons/run.ps1:114 on 5.1 the failure text holds only the first stderr line (reviews/694c-check3.md #3)
- Part C: tools/dino/picture-lessons/run.ps1:112 the cleanup results are ignored, so "were removed" may be wrong (reviews/694c-check3.md #4)
- Part C: tools/dino/picture-lessons/run.ps1:110 node missing from PATH is a non-terminating error and the pull is silently skipped (reviews/694c-check4.md #3)
- Part C: tools/dino/picture-lessons/run.ps1:114 cleanup results unchecked (reviews/694c-check4.md #4)
- Part C: tools/dino/picture-lessons/run.ps1:117 the failure message prints the full pull output (reviews/694c-check4.md #5)
- Part C: tools/dino/picture-lessons/run.ps1:104 pull output is collected silently, no progress, no timeout (reviews/694c-check4.md #6)
- Part C: tools/dino/picture-lessons/run.ps1:87 `npm ci` without `--ignore-scripts`, which `content.mjs` usage documents (reviews/694c-check5.md #1)
- Part C: tools/dino/picture-lessons/run.ps1:129 the message always says the pull failed, even when `npm ci` failed (reviews/694c-check5.md #2)
- Part C: tools/dino/picture-lessons/run.ps1:127 the `worktree remove` result is ignored (reviews/694c-check3.md #4, seen again in reviews/694c-check5.md)
- .github/scripts/site-checks-needed.test.mjs:16 the test encodes "the folder moved" as a behaviour contract (reviews/694a-high.md #6)
- Part B: tools/emulator/store-captions.ps1:15 header still names docs/store-listings/screenshots/<app>/<form>/ as the raw shots path (reviews/694b-review-1-2.md #2)
- Part B: tools/emulator/store-screenshots.ps1:33 (and store-captions.ps1:30) no existence check for the default marketing root D:\DinoMarketing (reviews/694b-review-1-2.md #4)
- Part B: tools/emulator/store-screenshots.ps1:341 a custom -OutRoot run overwrites the tracked repo frame-info.json (reviews/694b-review-2.md #1)
- Part B: tools/emulator/store-captions.ps1:317 -ShotsRoot is ignored for frame-info.json (reviews/694b-review-2.md #2)
- Part B: tools/emulator/store-screenshots.ps1:341 Set-Content throws for an app/form with no repo folder (reviews/694b-review-2.md #3)
- Part D: .claude/skills/create-dino-story/SKILL.md:18 (also :241-251) Gemini-only recovery and driving text survives the deletion of `gemini-grab.js` / `gemini-step.ps1 collect` (reviews/694d-high.md #3)
- Part D: .claude/skills/create-dino-story/illustrator-usage.mjs:142 comments and tests still name `gemini-step.ps1 save`; the count depends on `after-save.ps1`'s SAVED shape and is untested for it (reviews/694d-high.md #4)
- Part D: .claude/skills/create-dino-story/after-save.ps1:166 a failed row update only prints LOG WARNING and exits 0 (reviews/694d-medium.md #2)
- Part D: .claude/skills/create-dino-story/after-save.ps1:130 if Move-Item over the log fails, the `picture-log.jsonl.new-<guid>` temp file is left behind (reviews/694d-medium.md #3)
- Part D: .claude/skills/create-dino-story/after-save.ps1:126 a saved row with no `page` gets the kept name `-try.jpg` and later sheets overwrite it (reviews/694d-medium.md #4)
- Part D: .claude/skills/create-dino-story/after-save.ps1:108 Test-SamePath is not in a try/catch, so one row with an illegal path character fails the lookup on 5.1 (reviews/694d-medium.md #5)
- Part D: .claude/skills/create-dino-story/after-save.ps1:145 IsPathRooted accepts `\foo` and `C:foo` (reviews/694d-medium.md #6)
- Part D: .claude/skills/create-dino-story/save-guard-and-lineup.test.mjs:182 no test for the small-copy-failure row, byte-identical other rows, or a content/dino clone in a worktree vs the primary (reviews/694d-medium.md #7)
- Part D: .claude/skills/create-dino-story/save-guard-and-lineup.test.mjs:205 no test of the stale small-copy leaf case (reviews/694d-check2.md #2)
- Part D: .claude/skills/create-dino-story/after-save.ps1:129 the JSON round trip may re-escape untouched fields (reviews/694d-check2.md #3)
- Part D: .claude/skills/create-dino-story/after-save.ps1:126 a row with no `try` or `page` gives the try name `3-try` / `-try` (reviews/694d-check2.md #4)
- Part D: .claude/skills/create-dino-story/after-save.ps1:163 with -Copy the row update is skipped silently, no comment says so (reviews/694d-check2.md #5)
