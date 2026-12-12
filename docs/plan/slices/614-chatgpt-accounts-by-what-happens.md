# Slice 614: ChatGPT drawing judges accounts only by what happens, never by names it is given

**Product:** Dino

*Built, merged as PR #1895.*
**Kind:** tooling
**Touches:** `.claude/agents/chatgpt-draw.md`, `.claude/agents/dino-story-illustrator.md`, `.claude/skills/create-dino-story/` (chatgpt-inflight.ps1, check-chatgpt-brief.mjs, a new account-state file and script, chatgpt-grab.js only if needed), `.claude/skills/chatgpt-picture/SKILL.md`, their tests under `tools/` or `tests/`.

## Why

Owner, 2026-12-11, after a cover run stopped for 1.5 hours: the drawing helper read the elinsoft-2 account as "elinsoft support", the illustrator's brief said `avoid account: Elinsoft`, so the agent took the healthy account for the blocked one and stopped without drawing.

> "why the fuck do you care about the fucking account names?! the tool should read 2 accouts and see if they hit a limit. then just say that one is locked! it should not care about the name, if the account is free or anything else. it should also not take the accoutn neame from you! it should always check both by itself and mark them by the name it sees itself! it should always see the problems by doing the action and hitting the wall, not simply by warnings on the page. for example, by uploadind an image, it should see that there is a fucking 429, then it can say ok! I am fucking blocked from uploaded more! or by generating picutre, and then seeing that it fails because of limit, then reports that generation failed because of limit and it resets on x."

Earlier the same day the owner also set: never stop while an account is untried; stop only when both accounts are confirmed out, and record when each is free next.

## Decisions

1. **No account name comes in from outside.** Briefs carry no `avoid account`, no `account:` choice; the brief checker refuses either line. (A same chat still needs the account the chat was opened with: that comes from the tool's own state file, never from the caller.)
2. **The tool keeps its own account state.** A state file (git-ignored, under the repo's `tmp/` or the skill folder) lists each account the profile menu shows, keyed by the name the tool itself reads there, with: `ok`, or `blocked <uploads|pictures>` plus the time it saw it, the evidence (HTTP status and path, or ChatGPT's reply text) and the reset time when ChatGPT gave one. Plan tier (Free, Go, Plus) and whether an account is "free" do not matter and are not stored.
3. **Only a failed action marks an account blocked.** An upload whose own HTTP call answers 400 or more (e.g. 429 on `claim_and_finish`) blocks uploads on that account; a picture request that ChatGPT answers with a limit ("out of images ... try again at <time>") blocks pictures, with that reset time. Warnings, banners and toasts never mark anything and never stop anything.
4. **Pick and switch by state.** Before drawing, the tool skips any account whose block has not reset, uses the current account if it is not blocked, else switches to one that is not; after a failed action it marks the account and switches to the next not-blocked one and tries again. A wrong or empty name read never stops a picture: it still tries the action.
5. **Stop only when every listed account is blocked** for what this picture needs, and then answer one line listing each account (the name the tool saw), what it is blocked on, the evidence and the reset time. The illustrator reports that line word for word and stops; no other path stops a group for account reasons.
6. **Nothing is written into the primary checkout.** Owner, 2026-12-11: "are you fucking changing stuff on the main branch instead of the fucking worktree?" (a drawing run had appended `docs/books/three-little-pigs/picture-log.jsonl` in `D:\ReadTheStupidText`, which then blocked the main checkout's update once the same file merged). A run that has no worktree of its own (cover ideas, chatgpt-picture) writes its picture-log rows to its own work folder; the install PR copies them into the book's log. `chatgpt-draw` and `gemini-step.ps1` refuse a log path inside the primary checkout.
7. The illustrator stops passing `avoid account` and stops its own once-only switch rule for `LIMIT attachments`; chatgpt-draw does the switching.

## Work items

1. [x] Account-state file and a small script to read/mark/clear entries (expired blocks count as ok), with tests.
2. [x] `chatgpt-draw.md`: steps 3-5 use the state (pick, switch, mark on a failed upload or a limit reply, retry on the next account, stop only when all are blocked); remove `avoid account` and any rule that stops on a name read; keep the in-flight marker, lock and one-account-at-a-time rules.
3. [x] `check-chatgpt-brief.mjs`: refuse `avoid account`; a same-chat brief takes its account from the state/SAVED line as today but never from a caller-chosen name.
4. [x] `dino-story-illustrator.md` and `chatgpt-picture/SKILL.md`: remove `avoid account` and the illustrator-side switch; the final LIMIT line is relayed word for word.
5. [x] Tests green; no change that needs the owner to reload the Chrome helper unless unavoidable (if it is, say so in the slice).

## Built (2026-12-11)

- New `chatgpt-accounts.mjs` (+ test): one state file per user shared by every worktree, `~/.dino/chatgpt-accounts.json`, written atomically and never inside a primary checkout (round 1 review #9; override `--file` or `$CHATGPT_ACCOUNTS_FILE`); `pick` / `mark` / `ok` / `list` / `report`. A block with no reset time given expires by itself (uploads 1 h, pictures 12 h); a clock time or "in N hours" in ChatGPT's words is read as the reset.
- `chatgpt-draw.md`: new section *Accounts by what happens*; steps 1, 3, 4, 5, 6, 7 use it; `avoid account` and the `tried` list are gone; a `LIMIT:` of `__chatgptHealth()` is ignored as a warning. Brief checker refuses `avoid account`, and `account:` without `chat: same`, and a worktree or `log folder` that is a primary checkout. Illustrator and `chatgpt-picture` stop passing accounts and switching.
- Decision 6: `picture-log.ps1` takes `-LogFolder <dir>` and a `check` verb and refuses (exit 1) any log path inside a primary checkout (its `.git` is a folder); `gemini-step.ps1` passes `-LogFolder` through (a refused row is a `LOG WARNING`, the save still succeeds); `chatgpt-draw` runs `picture-log.ps1 check` before opening a tab.
- The Chrome helper `chatgpt-grab.js` changed once (round 1 review #1): `__chatgptDraw` no longer returns `LIMIT:` from a page banner before sending, and a limit is read only from the reply after the send. Medium review changed it again (a limit is read only from the reply turn, `__chatgptHealth` reports a banner as `OK | NOTICE: ...`). Its `chatver` is now `b6a78691`; after merge and a fast-forward of the primary the owner presses Reload at `chrome://extensions` and reloads the ChatGPT tabs.
- Known: the state file is per worktree, so two runs in different worktrees each learn blocks by hitting them (correct, only repeats one failed call); `$CHATGPT_ACCOUNTS_FILE` can point both at one file.
- `tools/dino/book-preview/build-preview.test.mjs` "Slice 496 #3" fails on `origin/main` too (not this slice).

## Not yet verified

- A live run where one account is really blocked and the tool switches by itself.
