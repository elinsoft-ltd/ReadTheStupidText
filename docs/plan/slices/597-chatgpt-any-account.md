# Slice 597 — Dino pictures: ChatGPT account switch uses whatever accounts the switcher shows, never fixed names
**Product:** Shared

*Built 2026-12-10, merged as PR #1823 (a2bef456b); item 4 (live call after the extension reload) not yet verified.*

**Touches:** `.claude/skills/create-dino-story/chatgpt-grab.js`, `.claude/skills/create-dino-story/chatgpt-grab.test.mjs`, `.claude/agents/chatgpt-draw.md`, `.claude/agents/dino-story-illustrator.md`, `.claude/skills/create-dino-story/SKILL.md`, `.claude/skills/create-dino-story/gemini-step.ps1` (comment only), `.claude/skills/chatgpt-picture/SKILL.md` (if it names accounts), `.claude/agents/chatgpt-draw.md` hash line

## Why

Owner, 2026-12-10: "on chatgpt, why is it doing it with names? this claude account has "ashkan s" and "Ashkan Sirous". Claude-b has access to "Ashkan sirous" and "elinsoft". I might change the accounts in the future. It should not be bound to their names, but to the available options when it goes to chatgpt! fix the skill and retry".

On 2026-12-10 the Ali Baba back-cover redraw hit "You're out of images" on "ashkan s"; `chatgpt-draw` looked for the fixed name `Elinsoft`, which this Chrome does not have, answered `MISSING: account row Elinsoft` and stopped, although a second account ("Ashkan Sirous") was in the switcher. The fixed names (`Elinsoft`, `ashkansirous`) are written in `chatgpt-draw.md` step 3, `SKILL.md` (*Drawing with ChatGPT instead*), `gemini-step.ps1`'s comment and the illustrator.

## Decisions

1. No account name is written anywhere in the skill, agents or helper. The accounts are whatever the ChatGPT profile menu's account submenu lists at the time (each row "<name> / <email>").
2. The helper gets `__chatgptAccounts()`: opens the profile menu and account submenu, reads every account row (rows with an "@"), closes the menu (DOM only: pointer events or Escape via `dispatchEvent` is a key event, so close by pressing the profile button again or clicking outside), and answers one line `ACCOUNTS <name1> | <name2> ...` (the current one marked `*`), or `MISSING: ...`.
3. The helper gets `__chatgptSwitchNext(tried)`: `tried` is a list of account names already out of images (the current one included). It opens the submenu, picks the first listed account not in `tried` (compare case-insensitively and with spaces removed), presses it and waits as `__chatgptSwitchAccount` does; answers `ACCOUNT <name>`, `NONE LEFT: <listed names>` or `MISSING`/`FAILED`. `__chatgptSwitchAccount(name)` stays for callers that name one.
4. `chatgpt-draw.md`: on LIMIT, add the current account to `tried` with its reset text, run `__chatgptSwitchNext(tried)`, and repeat once per listed account until a picture comes or `NONE LEFT`; then answer `LIMIT <account>: <reset text> / ...` for every account tried. The account logged is the name the profile button shows.
5. Name matching anywhere (the mid-draw account check in step 6, `menuRowFor`, `accountSubmenuTrigger`) compares case-insensitively with spaces removed, so "Ashkan Sirous" and "ashkansirous" are the same.
6. The new helper hash goes into `chatgpt-draw.md`'s helper check; the change reaches Chrome only after merge, the primary fast-forward and a Reload of the "Dino picture helper" extension at chrome://extensions (the owner's one click).

## Work items

- [x] 1. `chatgpt-grab.js`: `__chatgptAccounts()`, `__chatgptSwitchNext(tried)`, space-blind matching; header comment lists them.
- [x] 2. `chatgpt-grab.test.mjs`: tests for both with three listed accounts (one current, one tried, one free), `NONE LEFT`, and name matching with spaces; update the hash.
- [x] 3. `chatgpt-draw.md`, `SKILL.md`, illustrator, `gemini-step.ps1` comment, `chatgpt-picture/SKILL.md`: remove every fixed account name; describe the switch-next loop.
- [x] 4. Done, no change needed (2026-12-17): the live `MISSING: account submenu` on 2026-12-16 was a ChatGPT glitch, owner: "dino picture does not need changing. it was a glitch on chatgpt".

## Not yet verified

- None (item 4 closed by the owner, 2026-12-17).
