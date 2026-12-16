### Slice 668 — Dino pictures: `__chatgptAccounts()` finds the ChatGPT account submenu again
**Product:** Dino

*Planned 2026-12-16.*

**Touches:** `.claude/skills/create-dino-story/chatgpt-grab.js`, `.claude/skills/create-dino-story/chatgpt-grab.test.mjs`, `.claude/agents/chatgpt-draw.md` (helper hash line), `docs/plan/slices/597-chatgpt-any-account.md` (item 4), `docs/plan/unverified.md` (one line), this file.

## Why

Slice 597 item 4, checked live 2026-12-16 in Chrome on chatgpt.com: the extension already runs the Slice 597 helper (`chatver` b6a78691; `__chatgptDraw`, `__chatgptAccounts` and `__chatgptSwitchNext` are functions), but `__chatgptAccounts()` answered `MISSING: account submenu` twice, even after `__chatgptReady()` returned READY. The "Open profile menu" button exists (`aria-haspopup=menu`). So the helper cannot list the accounts and the picture agent cannot switch to the next account on its own when one runs out of pictures. The failing line is `openAccountSubmenu` (`accountSubmenuTrigger()` finds no row: it needs a shown menu row with `aria-haspopup="menu"`, no "@" in its text, and a first text line equal to the profile button's name).

## Decisions

1. Read the real profile menu DOM live first (open it in Chrome, read each row's role, `aria-haspopup`, text, level and the profile button's text) and write what was measured into this file before changing code; do not guess which part of `accountSubmenuTrigger` / `SELECTOR.menuRows` broke.
2. Fix only the selector path in `chatgpt-grab.js` so the account submenu opens and `__chatgptAccounts()` lists every account (current one marked `*`); no account name is written anywhere (Slice 597 Decision 1 stands). `__chatgptSwitchNext` shares `openAccountSubmenu`, so the same change fixes it.
3. `CHAT_VERSION` is bumped and the hash line in `chatgpt-draw.md` follows.
4. The unit-test page fixture gets the real menu shape that was measured, so the same breakage is caught next time.

## Work items

- [ ] 1. Live read of the profile menu DOM (rows, roles, popup attributes, text) in Chrome; record it here.
- [ ] 2. Fix the selector path in `chatgpt-grab.js`; bump `CHAT_VERSION`; update the hash in `chatgpt-draw.md`; update the test fixture and tests.
- [ ] 3. After merge and fast-forward: the owner presses Reload on the "Dino picture helper" extension at chrome://extensions (if `chatver` differs); one live `__chatgptAccounts()` call in Chrome lists the accounts. Then tick Slice 597 item 4 and delete the `unverified.md` line.

## Not yet verified

- Item 3 (live call listing the accounts).
