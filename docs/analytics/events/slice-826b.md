# Analytics events, Slice 826 part B

| Event | Fields | When it fires | Question it answers | Slice |
| --- | --- | --- | --- | --- |
| `passcode_set` | detail `<how>:<where>`: how `made`, `skipped`, `changed` or `reset`; where `setup`, `update` or `settings`; no book, never the numbers | on Continue (made, changed, reset) or "Skip the passcode" (skipped) on the Make a passcode page; once per ending, not when the page is left with Back | how many grown-ups use a passcode, and where they make, skip, change or reset it | 826 |
| `passcode_wait` | no detail, no book, never a count of tries | the 5th wrong try starts the 30-second wait; once per wait | how often 5 wrong tries happen | 826 |

Worker note: both names and the two word lists (`PasscodeUsage.Hows`, `PasscodeUsage.Wheres`) must be in the closed list `worker/events/dino.ts` (`passcode_set` as `pairDetail(PASSCODE_HOWS, PASSCODE_WHERES)`, `passcode_wait` as `emptyDetail`, both `sources: [NO_BOOK]`) and a line in `worker/events-ui.test.mjs`. Until then the Worker drops them. Nothing a user can reach sends them before part D and part E.
