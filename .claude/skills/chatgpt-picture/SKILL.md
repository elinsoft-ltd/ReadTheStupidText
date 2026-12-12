---
name: chatgpt-picture
description: Draw any one picture that is not a Dino book page (an ad or flyer picture, a store image, a social post picture) in ChatGPT in the user's Chrome - a prompt, optional reference pictures and an output path go to the chatgpt-draw agent, then optionally a local Real-ESRGAN x4plus high-res copy. Free or paid ChatGPT accounts, never upgraded or paid for. Use from ad-builder and store-listing, or on "draw this with ChatGPT", "make a picture for ...". Slice 536.
---

# Draw any picture with ChatGPT

For a picture that is **not** a book page or cover (those go through `create-dino-story`). It uses what Slice 535 built: the Haiku agent `chatgpt-draw` (`.claude/agents/chatgpt-draw.md`), the helper `chatgpt-grab.js` and the signed-in accounts (Free or paid) the ChatGPT profile menu lists (no account is named here; Slice 597). Never Gemini; never upgrade or pay, never a request for a sign-in.

## Input

- the **prompt text** (written by you; the agent never rewords it), saved to a prompt file in your own scratch or pack folder;
- **reference pictures**, 0 or more (a cover, a style mock, a flag sheet);
- the **output path**, a `.jpg` outside any book folder (a pack or scratch folder);
- whether the brief wants **high resolution** and at what size (default for a print picture: yes).

## Flow

1. **Combine references when there is more than one (Slice 610).** Free accounts allow only a few file attachments a day, so several references go on ONE labelled sheet: `pwsh .claude/skills/create-dino-story/reference-sheet.ps1 <out folder>/refsheet-<page>.jpg <files in order>` (at most 6 panels, the out folder must exist), and the brief's `attach` is that one sheet, copied into the `upload folder` like any attach file.
2. **Start `chatgpt-draw`** (Haiku, one picture per start, own tab) with a non-book brief:

   ```
   CHATGPT-DRAW BRIEF
   kind: non-book
   owner: <short-name-no-commas>
   prompt file: <path>
   attach: <files, in order, or none>
   upload folder: <folder the session may read>
   out: <path>.jpg
   worktree: <worktree path>
   ```

   **One chat for up to 4 related pictures (Slice 610; owner, 2026-12-11):** for several pictures of one set (the same flyer family or ad, same references) the first brief carries the `attach` files; add `chat: same <url>` and `attach: 0` to the next ones (the url is the `| chat <url>` at the end of the first `SAVED` line), saying "as in the pictures above" in the prompt. At most 4 pictures in one chat, one account (a switch means a new chat with the attachments again). Unrelated pictures keep a new chat each.

   No `stem`, `page`, `group`, `backup` or `redo`: no line-70 overlay, no accepted-page guard, and a picture log only with an optional `log folder: <work folder>` line (see Limits). The agent answers one line: `SAVED <path> <bytes> | png <original> | account <name> | chat <url>`, `REFUSED <ChatGPT's words>`, `LIMIT <attachments|pictures> <account>: <evidence>, resets <time> / ...` (every listed account, what it is blocked on), `BUSY <account>: <reset> (not switched: <owners> still drawing)` or `FAILED <step>: <reason>`.
3. **Look at the picture yourself** (full size, word by word for any text the picture must carry). A fault: one new start with a corrected prompt in a new chat, at most 2 fix rounds; keep the best (a fix round can make text worse). Known flaws left go into the caller's notes, never hidden.
4. **High-res, only when asked, local, never Gemini** (owner, 2026-12-08: Gemini's redraw drifted). The picture is about 1024x1536 (or 1086x1448); enlarge the kept original png (`<out folder>/chatgpt-png/<newest>.png`) with Real-ESRGAN x4plus exactly as `.claude/skills/create-dino-story/prompts.md` *High-res copy* says: unzip the official `realesrgan-ncnn-vulkan-20220424-windows.zip` (xinntao/Real-ESRGAN v0.2.5.0) into the git-ignored `tmp/realesrgan/` when missing, then `tmp/realesrgan/realesrgan-ncnn-vulkan.exe -i <png> -o <work>/<name>.x4.png -n realesrgan-x4plus -s 4` (never the anime model; about a minute). Glance once for light halos around outlines; a clear halo fails the copy and the plain picture stays. Make a real JPEG of it with `chatgpt-png-to-jpg.ps1` and, when the brief names a size (e.g. 1792x2400), scale or crop to that size with a separate command; the high-res copy goes beside the plain one as `<name>-hires.jpg`.

## Limits (the same as the books)

- Accounts may be Free or paid (owner upgraded one to Go, 2026-12-11; never assume a count); never upgrade, never pay, never ask the owner to sign in.
- **Accounts are judged only by what happens (Slice 614; owner, 2026-12-11).** Never put an account name in a brief: no `avoid account`, no account choice (the brief checker refuses them; only a same chat carries the `account` line of its first `SAVED`). `chatgpt-draw` reads the accounts itself, marks one blocked only when an action fails on it (an upload answered 429 or any HTTP error, a picture request answered with a limit), switches to the next one that is not blocked and tries again.
- `LIMIT` is the final answer: every listed account is blocked for what this picture needs. It stops the work: relay the line word for word (each account by the name the tool saw, what it is blocked on, the evidence such as `HTTP 429 claim_and_finish`, and the reset time), never retry before the reset, never switch to Gemini on your own.
- **No picture-log row goes into the primary checkout (Slice 614):** this skill has no book log, so add the brief line `log folder: <a folder in your own work folder or worktree `tmp/`>` when the picture should be logged; the rows land in `<log folder>/picture-log.jsonl` and the PR that installs the picture copies them into the book's log. `chatgpt-draw` refuses a log path inside the primary checkout.
- `BUSY` (Slice 608) means another agent is still drawing on the one ChatGPT account in use, so nothing was switched: wait a few minutes (e.g. 5) and start `chatgpt-draw` again for the same picture, at most 4 retries (about 20 minutes), then report it as blocked with the owners named; never wait for tomorrow because of it.
- `chatgpt.com` shows no access or a CAPTCHA: stop and report the host and address (`home/rules/chrome-browser.md`), never guess.
- At most one `chatgpt-draw` runs per picture; the book illustrators and this skill share the same two accounts, so the agent's in-flight markers and lock cover both.

## Callers

`ad-builder` (flyer and post pictures) and the `store-listing` skill (store images that are drawn, not screenshots) draw through this skill instead of by hand.
