# Slice 611: new front covers for 15 store books

**Product:** Dino
**Plan-cleanup check 2026-12-12 (verdict: close):** all 15 covers are on main (`git log origin/main -- content/dino/<stem>/cover.jpg` shows a 2026-12-11/12 commit for each); claim PR #1872 and the cover PRs are merged; `dino-store` runs are green (latest 48949508354, 2026-12-12). Items 2 and 3 ticked. The ChatGPT daily-limit *Watch* line is obsolete (no limit hit, drawing finished). The plan.md row still said 2 of 15; it is stale.
**Earlier check 2026-12-11 (verdict: keep open, now superseded):** 2 of 15 covers are live: three-little-pigs (PR #1881, quick-package cover PR #1891) and gingerbread-man (PR #1890, owner pick idea 3), each followed by a green `dino-store` run (48844335323, 48869093672, 48869476348). The other 13 books still have their old cover (`git log origin/main -- content/dino/<stem>/cover.jpg` shows Slice 157 only). Claim PR #1872 is a draft, open. The ChatGPT daily limit under *Watch* is a throughput note, not a wait that blocks the work.
**Touches:** `.claude/skills/dino-cover/SKILL.md`, `content/dino/<stem>/cover.jpg`, `cover-thumb.jpg`, `high-res/cover.jpg`, `art.md` and `docs/books/<stem>/picture-log.jsonl` of the 15 books below (one PR per accepted cover)

## Why

Owner, 2026-12-11: "I need a new cover for all the books I have in the store except the seagull series and Ali Baba because I generated those 4 in the past 2-3 days. for each of the books, use the new cover illustrator skill we built, suggest 3 ideas, show me in a preview page and let me pick one for refining or to push to production." The owner then said "agree with all 4" and "plan and implement it".

## Decisions (owner, 2026-12-11, "agree with all 4")

- **The books (15):** three-little-pigs, gingerbread-man, tortoise-and-hare, lion-and-mouse, goldilocks, red-riding-hood, ugly-duckling, little-red-hen, billy-goats-gruff, jack-and-the-beanstalk, town-mouse-country-mouse, elves-and-shoemaker, good-enough, freddy-and-the-slipper, gol-baghali-cat. That includes the free books that come inside the app. Not included: the three Captain Kathryn and Seagull books and Ali Baba.
- **The ideas are drawn:** 3 small pictures per book, drawn one book at a time. Each book is added to the one preview page as soon as its 3 are ready.
- **Author line:** the real author where `book.json` names one (Aesop, Brothers Grimm, Hans Christian Andersen, Ashkan Sirous, Elham Shafiei Gol & Ashkan Sirous). Books whose author is "Traditional" get no author line.
- **Front covers only.** The back covers stay as they are.
- `dino-cover` Mode 2 goes from 5 ideas to 3.
- **On the preview page, per idea:**
  - **Pick** sends that idea to full size, and it is installed once the owner says so.
  - **Change** (with a note) draws one new small picture of that idea.
- **Production:** an accepted cover is installed and merged the same way as PR #1868. The `dino-store` workflow then uploads the changed book to the live store.
- **Drawing:** ChatGPT only, one account at a time, through `chatgpt-draw` (Slice 608). With one Chrome, there is one drawing at a time.

## Work

- [x] 1. `dino-cover` SKILL.md: 3 ideas, the author-line rule, and one page for several books.
- [x] 2. (done for all 15, checked 2026-12-12: owner picked all 15) For each book in the order above: write 3 ideas, draw the 3 small pictures, and add the book to the preview page.
- [x] 3. (done for all 15, checked 2026-12-12: every cover.jpg last changed 2026-12-11/12 on origin/main; PRs #1872, #1881, #1890, #1891, #1896, #1900, #1902, #1904, #1908, #1914 merged; dino-store runs success, latest 48949508354) For each idea the owner picks: draw it at full size, run the checks and make the high-res copy. Show it to the owner. On their yes, install it, merge it and confirm the `dino-store` run.

## Picks

Owner, 2026-12-11: "dont wait after every1 build them all, give me a button to choose for each story on the preview page". All 14 books are drawn back to back with no stop between books; the preview page has **Pick this one** and **Change** (with a note) per idea, saved in the page's database (`picks/<stem>`: idea, kind pick|change, note, at). Read the picks with `db_list` on collection `picks` and act on each new one.

- three-little-pigs: idea 3 (pigs dancing at sunset, small wolf waving, straw-gold title). Owner, 2026-12-11: "idea 3 is good. approved. build the rest".
- Owner, 2026-12-11: "picked them all." Picks from the page: billy-goats-gruff 3, elves-and-shoemaker 1, freddy-and-the-slipper 2, gingerbread-man 3, gol-baghali-cat 3, goldilocks 3, good-enough 3, lion-and-mouse 3, little-red-hen 2, red-riding-hood 2, tortoise-and-hare 1, town-mouse-country-mouse 1, ugly-duckling 2. jack-and-the-beanstalk: idea 2 (owner, 2026-12-12: "good. agree").

## Done (2026-12-12)

All 15 covers are installed and merged (PRs #1881, #1891, #1890, #1896, #1900, #1902, #1904, #1908, #1914). The `dino-store` upload succeeded for each merge, the last one (Jack) included. No ChatGPT limit was hit while drawing.

## resume: (night 2026-12-11, nothing drawn)

- Item 2 did not start. The headless night session and its illustrator agent have no `Artifact` tool, so the preview page (and the owner's Pick/Change clicks) cannot be published or read from there. Run item 2 from a session that has Artifact (an interactive one), or build the page as local HTML first and publish it from such a session.
- The worktree's `content/dino/*/high-res/*.jpg` are LFS pointer files: for Image 1 (the style page), copy the page from the primary checkout `D:\ReadTheStupidText` or run `git lfs pull` for the 15 books' `high-res` folders, or `chatgpt-draw` uploads pointer text.
- `three-little-pigs/characters/` holds only `lineup.jpg`; check each of the other 14 books for character sheets; where only a line-up exists, use it as the character reference and say so on the page.

## Watch

- Free ChatGPT accounts allow 25 pictures each a day. The 45 idea pictures plus 15 full-size covers take about two days on two accounts.
