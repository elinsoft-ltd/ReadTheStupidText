### Slice 727 — Dino: book content is shared and linked into a worktree, copied only when a worktree changes books

**Product:** Dino

*In progress (wave 2026-12-24), draft PR.*

*New 2026-12-24, owner's ask in a session on a full D: drive; built by that interactive session the same day, so no night run picks it; no outside waits.*

**Untried:** none

**Analytics:** none: developer tooling only, no screen, button or choice a user sees.

**Touches:** `tools/dino/content/shared.mjs` (new) (over 20 lines), `tools/dino/content/shared.test.mjs` (new) (over 20 lines), `tools/dino/content/pull.mjs` (over 20 lines), `tools/dino/content/content.mjs` (under 20 lines), `tools/dino/content/push.mjs` (under 20 lines), `tools/dino/content/pull-push.test.mjs` (under 20 lines), `.gitignore` (1 line), `.claude/test-map.json` (under 20 lines), `tools/CLAUDE.md` (under 20 lines), `tests/CLAUDE.md` (under 20 lines), `.claude/skills/create-dino-story/SKILL.md` (under 20 lines), `.claude/skills/farsi-review-book/SKILL.md` (under 20 lines), `.claude/skills/reader-schema-bump/SKILL.md` (under 20 lines), `.claude/agents/dino-story-illustrator.md` (under 20 lines), `tools/dino/premade-audio/README.md` (under 20 lines)

## Why

Owner, 2026-12-24: "there is no point in dupllicating the media in the code. they are there to be tested. can we instead use a global place and somehow link it to the worktree instead of copying by defualt ?the only time we need to copy would be the time we change the content and would need to work with a different version of content that the worktree need to work on actuvely".

Read on this PC that day:

- `content\dino` in the worktree `s720c` held 3.81 GB for 24 books: 3.29 GB in 41,367 `.m4a` clips, 0.49 GB in 1,072 `.jpg` pictures, the rest text. D: (98.5 GB) had 3.9 GB free with four such worktrees.
- The machine cache `<primary .git>/dino-content-cache/sha256` already holds each of those files once. `placeFiles` (`tools/dino/content/pull.mjs:276`) copies them again into every worktree.
- Nothing fills `content/dino` when a worktree is made; an agent runs the plain pull before the Dino tests (`tests/CLAUDE.md:32`). The tests and the app build write nothing there (read by grep, not by a run).
- Branches hold different content versions: `content.lock` is tracked per branch, and `push` and `publish-text` move it (`tools/dino/content/push.mjs:290`, `publishtext.mjs:53`). A pull moves the folder to the branch's version (`pull.mjs:150-161`).
- Several book tools write into an existing file (BookBuilder `Books.cs:308`, `AudioPacks.cs:285`; `after-save.ps1 -Copy`).

## Probe, run 2026-12-24 in a scratch repo (git 2.53.0.windows.1, Node, this PC)

A folder link inside a worktree at the ignored path `content/dino`, pointing at a shared folder, then each way a worktree gets deleted or copied:

| Step | True folder symlink (`symlinkSync(..., 'dir')`) | Junction (`'junction'`) |
| --- | --- | --- |
| `git worktree remove --force` | shared folder untouched | **shared folder emptied** |
| Node `rmSync(recursive, force)` | untouched | untouched |
| `git clean -fdx` | untouched | untouched |
| `Remove-Item -Recurse -Force` (pwsh and 5.1) | untouched | untouched |
| Node `cpSync(recursive)` of the entry | copies the link, not the files | copies the link |
| `git ls-files -o -i` | one entry, `content/dino` | every file behind it |

Also: this PC can make a true folder symlink without elevation; git ignores it only with the pattern `/content/dino` (no trailing slash); `git -C content/dino rev-parse --show-toplevel` equals the link's real path.

So the link is a true folder symlink and never a junction: removing a worktree through a junction deletes the shared books.

## Decisions (owner, 2026-12-24: "ageed to alll", to the four suggested answers below)

1. One shared folder per content version, not one for everybody. A worktree links to the folder of the version its own `content.lock` names. The audio and pictures inside a shared folder are links to the one cache, so another version costs its text only.
2. A worktree gets its own folder by one explicit command, which the book-changing routines run first. Shared folders are read-only, so a routine that forgets it fails instead of changing everybody's books.
3. That own folder is a full real copy (the tools that write into a file would otherwise damage the cache).
4. The plain pull makes the link by default; an option on it gives the own copy. A shared version no worktree links to is deleted. The worktrees that exist today are left alone.

Decided by this session, 2026-12-24, from the probe: the link is a true folder symlink; when one cannot be made, the pull makes an own copy and says why. A junction is never made.

## Work

- [ ] 1. **Linked pull, end to end.** `content.mjs pull --dir content/dino` on a missing or empty folder, or on a link: build the shared folder for the pin when it is missing (`<git common dir>/dino-content-shared/<commit>/`: the private repo's clone at that commit, every listed binary as a hard link to the cache file, fetched into the cache first when absent; built under a temporary name and renamed, so two pulls at once cannot leave a half folder), mark its files read-only (not its `.git`, which tools fetch into), and make `content/dino` a true folder symlink to it. A link that points at another version is moved to the right one. `--include` and `--book` are accepted and print that a linked folder is always complete. `.gitignore` gains `/content/dino`. Tests: the link exists and resolves; a second worktree downloads nothing and adds under 1 MB; a changed pin moves the link; a hard link that cannot be made falls back to a copy inside the shared folder.
- [ ] 2. **Own copy.** `pull --own` gives a real folder as today's pull makes it (replacing a link, never touching what it pointed at); a plain pull on a real folder keeps today's behaviour, so an own copy stays an own copy. `push` (and any command that writes book files through `content.mjs`) refuses a linked folder with one line naming `pull --own`. When the symlink cannot be made the pull makes an own copy and prints why. Tests for each.
- [ ] 3. **Unused versions go.** At the end of a linked pull, and as `content.mjs shared --prune`: read every worktree of the repo (`git worktree list --porcelain`), collect where each `content/dino` link points, and delete each version folder none points at (clearing read-only first; never a folder being built). `content.mjs shared` alone lists the versions, their size on disk and which worktrees use each. Tests.
- [ ] 4. **It can never delete the shared books.** Tests that run the real commands on a real linked worktree in a temp repo: `git worktree remove --force`, `rmSync(recursive, force)`, `git clean -fdx` each leave the shared folder's files; a write into a shared file is refused; and a test that fails if any file under `tools/dino/content/` passes `'junction'` to a link call.
- [ ] 5. **Routines and rules.** Every routine that writes book files starts with `pull --own` instead of a pull with `--include`: `create-dino-story` (`SKILL.md`, `dino-story-illustrator.md`), `farsi-review-book`, `reader-schema-bump`, `tools/dino/premade-audio/README.md`; reading routines keep the plain pull. `tools/CLAUDE.md` (book content tools line) and `tests/CLAUDE.md:32` say: the plain pull links, `--own` copies, never make a junction and why. `.claude/test-map.json` covers the new test file.

## Verification

- `node .github/scripts/test-map.mjs run` picks the content tool tests; all pass.
- On this PC, in the slice's own worktree: note D: free space, run `npm ci --prefix tools/dino/content --ignore-scripts` then `node tools/dino/content/content.mjs pull --dir content/dino`; free space drops by under 400 MB (was about 3.8 GB); `content.mjs shared` lists one version used by this worktree.
- In that linked worktree the Dino content tests pass (`node .github/scripts/test-map.mjs run --group dino-content`).
- A second scratch worktree: the same pull adds under 1 MB; `git worktree remove --force` of it leaves the shared folder's file count unchanged.
- `pull --own` in a scratch worktree makes a real folder of about 3.8 GB, and `content.mjs push --dry-run` (or the push's own first check) no longer refuses.
