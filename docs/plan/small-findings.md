# Small review findings (not fixed)

Findings the reviewers marked small and nobody promoted, moved here from each merged slice's file. The feedback loop plans a slice at 10 or more open lines.

All 396 lines open on 2026-12-26 were triaged by Slice 750 (`docs/plan/slices/750-dino-feedback-loop-2026-12-24-leftovers.md`, item A5): 8 were already fixed and deleted, 388 are in its parts B to U. Lines held by Slice 704 part A, 719 or 746 stay in those slices' files. A new section goes below, newest first.

### Book: The North Wind and the Sun (PR #2714)

- src/Dino/DinoReader.Core/StoryEndingLine.cs:30 the spoken "that was the story of ..." and "now the story of ..." lines have wrong grammar in German, French, Italian, Portuguese and Polish when a title starts with an article ("die Geschichte von Der Nordwind"); every such book has it; the fix sets the title off after a colon and records those clips again (reviews/wind-content-high.md #1)

### Slice 760: Dino: leftovers from night 2026-12-26-1223

- `.github/scripts/ios-sim-replace.sh:120` on the replacement simulator `ios-open-book-swipe-back.yaml` failed ([run 52609518908](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52609518908)): the `open-book` launch left the app on the shelf for 120 s; the first simulator opened the book in 18 s in run 52577587012. The app was alive with no crash report. Cause not shown by the log (its app lines start after the launch). Likely: the replacement skips the cold start and the driver warm-up (Slice 748, skipped finding #6). The three flows of Slice 748's proof runs passed on a replacement.
