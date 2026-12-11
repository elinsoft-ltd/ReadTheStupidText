# Slice 611: new front covers for 15 store books

**Product:** Dino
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
- [ ] 2. For each book in the order above: write 3 ideas, draw the 3 small pictures, and add the book to the preview page.
- [ ] 3. For each idea the owner picks: draw it at full size, run the checks and make the high-res copy. Show it to the owner. On their yes, install it, merge it and confirm the `dino-store` run.

## Watch

- Free ChatGPT accounts allow 25 pictures each a day. The 45 idea pictures plus 15 full-size covers take about two days on two accounts.
