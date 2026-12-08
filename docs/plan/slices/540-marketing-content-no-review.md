### Slice 540 — Flyer and ad packs skip code review and the website checks
**Product:** Shared

*Built 2026-12-08, merged as PR #1681 (afeaed421). Planned 2026-12-08 from the owner, after four review passes and three fix rounds were spent on the printed flyers (PRs #1666, #1678): "I am just updating documents/ flyers. they are not even in the app ... there should be no code reviews steps for checking the images and for documents just -mid effort." Answers settled in RefineScope the same day ("agree with all. build it."). The merge-gate support for `singleReviewPaths` is ClaudeSkills Slice 97.*

**Touches:** `.claude/merge-gate.json`, `.github/workflows/site-checks.yml`, `.github/scripts/site-checks-needed.mjs`, `.github/scripts/site-checks-needed.test.mjs`, `.claude/skills/ad-builder/SKILL.md`

## Work

1. `.claude/merge-gate.json`: add `docs/marketing/**` to `contentPaths` (flyer pictures, PDFs and QR files need no code review), and add `"singleReviewPaths": [".claude/skills/ad-builder/**"]` (only an ad-builder script gets one medium review pass).
2. `.github/workflows/site-checks.yml`: add `docs/marketing/**` and `.claude/**` to `paths-ignore` (neither can affect the website or the Worker). `public-name` and `pr-gate` stay as they are.
3. `ad-builder` SKILL.md step 9 (Ship): a pack PR is content only, no code review; a change to `place-qr.mjs` or another script under `.claude/skills/ad-builder/` gets one medium review pass.
4. `.github/scripts/site-checks-needed.mjs` and its test: treat `docs/marketing/` and `.claude/` like `content/dino/`, so a push touching only those prefixes skips `site-checks` (the push-side twin of item 2).

`singleReviewPaths` takes effect only once ClaudeSkills Slice 97 (`singleReviewPaths` in `merge-gate.mjs`) has merged.
