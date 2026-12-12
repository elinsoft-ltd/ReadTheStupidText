### Slice 632 — Dino: site deploy: the live privacy page must match the repo
**Product:** Dino

*Planned 2026-12-12 (proposed by the plan-cleanup group 1 check; number given by the index pass). Claimed 2026-12-12 (night 2026-12-12-2209), in progress.*

**Touches:** `site/**`, `.github/workflows/**`, `wrangler.jsonc`, `worker/CLAUDE.md`

**Why.** origin/main `site/dino/privacy.html` says "aged 1 to 9" (Slice 504, 2026-12-05), but https://elinsoft.co.uk/dino/privacy still says "aged 3 to 9" on 2026-12-12 21:30Z, although three later commits touched that file (3f9ca74bc, 598d62c74 on 2026-12-10, e9d1904b7 on 2026-12-11). So "the next non-skip-CI merge deploys it" is disproved: the deploy path for `site/` is broken or never runs.

**Work.**
- [ ] 1. Find what deploys `site/` (Workers Builds config for the elinsoft.co.uk project, `worker/CLAUDE.md`, `gh run list`), read why the 2026-12-10/11 merges did not publish.
- [ ] 2. Fix the trigger through the pipeline (no shell deploy).
- [ ] 3. Add a CI or scheduled check that fetches the live /dino/privacy and /dino/ pages and fails when "aged N to 9" differs from the repo.
- [ ] 4. Done when `curl -s https://elinsoft.co.uk/dino/privacy | grep -o "aged [0-9] to 9"` prints "aged 1 to 9".
