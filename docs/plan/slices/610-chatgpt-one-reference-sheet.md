# Slice 610: send ChatGPT one reference sheet, not five pictures

**Product:** Dino

> Plan-cleanup check 2026-12-11: keep open. Item 3 is built (commit 088683a7b on origin/main fde3c5e9d). Items 1, 2 and 4 are still unbuilt: `git ls-tree origin/main` finds no `reference-sheet.ps1`, and `.claude` has no "panel 1" wording (dino-cover SKILL.md line 48 still says "Image 1"). No outside waits; the attachment-limit reset (Dec 12) is not a wait inside the work, item 4 can use any account with capacity. User's words on attachments found 2026-12-10: ChatGPT said free accounts get 3 file uploads a day, which is why this slice exists.
**Touches:** `.claude/agents/dino-story-illustrator.md`, `.claude/skills/create-dino-story/prompts.md`, `.claude/skills/dino-cover/SKILL.md`, a new `.claude/skills/create-dino-story/reference-sheet.ps1` and its test `.claude/skills/create-dino-story/reference-sheet.test.ps1`

**Claim:** draft PR opened 2026-12-12 by run-all-waves night 2026-12-12-0031 (items 1, 2 and 4).

## Why

2026-12-11: the Love from Seagull Island cover could not be drawn on either free ChatGPT account: both said "You've reached the limit for file attachments ... try again Dec 12". Each try sent 5 reference pictures (a style page, three character sheets, the line-up). The owner then drew a picture on one of these accounts with no attachment, so it still had picture capacity. Free accounts allow only a few attachments a day, so attachments run out long before pictures.

## Decisions

- Before a ChatGPT draw, the illustrator puts its reference pictures side by side on one labelled sheet (Image 1, Image 2, ... written above each), so a picture uses one attachment.
- The prompt refers to "panel 1", "panel 2" and so on, in place of "Image 1".
- **One chat for 3-4 pictures of the same book** (owner, 2026-12-11: "for chatgpt, I think it is ok not to open a new thread every time. lets try using the same one over and over. it is not like gemini who remembers the old image and shove wrong stuff into the context. maybe try 3-4 images with the same thread if tehy are from the same book"). The references are attached once, in the first message; the next pictures of that book are asked in the same chat with no new attachments, and a new chat starts after 4 pictures or for another book.
- When a limit is reached, the report quotes ChatGPT's own alert text and says whether it is the attachment limit or the picture limit (Slice 608).

## Work

- [ ] 1. `reference-sheet.ps1 <out.jpg> <a.jpg> <b.jpg> ...`: one JPEG sheet, panels in a row or grid, a number above each, at most 2048 px on the long side.
- [ ] 2. The illustrator and `dino-cover` build the sheet and attach only it; the *Draw with ChatGPT* template in `prompts.md` names the panels.
- [x] 3. chatgpt-draw takes `chat: same <url>` in its brief and answers the chat's URL; the illustrator keeps one chat per book for up to 4 pictures (`create-dino-story` SKILL.md and `prompts.md` say so for ChatGPT; Gemini keeps a new chat).
  Built (2026-12-11): `chatgpt-grab.js` `__chatgptDraw(prompt, n, 'same')` sends a follow-up in a chat that already has messages and grabs only the picture after the newest user message (a new chat still refuses; same with no message refuses); `chatgpt-draw.md` takes `chat: same <url>`, answers `| chat <url>` on SAVED, logs the real chat url as `-Chat`, and a same chat is one account only (a switch or another page answers `FAILED same chat`); `check-chatgpt-brief.mjs` accepts `chat: same` (no attach, follow-up prompt; outside the Touches line, needed or every same-chat brief fails the template check); illustrator, SKILL.md, prompts.md, `dino-cover` and `chatgpt-picture` say one chat per book for up to 4 ChatGPT pictures; extension manifest 1.1.0 -> 1.2.0, helper hash `30b7c00c`. Needs extension Reload + ChatGPT tab reload. Items 1, 2 and 4 stay open.
- [ ] 4. Test the script, then draw one picture with the sheet and compare it with a 5-attachment picture of the same book.

#### From review

- Skipped #6 (`D:\ReadTheStupidText-worktrees\reviews\chatgpt-same-chat-high.md`): "With `chat: same <url>` the template first sentence and the Image 1 checks are skipped, and nothing checks that the prompt carries "as in the pictures above", Sizes or Keep out, nor that the chat url and the 4-picture count match the book's picture log." - a follow-up prompt is free text (the book chat already holds the references and Sizes), so a fixed template check would only reject good prompts; the medium-word check still runs.
