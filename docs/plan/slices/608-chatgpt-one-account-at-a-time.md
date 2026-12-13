# Slice 608: one ChatGPT account in use at a time

**Product:** Dino

*Built 2026-12-11, merged as PR #1869 (433d70836).*

**Touches:** `.claude/skills/create-dino-story/chatgpt-inflight.ps1`, `.claude/skills/create-dino-story/chatgpt-inflight.test.mjs`, `.claude/agents/chatgpt-draw.md`, `.claude/agents/dino-story-illustrator.md`, `.claude/skills/chatgpt-picture/SKILL.md`

## Why

2026-12-11, the Seagull series covers. Two illustrators drew at once in the one Chrome. The Love from Seagull Island agent hit ChatGPT's
"limit for file attachments" on the new account while the X Marks agent was still working on that account. `WaitClear` answered `CLEAR` (the other
agent had not yet left its in-flight marker, which was written only right before sending). So it switched accounts, which changes ChatGPT for every
tab, then switched back again. The owner: "it probably cannot understand that changing a user profile in 1 tab will change it for all the tabs",
"make sure that the illustrator only users 1 profile at the same time", "if it gets 1 error for limit, it should wait the other parallel work finishes
it work then switch to the other profile. fix it if it is not the case".

## Decisions

- **A warning never blocks; only a failed step does** (owner, 2026-12-11: "the agent should not rely on pop up shit like that ! it should try uploading, writing the prompt and sending. if it fails on any steps, then it should report it."). ChatGPT showed an upload-limit warning on elinsoft-2 carried over from the other account; with 3 attachments the cover then drew fine. chatgpt-draw always uploads and sends, judges attachments only by the count, and answers `FAILED attach` with the page's words, never `LIMIT` or a switch for attachments.

- The in-flight marker is left at the start of a picture, before attaching, not only right before sending.
- `WaitClear` waits up to 9 minutes (one Bash call of 600 s). A marker counts for 10 minutes; older ones are a dead agent's. The agent refreshes its marker
  (re-`Mark`) in every WAITING pass and before the step 6 grab, so a live marker never goes stale.
- `WaitClear` never answers `CLEAR` while another marker is fresh, and an unreadable marker folder is `BUSY` (fail closed). On `CLEAR` it writes the caller's
  own marker. `Check <owner>` is the same look without waiting; chatgpt-draw runs it again after taking the lock and re-reads the current account (if
  someone else already switched, it does not switch again).
- At the end of the wait, or on any exit other than 0, a timeout or no answer, chatgpt-draw never switches: it answers `BUSY <account>: <reset> (not switched: <owners> still drawing)`,
  not `LIMIT`. The illustrator and `chatgpt-picture` wait about 5 minutes and start chatgpt-draw again for the same picture; only a `LIMIT` with no account left stops.
- A `LIMIT` answer names the kind and quotes ChatGPT's alert text: `LIMIT attachments <account>: <alert text>` ("reached the limit for file attachments") or
  `LIMIT pictures <account>: <alert text>` ("out of images"); `NONE LEFT` lists every account with its kind and text, never only the reset time (2026-12-11:
  both accounts showed the file-attachment limit, the owner then drew a picture with no attachment on one of them, and the report said only "LIMIT ... try again").
- The marker is left first thing in step 3 (before reading the account), again with the account, and `FAILED attach` runs `Clear`.

## Work

- [x] 1. `chatgpt-inflight.ps1`: `BUSY` with exit 3 in place of "switching anyway"; 900 s wait, 600 s freshness.
- [x] 2. Tests for `BUSY`, a 5-minute-old marker still counting, and the 10-minute dead-marker cut-off.
- [x] 3. `chatgpt-draw.md`: Mark at step 3 and 4 before attaching; the `BUSY` answer; one account at a time.
- [x] 4. Review fixes (`reviews/s608-high.md`): `Check` action, own marker on `CLEAR`, fail-closed folder read, 540 s wait, re-Mark in the WAITING loop and before the grab, `BUSY` answer in `chatgpt-draw.md`, `dino-story-illustrator.md` and `chatgpt-picture/SKILL.md` (these two files are now touched too), tests for each.

#### From review

- Medium pass (`reviews/s608-medium.md`) fixes: a `switching` marker that a first `Mark` waits for, a CreateNew lock around WaitClear and first Mark, BUSY retry cap of 4, Clear list after the first Mark, `svg` and `txt` narrowed in the merge gate (slice 609), account field kept for diagnostics.
- Skipped #7 (`D:\ReadTheStupidText-worktrees\chatgpt-one-account\reviews\s608-medium.md`): "Fail-closed test covers only a missing folder; no case for an unparseable/future-dated marker or Mark on an unwritable folder (exit 1, not 3)." - optional; an unreadable (not missing) folder cannot be made reliably on Windows, and the missing-folder test already covers the fail-closed path.
