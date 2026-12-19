# Slice 675 — Dino: book content moves out of the public repo into a private store (private repo for text, private bucket for audio and pictures)
**Product:** Dino

*In progress, 2026-12-18: part A built (PR #2208), reviewed, imported and verified against the real store, and the two bucket-only R2 keys of A1 exist (2026-12-18). Part B merged (PR #2246, merge commit 2412f4edc, 2026-12-19). Part C built in PR #2251 (branch feat/s675c, 2026-12-19); parts D to F not started.*

**Resume:** parts A, B and C are merged (part C: PR #2251, 2026-12-19; its private import is dino-content PR #1, merged with a merge commit). Part D is being built: first D-prep (branch `feat/s675d`), then D-removal (branch `feat/s675d2`). The content freeze has started. Polish and the owner's content fixes are on `main` since 04a7ea740. The two bucket-only R2 keys (A1) exist since 2026-12-18 in the secrets store, `dinoreader/secrets.env`: write = `DINO_CONTENT_R2_ACCESS_KEY_ID` + `DINO_CONTENT_R2_SECRET_ACCESS_KEY`, read-only = `DINO_CONTENT_R2_READ_ACCESS_KEY_ID` + `DINO_CONTENT_R2_READ_SECRET_ACCESS_KEY` (part C puts these two in Actions secrets), both with `DINO_CONTENT_R2_ACCOUNT_ID`; `content.mjs` reads S3 credentials from `DINO_CONTENT_R2_ACCESS_KEY_ID`, `DINO_CONTENT_R2_SECRET_ACCESS_KEY` and `DINO_CONTENT_R2_ACCOUNT_ID`.

**Touches:** `tools/dino/content/**` (new), `content.lock` (new), `content/dino/**`, `.gitignore`, `.gitattributes`, `.lfsconfig`, `tools/dino/DinoReader.BookBuilder/BookHash.cs`, `tools/dino/DinoReader.BookBuilder/HighResPack.cs`, `tests/Dino/DinoReader.Tests/**`, `.github/workflows/dino-store.yml`, `.github/workflows/tools-selftests.yml`, `.github/workflows/tests.yml`, `.github/workflows/dinoreader.yml`, `.github/workflows/dino-book-store-products.yml`, `.github/workflows/public-name.yml`, `.github/workflows/packs.yml`, `.github/workflows/site-checks.yml`, `.github/workflows/dino-content-backup.yml` (new), `.github/actions/dino-content/**` (new), `.github/scripts/ship-targets.mjs`, `.github/scripts/ship-targets.test.mjs`, `.github/scripts/site-checks-needed.mjs`, `.github/scripts/check-audio-record.mjs`, `.claude/merge-gate.json`, `.claude/skills/create-dino-story/**`, `.claude/agents/**`

**Why.** Owner, 2026-12-18: "this is an open source project ... I don't want my content to be exposed by everyone who could simply go and download it", "the project is getting huge because of all of this content", "the pull request per language would only grow. So just now for adding Italian, just a bit short of 2,000 files was added", and the three needs: "an assurance that the files will not be deleted", "the files to be accessible easily by the project, so the test can be run with the least amount of discrepancy", and "versioning, and ... I could look at it".

**Facts read on 2026-12-18 (`origin/main` at 46127494a):**
- `content/dino/` holds 20 books and 26,763 files. Text (json and md) is about 3.2 MB in 403 files. Pictures outside LFS are about 202 MB in 566 files (`pictures/` 62.7 MB, `characters/` 125.9 MB, covers 13.2 MB). In LFS: audio 25,448 files, 1.43 GB; high-res 346 files, 263 MB. (`.github/CLAUDE.md:173` says "about 510 MB"; that line is stale.)
- The repo `elinsoft-ltd/ReadTheStupidText` is public, 0 forks, 4 stars.
- Nothing from `content/dino` is bundled in the app (`NoBundledBooksTests.cs`); the apps download built books from the bucket `readthestupidtext-downloads`.
- About six independent path builders and many hard-coded paths read `content/dino` (C# `Books.ContentRoot()`, tests, `.mjs`, `.py`, `.ps1`, skills, agents). No setting overrides the folder. So the folder path stays the same and only where its files come from changes.
- A Git LFS object id is the SHA-256 of the file. `BookHash.Of` uses that id for high-res files, so a fingerprint list that stores SHA-256 gives the same book hash and no store book republishes.
- Vendor documentation, checked 2026-12-18 (`library-docs`):
  - R2 has no object versioning (`developers.cloudflare.com/r2/api/s3/api/`). It has bucket locks by key prefix, with an indefinite retention (`wrangler r2 bucket lock add <bucket> <name> <prefix> --retention-indefinite`, `developers.cloudflare.com/r2/buckets/bucket-locks/`). `PutObject` accepts `If-None-Match: *` (`.../r2/api/s3/conditional-operations/`). A write key very likely can delete too (the docs list `DeleteObject` under "Write" and do not say otherwise), so the lock is the protection, not the key.
  - R2 prices: 10 GB-month free, then $0.015 per GB-month, egress free (`.../r2/pricing/`). `wrangler r2 object put` sends one object per call, so bulk work uses the S3-compatible API.
  - GitHub: Actions on standard runners is free for a public repo, and checking out a second, private repo does not change that (`docs.github.com/en/actions/concepts/billing-and-usage`). GitHub recommends a deploy key over a personal token for one repo (`docs.github.com/en/actions/concepts/security/compromised-runners`).
  - History erase: `git-filter-repo --sensitive-data-removal --invert-paths --path <folder>` then `git push --force --mirror`; pull-request refs and cached views are removed only by GitHub Support; clones keep their copy (`docs.github.com/en/authentication/keeping-your-account-and-data-secure/removing-sensitive-data-from-a-repository`). How LFS objects are purged is not described there.

**Decisions (owner, 2026-12-18: "I agree with all the recommendations. Plan them and implement right away"):**
1. Text (stories, translations, book settings) goes in a new private GitHub repo. Audio and pictures go in a private Cloudflare bucket, each file stored under a fingerprint of its contents. The private repo keeps one list per book saying which fingerprints belong to it.
2. One command downloads the content into the same folder the tests read today. The public repo stops tracking that folder and records only which content version it needs. The pipeline runs the same command with a read-only key.
3. Three layers against deletion: bucket files are add-only (a changed file gets a new fingerprint and the old one stays); the pipeline's key can add and read but not delete; a weekly job copies everything to a second place.
4. The books are erased from the public repo's history as the last step, after the new setup has run tests and one release successfully, and after a full private copy of the repo as it is now is kept.
5. Accepted assumptions: pull request #2200 (Slice 664 part A, Italian) merges as it is and Italian moves with the other books; store-listing and marketing pictures stay in the public repo.

6. The plan as written (parts A to F, the design below and the planning session's own choices) is accepted. (owner, 2026-12-18, after reading the plan summary: "ok, agree with the plan. ship it")
7. Parts B to F are built by the wave loop (`run-all-waves`), not by the planning chat. (owner, 2026-12-18: "yes, let the waves build it.") Two steps stay with the owner: the read-only bucket key for part C (Cloudflare dashboard), and the go for the history erase in part F, given in the owner's own message that turn.
8. Replaces the first sentence of decision 7: one interactive session builds parts B to F one after the other; no night run is started meanwhile. (owner, 2026-12-18: "build all the slices 1 by 1. I will not run the night run. you just build this one.") The go for the history erase in part F still needs the owner's own message.

**Design (decided by the planning session, 2026-12-18; accepted by the owner in decision 6):**
- Private repo `elinsoft-ltd/dino-content`. Its tree is the `content/dino` tree: every `.json` and `.md` file at the same relative path (audio `manifest.json` files included), plus one `files.json` per book listing each binary file (`path`, `sha256`, `size`). Binary files are ignored by its `.gitignore`.
- Private bucket `dino-content-source`, key `sha256/<first two hex>/<sha256>`. An indefinite bucket lock on the prefix `sha256/`. Every upload sends `If-None-Match: *`.
- `content/dino` in a working copy is a clone of the private repo at the pinned commit, with the binary files placed beside the text. The public repo ignores the folder. So every reader and every writer keeps its path.
- `content.lock` at the public repo root holds the private repo commit the code is built and tested against. A content change shows in the public repo as a one-line change of that file.
- One tool, `tools/dino/content/content.mjs`: `pull` (clone or fetch at the pin, download binaries; `--include <glob>` for a subset, as the LFS `--include` pulls do today), `push` (hash new or changed binaries, upload, rewrite `files.json`, commit on a branch of the private repo, open its pull request, write the new commit to `content.lock`), `import --from-ref <ref>` (take a tracked `content/dino` tree of this repo into the store; repeatable), `verify` (every listed fingerprint exists in the bucket with the listed size; with `--deep` the bytes hash to it).
- Binaries are kept once per machine in a cache under the primary checkout's git folder (`git rev-parse --git-common-dir`), so each worktree links or copies from it and does not download again.
- The private repo runs no workflows of its own. Checks run in the public repo against the pin, which may point at a commit on a private branch before that branch merges.
- Second place for the weekly copy: a second bucket `dino-content-backup` written by a weekly workflow, and the machine cache above holds a full copy after `pull --all`. No new vendor account.
- No app code changes, so there is no Android or iOS task and no device check.

**Not moved (stays public):** `docs/store-listings/**`, `docs/marketing/**`, `docs/books/**` (picture logs), `book-plan.md`, the committed test books under `src/Dino/DinoReader.App/Resources/Raw/testbooks/`. The free books' built files in the public bucket `dino-free-files` stay public by design (`worker/CLAUDE.md:30-34`).

**Rules this slice keeps:** `.github/CLAUDE.md:174` (a package version is never reused; `meta.json` last), `.github/CLAUDE.md:203` (audio reaches R2 only through check-audio's verdict), `worker/CLAUDE.md:31` (the high-res pack needs real files), `src/Dino/DinoReader.App/CLAUDE.md:36` (a book is content only), `tools/CLAUDE.md:81` (the picture log stays in `docs/books/<stem>/`).

**A. The private store exists and holds a full, verified copy**
**Touches, part A:** `tools/dino/content/**` (new), `.github/workflows/tools-selftests.yml`
**Waits for:** none
- [x] **A1.** Create the private repo `elinsoft-ltd/dino-content` (trunk `main`, auto-delete of merged branches) and the bucket `dino-content-source` with the indefinite lock on `sha256/`. Create an R2 key limited to that bucket for writing and one for reading only; store both with `manage-secrets`.
  *A1 state, 2026-12-18 (coordinator, read back live):* repo `elinsoft-ltd/dino-content` (private, empty, auto-delete of merged branches on) and bucket `dino-content-source` with lock `keep-fingerprints` (prefix `sha256/`, indefinite) exist. **Still open: the two bucket-only R2 keys (write, read-only).** No stored Cloudflare token may create tokens (403 on the account token permission groups), so the keys must be made in the dashboard by the owner or with a token that has the permission; until then `content.mjs` takes S3 credentials from `DINO_CONTENT_R2_ACCESS_KEY_ID`, `DINO_CONTENT_R2_SECRET_ACCESS_KEY` and `DINO_CONTENT_R2_ACCOUNT_ID` in the environment, supplied by the coordinator for the real run. Store both keys with `manage-secrets` once they exist.
- [x] **A2.** `content.mjs import --from-ref origin/main`: upload every binary under its fingerprint (skip one already there), write each book's `files.json`, commit text and lists to the private repo. LFS files are fetched as real files first.
- [x] **A3.** `content.mjs verify --deep`, and unit tests for the list format, the key layout and "an existing fingerprint is never uploaded again" (run by a step in `tools-selftests.yml`).
  *Corrected 2026-12-18 by the coordinator: this repo has no `select-tests.mjs`.*
  *A3 state, 2026-12-18:* the unit tests (list format, key layout, an existing fingerprint is never uploaded again) exist in `tools/dino/content/content.test.mjs` and run in a step of `tools-selftests.yml` (29/29 pass). `verify --deep` has not run against the real bucket (no keys yet), so the box stays open.
  *Later state, 2026-12-18 (supersedes the A1 and A3 states above; ticked):*
  - A1: the lock rule `keep-fingerprints` was read back 2026-12-18: enabled, prefix `sha256/`, indefinitely. The two bucket-only keys were made in the dashboard on 2026-12-18 (account tokens `dino-content-source-write`, Object Read & Write, and `dino-content-source-read`, Object Read only; no expiry) and tested live: both list the bucket, the read key is refused a write (403), the write key wrote and deleted a test object outside `sha256/`, and both are refused on `readthestupidtext-downloads` (403). The import ran on the owner's PC with the stored `CF_BUILD_TOKEN` as S3 credentials (access key id = token id, secret = SHA-256 of the token, per developers.cloudflare.com/r2/api/tokens/).
  - A2: built `tools/dino/content/` (`content.mjs`, `importer.mjs`, `layout.mjs`, `source.mjs`, `store.mjs`). Real import of `origin/main` at 14fab5622 on 2026-12-18: 28,473 files in 20 books; 743 text files (14,449,899 bytes) to the private repo; 27,730 binary files (1,971,453,147 bytes, 27,692 distinct fingerprints) to the bucket; "uploaded 27026 (1832597245 bytes), already there 704". Private repo `main` is commit 0be7eef (765 files: 743 text, 20 `files.json`, `.gitignore`, `.gitattributes`). The run took about 88 minutes: about 40 for the LFS fetch and hashing, about 48 for the upload at roughly 400 files a minute.
  - A3: `verify --deep` on 2026-12-18: "20 books, 27692 fingerprints listed, 27692 in the bucket, 0 in the bucket and not listed" and "every listed fingerprint is in the bucket and its bytes hash to it", exit 0. Text check by the coordinator: 423 text files have the same git object id in the private repo and in the public repo at 14fab5622; the other 320 are the audio `manifest.json` files, which the public repo stores as LFS pointers, and each one's SHA-256 in the private repo equals the pointer's oid (0 mismatches). Unit tests: `node --test "tools/dino/content/*.test.mjs"` 29 pass; `.github/scripts` tests 728 pass; actionlint on `tools-selftests.yml` exit 0.

**Changed while building (part A):** tests run by a step in `tools-selftests.yml` (this repo has no `select-tests.mjs`); `import` gives each ref its own branch `import/<ref>-<commit>`; a `--book` filter and `--dry-run` were added; any file with a non lower-case extension is refused. `.gitattributes` with `* -text` is written into the private repo so git never changes a text file's bytes (promoted from `reviews/s675a-high.md` #8).

## Review (part A)
- `D:\ReadTheStupidText-worktrees\reviews\s675a-high.md` (high). Its header says 4 important; five findings (#1 to #5) are marked important in the file. Fixed: #1 verify refuses a missing, empty or fingerprint-less folder and a fingerprint listed with two sizes; #2 upper-case extension refused before any upload; #3 `--repo-dir` checked (exists, top folder of a clone, origin is `elinsoft-ltd/dino-content`) before any upload or write; #4 an empty tree, unknown `--book` or odd file mode is refused before any upload; #5 a re-run in the same clone no longer fails on "nothing to commit"; #8 `.gitattributes`. Small ones #6, #7, #9, #10, #11 are listed below, not fixed.
- `D:\ReadTheStupidText-worktrees\reviews\s675a-medium.md` (medium, check pass on the fixes). 1 important: #1 the clean-tree check missed ignored files and `writeStoreTree` deleted the book folder (data loss); fixed with `--ignored` in the clean check. Its small findings #2 to #7 are listed below, not fixed.
- review read: D:\ReadTheStupidText-worktrees\reviews\s675a-high.md findings 11/11 "An import that finds nothing still succeeds."
- review read: D:\ReadTheStupidText-worktrees\reviews\s675a-medium.md findings 7/7 "The clean-tree check cannot see ignored files"
- Suite run: `s675a-suite.txt` ends with `fail 0`.
- *From review:* every important finding was fixed; the medium #1 fix (`--ignored`) is checked by `D:\ReadTheStupidText-worktrees\reviews\s675a-check.md` (0 important) and the CI run of PR #2208.

#### Not yet verified (part A)
- [session] The new `tools-selftests.yml` step has not run on GitHub (it runs on PR #2208).
- [session] The tests added for the review fixes were not run against the pre-fix code.

#### For CLAUDE.md (for the index pass)
- `tools/CLAUDE.md`: "`tools/dino/content/content.mjs import` uploads to a bucket whose `sha256/` prefix is locked forever: run `--dry-run` first, and only against a clean clone of `elinsoft-ltd/dino-content`." (Slice 675: docs/plan/slices/675-dino-book-content-private-store.md)

#### Small review findings (not fixed)
(`reviews/s675a-high.md`; finding 8 was promoted and fixed as `.gitattributes` with `* -text`.)
- tools/dino/content/store.mjs:63 An upload carries no integrity check and an existing key of the same size is trusted.
- tools/dino/content/layout.mjs:83 The list format allows paths that collide on a case-insensitive or normalising file system.
- tools/dino/content/source.mjs:26 Import reads only the tracked tree, so files that `.gitignore` excludes but a working folder holds never reach the store.
- tools/dino/content/content.mjs:108 The origin match checks only the last two path segments, never the host, and not the push URL. (`reviews/s675a-medium.md` #2)
- tools/dino/content/content.mjs:126 A re-run is safe only in the same clone. (`reviews/s675a-medium.md` #3)
- tools/dino/content/content.mjs:117 The "top folder of a clone" test compares `resolve()` strings; git prints `D:/x`, the user may type `d:\x`, a junction or an 8.3 name, so a real clone is refused (the safe direction). (`reviews/s675a-medium.md` #5)
- tools/dino/content/content.mjs:135 `git add -A -- <book>` treats the book name as a pathspec, so `[`, `*` or `:(` in a book folder name change what is staged. (`reviews/s675a-medium.md` #6)
- tools/dino/content/layout.mjs:62 `assertLowerCaseExtension` also refuses binaries with an upper-case extension (`Cover.JPG`), though the ignore rules only matter for text files; one such file aborts a whole import (before any upload, so safe). (`reviews/s675a-medium.md` #7)
- tools/dino/content/content.mjs:125 A failed `git fetch origin` is swallowed, and the base comes from local refs. (`reviews/s675a-medium.md` #4)
- .github/workflows/tools-selftests.yml:290 `npm ci` runs on every pull request touching `tools/**`, though the tests never load the SDK.
- tools/dino/content/importer.mjs:54 After one upload task throws, `Promise.all` rejects at once but the other pool workers keep taking items.

**B. One command fills the same folder**
**Touches, part B:** `tools/dino/content/**` (new), `content.lock` (new)
**Waits for:** A
- [x] **B1.** `content.lock` with the commit from A2. `content.mjs pull` fills a folder from the pin, with `--include`, the machine cache, and a loading line per step (what it downloads, how many of how many).
- [x] **B2.** `content.mjs push`, as in the design, refusing to run when a listed file is missing on disk (so a partial folder never drops files from a list).
- [x] **B3.** Proof: `pull` into an empty scratch folder, then compare with the tracked `content/dino` of the same commit: every file byte-identical, none missing, none extra.

**Built (part B, 2026-12-19):** `pull.mjs`, `push.mjs`, `lock.mjs` (reads and writes `content.lock`) and `repo.mjs` (git helpers, the placed-files record and the pending-push record). B3 was read live with the read-only key: 28,473 of 28,473 tracked files of 14fab5622 identical, 0 missing, 0 different; 22 extra files are the store's own (20 `files.json`, `.gitignore`, `.gitattributes`). 27,692 objects, 1,907,268,386 bytes, 8.5 minutes into an empty cache.

**How it behaves (parts C and D build on this):**
- `--dir` has no default. `pull` refuses a folder that holds files tracked by the public repo, so `--dir content/dino` is refused until part D removes them.
- `pull` takes the S3 credentials from the write-key names only (small finding #9): part C maps the read-only secrets onto those names, or adds a fallback.
- `pull` records in the clone's `.git` (`content-pull-placed`) the fingerprint it last placed for each path. It overwrites a file only when its bytes match that record or the current list, and removes one only when they match the record; anything else is a local edit and is refused by name.
- `push` takes only `.m4a`, `.jpg`, `.json` and `.md`, skips known scratch files by name, and never pushes `main`. A new file type needs a change of that list first.
- `push` refuses a file that came from an older pin (after a one-book pull or an interrupted one) and says to run a full pull. A push that stopped halfway is finished by running it again.

## Review (part B)
- `D:\ReadTheStupidText-worktrees\reviews\s675b-high.md` (high). 4 important, all fixed: #1 scratch files uploaded for good, #2 a re-run after a failed push reported success, #3 a refused pull had already moved the clone, #4 dropped files stayed and came back with the next push. #6 (a deleted book folder not staged) was promoted and fixed.
- `D:\ReadTheStupidText-worktrees\reviews\s675b-medium.md` (medium, check pass on the fixes). 2 important, both fixed: #1 the re-run could push `main` or a merged branch, #2 an interrupted pull followed by a push brought the old files back.
- `D:\ReadTheStupidText-worktrees\reviews\s675b-check.md` (medium, only those two fixes). 1 important: #1 a one-book pull followed by a push could undo newer changes in the other books. It was the third finding with one cause, so that part was redesigned around the placed-files record.
- `D:\ReadTheStupidText-worktrees\reviews\s675b-check2.md` (medium, only the redesign). 1 important, fixed: #1 a pull run after a push that had stopped halfway overwrote the pushed edit on disk; `pull` now refuses until the push is finished.
- `D:\ReadTheStupidText-worktrees\reviews\s675b-check3.md` (medium, only that guard). 1 important, fixed: a leftover push record whose branch is no longer checked out blocked every later pull; the guard now counts only a push whose branch is checked out.
- `D:\ReadTheStupidText-worktrees\reviews\s675b-check4.md` (medium, check pass on the last guard fix). 0 important, 0 small.
- review read: D:/ReadTheStupidText-worktrees/reviews/s675b-check4.md findings 0/0 "Small findings: none."
- Tests: `node --test "tools/dino/content/*.test.mjs"` 63 pass, 0 fail.

#### Not yet verified (part B)
- [session] `push` has not run against the real store (fakes and local git repos only). D4 runs it on one real change.
- [session] The tests added for the review fixes were not run against the code before the fix.

#### Small review findings (part B, not fixed)
- high #5: a push branch starts from HEAD, so a second push in the same folder stacks on the first branch.
- high #7: a symlinked folder in the private repo, or a listed path equal to a text file, is not refused by `pull`.
- high #8: `--commit` is not checked as a 40-character id, and `--repo-url` is printed as given.
- high #9: `pull` has no read-key variable names (part C settles it).
- high #10: answered by the B3 numbers above.
- medium #3: edits to files at the private repo's root are not staged by `push`.
- medium #4: `--overwrite` does not cover a locally changed file that the new list dropped.
- medium #5: a resumed push ignores a different `--branch` without saying so.
- check #2 to #4: the push branch name is not required to start with `content/`; the lock path comes from the current folder's repo; a resumed branch is not compared with the remote.
- check #5, check2: a first pull that fails leaves a folder that must be deleted before trying again.
- check2: a locally edited file is refused even when the new pin did not change it; `push` has no outdated-file check in a folder that has no placed-files record.

**C. The pipeline and the tests read from the store**
**Touches, part C:** `tools/dino/content/**`, `content.lock`, `.github/actions/dino-content/**` (new), `.github/workflows/dino-store.yml`, `.github/workflows/tools-selftests.yml`, `.github/workflows/tests.yml`, `.github/workflows/dinoreader.yml`, `.github/workflows/dino-book-store-products.yml`, `.github/workflows/public-name.yml`, `.github/workflows/packs.yml`, `.github/workflows/site-checks.yml`, `.github/scripts/ship-targets.mjs`, `.github/scripts/ship-targets.test.mjs`, `.github/scripts/site-checks-needed.mjs`, `.github/scripts/check-audio-record.mjs`, `tools/dino/DinoReader.BookBuilder/BookHash.cs`, `tools/dino/DinoReader.BookBuilder/HighResPack.cs`, `tests/Dino/DinoReader.Tests/**`, `.claude/merge-gate.json`
**Waits for:** B
**Design of part C (building session, 2026-12-19; it replaces the first wording of C1 to C3 where they differ):**
- **No deploy key.** The organisation `elinsoft-ltd` has deploy keys switched off (GitHub answers 422 "Deploy keys are disabled for this repository"), and that setting stays as it is. The pipeline needs one credential only: the read-only R2 key, in the Actions secrets `DINO_CONTENT_R2_READ_ACCESS_KEY_ID`, `DINO_CONTENT_R2_READ_SECRET_ACCESS_KEY` and `DINO_CONTENT_R2_ACCOUNT_ID` (set 2026-12-19).
- **The text is in the bucket too.** Every text file of a private commit (`.json`, `.md`, each `files.json`) is also stored under its fingerprint, and a *text index* (sorted JSON, `{ version, commit, files: [{ path, sha256, size }] }`) is stored the same way. `content.lock` holds two lines: the private commit, and the fingerprint of its text index. A lock with only the commit still parses (a PC pull works from it); the bucket route refuses it by name.
- `push` uploads the text and the index before it writes the lock. `content.mjs publish-text [--commit <sha>] [--dry-run]` does the same for a commit that is already in the private repo. The coordinator runs it on the real store, never an agent: an agent uses fakes only, because nothing under `sha256/` can be deleted.
- **`content.mjs pull --from-bucket`** (what CI runs) needs no git access to the private repo. It reads the index by the lock, writes every text file, places the binaries that match `--include`, and writes a Git LFS pointer file (the same bytes Git LFS writes) for every other listed binary. So a job sees the same folder as a checkout without an LFS pull gives today, and the C# and Python readers, `check-schema` and `BookHash` need no new branch. `push` already refuses pointer files; a test covers a stub.
- `content.mjs` takes the write-key names, and for `pull`, `verify` and `changed` falls back to the read-only names.
- **`content.mjs changed --base <ref>`** prints the changed content paths (`content/dino/<book>/...`, with added, changed or deleted) between the lock at `<ref>` and the lock on disk, by comparing the two text indexes and the `files.json` lists they name. Paths only, never content.
- **Nothing switches over in part C.** The pin is older than `main` (the second Gingerbread review and Polish came later), so reading from it now would put live books back. The shared step `.github/actions/dino-content` picks the route itself: while `content/dino` is tracked (`git ls-files` finds files) it does today's Git LFS pulls with the same include patterns; when it is not tracked it runs the bucket pull. Part D's removal switches every workflow at once, and then deletes the old route.
- **No content in an Actions cache on the bucket route.** A cache of a public repo can be read by a pull request from a fork. Downloads from R2 are free, so the bucket route downloads each time. Today's high-res LFS cache stays on the LFS route and goes with it in part D.
- Secrets are not given to pull requests from forks; on one, the bucket route stops with a message that says so.
- `dino-store.yml` runs `git diff` and `git checkout` on `content/dino/<book>/audio-cast.json`. On the bucket route that folder is in no git repo, so the step compares with, and puts back, a copy taken before the command.

- [x] **C1.** The tool: text and text index in the bucket, the two-line `content.lock`, `publish-text`, `pull --from-bucket` with pointer stubs, `changed`, the read-only key names. The shared step (`.github/actions/dino-content`) with both routes; each workflow that reads content uses it in place of its LFS pulls (manifests only, per book and language audio, high-res).
- [x] **C2.** A test shows the same `BookHash` for the same book with real files, with LFS pointers and with the stubs `pull --from-bucket` writes.
- [x] **C3.** `ship-targets.mjs` maps a change of `content.lock` to `dinostore` (and to what `content/dino/**` maps today), with the changed book folders read from `content.mjs changed`; `check-audio-record.mjs` and `site-checks-needed.mjs` follow, and so do the path filters of the workflows that name `content/dino/`; `.claude/merge-gate.json` treats `content.lock` as content.
- [x] **C4.** No job prints book text or uploads book files as an artifact of the public repo (artifacts and logs of a public repo are public): list every `upload-artifact` and log step that carries content and remove or narrow it.
- [x] **C5.** Proof on the branch: the workflows pass on the LFS route with the same result as before; and a job that deletes the tracked folder first, pulls from the bucket and then runs the content tests and the read-only compare with the live store passes. Books that differ only because the pin is older than `main` are named; part D repeats the proof after its import and before the removal. (done 2026-12-19, see the two `content-from-bucket` runs under *Built*)

**Built (2026-12-19):**
- Tool: text index, two-line lock, `publish-text`, `pull --from-bucket`, `changed` (exit 3: the base has no two-line lock), read-only key names.
- Only `audio/**` and `high-res/**` are Git LFS files today. Pictures, covers, characters, inside and quick files are ordinary git files that `BookHash` reads, so the shared step always places those for real on the bucket route and writes pointer stubs for audio and high-res only.
- `ship-targets.mjs` maps `content.lock` to `dinostore` and does not expand it into book folders, because nothing there uses them (differs from C3's wording).
- The live-store compare (`compare-live-store.mjs`) compares each book's version from the public `/api/stories` list; the content hash needs a write-capable token, so it is not used.
- `hide-book-text.mjs` hides every line of `check-audio` it does not know as safe. A failing `DinoReader.Tests` assertion can still print book text in a public log: not filtered.
- Real run on this PC: `publish-text` put 763 text files and the index of private commit 0be7eef90 in the bucket (764 uploaded, 0 already there). `pull --from-bucket` with the read-only key took 44 s: 763 text files, 566 real binaries (186 MB), 27,164 stubs. Compared by git blob id with `content/dino` at 14fab5622 (28,473 files): 28,153 identical, the other 320 are the `manifest.json` files fetched for real instead of as pointers, 0 missing, 20 extra (`files.json`).
- First `content-from-bucket` run (PR head 5fab192bc): the pull worked, then 420 of 6,568 Dino tests failed, because the pin named the books of 14fab5622, before Polish and Ukrainian (Slice 664 part B), and the code on `main` needs credits in 17 languages. The pin has to move whenever `main`'s books do.
- Second import, 2026-12-19: `content/dino` of `main` at 04a7ea740 (Polish, Ukrainian, three new books, the owner's second reviews) is private commit 6d3d8e92d on an `import/...` branch, dino-content PR #1 (open, not merged: the merge gate asks for a review because that repo has no `contentPaths` setting). `publish-text`: 969 text files (299 objects uploaded, 671 already there). `content.lock` names it.
- Second `content-from-bucket` run (PR head 51b95512e): passed. 969 text files, 655 real binaries, 35,464 stubs pulled in about 60 s; Dino tests 6,588 pass, 0 fail, 8 skipped; `check`, `check-schema` and `check-audio` pass. The live compare names 16 of 19 store books, each with a live version above its `book.json` version, which the release does on purpose.

## Review (part C)
- `D:\ReadTheStupidText-worktrees\reviews\s675c-high.md` (high). 3 important, all fixed: #1 a retry without a sleep in `pull.mjs` (the findings file places it in `frombucket.mjs:110`, `placeDownloads`), #2 book text leaking through `hide-book-text.mjs`, #3 `check-audio-record.mjs` passing when the moved paths could not be read.
- review read: D:/ReadTheStupidText-worktrees/reviews/s675c-high.md findings 6/6 "a pull killed outright (runner cancel, SIGKILL) leaves a non-empty folder with no record"
- `D:\ReadTheStupidText-worktrees\reviews\s675c-check.md` (check pass on the fixes).
- The check pass found 1 important regression, fixed: `content-lock-paths.mjs` `readChanges` read `content.mjs changed` with spawnSync's default 1 MiB buffer, so a large pin move gave status null and `check-audio-record.mjs` refused a correct pull request. Both spawns of `check-audio-record.mjs` and `readChanges` now use `CHILD_MAX_BUFFER_BYTES` (256 MiB), and an error from the child is named by its code.
- Second check file: `D:\ReadTheStupidText-worktrees\reviews\s675c-check2.md`.
- Third check file, after the new pin and the merge of `main`: `D:\ReadTheStupidText-worktrees\reviews\s675c-check3.md`.
- Skipped: no important finding skipped.

#### Small review findings (part C, not fixed)
- check #2: `content-lock-paths.mjs:53` `readChanges` logs "treating every content path as changed" even where check-audio-record then fails; print it only in the CLI `main`.
- check #3: `check-audio-record.mjs:72` a head `content.lock` with only the commit line makes `content.mjs changed` exit 1 and the message blames the read key; add "or the lock has no text index (run publish-text)".
- check #4: `hide-book-text.mjs:26` `FILE` accepts only `name.ext` of letters, digits, `_`, `-`; another dot or a space hides the whole "clip file(s) missing" line.
- check #5: `pull.mjs:210` `placeFiles` has its own inline default sleep beside `DEFAULT_RETRY_SLEEP` (and `textindex.mjs:22` a third); export one.
- check #6: `hide-book-text.mjs:99` every unknown stderr line is hidden, so an unhandled .NET exception leaves only `<line hidden>` lines in the public log (accepted trade-off of failing closed).
- high #4: `textindex.mjs:104` uploads the index in the same pool as the files it lists, so an interrupted publish can leave an index before all its files.
- high #5: `changed.mjs:46` `textSide` drops every text path ending in `/files.json`, not only `<book>/files.json`.
- high #6: `frombucket.mjs:183` writes the placed record only in `finally`, so a pull killed outright leaves a folder the next `--from-bucket` refuses.

#### For CLAUDE.md (for the index pass)
- In `.github/CLAUDE.md` (or `tools/CLAUDE.md`): A workflow that reads `content/dino` goes through `.github/actions/dino-content`; never an own `git lfs pull` of it. (Slice 675: docs/plan/slices/675-dino-book-content-private-store.md)

**D. The public repo stops carrying the books**
**Touches, part D:** `content/dino/**`, `content.lock`, `.gitignore`, `.gitattributes`, `.lfsconfig`, `.github/workflows/**`, `.github/actions/dino-content/**`, `.github/scripts/**`, `.claude/skills/**`, `.claude/agents/**`, `tools/dino/**`, `tools/test-targets.ps1`, `tests/Dino/DinoReader.Tests/**`
**Waits for:** C
**Content freeze (owner's question, 2026-12-18):** content merges to `main` stay open through parts A, B and C. They stop when D1 starts and reopen, through `content.mjs push`, when D4 has passed. Before D1 the session building part D tells the owner the freeze starts. Right before D2 merges it compares the `content/dino` tree of `origin/main` with the commit D1 imported: if they differ, it runs the import again first.
**Design of part D (building session, 2026-12-19; it splits D into two pull requests):**
- **D-prep (branch `feat/s675d`): everything that must work without the folder, built while the folder is still tracked.** Items D0 and D3, plus the list below. After it merges nothing changes for anyone: the folder is still there and every tool works with it tracked or not.
- **D-removal (branch `feat/s675d2`): the removal only.** D2 and D0b, a moved `content.lock` if the books changed, nothing else. It is separate because GitHub matches a workflow's path filter against the first 300 changed files only, and the removal has about 37,000.
- **Credentials on this PC.** `content.mjs` takes a key from the environment first; when it is missing there, from the secrets store file (`DINO_CONTENT_SECRETS_FILE`, default `D:/secrets/dinoreader/secrets.env`, only when that file exists), reading only the five `DINO_CONTENT_R2_*` names. It never prints a value. So a writing routine types one command and no key handling.
- **One sentence replaces every `git lfs pull` of the books:** `node tools/dino/content/content.mjs pull --dir content/dino --include "content/dino/<book>/audio/**"`. The hints in `BookBuilder`, the tests, `upload-store-story.ps1`, `generate.py`, `make-video.mjs`, the promo tools, the skills and the agents say that. While the folder is tracked `pull` refuses it, and its message names `git lfs pull` for that case. Say "pointer", not "Git LFS pointer", where the text names the file itself.
- **The state on `main` of a book is no longer in this repo's git.** A tool that reads `origin/main:content/dino/...` (`render_all.py` `main_version`, and any other the builder finds) reads it from this repo while the folder is tracked, and otherwise from the clone that `content/dino` is (`pull` makes it a clone of `elinsoft-ltd/dino-content`): the commit that `content.lock` of `origin/main` names. A failed read raises, as today.
- A tool that commits, adds, restores or diffs book files with this repo's git is changed to the clone's git or to `content.mjs push`. `tools/test-targets.ps1` and `ship-targets.mjs` (local mode) must still pick the Dino suites when only files under an ignored `content/dino` changed: `content.lock` is the signal, and `content.mjs push` writes it.
- A test that needs the books and finds no `content/dino` folder fails with one line naming the pull command, not with a stack trace per book.
- **Rule texts** (`.github/CLAUDE.md`, `tools/CLAUDE.md`, `tests/CLAUDE.md`, `worker/CLAUDE.md`, `src/Dino/DinoReader.App/CLAUDE.md`, README) are listed below for the index pass, not edited on the branch.

**Unfinished book work in other working copies (read 2026-12-19, 04:50 UTC; none of it is on `main`, none of it belongs to this session, never edit those folders):** `old-books-batch2` (goldilocks, billy-goats-gruff, good-enough; a session was drawing in it at that minute), `old-books-batch1` (gingerbread-man, three-little-pigs, tortoise-and-hare; last change 2026-12-18 23:08), `good-enough-spoken-title` (good-enough Farsi audio), `fa-sound-words-2` (the newer redo of #2183). After the removal such work reaches the books through `content.mjs push`, never through a merge to `main`. The history rewrite of part F cannot run while any of them is unsaved.

- [ ] **D0 (from part C).** `release-shared.yml` calls `dinoreader.yml` without passing the three content secrets: pass them before D2, or the bucket route has no key there.
- [ ] **D0b (from part C).** Drop the LFS route of `.github/actions/dino-content` and the high-res LFS cache in `dino-store.yml` after the removal.
- [ ] **D1.** Bring the store up to date: `import` again from `origin/main` (Italian from #2200 and anything merged since), and convert each open content pull request (#2183, #2168, #2169, #2170 on 2026-12-18; reread the list) with `import --from-ref <its branch>` onto a private branch, pinned from its public branch.
- [ ] **D2.** Remove `content/dino` from the public repo's tip, ignore the folder, drop its LFS lines from `.gitattributes`, `.lfsconfig` and `packs.yml`.
- [ ] **D3.** The writing routines end with `content.mjs push`: `create-dino-story` and the Dino agents say so in place of "commit the book files"; the slice file lists for `update-docs` the rule lines for `.github/CLAUDE.md` (the stale 510 MB line, the LFS line) and `tools/CLAUDE.md`, and the README section "Book content".
- [ ] **D4.** Proof: a fresh worktree plus `content.mjs pull` passes the Dino test suite; one real content change (a one-word fix in one translation) goes through `push`, a pin change and `dino-store.yml`, and the live store's `meta.json` shows the new hash for that book only.

**E. Nothing is deleted: the lock, the keys and the weekly second copy**
**Touches, part E:** `.github/workflows/dino-content-backup.yml` (new), `tools/dino/content/**` (new)
**Waits for:** A
- [ ] **E1.** Bucket `dino-content-backup` with the same lock. A weekly workflow copies every object the backup lacks and mirrors the private repo (a bundle file) into it, then runs `verify` against both buckets. It fails loudly when a count differs.
- [ ] **E2.** Restore drill, read from live data: delete is refused on a locked object in each bucket (the refusal text is recorded); one book is rebuilt in a scratch folder from the backup bucket alone and is byte-identical.

**F. The books leave the public repo's history**
**Touches, part F:** `content/dino/**`
**Waits for:** D, E
- [ ] **F1.** Keep a full private copy of the repo as it is: a mirror clone with all LFS objects pushed to a new private repo `elinsoft-ltd/ReadTheStupidText-archive-2026-12`, checked by commit count and LFS object count.
- [ ] **F2.** With no open pull request and the owner's go in that turn (a force-push to `main`; the standing merge authorization does not cover it): `git-filter-repo --sensitive-data-removal --invert-paths --path content/dino` on a fresh clone, compare the tip's tree with `origin/main` (identical), `git push --force --mirror`, then re-create every local worktree.
- [ ] **F3.** Send GitHub Support the request the docs describe (repo, pull request count, first changed commits, the orphaned LFS objects file from the filter-repo output) and add the *Watch* line below to `plan.md` in the index pass.

*Watch (for `plan.md` Outstanding work, added by F3):* GitHub Support purges cached views, pull-request refs and LFS objects of `content/dino`. Read with `gh api repos/elinsoft-ltd/ReadTheStupidText --jq .size` and by opening an old commit link of a book file (must be 404). When it fires: note the date here.

**Verification:** A3, B3, C5, D4 and E2 above, each read from live data. After F2: `git log --all --oneline -- content/dino | wc -l` prints 0 on a fresh clone, and `gh api repos/elinsoft-ltd/ReadTheStupidText --jq .size` is recorded before and after.

**Cost note (planning session's estimate from the measured sizes and the R2 price page):** about 1.9 GB of binaries for 20 books in 15 languages. At 200 books and 22 languages that is roughly 28 GB per bucket, about $0.27 a month for the first bucket and about $0.42 for the backup.
