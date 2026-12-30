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

When the owner gives final approval, the book is packed and shipped (create-dino-story step 7 and the 7b store
product), and **its row is removed from this file** in the same docs change. Git history keeps the record.

## Rules

- **Order.** The table is in queue order, top first. The next `translated` book to enter `illustrating` is the
  highest one in the table.
- **Free books.** Add `access: free` to a free book's row when it is planned, so no store product is made for it (as its own item in the State cell, e.g. "`planned` (access: free)"; the products job reads it at `text-approved`, before the book's folder is on `main`).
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
- **Characters and places early (owner, 2026-12-17, replacing the 2026-11-30 rule that the characters were shown and approved in `illustrating`, before any page).** "After I approved the story, you have enough to create the characters and places for each book in parallel with generating the farsi voices. ... when I reviewed and approved the stories, I can just review the characters and farsi audio and leave you to generate images by your own, before my last full review." So at `story-approved` the coordinator starts, in parallel, the Farsi audio and the illustrator's `setup` mode (character sheets, line-up, place sheets). The `listening-review` page shows the characters, the places and the Farsi audio (at 1.75x) together, and "text approved" approves all of them. After `text-approved` the pages are drawn with no further owner OK; the only owner step left is the full review (`waiting-for-final-approval`). A character change the owner asks for after that is a redraw of the affected pages. Store products still start at `text-approved`, unchanged.
- **What the owner hears later (owner, 2026-11-30).** Once the English audio is rendered (with the translations), the
  coordinator sends a private listening page (nothing waits on it). The characters and places are no longer shown in `illustrating`: see the 2026-12-17 rule above.
- **Free to use everywhere.** A retold tale must be public domain in every country Dino sells in. Retell from the old
  original text, never from a film or a modern picture book. No trademarked character names or pictures (Beatrix
  Potter's are trademarked). No Winnie-the-Pooh before 2027-01-01.
- **Where the work lives.** Each book has its own branch and worktree from `draft-review` on
  (`feat/dino-book-<stem>`, `../ReadTheStupidText-worktrees/book-<stem>`), with a draft PR opened at once, so
  nothing is lost between rounds. A state change is a small docs PR to `main` that edits only that book's row.
- **Owner words only.** A move the owner makes (`story-approved`, the `listening-review` to `text-approved` move, final approval) is written only from the owner's
  own words, in the same turn, with the date.

## Books

| # | Book | Stem | State | Ages | Source to retell from | Agreed retelling | Branch / PR | Updated |
|---|---|---|---|---|---|---|---|---|
| 1 | Ali Baba and the Forty Thieves | `ali-baba` | `waiting-for-final-approval` (2026-12-09: all pictures passed the full review in 3 rounds; pages 7, 17, 18, cover and back cover drawn in ChatGPT; check-audio clean) | 8-10 | *One Thousand and One Nights*, Galland's French (1709-1717) | "Open sesame!" opens the robbers' cave; clever Morgiana fools the thieves, who end up stuck in their jars and are taken away by the town guards; Cassim is freed; no boiling oil, nobody cut or killed | `feat/dino-book-ali-baba`, draft PR #1601 (worktree `book-ali-baba`) | 2026-12-09 |
| 5 | The Ant and the Grasshopper | `ant-and-grasshopper` | `waiting-for-final-approval` (**approved by the owner, 2026-12-29: "ant and grasshopper is approved"**; merged the same day, not uploaded yet: held until Apple passes its in-app product, then the daily 03:30 UTC run of `dino-store.yml` uploads and lists it and this row goes; ready since 2026-12-29: 17 pages and both covers drawn, the full review passed on its second run after repairs, audio and pictures checks pass; the review page now shows the finished book for the owner's last look; translated 2026-12-29: 20 languages written, audio in all 22 passes `check-audio`; owner, 2026-12-29: "selected characters for ant and grasshopper. the voices and text is approved. do the rest."; Grasshopper is number 3 of the five; covers picked on the page 2026-12-29: front 5, back 1; Ant is Sulafat, Grasshopper is Achird; [review page](https://claude.ai/artifact/CHAsB1WfCkRVpif3Dn69cJ)) | young | Aesop (Townsend's 1867 English); La Fontaine's *La Cigale et la Fourmi* (1668) | The ants work all summer while the grasshopper sings; in winter they share their food and he plays music for them; next summer he helps | `feat/dino-book-ant-and-grasshopper`, PR #2713 merged (worktree `book-ant-and-grasshopper`) | 2026-12-28 |
| 6 | The Fox and the Crow | `fox-and-crow` | `waiting-for-final-approval` (since 2026-12-29: 14 pages and both covers in, the full review passed after four small repairs, audio and pictures checks pass; the review page shows the finished book; translated 2026-12-29: 20 languages written, audio in all 22 passes `check-audio`; owner, 2026-12-29: "fox and crow are approved, both text, and characters. only 1 comment on the audio but the rest is ok"; that comment, «تالاپ» read "taalaap", is recorded again; covers picked: front 3, back 1 (corrected by the owner on the page: "the one with the crew"); story approved by the owner, 2026-12-29: "I accept the second story: The Fox and the Crow wiht my edits. I selected the sounds. go to next level for it", with changes to pages 2, 8, 9 and 13; Crow is Kore, Fox is Achird; [review page](https://claude.ai/artifact/ADeNePrVYh57DYcunMEiYt)) | young | Aesop (Townsend's 1867 English); La Fontaine's *Le Corbeau et le Renard* (1668) | The fox praises the crow's singing, she opens her beak and the cheese drops; a short tale, so the writer stretches it to at least 10 pages | `feat/dino-book-fox-and-crow`, draft PR #2715 (worktree `book-fox-and-crow`) | 2026-12-28 |
| 7 | The North Wind and the Sun | `north-wind-and-sun` | `waiting-for-final-approval` (**approved by the owner, 2026-12-30: "The North Wind and the Sun is approved completely"**; merged the same day, not uploaded yet: held until Apple passes its in-app product, then the daily 03:30 UTC run of `dino-store.yml` uploads and lists it and this row goes; ready since 2026-12-29: 13 pages and both covers in, the full review passed after four small repairs, audio in all 22 languages and pictures checks pass; the review page shows the finished book; owner, 2026-12-29: "the story and characters are ok. I choose the woman instead of the man. just need to choose her voice. generate the rest."; his two notes on the Farsi of pages 4 and 12 are done; North Wind is Algenib, Sun is Umbriel; the Traveller is Kore and the covers are front 3 and back 2, picked on the page 2026-12-29; [review page](https://claude.ai/artifact/PJnpkq3tsv6e3gN4ADGj4Y)) | young | Aesop (Townsend's 1867 English); La Fontaine's *Phébus et Borée* (1668) | The wind and the sun bet who can get a traveller's coat off; the wind blows and he holds it tighter, the sun shines and he takes it off | `feat/dino-book-north-wind-and-sun`, PR #2714 merged (worktree `book-north-wind-and-sun`) | 2026-12-28 |
| 8 | The Man, the Boy and the Donkey | `man-boy-and-donkey` | `story-approved` (owner, 2026-12-30: "The Man, the Boy and the Donkey story and text accepted. the voices also selected. go to the next stage"; the Donkey is lost for good, his pick; voices: Man Orus, Boy Laomedeia, Donkey Umbriel, Woman Sulafat, Grandpa Charon, Girl Cleo, Townsman Zubenelgenubi; [review page](https://claude.ai/artifact/VWZK2FQ7yHEpz8cwc1sYAy)) | young | The Juha folk tale; Aesop; La Fontaine's *Le Meunier, son fils et l'âne* (1668) | A father and son take their donkey to market; whoever rides, someone on the road complains, so they keep swapping; you can't please everyone | `feat/dino-book-man-boy-and-donkey`, draft PR #2764 (worktree `book-man-boy-and-donkey`) | 2026-12-30 |
| 9 | The Emperor's New Clothes | `emperors-new-clothes` | `story-approved` (owner, 2026-12-30: "I selected the voices and read the text. I accept the book. the new pages should be written probably but go to the next stage."; the new pages come from his "do more pages since you can do it for 5-9 years.", up to 26 in all, and are being written; the 18 pages he read keep their wording apart from his own notes; he reads the new pages when he listens to the Farsi; voices: Emperor Algenib, Minister and Dad Sadaltager, Councillor Iapetus, Snip Puck, Snap Achird, Child Cleo, Crowd Fenrir; [review page](https://claude.ai/artifact/7myjr9AJEt2o4P8PNicvCp)) | 5-9 | Hans Christian Andersen, 1837 | Two tricksters "weave" invisible cloth; a child says what everyone sees; the emperor is naked, as in Andersen (owner, 2026-12-30: "being naked is ok!"), and laughs at himself | `feat/dino-book-emperors-new-clothes`, draft PR #2765 (worktree `book-emperors-new-clothes`) | 2026-12-30 |
| 10 | The Crow and the Pitcher | `crow-and-pitcher` | `listening-review` (2026-12-30: the Farsi audio, the character and place sheets, 5 front and 2 back cover sketches are on the page, waiting for the owner's "text approved" and his cover pick; story approved by the owner, 2026-12-30: "The Crow and the Pitcher is ok. both the story and the text"; Crow is Laomedeia, picked on the page; [review page](https://claude.ai/artifact/DKtB3bXQkcd3aFgXdoYxwu)) | young | Aesop (Townsend's 1867 English) | A thirsty crow drops pebbles into a jug one by one until the water rises high enough to drink; a short tale, so the writer stretches it to at least 10 pages | `feat/dino-book-crow-and-pitcher`, draft PR #2766 (worktree `book-crow-and-pitcher`) | 2026-12-30 |
| 11 | The Monkey and the Turtle | `monkey-and-turtle` | `planned` | young | *Kalila wa Dimna*, Ibn al-Muqaffa's Arabic (8th century), the monkey and the turtle | A monkey shares figs with a turtle friend; the turtle's wife wants the monkey brought home for his figs, and the clever monkey talks his way back up his tree; they stay friends | | 2026-11-29 |
| 12 | The Boy Who Cried Wolf | `boy-who-cried-wolf` | `planned` | young | Aesop (Townsend's 1867 English translation) | The wolf only frightens the sheep, which run off into the woods; the villagers help find every one; the boy says sorry and learns to tell the truth | | 2026-11-29 |
| 13 | The Fisherman and His Wife | `fisherman-and-his-wife` | `planned` | 6-8 | Brothers Grimm, tale 19 (written down from Philipp Otto Runge's Low German telling, 1812) | A fisherman lets a magic fish go; his wife sends him back to wish for a bigger house, then a castle, then more, until it all vanishes and they are happy again in their little hut; nobody hurt, no storm danger | | 2026-11-29 |

The writer checks each source text and its public-domain status before a book moves to `draft-review`, and writes
both into `content/dino/<stem>/original.md`.
