### Slice 758 — Dino: the website's privacy page gets the missing sentence about cancelling a download
**Product:** Dino

*Plan cleanup 2026-12-27: keep open, all three work items are left (the live page still lacks the sentence; `privacy-in-step` run 52134088475 failed; only paragraph 16 differs, compared over all 51 paragraphs). One claim below was wrong: dino-v1.150.11 (cut 09:23Z) does not hold the Cancel change, merged 12:40Z (#2657, 620a81a7e, in no tag). `release-dino` run 52134094237 (started 15:59Z on c7438ef5a, which holds it) was still in its tests. The sentence does not wait on that release.*

*Planned 2026-12-27 (owner: "add a slice for the remaining work").*
*Built 2026-12-29: the sentence is on the live privacy page (elinsoft-site PR #26, merged as 355dee60); claim and docs PR here merged as PR #2731 (e5917ca2b).*

**Untried:** none

**Analytics:** none: one sentence on a legal text page; no screen, button or choice changes.

**Touches:** `docs/plan/slices/758-dino-privacy-page-cancel-sentence.md` (new) (under 20 lines). The page itself is in `elinsoft-ltd/elinsoft-site`, file src/pages/dino/privacy.astro (under 20 lines), on a branch and PR of that repo.

## What is wrong (read 2026-12-27)

- Slice 739 part D (#2657, the Cancel button on a store download) added a sentence to `site/dino/privacy.html` here. The hand copy that the stores link, https://elinsoft.co.uk/dino/privacy, does not have it.
- ~~That app change is already in the release tag dino-v1.150.11, so nothing has to be waited for.~~ Wrong (read 2026-12-27): `git tag --contains 620a81a7e` lists no tag. The change is on `main` and ships with the next Dino release; nothing has to be waited for.
- `node .github/scripts/check-elinsoft-privacy.mjs` fails on this and names only paragraph 16. elinsoft-site PR 23 (Slice 756 part A) is merged and live, so the difference it covered is gone.

## Work items

- [x] 1. In elinsoft-site, src/pages/dino/privacy.astro, the "Anonymous usage counts" paragraph, add after "three fixed words, about no book);" the sentence as it stands in `site/dino/privacy.html` on `origin/main`: "that the book page showed Cancel during a store download, that it was pressed (during the purchase check, the wait for the connection, the book or its audio) and how the download ended (done, failed, cancelled, or only its audio cancelled), each about the store book and the app language, from fixed lists;". Compare the whole page again first, and copy whatever else the app's page has gained by then, if the release that holds it is out.
- [x] 2. Merge it through that repo's gate and confirm the site's deploy.
- [x] 3. Run `privacy-in-step.yml` by hand on `main` and confirm it is green. The index pass then removes the "Watch (privacy page, Slice 596)" line from `plan.md`.

Not here: starting that check at every night's end is Slice 755 item 1.

## Verification

- `node .github/scripts/check-elinsoft-privacy.mjs` exits 0 against the live page.
- elinsoft-site: `npm run build`, `npx astro check` and `npm test` pass.

*Changed while building:* nothing. The whole page was compared first and nothing else was missing.

## Built and verified (2026-12-29)

- elinsoft-site PR #26 (https://github.com/elinsoft-ltd/elinsoft-site/pull/26), merged as 355dee60: one line of src/pages/dino/privacy.astro.
- Build: 5 pages; `astro check` 0 errors, 0 warnings; `npm test` 45 passed, 0 failed.
- Cloudflare "Workers Builds: elinsoft-site" on the merge commit: success.
- `check-elinsoft-privacy.mjs` against https://elinsoft.co.uk/dino/privacy printed "in step: 51 paragraphs, effective date 27 December 2026", exit 0.
- `privacy-in-step` run 52434547577 on `main`, started by hand 2026-12-29T02:37Z: success.
- No device check: a website text only.

## Review

- `D:/ReadTheStupidText-worktrees/reviews/s758-el-medium.md` (elinsoft-site PR #26, medium): 0 important, 0 small.

*From review:* no findings skipped

review read: D:/ReadTheStupidText-worktrees/reviews/s758-el-medium.md findings 0/0 "The added sentence equals the one in site/dino/privacy.html"

#### Not yet verified

Nothing.

#### For the index pass

- Remove the "Watch (privacy page, Slice 596)" line from `plan.md`.
- Move the row of Slice 758 to `docs/plan/notes/slices-done.md`.
- No rule or README line to lift; no analytics events.
