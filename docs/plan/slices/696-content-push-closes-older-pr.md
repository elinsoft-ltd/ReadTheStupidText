### Slice 696 — A newer content push closes the same slice's older content pull request
**Product:** Dino

*Planned.*

**Touches:** `tools/dino/content/push.mjs`, `tools/dino/content/content.mjs`, `tools/dino/content/supersede.mjs` (new), `tools/dino/content/supersede.test.mjs` (new), `tools/dino/content/pull-push.test.mjs`, `.claude/merge-gate.json`, `.github/CLAUDE.md`

**Untried:** none

**Why.** `content.mjs push` opens a pull request in the private `elinsoft-ltd/dino-content` and never closes an earlier one, and its body does not say which slice it belongs to. In the night of 2026-12-20 #7 (Romanian, 664f) and #9 (Turkish, 664e) were left open side by side and only #7's title told them apart. The review side of the same request is ClaudeSkills Slice 558.

**Decision** (recommended answer put to the owner 2026-12-21; owner: "agree to all 4. plan and implement it"): the push closes any older open content pull request from the same slice only, with a note naming the one that replaces it.

- [ ] 1. `content.mjs push --slice <id>` (for example `664e`). Without it the id is read from the public repo's branch name (`feat/s664e` and `feat/s664e-2` both give `664e`); any other branch gives no id. The pull request's body gets one line `Slice: <id>` when there is an id.
- [ ] 2. After the new pull request is open, every other open one in the private repo whose body has exactly the same `Slice: <id>` line and which is older (lower number) is closed with the comment `Replaced by <url>`. Its branch stays. No id: nothing is closed. A pull request with no `Slice:` line or another id is never closed. `--no-pr` and `--dry-run` close nothing. A failed close prints one warning with the pull request's address, and the push still succeeds and writes the lock.
- [ ] 3. `.claude/merge-gate.json` gets `"contentLock": { "file": "content.lock", "repo": "elinsoft-ltd/dino-content" }`, read by ClaudeSkills Slice 558 part B (ignored before that merges).
- [ ] 4. `.github/CLAUDE.md`, where the push is described: the `Slice:` line, the closing rule, and that the content pull request is reviewed and merged before the public one.
- [ ] 5. Tests with an injected `gh`: same slice closed, other slice and unmarked left, `664e` never matches `664` or `664f`, a newer one left, no id, a failed close, branch names.

**Verification**
- `node --test` over `tools/dino/content/` green.
- Live: the next Turkish push (664e) carries `Slice: 664e` and leaves 664f's #7 open.
