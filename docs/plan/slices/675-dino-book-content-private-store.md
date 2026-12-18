# Slice 675 — Dino: book content moves out of the public repo into a private store (private repo for text, private bucket for audio and pictures)
**Product:** Dino

*Planned.*

**Touches:** `tools/dino/content/**` (new), `content.lock` (new), `content/dino/**`, `.gitignore`, `.gitattributes`, `.lfsconfig`, `tools/dino/DinoReader.BookBuilder/BookHash.cs`, `tools/dino/DinoReader.BookBuilder/HighResPack.cs`, `tests/Dino/DinoReader.Tests/**`, `.github/workflows/dino-store.yml`, `.github/workflows/tools-selftests.yml`, `.github/workflows/tests.yml`, `.github/workflows/dinoreader.yml`, `.github/workflows/dino-book-store-products.yml`, `.github/workflows/public-name.yml`, `.github/workflows/packs.yml`, `.github/workflows/site-checks.yml`, `.github/workflows/dino-content-backup.yml` (new), `.github/actions/dino-content/**` (new), `.github/scripts/ship-targets.mjs`, `.github/scripts/ship-targets.test.mjs`, `.github/scripts/site-checks-needed.mjs`, `.github/scripts/check-audio-record.mjs`, `.github/scripts/select-tests.mjs`, `.claude/merge-gate.json`, `.claude/skills/create-dino-story/**`, `.claude/agents/**`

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

**Design (decided by the planning session, 2026-12-18; not the owner's words):**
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
**Touches, part A:** `tools/dino/content/**` (new), `.github/scripts/select-tests.mjs`
**Waits for:** none
- [ ] **A1.** Create the private repo `elinsoft-ltd/dino-content` (trunk `main`, auto-delete of merged branches) and the bucket `dino-content-source` with the indefinite lock on `sha256/`. Create an R2 key limited to that bucket for writing and one for reading only; store both with `manage-secrets`.
- [ ] **A2.** `content.mjs import --from-ref origin/main`: upload every binary under its fingerprint (skip one already there), write each book's `files.json`, commit text and lists to the private repo. LFS files are fetched as real files first.
- [ ] **A3.** `content.mjs verify --deep`, and unit tests for the list format, the key layout and "an existing fingerprint is never uploaded again" (registered in `select-tests.mjs`).

**B. One command fills the same folder**
**Touches, part B:** `tools/dino/content/**` (new), `content.lock` (new)
**Waits for:** A
- [ ] **B1.** `content.lock` with the commit from A2. `content.mjs pull` fills a folder from the pin, with `--include`, the machine cache, and a loading line per step (what it downloads, how many of how many).
- [ ] **B2.** `content.mjs push`, as in the design, refusing to run when a listed file is missing on disk (so a partial folder never drops files from a list).
- [ ] **B3.** Proof: `pull` into an empty scratch folder, then compare with the tracked `content/dino` of the same commit: every file byte-identical, none missing, none extra.

**C. The pipeline and the tests read from the store**
**Touches, part C:** `.github/actions/dino-content/**` (new), `.github/workflows/dino-store.yml`, `.github/workflows/tools-selftests.yml`, `.github/workflows/tests.yml`, `.github/workflows/dinoreader.yml`, `.github/workflows/dino-book-store-products.yml`, `.github/workflows/public-name.yml`, `.github/workflows/packs.yml`, `.github/workflows/site-checks.yml`, `.github/scripts/ship-targets.mjs`, `.github/scripts/ship-targets.test.mjs`, `.github/scripts/site-checks-needed.mjs`, `.github/scripts/check-audio-record.mjs`, `tools/dino/DinoReader.BookBuilder/BookHash.cs`, `tools/dino/DinoReader.BookBuilder/HighResPack.cs`, `tests/Dino/DinoReader.Tests/**`, `.claude/merge-gate.json`
**Waits for:** B
- [ ] **C1.** A read-only deploy key on the private repo and the read-only R2 key as Actions secrets of the public repo. One shared step (`.github/actions/dino-content`) that runs `content.mjs pull` with the subset a job needs; each workflow that reads content uses it in place of its LFS pulls (manifests only, per book and language audio, high-res with its cache keyed by fingerprints).
- [ ] **C2.** `BookHash` and `HighResPack` read the fingerprint from `files.json` when the file is not an LFS pointer; a test shows the same hash for the same book both ways.
- [ ] **C3.** `ship-targets.mjs` maps a change of `content.lock` to `dinostore` (and to what `content/dino/**` maps today), reading the changed book folders from the private repo's diff between the old and new pin; `check-audio-record.mjs` and `site-checks-needed.mjs` follow; `.claude/merge-gate.json` treats `content.lock` as content.
- [ ] **C4.** No job prints book text or uploads book files as an artifact of the public repo (artifacts and logs of a public repo are public): list every `upload-artifact` and log step that carries content and remove or narrow it.
- [ ] **C5.** Proof on the branch: `dino-store.yml` by manual start reports zero books behind the live store; `tests.yml` and `tools-selftests.yml` pass with the tracked folder deleted in the job before the pull.

**D. The public repo stops carrying the books**
**Touches, part D:** `content/dino/**`, `.gitignore`, `.gitattributes`, `.lfsconfig`, `.github/workflows/packs.yml`, `.claude/skills/create-dino-story/**`, `.claude/agents/**`
**Waits for:** C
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
