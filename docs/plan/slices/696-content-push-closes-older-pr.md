### Slice 696 — A newer content push closes the same slice's older content pull request
**Product:** Dino

*Built 2026-12-21, merged as PR #2330 (ad4db03d7) on 2026-12-21; the live check and the contentLock refusal are not yet verified (see Not yet verified).*

**Touches:** `tools/dino/content/push.mjs`, `tools/dino/content/content.mjs`, `tools/dino/content/supersede.mjs` (new), `tools/dino/content/supersede.test.mjs` (new), `tools/dino/content/pull-push.test.mjs`, `.claude/merge-gate.json`, `.github/CLAUDE.md`

**Untried:** none

**Why.** `content.mjs push` opens a pull request in the private `elinsoft-ltd/dino-content` and never closes an earlier one, and its body does not say which slice it belongs to. In the night of 2026-12-20 #7 (Romanian, 664f) and #9 (Turkish, 664e) were left open side by side and only #7's title told them apart. The review side of the same request is ClaudeSkills Slice 558.

**Decision** (recommended answer put to the owner 2026-12-21; owner: "agree to all 4. plan and implement it"): the push closes any older open content pull request from the same slice only, with a note naming the one that replaces it.

- [x] 1. `content.mjs push --slice <id>` (for example `664e`). Without it the id is read from the public repo's branch name (`feat/s664e` and `feat/s664e-2` both give `664e`); any other branch gives no id. The pull request's body gets one line `Slice: <id>` when there is an id.
- [x] 2. After the new pull request is open, every other open one in the private repo whose body has exactly the same `Slice: <id>` line and which is older (lower number) is closed with the comment `Replaced by <url>`. Its branch stays. No id: nothing is closed. A pull request with no `Slice:` line or another id is never closed. `--no-pr` and `--dry-run` close nothing. A failed close prints one warning with the pull request's address, and the push still succeeds and writes the lock.
- [x] 3. `.claude/merge-gate.json` gets `"contentLock": { "file": "content.lock", "repo": "elinsoft-ltd/dino-content" }`, read by ClaudeSkills Slice 558 part B (ignored before that merges).
  - The key is in the file, but ClaudeSkills Slice 558 part B is not merged (its plan row on `origin/main` is "planned", and no `contentLock` is read anywhere in ClaudeSkills `origin/main`), so the merge gate does not yet refuse a content merge on it.
- [x] 4. `.github/CLAUDE.md`, where the push is described: the `Slice:` line, the closing rule, and that the content pull request is reviewed and merged before the public one.
- [x] 5. Tests with an injected `gh`: same slice closed, other slice and unmarked left, `664e` never matches `664` or `664f`, a newer one left, no id, a failed close, branch names.

**Verification**
- `node --test` over `tools/dino/content/` green.
- Live: the next Turkish push (664e) carries `Slice: 664e` and leaves 664f's #7 open.

*Changed while building:* `--slice` is also refused with `--dry-run` (`MODE_CONFLICTS` in `content.mjs`). A malformed `--slice` is refused at the start of `runPush`, before any upload. A reused open pull request without the `Slice:` line gets it added to its body (existing text kept byte for byte) before anything is closed; one carrying another `Slice:` line is left alone and closes nothing. The branch id is read with `git -C <folder of content.lock> symbolic-ref`, only when `--slice` is absent, and the id with its source is printed before anything is closed. Non-list JSON from `gh` only warns.

*Verified:* `node --test supersede.test.mjs pull-push.test.mjs` in `tools/dino/content/`, 51 of 51 pass (check pass, 696-check.md). The test for #3 does guard the fix: with `olderOfSlice` moved back outside the try in a scratch copy it fails with a TypeError, with the fix it passes.

#### From review
- review read: D:/ReadTheStupidText-worktrees/reviews/696-high.md findings 9/9 "A malformed `--slice` is refused only inside `openAndSupersede`, after the upload, branch push, text and bundle are done"
- review read: D:/ReadTheStupidText-worktrees/reviews/696-check.md findings 3/3 "If `gh pr create` or the `gh pr list --head` lookup inside `openPullRequest` throws (gh signed out or offline)"
- Fixed #1 (696-high.md): tools/dino/content/push.mjs - pull-push.test.mjs "a malformed --slice is refused before the client, the branch or the lock is touched"
- Fixed #2 (696-high.md): tools/dino/content/supersede.mjs, push.mjs - pull-push.test.mjs "a reused open PR without the Slice line gets it added, the body kept byte for byte; another slice line is never replaced and closes nothing"
- Fixed #3 (696-high.md): tools/dino/content/supersede.mjs - pull-push.test.mjs "JSON from gh that is not a list only warns; the lock is still written"
- Fixed #4 (696-high.md): tools/dino/content/push.mjs - pull-push.test.mjs "the slice id comes from the branch of the worktree holding content.lock, not the process cwd; a detached head gives none"
- Skipped #5 (`reviews/696-high.md`): "small tools/dino/content/push.mjs:262 Closing is not tied to content: the new push replaces an older same-slice PR even when the new branch does not descend from the older PR's commit (two pushes of the same slice pulled from the same `content.lock`, different books or languages)." - small, not promoted; the slice design accepts "same slice replaces".
- Skipped #6 (`reviews/696-high.md`): "small tools/dino/content/supersede.mjs:60 `--limit 100` silently ignores open PRs beyond the first 100, and the `Slice:` line is matched in any open PR body, including a hand-written PR that quotes it." - small, not promoted.
- Skipped #7 (`reviews/696-high.md`): "small tools/dino/content/content.mjs:92 `--slice` together with `--no-pr` is accepted although nothing reads it in that mode (and a malformed value is never checked), while the USAGE sentence and MODE_CONFLICTS say an option the mode never reads is refused (`--slice` is refused with `--dry-run`)." - small, not promoted.
- Skipped #8 (`reviews/696-high.md`): "small tools/dino/content/pull-push.test.mjs:251 Tests that inject `openPr` but no `publicBranch` call the real `git rev-parse` of the test process, so PR bodies depend on the branch the suite runs on (a `feat/sNNN` worktree adds a `Slice:` line, CI's detached HEAD does not)." - small, not promoted (the branch is now read from the lock's folder, not the process cwd, which removes most of the dependence).
- Skipped #9 (`reviews/696-high.md`): "small .github/CLAUDE.md:173" - small, not promoted.
- Check pass (`reviews/696-check.md`): findings 1-4 of 696-high.md confirmed fixed, no important finding; its 3 small findings are listed below, not fixed.

#### Small review findings (not fixed)
- tools/dino/content/push.mjs:266 if `gh pr create` or the `gh pr list --head` lookup in `openPullRequest` throws (gh signed out or offline), the push throws before `writeLock`, leaving the lock on the old commit; not new, wrapping the call with a warning would resume cleanly (reviews/696-check.md #1)
- tools/dino/content/push.mjs:254 the slice id comes from whatever git repo holds the `--lock` file, so an odd `--lock` inside another repo's `feat/sNNN` worktree could close that number's PRs; the source is printed first (reviews/696-check.md #2)
- tools/dino/content/pull-push.test.mjs:296 no test for a `gh pr view` that prints non-JSON or `null` in `ensureSliceLine` (only warns when probed by hand) (reviews/696-check.md #3)

#### For CLAUDE.md
- `.github/CLAUDE.md` (already changed on this branch, line in the content-store paragraph): `content.mjs push` puts one `Slice: <id>` line in the `dino-content` pull request body (`--slice <id>`, else read from the public branch `feat/s<id>` or `feat/s<id>-2`) and closes every older open pull request there with exactly that line, comment `Replaced by <url>`; no id, `--no-pr` or `--dry-run` closes nothing. (Slice 696: docs/plan/slices/696-content-push-closes-older-pr.md) The sentence "The content pull request is reviewed and merged before the public one" is a process rule until ClaudeSkills Slice 558 part B reads `contentLock`; the index pass may word it that way (reviews/696-high.md #9).

#### For README.md
Nothing user-facing.

#### Not yet verified
- [chrome] Live: the next Turkish push (664e) carries `Slice: 664e` in the `elinsoft-ltd/dino-content` pull request and leaves 664f's #7 open; not run, needs a real push.
- [session] The `contentLock` refusal of a content merge by the merge gate is active only after ClaudeSkills Slice 558 part B is merged (not merged, plan row "planned"); until then nothing enforces the content-before-public merge order.
