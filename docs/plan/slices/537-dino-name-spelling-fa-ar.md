### Slice 537 — Dino's name in Persian and Arabic script: داینو / داينو, never دینو / دينو
**Product:** Dino

*Built 2026-12-08, merged as PR #1714 (22d97ed9b) and PR #1719 (9c88cab7a); item 5 (S21 check) passed 2026-12-08.*

*Plan-cleanup check 2026-12-08: keep open, nothing built. origin/main still holds دینو on 23 lines (fa.resx), دينو on 24 (ar.resx), ディノ on 14 (ja.resx), دینو on 2 lines (store-listings fa.md). Item 4's grep also finds the old spelling in `worker/sonos-labels.ts` (lines 36, 37, 128, 129) and the asserts in `worker/sonos-link.test.mjs:1116` and `worker/sonos-shelves.test.mjs:97`: part of item 4. No book text or `site/` hit.*

*Planned 2026-12-07 from the owner's correction while making the first flyers: "it is dino- read as daino! not read as dino!". The name is said "Dai-no"; دینو / دينو read "Dee-no".*

**Touches:** `src/Dino/DinoReader.App/Resources/Strings/AppResources.fa.resx`, `src/Dino/DinoReader.App/Resources/Strings/AppResources.ar.resx`, `docs/store-listings/dino/fa.md`, `src/Dino/DinoReader.App/Resources/Strings/AppResources.ja.resx`, `worker/sonos-labels.ts`, `worker/sonos-link.test.mjs`, `worker/sonos-shelves.test.mjs`, `tools/dino/promo/youtube/lib/strings.mjs`, `tools/dino/sonos-subscribe/test_subscribe_clips.py`

*Changed while building:* counts replaced: fa.resx 23 lines, ar.resx 24, ja.resx 14, fa.md 2, `worker/sonos-labels.ts` 4 lines, the two worker tests and `test_subscribe_clips.py`, `tools/dino/promo/youtube/lib/strings.mjs` 3 lines. Checks: worker 814 pass, promo youtube 65 pass, `DinoReader.Tests` 5810 pass, `Shared.Tests` 1813 pass. Static grep: 0 old spellings left in `src/`, `worker/`, `tools/`, `site/`.

## Review

- review read: D:/ReadTheStupidText-worktrees/reviews/s537-high.md findings 4/4 "The fa and ar subscribe messages now say داینو / داينو, but the spoken clips are rendered once and kept in R2."
- review read: D:/ReadTheStupidText-worktrees/reviews/s537-medium.md findings 2/2 "The spoken clips `subscribe-fa.m4a` and `subscribe-ar.m4a` still say the old name."
- High #1 (important, spoken Sonos clips): recorded as a follow-up below, not fixed in this slice.
- High #3: applied (this status line, the Touches list and the notes).
- Skipped #2 (`reviews/s537-high.md`): "The imported Sonos Claude Design mocks still show the old spelling" - the mocks are not edited (reconstructed reason; see Follow-up). Medium #1 is the same finding.
- Medium #2: open. The follow-up has no slice number yet; one must be written (reported to the caller).
- High #4 (nit list, 3 nits in all) and medium nits needed no code change.

*Japanese added 2026-12-08: the owner chose ダイノ ("Dai-no") over the app's ディノ ("Di-no") when the Japanese flyer was made ("\"Dai-no\"").*

## Work

1. [x] `AppResources.fa.resx`: every `دینو` becomes `داینو` (23 lines hold it, counted with `grep -c` on 2026-12-07).
2. [x] `AppResources.ar.resx`: every `دينو` becomes `داينو` (24 lines).
3. [x] `docs/store-listings/dino/fa.md`: the 2 lines with `دینو` use `داینو`. The repo text only; pushing it to the stores is a store write and waits for the owner's own ask that turn (`home/rules/store-publishing.md`).
4. [x] Grep the rest of the repo (book texts in `content/dino/*/translations/`, the Farsi review tables, the Worker and `site/`) for either wrong spelling and fix any found in the same pass; a Farsi pronunciation table that already maps the Latin "Dino" stays as it is.
5. Check the Persian, Arabic and Japanese app screens that show the name on the S21 (`device-test`), Dino dev build.
6. [x] `AppResources.ja.resx`: every `ディノ` becomes `ダイノ` (14 lines, counted with `grep -c` on 2026-12-08; no other repo file holds `ディノ`). Item 4's grep covers Japanese too.

## Not yet verified

- [x] [phone] Item 5 (the S21 check of the fa, ar and ja screens): verified on the S21, 2026-12-08 ~23:10 UTC, Debug arm64 build of origin/main including PR #1714. The Store tab subtitle shows داینو (fa), داينو (ar) and ダイノ (ja): PASS all three. The onboarding/first-run and title/about screens were not reached (the dev app was past first run). The resx grep found 0 old spellings. Screenshots: `D:\ReadTheStupidText-worktrees\reviews\dt537\`. Note: on the S21 `uiautomator dump` is killed (rc 137), so `tools/phone` `tap.ps1` fails; hooks plus screenshots were used instead.

## Follow-up (from review, `reviews/s537-high.md`)

- Sonos subscribe clips (`subscribe-fa.m4a`, `subscribe-ar.m4a`) still speak the old name: they need a re-render and an upload under Slice 439's upload route. Not done here, outside this slice (the text label in `worker/sonos-labels.ts` is already right).
- The `docs/design/sonos/` mocks (`FA-Home`, `SET-FA-Home`, `FA-All`, `FA-Bedtime`) keep the old spelling on purpose: mocks are not edited.
- Already-published YouTube playlists keep the old spelling; the owner renames them at https://studio.youtube.com.

## Not in this slice

- The flyers and the `ad-builder` skill already use the right spelling (PR #1660).
