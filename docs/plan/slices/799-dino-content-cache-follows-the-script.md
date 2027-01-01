### Slice 799: The book content cache stays in this repo, whatever folder a pull is started from

**Product:** Dino

*Built 2027-01-01, PR #2953 (the merge follows).*

**Untried:** none: the new test runs a pull from an unrelated repo's folder

**Analytics:** none: a developer tool only, nothing a user of an app sees changes

**Touches:** `tools/dino/content/pull.mjs` (under 10 lines), `tools/dino/content/pull-push.test.mjs` (over 20 lines), `docs/plan/slices/799-dino-content-cache-follows-the-script.md` (under 20 lines)

**Starts after:** none.

**Waits for:** none

## Why

A pull started from another repo's folder (for example ClaudeSkills) does not find the book files already on this PC. It downloads them again into that repo's `.git` folder: a second copy of the same files. ClaudeSkills Slice 625a saw such a copy of 3.3 GB.

## What is known (read on `origin/main` at 4936e23f1, 2027-01-01)

- `runPull` in `tools/dino/content/pull.mjs` sets `cacheDir: deps.cacheDir ?? join(gitCommonDir(process.cwd()), CACHE_FOLDER)`. `CACHE_FOLDER` is `dino-content-cache`.
- `gitCommonDir` (`source.mjs`) runs `git rev-parse --git-common-dir` in the folder it is given. In a worktree that is the main checkout's `.git`.
- `runPull` is the only place that names the cache folder. It hands it to the own-folder pull and to the linked pull. `pull --from-bucket` (CI) uses no such cache.
- The only command line caller of `runPull` is `content.mjs pull`. The tests that call `runPull` pass `deps.cacheDir`.
- No other script under `tools/` works out the cache folder.
- The default lock file also comes from the current folder (`lockFileOf` in `lock.mjs`). So from a repo with no `content.lock`, a pull needs `--commit` or `--lock`.

## Decisions

Decided by this session:

- The default cache folder comes from the repo that holds `pull.mjs`: `gitCommonDir` of the script's own folder. A worktree's script still gives the main checkout's `.git`, so all worktrees keep one cache.
- `--dir`, the default lock file and the shared books folder stay as they are. They say which folder and which version to fill, not where downloads are kept.
- An extra copy already on a PC is not removed here. ClaudeSkills Slice 625a item A6 does that.

## Work

1. [x] Probe (the smallest run that shows it): the test of item 3, run before the fix. Result: it fails. The pull started in the unrelated repo looked for the files in that repo's `.git/dino-content-cache` (not there), found nothing, and went to the bucket (`missing environment variables: DINO_CONTENT_R2_READ_ACCESS_KEY_ID ...`, no credentials in the test), instead of the tool repo's cache that already held all 3 files. The unrelated repo's `.git` held no `dino-content-cache` yet only because the run died before its first download; with credentials it would have written one there.
2. [x] `pull.mjs`: the default cache folder is worked out from the script's own folder, not from `process.cwd()`.
3. [x] Test: a copy of the tool sits in a temporary repo whose cache already holds the files, and a worktree of that repo holds a second copy of the tool. The real command line `pull` is started with an unrelated repo as the current folder, once with each copy. Both runs take the files from the first repo's cache, and the unrelated repo's `.git` gets no `dino-content-cache`. No `deps.cacheDir`, no bucket, no real credentials, and nothing is written to this checkout's cache.

## Verification

- `node .github/scripts/test-map.mjs run`.
- Windows, at 030f96939: exit 0; 3 groups run (scripts-node, scripts-node-owner, tools-node), 0 skipped, 2368 test cases.
- The new test fails without the fix and passes with it (cloud run, Linux); it passes on Windows too.
- In the cloud's Linux session 13 tools-node tests failed; that session reported the same 13 fail on `origin/main` without this change.

*Changed while building:* nothing in behaviour. The cloud session wrote the code and test but could not start the `code-review-pass` agent, so review, checks, docs and merge ran on the PC.

#### From review

- review read: `reviews/s799-medium.md` findings 1/1 "a pull run with GIT_DIR set still caches in that other repo" (level medium, Important findings: 0)
- Skipped #1 (`reviews/s799-medium.md`): "a pull run with GIT_DIR set still caches in that other repo" - small findings are listed, not fixed; the old current-folder code behaved the same.

#### Small review findings (not fixed)

- tools/dino/content/pull.mjs:368 a pull run with GIT_DIR set still caches in that other repo (reviews/s799-medium.md #1)
