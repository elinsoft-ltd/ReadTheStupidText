# Slice 609: one medium review for anything that is not code

**Product:** Shared

*Built 2026-12-11, merged as PR #1869 (433d70836).*

**Touches:** `.claude/merge-gate.json`

## Why

Owner, 2026-12-11: "change the rules. for chagnes in the picture and text, basically anything that is not code, we just need 1 review on mid effort. not the 2 reviews."

## Decisions

- Pictures, sound, video, fonts and text files (`png`, `jpg`, `jpeg`, `webp`, `gif`, `ico`, `m4a`, `mp3`, `wav`, `mp4`, `ttf`, `resx`, `resw`, `strings`) anywhere in the repo are `singleReviewPaths`: a PR made only of these (plus docs) needs one medium review, not high then medium.
- Markdown and the `contentPaths` (book content, store listings, book docs, marketing) keep needing no review, as before.
- A PR that also changes code (C#, scripts, YAML, JSON, project files) keeps the full gate.

## Work

- [x] 1. `.claude/merge-gate.json`: the globs above added to `singleReviewPaths` (the hook reads it from `origin/main`, so it applies from the merge on).

#### From review

- `svg` (can carry script) and `**/*.txt` (matches `requirements.txt` and build lists) are not single-review: `txt` is narrowed to licence, font-licence and fixture folders (`.github/licenses/*.txt`, `**/Licenses/*.txt`, `**/fonts/*.txt`, `**/fixtures/*.txt`), since `singleReviewPaths` has no negation (`reviews/s608-medium.md` #5).
