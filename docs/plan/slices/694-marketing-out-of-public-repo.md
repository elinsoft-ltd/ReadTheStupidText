# Slice 694 — Dino: marketing material, store pictures and picture logs move out of the public repo (no history rewrite)
**Product:** Dino

*In progress (wave 2026-12-20), draft PR.* Part A is being built.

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
**Touches, part A:** `docs/marketing/**`, `tools/dino/promo/**`, `docs/design/marketing/**`, `unused/**`, `.claude/skills/ad-builder/**`, `.claude/skills/dino-reel/**`, `.claude/skills/summary-of-the-day/**`, `.github/workflows/site-checks.yml`, `.github/scripts/check-no-tracked-books.mjs`, `.github/scripts/check-no-tracked-books.test.mjs`, `tools/dino/icon/make-icons.mjs`, `tools/dino/icon/icon-files.json`, `tools/dino/icon/expected-sizes.txt`, `tools/CLAUDE.md`, `CLAUDE.md`, `.github/scripts/site-checks-needed.mjs`, `.github/scripts/site-checks-needed.test.mjs`, `.claude/merge-gate.json`, `.gitignore`, `tools/emulator/record-reel.ps1`, `worker/CLAUDE.md`, `docs/DEPLOYING.md`, `docs/analytics/ninjalog-queries.md`
**Waits for:** none

*Part A scope, decided by the coordinator at claim time (2026-12-20 19:58Z), from the premise check and A2's rule (keep what the icon tools, store tools and store listing skill read):*
- Moves: `docs/marketing/**`, `docs/design/marketing/**`, `unused/**`, and from `tools/dino/promo/`: `reels/`, the music, `recordings/` and `linkedin/` (ad material).
- Stays here, with its reader:
  - `tools/dino/promo/store/**` is read by `store-screenshots.yml:189`, `.github/scripts/ios-sim-store-shots.sh:815`, the icon tools and the `store-listing` skill (line 147).
  - `tools/dino/promo/linkedin/{a-deleted-feature,b-bedtime,c-five-weeks}/assets/images/dino-icon.png` (3 files) are read by `make-icons.mjs:52-54`, `icon-files.json`, `expected-sizes.txt`, `DinoIconFilesTests.cs:56`, `ship-targets.mjs:236`, `dinoreader.yml:38-39` and `release-dino.yml:90-91`. The rest of `linkedin/` moves.
  - `tools/dino/promo/youtube/**` stays for now. Draft PRs #2291, #2292 and #2293 (Slice 664 parts D-F) edit `youtube/lib/strings.mjs`, and `tools-selftests.yml:403` runs it. It moves in B5.
  - `tools/dino/promo/store-landscape/**` stays for now. It is store art, so it moves with the store pictures in part B (B5).
- Touches gained from the premise check: `site-checks-needed.mjs` and its test (they skip `docs/marketing/`), `.claude/merge-gate.json` (its `docs/marketing/**` and `ad-builder` globs), `.gitignore` (`linkedin` lines), the comment in `record-reel.ps1`, and prose lines in `worker/CLAUDE.md`, `docs/DEPLOYING.md` and `docs/analytics/ninjalog-queries.md`.
- [ ] **A1.** Create the private repo `elinsoft-ltd/dino-marketing` with `main` as trunk and its ruleset. Clone it to `D:\DinoMarketing`. Give it a `CLAUDE.md` that says what it holds and where the app repo is.
- [ ] **A2.** Copy `docs/marketing/**`, `docs/design/marketing/**` and `unused/**` into it. Copy the parts of `tools/dino/promo/**` that only marketing uses (reels kit, music, recordings, YouTube helper). Commit and push there. Leave in this repo any `tools/dino/promo` file the icon tools or the store listing skill still read; list each such file in this slice with its reader.
- [ ] **A3.** Move the `ad-builder`, `dino-reel` and `summary-of-the-day` skills and their tests to the new repo's `.claude/skills/`. Fix their paths. The reel maker calls `D:\ReadTheStupidText\tools\emulator\record-reel.ps1` (decision 4). The ad maker reads the listing text from `D:\ReadTheStupidText\docs\store-listings\dino`.
- [ ] **A4.** Delete the moved files here. Fix `site-checks.yml`, the icon tools and the `CLAUDE.md` lines that name the moved skills.
- [ ] **A5.** Extend `check-no-tracked-books.mjs` (and its test) with the moved paths, so re-adding one fails a pull request.

**B. Store screenshots and header art**
**Touches, part B:** `docs/store-listings/screenshots/**`, `docs/store-listings/creative/**`, `.github/workflows/store-submit.yml`, `.github/workflows/store-screenshots.yml`, `tools/emulator/store-screenshots.ps1`, `tools/emulator/store-captions.ps1`, `tools/emulator/store-size-check.ps1`, `tools/test-test-targets.ps1`, `.claude/skills/store-listing/**`, `.github/scripts/check-no-tracked-books.mjs`, `.github/scripts/check-no-tracked-books.test.mjs`, `tools/dino/promo/store-landscape/**`, `tools/dino/promo/youtube/**`, `.github/workflows/tools-selftests.yml`
**Waits for:** A
- [ ] **B1.** Copy the picture files of `docs/store-listings/screenshots/**` and `docs/store-listings/creative/**` into the marketing repo. `captions.json` and other text stay here.
- [ ] **B2.** The screenshot and caption tools write into `D:\DinoMarketing` (or a path set in the environment in CI). The store listing skill points there.
- [ ] **B3.** `store-submit.yml` (and any other workflow that reads the pictures) checks out the marketing repo with a read-only deploy key, stored as an Actions secret and in `D:\secrets`.
- [ ] **B4.** Delete the moved pictures here and add the paths to the guard.
- [ ] **B5.** Move `tools/dino/promo/store-landscape/**` and, once draft PRs #2291-#2293 have merged or closed, `tools/dino/promo/youtube/**` into the marketing repo. Drop or repoint the `tools-selftests.yml` youtube job (`tools-selftests.yml` and `tools/dino/promo/youtube/**` join part B's Touches). Then add both paths to the guard.

**C. Book picture logs into the private book repo**
**Touches, part C:** `docs/books/**`, `tools/dino/picture-log.ps1`, `tools/dino/picture-lessons/**`, `tools/dino/book-preview/model.mjs`, `.claude/skills/create-dino-story/**`, `.claude/skills/picture-lessons/**`, `.claude/skills/dino-storytelling/SKILL.md`, `.claude/skills/farsi-review-book/SKILL.md`, `.claude/agents/dino-story-writer.md`, `.claude/agents/dino-story-reviewer.md`, `.claude/agents/picture-lessons.md`, `.claude/merge-gate.json`, `tools/CLAUDE.md`, `.github/scripts/check-no-tracked-books.mjs`, `.github/scripts/check-no-tracked-books.test.mjs`
**Waits for:** A
- [ ] **C1.** Move each book's picture log from `docs/books/<stem>/` into its own book folder under `content/dino/<stem>/` and push it with `content.mjs push`. Text goes to the private repo and any picture goes to the bucket.
- [ ] **C2.** Point the picture log writer, the picture lessons collector, the book preview and every skill and agent line at the new place. Then delete `docs/books/` here and add it to the guard.

**D. The book kit uses the global drawers**
**Starts after:** ClaudeSkills Slice 557 merged and installed.
**Touches, part D:** `.claude/agents/chatgpt-draw.md`, `.claude/agents/gemini-draw.md`, `.claude/agents/dino-story-illustrator.md`, `.claude/skills/chatgpt-picture/**`, `.claude/skills/create-dino-story/**`, `.claude/skills/dino-cover/SKILL.md`, `.claude/skills/store-listing/SKILL.md`, `CLAUDE.md`
**Waits for:** C
- [ ] **D1.** Delete this repo's copies of the two drawing agents, the one-picture skill and the browser scripts that ClaudeSkills Slice 557 moved. Keep the book-only scripts.
- [ ] **D2.** The illustrator's briefs name the book's picture log file explicitly, so the global drawers add their line there. Update `dino-cover`, `store-listing` and `CLAUDE.md` to name the global tools.

**Verification:**
- After A: `git ls-files docs/marketing tools/dino/promo/reels unused docs/design/marketing` prints nothing here. The guard test fails a sample pull request that adds `docs/marketing/x.png`. In `D:\DinoMarketing` the ad maker makes one test flyer pack and the reel maker renders one short reel from a fresh recording.
- After B: the checkout-and-read steps of `store-submit.yml` find every screenshot in the marketing checkout. They are tested by a run that stops before any store write, because a store write needs the owner's ask that turn. `store-screenshots.ps1` writes one shot into `D:\DinoMarketing`.
- After C: `content.mjs verify` passes. `picture-lessons/collect.mjs` reads the logs from the new place and gives the same counts as before.
- After D: one book picture drawn by the illustrator through the global ChatGPT drawer answers `SAVED` and its log line lands in the book's log.
- The summed blob size of `git ls-tree -r -l origin/main` drops by about 380 MB after all parts.

**Watch:** draft PR #2293 (Slice 664 part F) adds Romanian screenshots under `docs/store-listings/screenshots/`. If it is still open when part B starts, part B copies its screenshots too once it merges, or it rebases onto part B and writes to the marketing repo.
