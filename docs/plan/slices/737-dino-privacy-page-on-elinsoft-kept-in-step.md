### Slice 737 — Dino: the privacy page the stores link matches the app's, and stays matched
**Product:** Dino

*Built 2026-12-26 (planned 2026-12-25): items 1 to 7 done; merged as PR #2521 (7a42a7753) and PR #2540 (a62379960), item 7 as PR #2590 (7b455a894) with elinsoft-ltd/elinsoft-site PR 20 (5c7c5a33d).*

**Untried:** none

**Analytics:** none: a legal text page and a repo check; no screen, button or choice changes.

**Touches:** `.github/scripts/check-elinsoft-privacy.mjs` (new) (over 20 lines), `.github/scripts/check-elinsoft-privacy.test.mjs` (new) (over 20 lines), `.github/workflows/privacy-in-step.yml` (new) (over 20 lines), `.claude/test-map.json` (not needed: the scripts-node glob already runs the new test), `worker/CLAUDE.md` (under 20 lines), `site/dino/privacy.html` (under 20 lines), `PRIVACY.md` (under 20 lines)

## What is wrong (both read 2026-12-25)

- https://elinsoft.co.uk/dino/privacy, the address the stores link, is dated 10 December 2026, says "Crash reports (Android and iPhone)" and that Windows sends no crash reports.
- `site/dino/privacy.html` here is dated 24 December 2026 and says Windows sends them.
- The elinsoft page is `src/pages/dino/privacy.astro` in `elinsoft-ltd/elinsoft-site`, a hand copy of this file in that site's layout (Slice 632, elinsoft-site Slice 07). Nothing copies it. The only check is that repo's `scripts/check-live-privacy.mjs`, run by hand, which compares the age range only, so this difference passes it.
- elinsoft-site PR 17 (draft, held until the Hindi release, Slice 664 part H) edits the same page. It says the app offers twenty-two languages; `site/dino/privacy.html` still says fifteen.

## Work items

- [x] 1. In `elinsoft-ltd/elinsoft-site`, a PR that puts the current text of `site/dino/privacy.html` into `src/pages/dino/privacy.astro` (that site's layout kept), merged; its pipeline deploys it (never from a shell). Leave PR 17's sentence to PR 17, and say on that PR that `site/dino/privacy.html` here needs the same number when it merges.
- [x] 2. A check here that compares the effective date and the visible body text of `site/dino/privacy.html` with the live elinsoft page, and names the first paragraph that differs. Tested with two fixed texts, no network.
- [x] 3. A workflow that runs it after a merge to `main` that changes `site/dino/privacy.html`, and once a week. It goes red while the elinsoft page is behind; that is the reminder.
- [x] 4. A rule in `worker/CLAUDE.md`: a slice that changes `site/dino/privacy.html` also updates the elinsoft-site page in the same slice.
- [x] 5. After the deploy, run the check against the live page and write the result here. *Done 2026-12-25: elinsoft-site PR 18 merged 13:05 UTC; `check-elinsoft-privacy.mjs` against the live page exits 0 (49 paragraphs, effective date 25 December 2026); `privacy-in-step.yml` run 51852453091 on `main` succeeded.*
- [x] 6. (Do before item 1; found by the 2026-12-25 index pass.) `PRIVACY.md` and `site/dino/privacy.html` say the app "sends no count about the switch in Settings" for new-books notifications, but Slice 724 part D sends `setting_changed` `new_books_notification` with on or off (`src/Dino/DinoReader.App/NewBooks/NewBooksPushCard.cs:34`). Fix the sentence and the effective date in both files. *Done 2026-12-25, both files dated 25 December 2026. The sentence now says the switch is counted, on or off. Also corrected in `site/dino/privacy.html`: the list of counted settings is marked "for example" (Slice 724 part D added the music, playlist lock-screen and notification settings). Items 1 to 5 carry this text to the elinsoft page.*
- [x] 7. Correct the contradiction between "No other services" (the app requests only this project's own server and the app store's purchase service) and the "new books" notification paragraph (Firebase Cloud Messaging, and Apple's push service on iPhone), in `site/dino/privacy.html`, any other copy of the claim, and the elinsoft page. Publish it together with Slice 735's new sentence. Waits on Slice 744. *Done 2026-12-26: PR #2590 (Slice 744) and elinsoft-site PR 20. On the live page read that day, the effective date is 26 December 2026 and 48 of 49 paragraphs match this repo's page; paragraph 16 also names download counts that elinsoft-site PR 21 published ahead of this repo's PR #2602 (Slice 596, open), so the check exits 1 until that merges.*

## Owner's approval (2026-12-25)

Asked "when 735 merges, may I publish its new sentence together with a correction to that contradiction?", the owner answered "yes". It covers those two text changes on the website and in the app's own policy page, and nothing else.

Not published on 2026-12-25: reading the code showed that an iPhone contacts Google on "Not now" (Slice 744), so naming only the opt-in notification as the exception would not be true.

## Verification

`curl -sL https://elinsoft.co.uk/dino/privacy` shows this file's effective date and the Windows crash-report wording; the new check exits 0.

## Built

Items 2, 3 and 4: the check `.github/scripts/check-elinsoft-privacy.mjs` with its test, the workflow `privacy-in-step.yml` (after a merge to `main` that changes `site/dino/privacy.html`, and weekly), and the rule in `worker/CLAUDE.md`.

Item 1 is not done: draft PR https://github.com/elinsoft-ltd/elinsoft-site/pull/18 is open and NOT merged (merging that repo deploys; the owner's main session holds it). Its text was refreshed from main at 494f8f38d (after PRs #2529 and #2375 changed `site/dino/privacy.html`; effective date still 25 December 2026); a later change here needs the same refresh before it merges. It also names Windows for crash reports in the /dino parents row (`src/data/links.ts`). The note for elinsoft-site PR 17 is posted there; the source page now has no number of languages in that sentence.

## Changed from the plan

`.claude/test-map.json` turned out not to be needed: the scripts-node glob already runs the new test.

## Verified

- 7 new tests pass.
- The check against the live page on 2026-12-25 exits 1 (repo "25 December 2026", live "10 December 2026"), as expected before the deploy.
- Against the built page of PR 18 it exits 0 (49 paragraphs). (Before Slice 739b added its sentence.)

## Not yet verified

- [cloud] The live page after the deploy (item 5).
- [cloud] A run of `privacy-in-step.yml` on GitHub. (Settled 2026-12-25: hand-started runs 51822032654 and 51841321861 ran it; the second log names the real difference. No run from a merge yet: merges marked `[skip ci]` start none.) Plan-cleanup 2026-12-26: a merge has started one since (push run 51925997910, #2590), and for `[skip ci]` merges the batched release (ClaudeSkills `batch-release.mjs`) hand-starts every workflow the merge would have started, this one included (dispatched runs 51922510765 and 51935638865, seconds before that batch's release-dino), so no extra release step is needed.
- Live check 2026-12-25: both fail. Run 51841321861 and the script run by hand report the live https://elinsoft.co.uk/dino/privacy effective 10 December 2026 against 25 December 2026 in the repo; https://github.com/elinsoft-ltd/elinsoft-site/pull/18 is still an open draft (item 1). Since then PR 18 is merged and the check passes (item 5).

## Review

- `D:/ReadTheStupidText-worktrees/reviews/737-high.md` (0 important).
- Item 1, elinsoft-site: `D:/elinsoft-site-worktrees/reviews/737-medium.md` (1 important, fixed) and `D:/elinsoft-site-worktrees/reviews/737-check.md` (0 important), and `737-check2.md` for the refresh.

#### Small review findings (not fixed)

- 3 lines, moved to docs/plan/small-findings.md.
