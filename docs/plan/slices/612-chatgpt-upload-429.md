# Slice 612: ChatGPT drawing reads the upload's real answer (HTTP 429) and waits at most 5 minutes

*Built 2026-12-11, merged as PR #1880 (76d26fb92).*

**Product:** Dino
**Kind:** tooling
**Touches:** `.claude/skills/create-dino-story/chatgpt-grab.js`, `chatgpt-grab.test.mjs`, `manifest.json`, `chatgpt-inflight.ps1` (and its test if any), `.claude/agents/chatgpt-draw.md`, `.claude/agents/dino-story-illustrator.md`, `.claude/skills/chatgpt-picture/SKILL.md`, `.claude/skills/create-dino-story/SKILL.md`

## Why

Owner, 2026-12-11, with a DevTools screenshot: on the Elinsoft account every picture upload failed. The composer tile said "Upload failed", a red toast said "We're having trouble processing uploads right now. Please try again later", and the request `POST https://chatgpt.com/backend-api/files/upload_reservations/<file id>/claim_and_finish` answered **429 Too Many Requests**. elinsoft-2 was not failing. The agents never read that answer. They retried on another account and piled on more requests, and I told the owner the accounts were "out" without evidence. Owner's words: "update the tooling you wrote to capture this action ... you should factor this. right now, elisoft account is failing with this on upload, but elinsoft-2 is not failing. I upgraded it to go. also, reduce your timeout from up to 15 minutes to up to 5 min."

## Decisions

- The helper records the real HTTP answer of ChatGPT's own upload calls (any `fetch` to `/backend-api/files/`), not a guess from the page. A status of 400 or above on any of them is an upload failure. The 429 is the case the owner saw.
- An upload failure is reported with the evidence: the status, the endpoint's last path part (e.g. `claim_and_finish`) and the toast text if one shows. Format: `LIMIT attachments <account>: HTTP 429 claim_and_finish: <toast text>`.
- An upload failure is never retried on the same account. It counts as that account's attachment limit, so the existing one-account-at-a-time switch applies (Slice 608). The next account is tried once. If it fails the same way, the agent stops and reports both answers.
- The "Upload failed" tile is not an attached picture: `__chatgptAttached()` never counts it.
- ChatGPT accounts may be Free or paid (the owner upgraded elinsoft-2 to Go, 2026-12-11). The tooling never assumes "Free" or 25 pictures. Agents still never upgrade, pay or sign in.
- No single wait in the ChatGPT drawing path is longer than 5 minutes (owner, 2026-12-11: "reduce your timeout from up to 15 minutes to up to 5 min"). This covers the account-switch wait (`WaitClear`, 9 min now), the in-flight marker staleness (10 min now), the `WAITING` resume loop (about 6 min now) and any Bash `timeout` given for those calls.

## Work items

1. [x] `chatgpt-grab.js`: at load, wrap `window.fetch` once (keep the original's behaviour and return value untouched) to record each `/backend-api/files/` response with a status of 400 or above: status, last path part, time. Add `window.__chatgptUploadStatus()`: `OK` when no failure since the last `__chatgptAttachStart()`, or `UPLOAD FAILED <status> <path part>: <toast text or "no message">`. Add `window.__chatgptAttachStart()`, which clears the record before an attach. The toast text is read from `[role="alert"]` or the toast region only.
2. [x] `chatgpt-grab.js`: `composerImages()` / `__chatgptAttached()` skip tiles showing "Upload failed". Bump the helper hash (the `chatver` check line in `chatgpt-draw.md`) and the `manifest.json` version.
3. [x] `chatgpt-grab.test.mjs`: cover the fetch wrapper (a 429 on `claim_and_finish` is recorded and reported with the toast; a 200 is not; non-files URLs ignored; the original response is returned), `__chatgptAttachStart` clearing, and the failed tile not counted.
4. [x] `chatgpt-draw.md` step 4: call `__chatgptAttachStart()` before `file_upload`. Then, while polling `__chatgptAttached()`, also call `__chatgptUploadStatus()`. On `UPLOAD FAILED ...`: send nothing, log it, and answer `LIMIT attachments <account>: HTTP <status> <path part>: <toast>`. Do not attach again on that account. Remove "Free is 25 pictures" and any "Free accounts only" wording (accounts may be Free or paid; never upgrade, pay or sign in).
5. [x] Waits capped at 5 minutes: `chatgpt-inflight.ps1` `WaitClear` waits at most 4.5 minutes and a marker counts as live for 5 minutes. The Bash `timeout` for it is 300000. The `__chatgptResume()` loop is at most 6 calls (about 4.5 minutes). Every place in `chatgpt-draw.md`, `dino-story-illustrator.md`, `create-dino-story/SKILL.md` and `chatgpt-picture/SKILL.md` that states those numbers says the new ones.
6. [x] `dino-story-illustrator.md`: on `LIMIT attachments <account>: HTTP ...` from chatgpt-draw, switch to the next account once (one account at a time). If that one also answers an upload failure, stop and report both answers word for word; never loop.
7. [x] Run `node --test ".claude/skills/create-dino-story/*.test.mjs"` and the inflight script's tests if present; all pass.

## Not yet verified

- [owner] **You:** after this merges, press Reload on "Dino picture helper" at chrome://extensions and reload the chatgpt.com tabs (the helper hash changes).
