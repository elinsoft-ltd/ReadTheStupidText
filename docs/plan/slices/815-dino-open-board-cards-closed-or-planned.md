### Slice 815 — Dino: every open bug and problem card on the board is checked, then closed or planned as a bug slice
**Product:** Dino

*Built, merged as PR #3024 (5ca2089ac).*

**Untried:** none

**Analytics:** none: plan documents and board cards only; no app screen or event changes.

**Touches:** `docs/plan/notes/2027-01-01-board-cards.md` (new) (over 20 lines), `docs/plan/unverified.md` (over 20 lines)

**Kind:** planning work on a `plan/` branch. Its pull request adds the new bug slice files and their plan rows, as any plan does; no app code changes.

#### The owner's words (2027-01-01)

- "I have houndreds of bugs and problems on my board, but only a few planned items. like for RTST, there is 12 slices but 156 problems and bugs. I think most of them are outdated. ... can we clean them?"
- "everything in this board is basically a task! as such, someone will do it and then it should be done! ... if the actor is the agent, the night run should take it and implement it. and then it should be gone. the same as feature slcies."
- "bugs are simply slices that have different type, and implementation plan."

#### What is there (live board, read 2027-01-01 about 22:00 UTC)

- 156 open cards in this project that are not archived: 134 of type problem, 22 of type bug.
- 122 of them sit under slices already done; 15 under a slice or part the board no longer has; 14 under slices in progress, blocked or open; 3 with no slice.
- By the day of their last report: 64 under two days, 81 two to seven days, 9 seven to fourteen, 2 older.
- About 30 say only that a check did not run (free memory under 8 GB for the test VM, the PC lock held, the 10-minute cap).
- A spot check of six against `origin/main` found fixed ones still open: the cut price on the book page (three cards; fixed in Slice 775's notes, "The price was cut"), the thank-you flow's log markers (two cards; the flow now expects `analytics-event after_purchase_choice`) and the gingerbread story name in `leave-book-stops-read.yaml`.
- Some look real and unplanned, for example the Sonos link failures, the Windows crash "Window was already deactivated" (seen once in three runs, Slice 803's notes) and the free preview label that wraps on a phone.
- Nothing closes these cards today. The rule that stops new ones, and the `**Type:** bug` line, are ClaudeSkills Slice 632 and agent-progress-board Slice 101; this slice is only the one-time cleanup here.

#### Decisions

Decided by the planning session, 2027-01-01, from the owner's words above.

- Every card gets one of four verdicts, each with its proof: **fixed** (the commit, slice note or passing run), **duplicate** (the card it repeats), **check did not run** (its line on the untested list), **real** (the bug slice it goes into).
- A card is closed only with its verdict written on it as the closing note. No card is closed for its age alone.
- Real ones become slices of type bug in this plan, grouped by cause: one slice for several cards with one cause, and a broken test script is a bug slice like an app fault. A card under a slice still in progress goes into that slice's own file as a work item or a Not yet verified line, not a new slice.
- The list is read again from the live board when the work starts; the numbers above are that day's.

#### Work

- [x] 1. Read every open bug and problem card of this project from the live board into `docs/plan/notes/2027-01-01-board-cards.md`: key, title, the slice it names, the day of its last report.
- [x] 2. Verdicts, one read-only agent per group of cards that share a slice: each card checked against `origin/main` (code, flow files, slice notes) and later runs named in the slice files; the verdict and its proof written beside the card in the note. A cause read from code alone is written as "likely".
- [x] 3. Every "check did not run" card: its check is on `docs/plan/unverified.md` under its slice with the right tag, added when missing.
- [x] 4. Every "real" card: written into a bug slice (`**Type:** bug`, where it was found, the evidence, how to see it, the fix, the check), grouped by cause, each with its row in `plan.md`; or into its running slice's file.
- [x] 5. Every card closed on the board with its verdict as the note ("fixed in ...", "same as ...", "check is on the untested list", "planned as Slice N"). The totals per verdict and the numbers of the new slices written here.
  - Totals, 156 cards, all closed: fixed 118, same as another card 19, real 13, check did not run 6.
  - New slices for the real ones: 818, 819, 820, 821, 822, 823, 824 and 825 (parts A to D). Two went into running slices: item G3 of Slice 771 and item A7 of Slice 773.
  - Both verification points below passed on 2027-01-01: the live board listed no open bug or problem card of this project after the closing, and a script found every named slice file and every quoted `unverified.md` line.

**Review.** Docs only, no code review.

**Verification.**

- The live board shows no open bug or problem card of this project whose key is in the note (read after item 5).
- Every "real" row of the note names a slice file that exists on the branch, and every "check did not run" row names a line in `docs/plan/unverified.md`.
