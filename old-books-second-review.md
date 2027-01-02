# Old books: second review

The owner's full review of a book before it goes to the store covers six things: the English and Farsi text, what
differs from the original story, the page pictures, the front cover, the back cover and the Farsi audio (owner,
2026-12-18, after reviewing Bremen Town Musicians, Fisherman and the Jinni and Ali Cogia that way). The 20 books below
were in `content/dino/` before that and did not get it. They are reviewed again, three at a time, on one private page
per batch. The owner says in chat what to change (book and page number); each fix is made in the book and the row is
ticked when the owner says the book is fine.

Each page is built only from what the repo already holds (`story.md`, `translations/fa.json`, `pictures/`, `cover.jpg`,
`back-cover.jpg`, the Farsi clips of `audio/fa/` joined per page, and `content/dino/<stem>/original.md` where it exists).
Nothing is drawn, recorded or translated for it. A later batch's page is built when the batch before it is done, so it
shows the fixes already made.

**No source notes:** 17 of the 20 books have no `content/dino/<stem>/original.md`, so "what differs from the original"
cannot be shown for them; their pages say so. Only Ali Baba, Golbaghali Kitten and Destination Seagull Island have one.

| Batch | Book | Stem | Kind | Ages | Out since | Source notes | Review page | Reviewed |
|---|---|---|---|---|---|---|---|---|
| 1 | The Three Little Pigs | `three-little-pigs` | Starter | 3-5 | 2026-10-25 | no | https://claude.ai/artifact/DFP3BRJzoz55P5tTKVsQNe | approved by the owner, live |
| 1 | The Gingerbread Man | `gingerbread-man` | Starter | 3-5 | 2026-10-25 | no | same page | approved by the owner, live |
| 1 | The Tortoise and the Hare | `tortoise-and-hare` | Starter | 3-5 | 2026-10-25 | no | same page | approved by the owner, live |
| 2 | Good Enough | `good-enough` | Starter | 6-8 | 2026-10-25 | no | https://claude.ai/artifact/XXDCkgEs3wWRa6FDBNkWSk | approved by the owner, live (2026-12-20) |
| 2 | Goldilocks and the Three Bears | `goldilocks` | Store | 3-5 | 2026-10-24 | no | same page | approved by the owner, live (2026-12-20) |
| 2 | The Three Billy Goats Gruff | `billy-goats-gruff` | Store | 3-5 | 2026-10-24 | no | same page | approved by the owner, live (2026-12-20) |
| 4 (now) | The Lion and the Mouse | `lion-and-mouse` | Store | 3-5 | 2026-10-24 | no | https://claude.ai/artifact/KZB8WfoXb8gQaPP3PYyxYJ | with the owner since 2027-01-02 |
| 4 (now) | The Little Red Hen | `little-red-hen` | Store | 3-5 | 2026-10-24 | no | same page | with the owner since 2027-01-02 |
| 4 (now) | Little Red Riding Hood | `red-riding-hood` | Store | 6-8 | 2026-10-24 | no | same page | with the owner since 2027-01-02 |
| 3 (done) | Jack and the Beanstalk | `jack-and-the-beanstalk` | Store | 6-8 | 2026-10-24 | no | https://claude.ai/artifact/E8ctgQPeRdVwgYVvyoGTXv | approved by the owner 2026-12-21 ("aprove jack and the beanstock and ship it"); uploaded by the pull request that added this line |
| 5 (next) | The Elves and the Shoemaker | `elves-and-shoemaker` | Store | 6-8 | 2026-10-24 | no | | |
| later | The Town Mouse and the Country Mouse | `town-mouse-country-mouse` | Store | 6-8 | 2026-10-24 | no | | |
| later | The Ugly Duckling | `ugly-duckling` | Store | 6-8 | 2026-10-24 | no | | |
| 3 (done) | X Marks the Treasure! | `x-marks-the-treasure` | Store | 3-5 | 2026-10-26 | no | same page as Jack | approved by the owner 2026-12-21, live (store run 50767070516) |
| 3 (done) | Freddy and the Slipper | `freddy-and-the-slipper` | Store | 3-5 | 2026-11-01 | no | same page as Jack | approved by the owner 2026-12-21, live (store run 50772435953) |
| later | Love from Seagull Island | `love-from-seagull-island` | Store | 3-5 | 2026-11-17 | no | | |
| later | Happy Birthday Seagull | `happy-birthday-seagull` | Store | 3-5 | 2026-11-29 | no | | songs approved 2027-01-01 (Slice 811); the whole book not yet |
| 5 (next) | Golbaghali Kitten | `gol-baghali-cat` | Store | 2-5 | 2026-12-01 | yes | | songs approved 2027-01-01 (Slice 811); the whole book not yet |
| later | Destination Seagull Island | `destination-seagull-island` | Store | 3-5 | 2026-12-15 | yes | | |
| 5 (next) | Ali Baba and the Forty Thieves | `ali-baba` | Store | 8-10 | 2026-12-06 | yes | | |

## Where it stands and how to continue (2027-01-02)

Batch 4 (Lion and the Mouse, Little Red Hen, Little Red Riding Hood) is with the owner. Batch 5 is the owner's pick of
2027-01-02: "the batch after would be golbaghali, elves and shoe maker and alibaba".

9 of the 20 books are reviewed and live (the rows above that say so). 11 are left: Lion and the Mouse, Little Red Hen,
Little Red Riding Hood, Elves and the Shoemaker, Town Mouse and Country Mouse, Ugly Duckling, Love from Seagull Island,
Happy Birthday Seagull, Golbaghali Kitten, Destination Seagull Island, Ali Baba. The owner picks which three come next
(Freddy, X Marks and Jack were picked out of order); rows marked "later" have no batch yet.

To continue in a new chat, say: "continue the old books second review from `old-books-second-review.md`, next batch:
<three books>". One batch goes like this:

1. A worktree from `origin/main`, `npm ci --prefix tools/dino/content --ignore-scripts`, then
   `node tools/dino/content/content.mjs pull --dir content/dino` (the whole library: a push refuses a partial pull).
2. Build one private review page for the three books (per page: picture, English, Farsi pieces, one play button with
   the page's Farsi clips joined; plus title, "now the story" line, ending and both covers). The owner comments on it.
3. Each comment: fix `translations/fa.json` (and `titles.json`), add the word to
   `.claude/skills/create-dino-story/fa-glossary.md`, record only the changed clips
   (`python tools/dino/premade-audio/render_all.py --books <stems> --langs fa --no-book-steps`), rebuild the page,
   answer in the comment thread.
4. A book is uploaded only after the owner says it is approved, one book per pull request: `build-listen-all <stem>`,
   `check-audio <stem>`, `check`, `content.mjs push --dir content/dino --branch <name> --title <text>`, one high
   `code-review-pass` on the private pull request (the merge check asks for a `## Review` there), merge it, then the
   public pull request with `content.lock`; `dino-store.yml` uploads the book on merge.

Known words to fix when these books come up (owner's corrections from batch 3, already in the glossary): Little Red Hen
and Ugly Duckling still write «خش خش» (must be «خِش خِش»); Happy Birthday Seagull still writes «یو هو» (must be
«یُ هُ، یُ هُ!»); Destination Seagull Island still writes «خورش سبزیجات» (must be «خورِشت سبزیجات»).

Not a book fix: the Farsi speaker line that is read on the wrong page or twice (Freddy pages 6 and 11, Jack page 5) and
the old Farsi titles on the app's shelf are code, planned as Slice 695.

"Out since" is the `added` date in the book's `book.json`. Ali Baba is in `content/dino/` but its `book-plan.md` row
still says `waiting-for-final-approval`; its second review can stand as that approval.
