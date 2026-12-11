# Slice 610: send ChatGPT one reference sheet, not five pictures

**Product:** Dino
**Touches:** `.claude/agents/dino-story-illustrator.md`, `.claude/skills/create-dino-story/prompts.md`, `.claude/skills/dino-cover/SKILL.md`, a new `.claude/skills/create-dino-story/reference-sheet.ps1` and its test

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
- [ ] 3. chatgpt-draw takes `chat: same <url>` in its brief and answers the chat's URL; the illustrator keeps one chat per book for up to 4 pictures (`create-dino-story` SKILL.md and `prompts.md` say so for ChatGPT; Gemini keeps a new chat).
- [ ] 4. Test the script, then draw one picture with the sheet and compare it with a 5-attachment picture of the same book.
