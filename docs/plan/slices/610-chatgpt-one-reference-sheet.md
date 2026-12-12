# Slice 610: send ChatGPT one reference sheet, not five pictures

**Product:** Dino

> Plan-cleanup check 2026-12-11: keep open. Item 3 is built (commit 088683a7b on origin/main fde3c5e9d). Items 1, 2 and 4 are still unbuilt: `git ls-tree origin/main` finds no `reference-sheet.ps1`, and `.claude` has no "panel 1" wording (dino-cover SKILL.md line 48 still says "Image 1"). No outside waits; the attachment-limit reset (Dec 12) is not a wait inside the work, item 4 can use any account with capacity. User's words on attachments found 2026-12-10: ChatGPT said free accounts get 3 file uploads a day, which is why this slice exists.
**Touches:** `.claude/agents/chatgpt-draw.md`, `.claude/skills/chatgpt-picture/SKILL.md`, `.claude/agents/dino-story-illustrator.md`, `.claude/skills/create-dino-story/prompts.md`, `.claude/skills/dino-cover/SKILL.md`, a new `.claude/skills/create-dino-story/reference-sheet.ps1` and its test `.claude/skills/create-dino-story/reference-sheet.test.mjs`, `.claude/skills/create-dino-story/check-chatgpt-brief.mjs` and its test `.claude/skills/create-dino-story/check-chatgpt-brief.test.mjs` (a brief that attaches the sheet must pass the checker)

*Built 2026-12-12, merged as PR #1921 (643b9356e, 2026-12-12T01:10Z). Items 1-3 built; item 4's script test done, the live ChatGPT comparison is open in `docs/plan/unverified.md`.*

**Claim:** draft PR opened 2026-12-12 by run-all-waves night 2026-12-12-0031 (items 1, 2 and 4).

## Why

2026-12-11: the Love from Seagull Island cover could not be drawn on either free ChatGPT account: both said "You've reached the limit for file attachments ... try again Dec 12". Each try sent 5 reference pictures (a style page, three character sheets, the line-up). The owner then drew a picture on one of these accounts with no attachment, so it still had picture capacity. Free accounts allow only a few attachments a day, so attachments run out long before pictures.

## Decisions

- Before a ChatGPT draw, the illustrator puts its reference pictures side by side on one labelled sheet (Image 1, Image 2, ... written above each), so a picture uses one attachment.
- The prompt refers to "panel 1", "panel 2" and so on, in place of "Image 1".
- **One chat for 3-4 pictures of the same book** (owner, 2026-12-11: "for chatgpt, I think it is ok not to open a new thread every time. lets try using the same one over and over. it is not like gemini who remembers the old image and shove wrong stuff into the context. maybe try 3-4 images with the same thread if tehy are from the same book"). The references are attached once, in the first message; the next pictures of that book are asked in the same chat with no new attachments, and a new chat starts after 4 pictures or for another book.
- When a limit is reached, the report quotes ChatGPT's own alert text and says whether it is the attachment limit or the picture limit (Slice 608).

## Work

- [x] 1. `reference-sheet.ps1 <out.jpg> <a.jpg> <b.jpg> ...`: one JPEG sheet, panels in a row or grid, a number above each, at most 2048 px on the long side (built 2026-12-12; at most 6 panels).
- [x] 2. The illustrator and `dino-cover` build the sheet and attach only it; the *Draw with ChatGPT* template in `prompts.md` names the panels.
- [x] 3. chatgpt-draw takes `chat: same <url>` in its brief and answers the chat's URL; the illustrator keeps one chat per book for up to 4 pictures (`create-dino-story` SKILL.md and `prompts.md` say so for ChatGPT; Gemini keeps a new chat).
  Built (2026-12-11): `chatgpt-grab.js` `__chatgptDraw(prompt, n, 'same')` sends a follow-up in a chat that already has messages and grabs only the picture after the newest user message (a new chat still refuses; same with no message refuses); `chatgpt-draw.md` takes `chat: same <url>`, answers `| chat <url>` on SAVED, logs the real chat url as `-Chat`, and a same chat is one account only (a switch or another page answers `FAILED same chat`); `check-chatgpt-brief.mjs` accepts `chat: same` (no attach, follow-up prompt; outside the Touches line, needed or every same-chat brief fails the template check); illustrator, SKILL.md, prompts.md, `dino-cover` and `chatgpt-picture` say one chat per book for up to 4 ChatGPT pictures; extension manifest 1.1.0 -> 1.2.0, helper hash `30b7c00c`. Needs extension Reload + ChatGPT tab reload. Items 1, 2 and 4 stay open.
- [x] 4. (script tested; live comparison moved to docs/plan/unverified.md) Test the script (done), then draw one picture with the sheet and compare it with a 5-attachment picture of the same book (the live comparison is not done: see *Not yet verified*).
  Built (2026-12-12): items 1 and 2 (`reference-sheet.ps1`; its test is `reference-sheet.test.mjs` run by `node --test`, the style of the other skill scripts, on the real Ali Baba reference pictures; illustrator, `dino-cover` and `prompts.md` say "panel N"). Script test of item 4 done. **Not yet verified:** the live ChatGPT picture with the sheet next to a 5-attachment picture (needs the owner's Chrome). `check-chatgpt-brief.mjs` accepts a brief whose one `attach` is `refsheet-<page>.jpg` (in the out or the book's folder, named for the brief's page, a non-empty JPEG, never the cover or a cand-*; the template, medium-word and cover guards still run on the prompt). **Open:** the checker cannot see the panels' sources (the brief has no field for them), so it does not verify that panel 1 is a Gemini page; the illustrator does that when it builds the sheet. The sheet script takes at most 6 panels.

## Review

Findings files: `D:\ReadTheStupidText-worktrees\reviews\610-high.md`, `D:\ReadTheStupidText-worktrees\reviews\610-medium.md`, `D:\ReadTheStupidText-worktrees\reviews\610-medium-check.md`; suite run: `D:\ReadTheStupidText-worktrees\reviews\610-suite.md`.

#### Not yet verified

- [chrome] One ChatGPT picture drawn with the single reference sheet, compared with a 5-attachment picture of the same book (item 4's live half). Needs the owner's Chrome and a ChatGPT account with picture capacity, and the extension Reload (and ChatGPT tab reload) from item 3 first.

#### From review

- Skipped #6 (`D:\ReadTheStupidText-worktrees\reviews\chatgpt-same-chat-high.md`): "With `chat: same <url>` the template first sentence and the Image 1 checks are skipped, and nothing checks that the prompt carries "as in the pictures above", Sizes or Keep out, nor that the chat url and the 4-picture count match the book's picture log." - a follow-up prompt is free text (the book chat already holds the references and Sizes), so a fixed template check would only reject good prompts; the medium-word check still runs.
- Skipped #1 (`D:\ReadTheStupidText-worktrees\reviews\610-medium.md`): "A brief with a refsheet skips checkFirstAttach and checkLaterAttach, so panel sources are never checked (panel 1 an accepted Gemini page, rest from characters/)." - the panel sources cannot be known from the brief; already recorded as Open in this slice.
- Skipped #4 (`D:\ReadTheStupidText-worktrees\reviews\610-medium.md`): "Pictures drawn as loaded, EXIF orientation ignored; panel height sized from the single tallest aspect so mixed aspects waste space; no warning when a panel falls under the ~650 px that prompts.md promises (6 panels is about 666 px rows)." - speculative for the Gemini/ChatGPT pictures this takes (no EXIF rotation, similar aspects).
- Skipped #6 (`D:\ReadTheStupidText-worktrees\reviews\610-medium.md`): "New checker paths untested: sheet plus a second attach, sheet outside out/book folder, wrong page name, non-JPEG sheet, chat: same with a sheet." - the checker paths are covered in check-chatgpt-brief.test.mjs; the Ali Baba skip is the same as the sibling script tests.
- review read: `D:\ReadTheStupidText-worktrees\reviews\610-medium-check.md` findings 6/6 "Sheet briefs skip the page/characters checks; a sheet built from cover/back cover/cand-*/wrong page passes"
- Skipped #1 (`D:\ReadTheStupidText-worktrees\reviews\610-medium-check.md`): "Sheet briefs skip the page/characters checks; a sheet built from cover/back cover/cand-*/wrong page passes" - the brief carries no field naming the panel sources, so the checker cannot confirm panel 1 is a Gemini page or that no cover/cand is inside the composite; the same limit is recorded Open in this slice (two review rounds), and accepting the sheet by name, folder and JPEG header is the designed trade-off.
- Skipped #2 (`D:\ReadTheStupidText-worktrees\reviews\610-medium-check.md`): "`pageFromOwner` falls back to text after the last hyphen when owner lacks" - nit, a speculative edge case (hyphenated page name with no stem) for pictures this pipeline names itself.
- Skipped #3 (`D:\ReadTheStupidText-worktrees\reviews\610-medium-check.md`): "`SHEET_NAME` accepts `.jpeg` but `checkSheetFile` wants" - nit, the script always writes `.jpg`, so a `.jpeg` sheet is never produced here.
- Skipped #4 (`D:\ReadTheStupidText-worktrees\reviews\610-medium-check.md`): "`isInside` is textual: no symlink/junction resolution, and" - nit, the out and book folders are made by the pipeline and hold no symlinks or `..sheets` folders.
- Skipped #5 (`D:\ReadTheStupidText-worktrees\reviews\610-medium-check.md`): "No check that OutFile differs from an input picture, no extension check;" - nit, the illustrator passes a fresh `refsheet-<page>.jpg` path, never an input picture.
- Skipped #6 (`D:\ReadTheStupidText-worktrees\reviews\610-medium-check.md`): "System.Drawing ignores EXIF orientation; a rotated JPEG appears sideways and" - nit, Gemini and ChatGPT pictures carry no EXIF rotation (same reason as the skip of 610-medium.md #4).
