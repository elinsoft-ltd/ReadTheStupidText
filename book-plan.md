# Book plan: Dino Reader books

This is the plan for **making books**, kept apart from the build plan (`plan.md`). A book is content, not code. No
build agent ever reads or changes this file (`run-wave`, `run-all-waves`, `implement-slice`, `plan-cleanup`,
`parallel-check`), and a book never gets a `plan.md` slice. Only the book coordinator (the session running the
`create-dino-story` skill) and its book agents use it. (Owner, 2026-11-29.)

## States

Each book is one row. It moves through these states, in this order:

| State | What it means | Who moves it on |
|---|---|---|
| `planned` | We agree on what to make: the source tale and how it will be retold. | Coordinator, when it starts the text |
| `draft-review` | The writer wrote the English and the Farsi text and listed what it changed from the original tale; voice suggestions are ready. **No audio yet.** The owner reads the text on one review page, corrects it and picks the voices. The book stays here through every round of corrections. | Owner: "story approved" (text and characters OK) |
| `story-approved` | The owner approved the English, the Farsi text and the characters' voices. The coordinator now, in parallel, renders the Farsi audio, draws the character sheets, line-up and place sheets (`setup`) and draws the 5 front and 1-2 back cover idea sketches (`cover-ideas`; `dino-cover`). | Coordinator, when the Farsi audio and the setup sheets are done and the listening page is sent |
| `listening-review` | The Farsi audio, the characters and the places exist. The owner listens and looks on one page (with a Covers row: the sketches numbered 1-5, one pick per book), and corrects the reading, the Farsi text, the characters and the places. The book stays here through every round of corrections. | Owner: "text approved" (also approves the characters and places) |
| `text-approved` | The owner approved the Farsi reading and text, the characters and the places. The other 13 translations start. | Coordinator, when all 14 translations pass |
| `translated` | All 15 languages are written. The book waits for the illustration slot. | Coordinator, when the slot is free |
| `illustrating` | The pages are being drawn, with no further owner OK. **Only one book is ever in this state.** | Coordinator, when the full picture review passes |
| `illustration-paused` | The owner put a high-priority book first. This one waits until that book is drawn. | Coordinator, when the priority book leaves `illustrating` |
| `waiting-for-final-approval` | Text, translations, pictures, audio and the owner's picked front and back cover are done. The owner looks at the whole book. | Owner: "approved" |

When the owner gives final approval, the book is packed and shipped at once (create-dino-story step 7; it waits for
no store), and **its row is removed from this file** in the same docs change. Git history keeps the record.

## Rules

- **Order.** The table is in queue order, top first. The next `translated` book to enter `illustrating` is the
  highest one in the table.
- **New books are Dino Plus only (owner, 2026-12-31; Slice 793).** No new book is sold on its own in any store: no store product is made or asked for in any state, and no book waits for a store before it is published. Nothing is written in the row or in `book.json` for it.
- **Free books.** Add `access: free` to a free book's row when it is planned, as its own item in the State cell, e.g. "`planned` (access: free)"; its `book.json` says `access: "free"`.
- **One book in illustration.** Two illustrators may still draw that one book at once, in page groups. Only page drawing counts for this rule: the `setup` sheets (characters, line-up, places) of a book in `story-approved` or `listening-review` do not, though the machine-wide cap of two illustrators at once still holds.
- **High priority.** When the owner names a book as high priority, it moves to the top of the table and its text and
  translation go first. When it is ready for pictures, the book in `illustrating` becomes `illustration-paused`:
  illustrators already running finish the page group they are on, no new group starts for it, and the priority book
  takes the slot. When the priority book reaches `waiting-for-final-approval`, the paused book goes back to
  `illustrating` before any other book.
- **What the owner reads in `draft-review` (owner, 2026-12-17, replacing the 2026-11-30 flow).** `content/dino/<stem>/original.md` keeps the source
  text with where it came from and why it is free to use. The writer writes the English (`story.md`) and only the
  Farsi translation. **No audio is rendered in this state.** The owner gets one private page (Artifact) with the
  original tale in full, what changed from it (each change marked as forced by a named owner rule, or as the writer's own choice
  that needs the owner's OK), the English and the Farsi side by side per page, and voice suggestions per character
  (a written reason, plus short samples of voices that already exist from earlier books; three candidates for a character
  no earlier voice fits). The owner corrects the text and picks the voices on that page. The Farsi uses
  `.claude/skills/create-dino-story/fa-glossary.md`: plain Farsi words (sailor is «ملوان», not «بحری») and every name with its vowel marks;
  each book's names are added to it.
- **Series keep their voices (owner, 2026-12-17).** A row in a series carries `series: <name>` as an item in its State cell
  (like `access: free`). The series' voices live in `.claude/skills/create-dino-story/series/<name>-voices.md`, written when the first book of
  the series has its voices approved. A later book of the series takes those voices without a question; the page asks
  only about new characters and shows each reused voice as "fixed by the series". The owner may override one on purpose.
- **`story-approved` to `listening-review` (owner, 2026-12-17).** Only after the owner says the text and the characters are OK does
  the coordinator render the Farsi audio (`tools/dino/premade-audio`, Farsi only) and send the same review page with a play button
  per page. The owner then corrects the reading and the Farsi text; each fix re-renders only the changed clips. When the
  owner says it is right, the book is `text-approved` and the other 13 translations start.
- **Characters and places early (owner, 2026-12-17, replacing the 2026-11-30 rule that the characters were shown and approved in `illustrating`, before any page).** "After I approved the story, you have enough to create the characters and places for each book in parallel with generating the farsi voices. ... when I reviewed and approved the stories, I can just review the characters and farsi audio and leave you to generate images by your own, before my last full review." So at `story-approved` the coordinator starts, in parallel, the Farsi audio and the illustrator's `setup` mode (character sheets, line-up, place sheets). The `listening-review` page shows the characters, the places and the Farsi audio (at 1.75x) together, and "text approved" approves all of them. After `text-approved` the pages are drawn with no further owner OK; the only owner step left is the full review (`waiting-for-final-approval`). A character change the owner asks for after that is a redraw of the affected pages.
- **What the owner hears later (owner, 2026-11-30).** Once the English audio is rendered (with the translations), the
  coordinator sends a private listening page (nothing waits on it). The characters and places are no longer shown in `illustrating`: see the 2026-12-17 rule above.
- **Free to use everywhere.** A retold tale must be public domain in every country Dino sells in. Retell from the old
  original text, never from a film or a modern picture book. No trademarked character names or pictures (Beatrix
  Potter's are trademarked). No Winnie-the-Pooh before 2027-01-01.
- **Where the work lives.** Each book has its own branch and worktree from `draft-review` on
  (`feat/dino-book-<stem>`, `../ReadTheStupidText-worktrees/book-<stem>`), with a draft PR opened at once, so
  nothing is lost between rounds. A state change is a small docs PR to `main` that edits only that book's row.
- **Ages:** "young" in the Ages column means 1-5 (`ageMin` 1, `ageMax` 5), never 3-5 (owner, 2026-12-31: "I dont have that! it should be changed to 1-5").
- **Stories we don't publish.** Read the list at the end of this file before suggesting or planning a tale: a story on it is never suggested, written or drawn again unless the owner names it. A tale that only works with a part our rules forbid belongs there, not in the queue.
- **Owner words only.** A move the owner makes (`story-approved`, the `listening-review` to `text-approved` move, final approval) is written only from the owner's
  own words, in the same turn, with the date.

## Books

| # | Book | Stem | State | Ages | Source to retell from | Agreed retelling | Branch / PR | Updated |
|---|---|---|---|---|---|---|---|---|
| 12 | The Boy Who Cried Wolf | `boy-who-cried-wolf` | `waiting-for-final-approval` (since 2026-12-31; all 18 pages, covers, languages and audio done, full review passed, the review page shows the finished book; characters approved and pages asked for by the owner after he had the listening page, 2026-12-31: "the fisherman, the crow  and the boy who cried wolfs characters are approved. draw the pages"; on his word the pages are drawn while the other languages are translated; cover picks front 1, back 1; story approved by the owner, 2026-12-31: "The Boy Who Cried Wolf: the story is accepted. the translation had 2 problems that I told you. after fixing them you can go to the next stage"; both fixed; voices: Boy Achird, Farmer Umbriel, Baker Sulafat, Old Man Iapetus, Wolf Elio; the lamb has one black ear, and three cover sketches show two: pin it in the page prompts; [review page](https://claude.ai/artifact/FobaiJRmii7z6yeC777eAV)) | young | Aesop (Townsend's 1867 English translation) | The wolf only frightens the sheep, which run off into the woods; the villagers help find every one; the boy says sorry and learns to tell the truth | `feat/dino-book-boy-who-cried-wolf`, draft PR #2861 (worktree `book-boy-who-cried-wolf`) | 2026-12-30 |
| 13 | The Fisherman and His Wife | `fisherman-and-his-wife` | `waiting-for-final-approval` (since 2026-12-31; all 25 pages, covers, languages and audio done, full review passed, the review page shows the finished book; characters approved and pages asked for by the owner after he had the listening page, 2026-12-31: "the fisherman, the crow  and the boy who cried wolfs characters are approved. draw the pages"; cover picks front 2, back 1; story approved by the owner, 2026-12-31: "The Fisherman and His Wife is approved and the voices are selected other than page 26 that is. you can start the next steps after removing the page 26"; page 26 is removed, 25 pages; voices: Fisherman Sadaltager, Ilsabil Vindemiatrix, Flounder Iapetus; [review page](https://claude.ai/artifact/N3vtLQQAbqUBpZMZYKiCVB)) | 6-8 | Brothers Grimm, tale 19 (written down from Philipp Otto Runge's Low German telling, 1812) | A fisherman lets a magic fish go; his wife sends him back to wish for a bigger house, then a castle, then more, until it all vanishes and they are back in the dirty old hut, as in Grimm, with no happy ending (owner, 2026-12-31: "there is no need to end it well"); nobody hurt; the storm and its ships in danger stay (owner, 2026-12-31: "storm danger, ship tossing up and down is ok") | `feat/dino-book-fisherman-and-his-wife`, draft PR #2862 (worktree `book-fisherman-and-his-wife`) | 2026-12-30 |
| 14 | The Magic Porridge Pot | `magic-porridge-pot` | `waiting-for-final-approval` (since 2027-01-01; all 17 pages, covers, languages and audio done, full review passed, the review page shows the finished book; owner, 2027-01-01, after he had the listening page: "characters of both books are accepted. continue"; as with the Wolf, the pages are drawn while the other languages are translated; cover picks front 4, back 2; [review page](https://claude.ai/artifact/UUWfyK17WRvQUszpqqcb92)) | young | Brothers Grimm, tale 103 (*Der süße Brei*) | A girl gets a pot that cooks porridge when told to; her mother starts it but does not know the words to stop it, and porridge fills the house and the street; the girl comes home and stops it, and whoever wants to come back to town has to eat their way in; nobody hurt | `feat/dino-book-magic-porridge-pot`, draft PR #2925 (worktree `book-magic-porridge-pot`) | 2027-01-01 |
| 15 | Hans in Luck | `hans-in-luck` | `waiting-for-final-approval` (since 2027-01-01; all 26 pages, covers, languages and audio done, second full review passed, the review page shows the finished book; owner, 2027-01-01, after he had the listening page: "characters of both books are accepted. continue"; the Grinder's song is read by Google's voice until a sung version is made; cover picks front 3, back 1; [review page](https://claude.ai/artifact/Khu5XCRtnm9JTRkoXFuQ2q)) | 6-8 | Brothers Grimm, tale 83 (*Hans im Glück*) | Hans swaps a lump of gold for a horse, then a cow, a pig, a goose and a grindstone, which falls into a well; he goes home with nothing, sure he is the luckiest person alive, as in Grimm; nobody hurt | `feat/dino-book-hans-in-luck`, draft PR #2926 (worktree `book-hans-in-luck`) | 2027-01-01 |
| 16 | Juha Counts His Donkeys | `juha-counts-his-donkeys` | `planned` (owner, 2026-12-31: "add 3 and 4 to the book plan as well") | young | The Juha folk tale (Middle Eastern) | Juha counts ten donkeys while walking but only nine while riding, because he forgets the one he is sitting on; a short tale, so the writer stretches it to at least 10 pages | | 2026-12-31 |
| 17 | The Enormous Turnip | `enormous-turnip` | `planned` (owner, 2026-12-31: "add 3 and 4 to the book plan as well") | young | Russian folk tale (Afanasyev's collection; Tolstoy's retelling) | Everyone pulls at the turnip together, and the little mouse makes the difference | | 2026-12-31 |

The writer checks each source text and its public-domain status before a book moves to `draft-review`, and writes
both into `content/dino/<stem>/original.md`.

## Stories we don't publish

- **The Monkey and the Turtle** (`monkey-and-turtle`; *Kalila wa Dimna*). Owner, 2026-12-31, after reading the draft: "The Monkey and the Turtle is too rough! and taking away any of the parts would break the merit of the story. put it in the bad story list that I do not want to publish". The draft is in the closed PR #2859.
