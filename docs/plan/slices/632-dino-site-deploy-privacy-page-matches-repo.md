### Slice 632 — Dino: site deploy: the live privacy page must match the repo
**Product:** Dino

*Planned 2026-12-12 (proposed by the plan-cleanup group 1 check; number given by the index pass). Claimed 2026-12-12 (night 2026-12-12-2209). Finding merged as PR #1977 (2f682e3); items 2-4 are work in another repo.*

**Touches:** `site/**`, `.github/workflows/**`, `wrangler.jsonc`, `worker/CLAUDE.md`

**Why.** origin/main `site/dino/privacy.html` says "aged 1 to 9" (Slice 504, 2026-12-05), but https://elinsoft.co.uk/dino/privacy still says "aged 3 to 9" on 2026-12-12 21:30Z, although three later commits touched that file (3f9ca74bc, 598d62c74 on 2026-12-10, e9d1904b7 on 2026-12-11). So "the next non-skip-CI merge deploys it" is disproved: the deploy path for `site/` is broken or never runs.

**Work.**
- [x] 1. Find what deploys `site/`. **Finding (read live 2026-12-12 23:59Z): this repo's deploy is not broken.** `curl` of `https://dino.elinsoft.co.uk/privacy` and `https://dinoreader.sirous.uk/privacy` (the two hosts this Worker serves from `site/`, `wrangler.jsonc` routes) both print "aged 1 to 9". `https://elinsoft.co.uk/dino/privacy` is not served by this Worker (no `elinsoft.co.uk` apex route in `wrangler.jsonc`); it is the Astro page `src/pages/dino/privacy.astro` of the separate repo `elinsoft-ltd/elinsoft-site` (`D:\elinsoft-site`), whose `origin/main` line 33 says "aged 3 to 9". Slice 501 made `elinsoft.co.uk/dino` the marketing home, so the Play, App Store and Alexa privacy links (`alexa/skill-package/skill.json` etc.) point at the stale copy. The premise "the deploy path for `site/` is broken" was wrong.
- [ ] 2. **Moved to `elinsoft-site` (another repo, not this slice's Touches):** change `src/pages/dino/privacy.astro` there to the text of `site/dino/privacy.html` here (age line "aged 1 to 9" and the deletion section of 2026-12-10); merge through that repo's Workers Builds. Needs its own slice in `elinsoft-site/docs/plan/` (check first whether the page is meant to be a copy of this repo's file).
- [ ] 3. **Moved to `elinsoft-site`:** a check that fetches the live `elinsoft.co.uk/dino/privacy` and fails when "aged N to 9" differs from this repo's `site/dino/privacy.html`. Either repo can host it; the live-page fetch must cover all three hosts.
- [ ] 4. Done when `curl -s https://elinsoft.co.uk/dino/privacy | grep -o "aged [0-9] to 9"` prints "aged 1 to 9" (waits on items 2 and 3 in `elinsoft-site`).

*resume: no buildable work is left in this repo; items 2-4 are in `elinsoft-ltd/elinsoft-site`. Whoever builds them starts from the finding in item 1.*
