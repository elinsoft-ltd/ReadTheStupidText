---
name: create-dino-story
description: Make or illustrate a Dino Reader book - gentle story text for ages 1-9, cast descriptions, a cover and one picture per page drawn by driving the Gemini web app in the user's Chrome, a quality check of every picture on its small copy, then build, test and upload (a new book is Dino Plus only, never sold on its own). Use when the user says "make a Dino story", "illustrate <story>", "add pictures to <story>", "add a story to the store", "next book", "approve <book>", or anything in `book-plan.md`.
---

# Create or illustrate a Dino Reader story

Dino Reader's readers are **1 to 9 years old**. Two rules beat everything else in this skill, including
the classic tale and Gemini's output (Decision 130, Slice 119):

1. **Nobody gets hurt.** No eating, burning, boiling, drowning, beating, dying, falling to death, or
   threats of any of it; no "licks his lips". Conflicts end
   gently: cold bubbly water, a fright that turns into a laugh, a sorry, running home, a new friend.
   **A book whose minimum age is 6 or more keeps the source's own ending**, sad, unfair or bitter as it is: no happy, comforting or made-up last page, and the characters feel what the story makes them feel (owner, 2026-12-31, on The Fisherman and His Wife: "there is no need to end it well. the 6 year olds can understand the consequences and the greed"; "the wife should have been devestated"). Only "nobody gets hurt" and "nothing religious" still change it.
   **Fire, lamps, matches, hearths, hot water and breaking glass near a character are fine** when nobody is actually burned, scalded or cut (owner, 2026-12-17: "there is no problem for any kids to see fire near characters"; the old "no fire or hot water near a character" line made writers cut a lamp, a match and a hearth from Bremen).
   **The rule is about characters, people and animals, never about things:** boats sink, roofs break, houses blow down, storms rage, as in the source (owner, 2026-12-29, on La Fontaine's sunken boats softened to bobbing ones: "no one is hurt! boats are not people! the rule does not apply!"). **Danger alone is not harm either:** ships tossing in a storm and firing their guns for help stay, because nobody is hurt (owner, 2026-12-31, on The Fisherman and His Wife: "storm danger, ship tossing up and down is ok. no body is getting hurt so the rule does not apply here"), and a retelling line in `book-plan.md` never softens the source beyond the owner's own rules. Take every owner rule at its exact words; one that has to be stretched to reach a detail does not reach it, and the detail stays.
   **A retelling changes the original only where one of the owner's named rules forces it** (nobody hurt, killed, cooked or threatened; nothing religious, and old myths are not religion: owner, 2026-12-29, "greek gods are not religious ... they are just myth. no one beleive in them!", so Phoebus, Boreas, Iris or a phoenix stay as the source has them; page and word limits). Every other detail of the source stays, whatever the writer thinks of it (owner, 2026-12-17: "dont change stories on your own unless it breaks my rules"). `original.md`'s change list names, for each change, the rule that forces it; a change with no named rule is put back. The reviewer fails a change with no rule.
   **A grown-up who is naked in the source stays naked** (owner, 2026-12-30, on the Emperor put in long underwear in *The Emperor's New Clothes*: "nope! being naked is ok! update the fucking skill!"): never add underwear or clothes the tale does not have, in the text or the picture. The text says it plainly and funnily. The picture is a simple cartoon and never shows private parts: he is drawn from behind or something in the scene is in the way, and the picture plan names what. A child character is never drawn naked.
2. **No picture is accepted without the check on its small copy** (step 5). Nobody, the coordinator included, ever opens a whole original at full size (Slice 375): look at `<name>.small.jpg` (896x1200), and open a full-size crop only for one named fault. A rejected picture is never kept: candidates are saved only to be checked, and rejected ones are deleted.
3. **A picture the user accepted is theirs: never redraw it or save over it unless the user names that page.** When the user accepts a page ("OK", "accepted", "that one is fine"), write it in the same turn in `art.md`'s `## Accepted by the user` list (page, file name, size in bytes, date). Every redraw brief lists those pages as do-not-touch, and a new rule (new character sheets, a new crowd) changes only pages not on the list unless the user says otherwise. Before any picture is saved over an existing file in `high-res/`, `pictures/` or the book folder, copy the old file to `<working folder>/previous/<name>` first. `after-save.ps1` enforces both (Slice 447; Slice 694 part D): it refuses (exit 1, file untouched) a target listed in the nearest `art.md`'s `## Accepted by the user` table unless called with `-UserAskedRedo` (use it only when the user named that page), and copies any picture it replaces to the working folder's `previous/` first (always pass `-BackupFolder <working folder>/previous`; a target inside a book folder, one with an `art.md` above it, is refused with exit 1 and nothing touched when it is missing, and a `cand-*` target without it backs up to `previous/` beside it; never inside `content/` or `high-res/`). The list may be a table or bullets (any picture file name in the section counts, heading matched by prefix); a section with entries but no readable file name refuses every save, so fix the list. `after-save.ps1` takes the same `-UserAskedRedo` and `-BackupFolder` (the global `gemini-step.ps1 save` of the drawer writes only to the staging folder). A count of "missing" pages is read from that list and the folder, never from the last review. The list holds only the user's own words: a coordinator's "done and accepted" status line is not an acceptance until the user says so. Two more round rules from the same book: check each page against its plan line the moment it is saved and redraw it before starting the next, and compare every new place sheet with the book's other place sheets (same seats, walls, lights) before accepting it. (2026-11-14, Good Enough: a round I scheduled redrew nine pages the user had accepted and saved over them with no copy; the user's 2 missing pages became 10 until the scratch copies were found.)
   **Recover before you redraw.** Every try stays in the book's `tries/` folder (the `kept` copy of its picture-log row) and in the drawer's `chatgpt-png/` originals. Before redrawing a page that is missing or was lost, take the pictures that page already had from there, and check them on their small copies; redraw only a page whose every earlier picture failed the review. (The user, 2026-11-14: "no need to regenerate them. you should only regenerate the ones that was failing a review".)

Every book is one folder, `content/dino/<stem>/` (Slice 157): `story.md`, `book.json`, `pictures/`, `cover.jpg`, `cover-thumb.jpg`, `translations/`, `art.md` and `characters/`.
Per-book prompts, cast and check results live in `content/dino/<stem>/art.md`.

## 0. The book plan (`book-plan.md`)

Books are planned in **`book-plan.md`** at the repo root, never in `plan.md` (owner, 2026-11-29: "The books are not
something we build"). Read it first; it holds the states, the queue and the rules, and it wins over this skill on
order and states. In short:

- `planned` → `draft-review` → `story-approved` → `listening-review` → `text-approved` → `translated` → `illustrating`
  (or `illustration-paused`) → `waiting-for-final-approval` → shipped, and the row is removed. (Flow of owner, 2026-12-17;
  the old `transcribed` state is gone.)
- **`draft-review` (no audio):** the writer writes `content/dino/<stem>/original.md` (the source text, where it came from, why it
  is public domain everywhere) and `story.md`, **and the Farsi translation only** (`translations/fa.json`, with the Farsi
  glossary, step 1), and `original.md`'s change list names, per change, the owner rule that forces it (no rule, no change).
  The reviewer checks only the owner's rules, the page and word limits and fidelity to `original.md`, never taste. The
  coordinator publishes **one private review page (Artifact tool, built before the owner asks where to read)** with the original
  tale in full, the change list (rule-forced vs the writer's own choice needing the owner's OK), the English and Farsi side by
  side per page, and **voice suggestions per character**: a written reason plus short samples of existing voices from earlier
  books (nothing new is rendered); three candidates only for a character no earlier voice fits; a series book takes the series'
  voices (`.claude/skills/create-dino-story/series/<name>-voices.md` in this repo, since `content/dino/` holds only book folders; row item `series: <name>`) and the page asks only about new characters.
  **Render no Farsi audio and no voice samples in this state.** The owner corrects the text and picks voices. Every
  correction round stays `draft-review` and fixes the English, the Farsi and the glossary together; the page is republished.
- **`story-approved`** only on the owner's own words ("story approved": text and characters OK). Then the coordinator starts **three things in parallel
  (owner, 2026-12-17; covers 2026-12-18)**: the `dino-story-illustrator` in `setup` mode (character sheets, line-up, place sheets; ChatGPT only, within the cap of two illustrators at once; these do not count as the one book in `illustrating`), the **cover ideas** (a non-series book: the coordinator writes 5 front and 1-2 back ideas from the text itself and the illustrator's `cover-ideas` mode draws them as small sketches; never a text list for the owner, never an ask for ideas; `dino-cover` skill, Mode 2; a series book reuses the series design and has no ideas), and renders the
  **Farsi clips only** (`tools/dino/premade-audio`, Farsi; the Farsi songs first, see *Sung lines*) with the picked voices (`audio-cast.json`) and sends the same page
  with a play button per page (per-page MP3 files; the page cannot play m4a). **Every audio element on the page plays at 1.75x,
  always (owner, 2026-12-17: "1x is too slow"):** set `playbackRate = 1.75` at `loadedmetadata`, at `play` and at `ratechange`.
- **`listening-review`:** the owner listens to the Farsi and looks at the characters and places on **one private page** (the review page, with the character sheets, line-up and place sheets added, each named with the pages that use it, and a **Covers** row: the 5 front sketches numbered 1-5 and the 1-2 back sketches, with one pick per book; the pick may come any time before `waiting-for-final-approval` and unblocks the final cover), and corrects the reading, the Farsi text (a name's spelling, a word, an idiom
  said by meaning), the characters and the places. Each Farsi fix is made in `fa.json` and the glossary and only the changed clips are re-rendered; a character or place change goes back to a `setup` illustrator for those sheets only; the page is
  republished. The owner's "text approved" moves the book on **and also approves the characters and places**: write it in `art.md` under `## Characters accepted by the owner` (files, date, his words) the same turn.
- **`text-approved`** only on the owner's own words. Then the writer translates every other language in `UiLanguage.Supported` (step 1). All of them
  pass → `translated`. No store product is made, at this or any other state: a new book is Dino Plus only (step 7b).
- **After `text-approved` the coordinator draws the pages on its own (owner, 2026-12-17):** no further owner OK before the pictures; the only owner step left is the full review (`waiting-for-final-approval`). A character change after that is a redraw of the affected pages.
- **One book in `illustrating`** at a time (only page drawing counts, not `setup` sheets), the highest `translated` row. A high-priority book pauses it
  (`illustration-paused`): running page groups finish, no new group starts, and the paused book resumes first when
  the priority book is drawn.
- **`waiting-for-final-approval`** when the full review passed, `check-audio` prints no gap and the book has its **picked cover** (front and back made by `dino-cover`; no pick, no state). The owner's
  approval starts step 7, and the book is published at once: it waits for no store (step 7b); the docs change that ships the book also removes its row.
- Every state change: a small docs PR to `main` editing only that book's row (state, branch / PR, date).

## Who does what

The main thread coordinates and never drives Gemini or writes a book's text itself; that keeps its
context free of screenshots, pictures and the translation files.

1. **`dino-story-writer`** (Opus, high effort): steps 1-2 with the `dino-storytelling` skill. Several may
   run at once, one book each, in their own worktrees.
2. **`dino-story-reviewer`** (Opus, high effort), **text** mode: the owner's rules (rule 1, nothing religious), page and word
   limits, one action per page, fidelity to `original.md`, the picture plan; **not taste** (owner, 2026-12-17). Failed pages go back to the writer, then review again, before any
   picture is drawn, since pictures cost Gemini quota.
   **Voices are chosen in `draft-review`, before any audio** (owner, 2026-12-17; the user, 2026-11-18, wanted them early too). In the same turn that the English and Farsi text go to the user
   for their read, put the voice suggestions on the same review page (see `draft-review` above); no `voice-pick` samples are rendered
   for a new Farsi voice until the owner has approved the text and characters. The cast rarely changes with a
   text edit, and clips of unchanged lines are reused. Once the user accepts the text, compare its speakers and tagged lines
   (a new speaker, a chorus line such as "they said together", a renamed character) with the picks, and ask about every new
   voice decision at once, in that same turn, never later. With the picks in, render the English audio while the pictures are
   drawn, and each translation's audio as soon as it is written, so nothing waits on the user at the end.
   **Listening page (`listening-review`, owner, 2026-12-17).** Only after "story approved" and the Farsi clips are rendered
   (and again after any re-render), the coordinator republishes the review page (Artifact tool) with, per page, the English and
   the Farsi text and a play button for the Farsi clip, plus the character sheets, line-up and place sheets from `setup` (once it has reported). **Farsi audio on this page plays at 1.75x, always** (owner, 2026-12-17:
   "1x is too slow"): every audio element gets `playbackRate = 1.75` at `loadedmetadata`, `play` and `ratechange`. The owner's
   fixes are made in `fa.json` and the glossary and only changed clips re-rendered; the owner's "text approved" ends the state.
   The English audio and each translation's audio are rendered after that, with the translations, and checked by `check-audio`
   before `waiting-for-final-approval`.
3. **`dino-story-illustrator`** (Sonnet, medium effort): steps 3-6. **Two at once across the machine, on separate books or on page groups of one book** (the user's choice,
   2026-11-17, after two of four tabs got stuck on Love from Seagull Island; it was four from 2026-10-26; page groups 2026-11-01; the user may raise it again). **Each illustrator opens its own tab with `tabs_create_mcp` and uses only that `tabId`**: never a tab `tabs_context_mcp` lists or hands it (other illustrators' chats are there; 2026-11-17 one was handed two foreign tabs), and it never closes a tab or tab group it didn't open (one closed another's tab group the same day). What makes it work: every illustrator acts only on its own `tabId` (the global `chatgpt-draw` agent opens and closes its own tab per picture; no key events, never `computer` clicks); the lock (`~/.claude/skills/picture-draw/gemini-lock.ps1`) is held only around an account switch and the save, by the drawer; each illustrator closes its own tab when done (reset tab groups left ~20 orphans). Four in parallel
   drew about 39 accepted pictures an hour against 15-25 for one, but the limit is two (user, 2026-11-17, confirmed 2026-11-25). If Gemini answers 1095 or shows a CAPTCHA, report
   it; at most 3 reloads to look for a model or menu item that isn't there, then report it missing; never reduce the number of illustrators without asking the user. It ends with `contact-sheet.jpg`, every picture on one sheet.
   **One book is drawn by 2 illustrators at once whenever the machine has room** (the user, 2026-11-01: pages
   hardly depend on each other; each chat only needs the line-up and its page descriptions). The cap of two
   counts across the machine, and only one book is ever in `illustrating` (`book-plan.md`), so both slots go to that book. Three phases:
   - **Setup, one illustrator (`setup` mode, SKILL.md step 3's character chat, step 2 in the agent file):** the character sheets and line-up, plus one **place sheet** per
     setting used on several pages (kitchen, garden, bedroom...), drawn in the same chat right after the line-up, saved as
     `characters/place-<slug>.jpg` and listed in `art.md` with the pages that use each. Place sheets keep the
     same room or garden across parallel chats (Freddy and the Slipper drew three different gardens in three chats).
   - **Setup runs at `story-approved`, and "text approved" accepts it (owner, 2026-12-17, replacing the 2026-11-30 step "show me and get an approval before generating the pages").** The coordinator starts `setup` at `story-approved`, in parallel with the Farsi audio, and when it reports puts the character sheets, the line-up and the place sheets (each named, with the pages that use it) on the `listening-review` page beside the Farsi audio. The owner's "text approved" accepts them: write the acceptance (files, date, his words) in `art.md` under `## Characters accepted by
     the owner` the same turn. No further OK is asked before the pages: after `text-approved` and `translated` the coordinator starts the `pages` groups on its own. A change the owner asks for before approval goes back to a `setup` illustrator for those sheets only, then the page again; after the pages exist it is a redraw of the affected pages. A book whose characters the owner already accepted skips setup.
     **Brief to start it:** "Mode `setup` for book `<stem>` (worktree `<path>`): the character sheets, the line-up and one place sheet per setting used on several pages, ChatGPT only (`draw with: chatgpt`), saved under `characters/`, listed in `art.md`; report and stop, draw no page. The book is in `story-approved`; this is not the `illustrating` slot."
   - **Pages, 2 illustrators (`pages` mode), each with its own page group** (pages 1-7, 8-14 ...; **never the cover or back cover: those are made by the `dino-cover` skill**, Slice 607):
     each pastes the line-up and the place sheet its pages use (two pictures: `Put` the line-up and paste, wait for the thumbnail,
     then `Put` the place sheet and paste, all inside one lock hold), works in its own tab with the lock owner
     `<stem>-<group>`, the group label a simple word without commas (`g1`..`g4`; the brief lists each group's pages), saves candidates to its own sub-folder of the working folder and writes its check rows to
     `<working folder>/<group>/checks.md`, never to `art.md` (one writer per file). Pages that really depend on
     another picture (the same pose continued, an object handed over) go in the same group. **No group is more than about 5
     pictures** (Slice 356): the context an agent re-reads grows about 15k per picture, so a long book is split into more groups,
     each a fresh agent that stops and reports when its group is done; run them as the four slots free up.
   - **Finish, one illustrator (`finish` mode):** first checks that every page and the cover has an accepted picture (from this run's groups, or the repo's existing ones for pages not redrawn) and stops naming any missing page, then merges every group's check rows into `art.md`, runs
     `prepare-story-pictures.ps1`, the contact sheet and `stamp`, then the full review runs as usual. Redraws after
     the review are split into groups the same way when there are more than three; each redraw group has at most three
     pictures (the redraw rule stays at three, below the general cap of 5 above).
4. **`dino-story-reviewer`**, **full** mode: every picture's small copy (a full-size crop only for one named fault) against its page and the line-up,
   and characters, places and time of day consistent across the book. Failed pages go back to the
   illustrator (or the writer), then review again until `PASS`. The coordinator may glance at the contact
   sheet but never accepts a book from it. Then step 7 goes through the usual gate and ship.

The reviewer never reviews its own work and changes nothing. Its pass is required before a book ships;
the illustrator's own step 5 check still runs on every candidate.

Version bump (starters only; Slice 239): the writer bumps it when the text changes; the illustrator bumps it when only pictures change
(`dotnet run --project tools/dino/DinoReader.BookBuilder -- stamp <stem>` raises `version` in the book's `book.json` and stores its content hash; CI's `check` fails when a starter changed without it).
A **store book needs no stamp**: `publish-store` compares its content hash with the live store and uploads a changed book as live + 1. A store book is content only: it never edits `src/`, `tests/`
or app files (its titles are `content/dino/<stem>/titles.json`, no row in `ShippedTitles.cs`; tests derive book counts from the folder), so its PR and merge run no test, no app build and no
PR check, only the store upload. No book is bundled in the app any more (Slices 261, 265), so every book change, audio clips included, runs only the store upload. Deleting a store book's folder delists it on the next merge (packages stay).
**Three check stages (Slice 558), one list of checks that `build --live` also runs:** `dotnet run --project tools/dino/DinoReader.BookBuilder -- check <stem> --stage text|pictures|audio`. `text` (id, title/author/credit, age range, `titles.json`, `story.md`, builds, 8 to 18 pages, or 8 to 26 when the book's minimum age is 5 or more, cast and voices) is run by the writer at its end and by the illustrator before it draws (a failure means no drawing); `pictures` (adds one picture per page and the high-res gate) is run by the illustrator at its end and **must pass before any audio is rendered**; `audio` is `check-audio`. They match the book states of `book-plan.md`: `text` from `draft-review` on, `pictures` before `waiting-for-final-approval`, `audio` before it ships.
**A book reaches the store only with complete audio (Slice 277):** `dotnet run --project tools/dino/DinoReader.BookBuilder -- check-audio <stem>` must print no gap (after `node tools/dino/content/content.mjs pull --dir content/dino --include "content/dino/<stem>/audio/*/manifest.json"`):
a pack in every language in `UiLanguage.Supported`, a clip for every sentence the app reads, no clip for text that changed, no missing or empty clip file. The app has no device-voice fallback, so after any text
change regenerate the clips with `tools/dino/premade-audio` before the PR (`python tools/dino/premade-audio/render_all.py --books <stem>[,<stem>...]` renders every language of one or many books in one batch round, then runs `build-listen-all`, `check-audio`, `stamp`, `build` and `check` once: the premade-audio README, *Batch mode*). **Google audio goes by batch only (half price). Never ask Google or any other service to listen to a clip and say what it hears: the owner listens.** `publish-store` and `tools/dino/upload-store-story.ps1` refuse a book with a gap (`-CheckOnly` runs just the check); `check-audio --live` checks what the live store serves.
**A sound word the voice gets wrong is fixed with a kept recording of the word, never with another spelling (Slice 809, owner 2027-01-01 on «شالاپ»).** `say-words.json` names the recordings per voice and the render cuts them into the line (premade-audio README). After every Farsi render the coordinator lists each line holding a listed word and says where its sound came from (the report `generate.py` and `render_all.py` print: a kept recording, an accepted clip, or "the voice itself: the owner has to hear this one") before the page goes to the owner; a line whose sound is the voice's own is named to the owner as one to hear. When the owner accepts a take of a word, cut it into `tools/dino/premade-audio/words/<lang>/`, add it to `say-words.json` and render again the same turn.
**Book files are pushed, not committed (Slice 675):** the books live in the private content store and `content/dino` is a pull of it (this repo's git ignores the folder), so no routine commits, adds or restores a book file with this repo's git. **A routine that will write one book's files starts with `node tools/dino/content/content.mjs pull --own --dir content/dino --include "content/dino/<stem>/**"`** (the worktree's own writable copy: the text of every book, about 44 MB, plus the pictures and audio of that one book; the plain pull links to shared, read-only books, where a write and `push` are refused; Slice 727). **A new book has no files to fetch yet, so its include is `--include "*/story.md"`** (text only). Never run `--own` without an `--include` for one book: it copies every book's media, about 4 GB per worktree, and three of them filled D: on 2026-12-28; `push` leaves the books whose media was not pulled alone. Only work that changes every book takes the full copy, after reading the free space on D:. Run the pull once, before the first change, since a pull refuses a folder with unpushed text changes. A routine that wrote or changed book files (text, translations, pictures, audio, `files.json` inputs, and each book's `picture-log.jsonl`, which `picture-log.ps1` writes into the gitignored `content/dino/<stem>/`) ends with `node tools/dino/content/content.mjs push --dir content/dino`, run by the caller (the writer and illustrator agents never push themselves; they leave the files in the folder and say so): it uploads new fingerprints, opens the private repo's pull request and writes the new pin to `content.lock`, and the public pull request is that one-line change. Read a book as it is on `main` from the clone (`git -C content/dino show <commit>:<stem>/book.json`, the commit is line 1 of `content.lock` on `origin/main`), never `git show origin/main:content/dino/...`.
**The listening track is built on this PC and pushed (Slice 409, Slice 675):** after the clips (or any change to them), in the worktree's own copy (`node tools/dino/content/content.mjs pull --own --dir content/dino --include "content/dino/<stem>/**"`, unless the folder already is one), run `dotnet run --project tools/dino/DinoReader.BookBuilder -- build-listen-all <stem>` (build-audio, then the `listen-<lang>-v<n>.m4a` track of every language, ffmpeg from the PATH); push the tracks and `audio-cast.json` with the rest of the book (the paragraph *Book files are pushed, not committed* above). `check-audio` fails a book whose track is missing or older than its clips, and CI installs no ffmpeg. **The work that makes existing books' store files stale (a new track, a pack format, a picture size) rebuilds, pushes and uploads every affected book in its own PR and release run; a later unrelated upload never carries its backfill.**

Helpers in this folder: `after-save.ps1` (step 6, the book-only steps after the drawer's save), `contact-sheet.ps1`, `true-size-lineup.py` (line-up step), `picture-files.ps1` (the verdict) and `accepted-pages.ps1` (the save guard `after-save.ps1` loads). The drawing tools (the drawers, their scripts, the lock, the screen-on helper `gemini-keep-awake.ps1`, the reference sheet, the PNG-to-JPG converter and the Chrome helper) are global: `D:\ClaudeSkills\skills\picture-draw` (installed as `~/.claude/skills/picture-draw/`).

## Sung lines (Slice 770)

A line a character sings is an ElevenLabs Music song, voice plus backing music (owner, 2026-12-30: "this is good. voices match. apply this on the skill so it would be used going forward. fall back to google tts if I am out of credit in elevenlabs"). **Only sung lines:** everything else stays on Gemini, and ElevenLabs' "[singing]" text-to-speech voice is never used (owner: "neither are singing").

1. **Mark it** in `audio-cast.json`: `{"speaker": "Ant", "source": "<the English verse>", "sing": {"style": "Jolly children's marching song, one warm bright solo female voice", "seconds": 10}}`. The style names the kind of song and a singer like the character's Gemini voice (woman, man, boy, girl; warm, bright, deep); keep the same singer for all of a character's songs. The tool adds the language and the rest of the approved prompt.
2. **When:** in `listening-review` the Farsi songs before the Farsi render (`--langs fa`); the other languages' songs after `translated`, before their render (`--langs all`). List them: `python tools/dino/premade-audio/songs.py list --books <stem> --langs <fa|all>`.
3. **Read the credit once:** the ElevenLabs connection's `account_get_usage` (`character_limit` minus `character_count` is what is left). **A free `tier` counts as no credit for a book that goes to a store,** because the free plan gives no commercial licence: make no song, and tell the owner so once per book. **No ElevenLabs tools in this session is not "no connection":** the plugin is signed in on the second account, so run the steps through `claude -p` with `CLAUDE_CONFIG_DIR=C:/Users/ashka/.claude-b` and `--allowedTools` naming only the tools below (2027-01-01: two songs of Hans in Luck went to Google's voice because nobody looked there).
   **Copy the lyrics with their rows:** `songs.py list` writes each line of the verse on its own row under `[Verse]` and ends the prompt with "Sings the lines once each ..."; give a long two-line verse 15 seconds (`"seconds": 15` in the cast) (the same verse as one row in 10 seconds sang its first line three times and dropped the second). **Mark every linking -e and doubtful vowel of a Farsi verse first** (`fa-glossary.md`, *any sung line*): the singer guesses the unmarked ones, and eight songs were made again for it (owner, 2027-01-01). When the owner says a song is wrong, make it again once and put it on the page; no set of samples to pick from (owner, 2027-01-01: "all 3 were ok. you just needed to regenerate it once").
4. **Make them** (one song at a time; for many, up to 6 in one session and 5 sessions at once, as the 374 songs of Slice 811 were): `creative_create_flow` once per book, then per song `creative_generate_in_flow` with that `flow_id`, `node_type` music, model `eleven_music_v2_5`, the entry's `prompt`, and `model_parameters` `{"duration_seconds": <seconds>, "lyrics_type": "custom", "lyrics": "<lyrics>"}`, all copied from the list. Poll `creative_get_flow_run_status` until it is done (50-60 s a song), never send the same generation twice (it is charged again), download the file into the worktree's `tmp/` (keep it there until step 6 is done), then `python tools/dino/premade-audio/songs.py add --book <stem> --lang <code> --clip <clip> --file <mp3>`.
5. **Stop at the first refusal or error, or when the credits left are fewer than the next song's `credits`.** A paid plan also has a monthly cap on music minutes (Creator 62, Pro 304; https://elevenlabs.io/music-terms, read 2026-12-30), so a refusal can come with credits left; it is handled the same way. Nothing waits for the missing songs: the normal render (`render_all.py`) reads every sung line without a song in Google's voice. The report names those lines (book, language, lyrics) from a last `songs.py list`, so they can be made later; a later `songs.py add` plus `render_all.py` puts them in.
6. **After that language's render, add each song again:** run the same `songs.py add` with the kept file, so the volume matches the character's speech (before the render a new book has no speech clip to match), then `render_all.py` for the book steps. No new song is made.

## Board card and steps (Slice 431)

The coordinator opens **one card per book** before any work and keeps its steps current, so the agent board's process
optimiser can see the book's flow. **Reports fail open: a board error, a missing token or an unknown flag is skipped and
never stops, delays or fails a book; never wait on a report.**

- Card: `report_progress` (the `agent-board` tool) with key `readthestupidtext/task-<id>` (`<id>` a short random id, the same for the whole book), type `unplanned`, agent `session`, status `in_progress`, title "Dino book <stem>", outcome "Book <stem> shipped", why "A new Dino Reader book in every store", and `steps` as below. Resend the whole list at every step change.
- Steps (id = the process key with `-` for `/`; one `process` key each, the same key for the same kind of step in every book):

  | Step id | Process key | Who reports it |
  |---|---|---|
  | `story-write` | `story/write` | writer |
  | `story-translate-fa` | `story/translate-fa` | writer (the Farsi translation and glossary entries, in the `draft-review` round) |
  | `story-text-review` | `story/text-review` | reviewer (text) |
  | `story-voices` | `story/voices` | coordinator (the voice suggestions per character, built into the `draft-review` page before any audio; no `voice-pick` samples are rendered) |
  | `story-owner-read` | `story/owner-read` | coordinator (`draft-review`: the owner reads the English and Farsi text and picks voices, until "story approved"; active at the same time as `story-voices`) |
  | `story-audio-fa` | `story/audio-fa` | coordinator (only after `story-approved`: the Farsi clips rendered with the picked voices) |
  | `story-audio-listen` | `story/audio-listen` | coordinator (`listening-review`: the same page republished with the Farsi players, at 1.75x; blocked on the owner until "text approved") |
  | `story-translate` | `story/translate` | writer (every other language's translation; only after "text approved") |
  | `book-illustrate-setup` | `book/illustrate-setup` | illustrator (`setup`) |
  | `book-characters-owner-ok` | `book/characters-owner-ok` | coordinator (`blocked`, `waits_on: "owner"`, from the characters page until the owner's OK; sent like `story/owner-read`, with `needs_you`) |
  | `book-illustrate-group-g1`, `-g2`, ... | `book/illustrate-group` | illustrator (`pages`, one step id per group, created by the coordinator and named in that illustrator's brief) |
  | `book-illustrate-finish` | `book/illustrate-finish` | illustrator (`finish`, or `all`) |
  | `book-review`, `book-review-r2`, ... | `book/review` | reviewer (full; **a rerun after a FAIL gets a new step id and label** such as `book-review-r2` / "Review 2", so the first run's `findings` count is kept; the same for `story-text-review-r2`, and any redo of a step) |
  | `book-build` | `book/build` | coordinator |
  | `book-farsi-review` | `book/farsi-review` | farsi-review (a later, separate flow, Slice 154; the coordinator adds the step when it starts the review and names it in that brief) |

- **`story/owner-read` is sent as a `blocked` step with `waits_on: "owner"`** and a note naming what it waits on, from the moment the English goes to the user until they approve it; put the question in the card's `needs_you` ("Read the English and Farsi of <stem> and pick the voices; say 'story approved' when the text and characters are right", with the link) and its `after_answer`. **While the question is open the coordinator resends the same `needs_you` and `after_answer` in every `report_progress` (a report without them clears the question), keeps the step `blocked` with its note, and reports at least every 5 minutes.** The turn the user approves it sends `needs_you: null` and sets the step `done`.
- **`book/illustrate-group` and `book/illustrate-finish` start only after `book/characters-owner-ok` is done**, the same way.
- **`story/translate` starts only after the owner's "text approved"** (the end of `listening-review`; rule of 2026-11-17, step 1 below): never mark it active, and never dispatch the writer's round for the other languages, before that. The Farsi translation (`story/translate-fa`) is the one exception: it is part of the text the owner reads (2026-11-30). The optimiser's "work before approval" check reads this order; this flow is its negative case.
- Each agent reports its own step with `--under-step <step id>` as a child of the card (the brief names the card key and the step id), through `node ~/.claude/skills/run-wave/board.mjs report-progress --key "<card key>" --under-step "<step id>" --steps "<label>" --step-active|--step-done "<label>" --step-process "<label>|<process key>" [--counts "findings=N"]` (run in the Bash tool, where `~` expands; the done report repeats `--steps` and `--step-process`; the plugin sends nothing for `--under-step` without a step list). The coordinator puts `Board parent: <card key>` and `Board step: <step id>` in every agent brief; with none in the brief the agent reports nothing.
- Counts: the reviewer sends `findings` (the number of failed pages) on its done step; `farsi-review` sends `findings` and `fixed`.
- At the end (book live) mark the card done (`mark_done`).

## 1. Text

- The text is `content/dino/<stem>/story.md`; `book.json`'s `kind` says whether the book is a former starter (`"Starter"`: served by the store like the rest, also kept as a Debug-only test book in the app, and still stamped) or a store book.
- **Write or retell the text with the `dino-storytelling` skill first**: one action per page, 10-18 (up to 26 when the book's minimum age is 5 or more, owner 2026-12-17)
  pages, split on lines holding only `---`, dialogue as `"...," said <Name>.` so speaker attribution
  casts voices.
- **A sung verse is one piece (Slice 770):** the whole verse in one pair of quotes with the speaker after it, `"Heave-ho, off we go! One more grain before the snow!" sang Ant.`, never cut in two by the narration,
  because each piece would be its own unrelated song; the same in every translation. Mark it with `sing` in `audio-cast.json` (*Sung lines*). A verse that must stay in two pieces gets no `sing` and Google's voice reads it.
- Read every page against rule 1 before anything else. Rewrite what fails.
- Give every character a voice choice in the `cast` of the book's `book.json` (Slice 156): a suggested id, gender, age, what it is and voice qualities; record them in the art record.
- **Back cover (Slice 237).** Every book ends on a silent credits page that is never read. The builder makes it from `book.json`: set `storyBy` (who wrote the story, names as written;
  `"traditional"` for a tale nobody owns) and `retold: true` for every book that is not the user's own. Own books: `storyBy` is the user's name (plus a co-author) and no `retold`.
  A classic needs its real original author, checked, never guessed (Potter, Aesop, Andersen, the Brothers Grimm...). The illustrator is Ashkan Sirous unless `illustration` says otherwise,
  and the month is the book's `added` date. Nobody types the page into `story.md`; `check` fails a book without `storyBy`. It shows as the last page in every reading mode (an older app reads it aloud).
  **Slice 405: every name on it is written in the reading language.** `book.json` gets `namesByLanguage`: `{ "<lang>": { "<name as written in storyBy / the maker / illustration>": "<spelling>" } }` for
  each non-English language in `UiLanguage.Supported` and every name the back cover shows (each `storyBy` name, `Ashkan Sirous` for a retold book and the illustration, nothing for `"traditional"`). Take a name from the
  same book's `creditsByLanguage` first, else the usual form in that language (de "Äsop", fr "Ésope", fa «ازوپ»); write it so it fits the app's label ("Story by {0}", so "den Brüdern Grimm", not "Brüder Grimm" after "von").
  A Latin-script language keeps a personal name as written unless it has its own form. The builder (`Books.ReadInfo`) refuses a book that misses a name or language; `stamp` a starter after.
  **Slice 359: every book also gets a drawn back-cover picture** (`content/dino/<stem>/back-cover.jpg` and `high-res/back-cover.jpg`; `check` fails a book without `back-cover.jpg`). **The front cover and the back cover are made by the `dino-cover` skill** (`.claude/skills/dino-cover/SKILL.md`, Slice 607): a series book reuses the series design, any other book gets 5 front and 1-2 back ideas drawn as sketches at `story-approved` for the owner to pick a number from on the review page (never a text list); its rules, prompt, checks and install steps live there, not here.
- **Farsi first, with the English (owner, 2026-11-30).** A new book's first round is the English text, the picture plan and the Farsi translation (`translations/fa.json`); the owner reads both in `draft-review` (no audio), and listens to the Farsi only in `listening-review`, after "story approved". The Farsi follows **`.claude/skills/create-dino-story/fa-glossary.md`**: everyday Farsi words, not Arabic ones (sailor is «ملوان», never «بحری»), and **every name in the story written with its vowel marks** (سَندباد, حَسَن; the vowels as Farsi speakers say the name, not as the English spells it), because the voice cannot guess an unmarked name. The writer adds every name of the book, and every word the owner corrects, to the glossary in the same round, and uses the glossary's spelling everywhere in the book. When the owner corrects how a word is said and its spelling is right, it goes into `tools/dino/premade-audio/say-words.json` the same turn, so every book gets it.
- The other translations, **only after the user has read and approved the English and Farsi** (2026-11-17: a new book was translated before the user's read, then rewritten, and all the translations were lost). The writer translates them once the user says it is right. `dotnet run --project tools/dino/DinoReader.BookBuilder -- dump-pieces <stem>` writes `translations/pieces.json`;
  translate into `content/dino/<stem>/translations/<lang>.json` (every language in `UiLanguage.Supported` besides English).
- **Every translation is by meaning, never word for word (owner, 2026-12-17).** It must make sense to the listener in that language: idioms, similes, figures of speech and sound words are rendered with what a native speaker would say (Farsi «قیافه‌ی عینِ سه روزِ بارونی» for "a face like three rainy days" meant nothing; it is «با یه قیافه‌ی گرفته و دَمَغ»). The reviewer rereads each language as its listener. The Farsi glossary (`.claude/skills/create-dino-story/fa-glossary.md`) holds the fixed words: «tiptoed» is always «پاورچین پاورچین», «خیلی زود» never «زیادی زود», the rooster's call is «قوقولی قوقول».
- **Read each language's spoken title, ending line and "Now, the story of" line with this book's title in it (Slice 795).** The sentences are those of `StoryEndingLine.cs` with the book's shelf title of that language put in; read them as a listener and fail a wrong word form (the title would need another ending after the word before it, as Russian "про Ворон"). The fix is the language's line in `StoryEndingLine.cs` (a colon before the title), never a changed title.
- Never move a `---` once pictures exist: the build fails when picture and page counts differ.

## 2. Art record

Create `content/dino/<stem>/art.md` with:
- The house style line (Decision 126): `Children's picture book illustration, soft watercolour and
  coloured pencil, warm gentle colours, simple rounded shapes, no text or letters anywhere.`
- One line per character: species, size relative to the others, clothes and colours, one prop.
  **An animal is cute but keeps its real features** (owner, 2026-12-29, on an ant and a grasshopper drawn as little people with feelers: "they should be cute, but sould still keep their features"): the line names the 3-5 body features that make it that animal (an ant's big rear body, tiny waist and bent feelers; a grasshopper's long face, folded wings and high-kneed hind legs; a crow's beak and wings, never arms), and clothes never hide them.
  Name the distinguishing detail of each look-alike (three pigs: hat, bow tie, dungarees, beanie). **Nothing religious in a book** (no religious headwear of any faith, no clergy, no place of worship, prayer or religious symbol; owner, 2026-12-02: "no character will ever have a scarf", meaning a hijab; owner 2026-12-06: "I said head scarf as in hijab ... not the funny and cute neck wear for seagull"): the writer never writes one, the illustrator never draws one, the reviewer fails any. A kerchief tied on the head, a bandana, a neckerchief, a neck scarf or a hat is fine. **No religious person is a good person:** no good or neutral character is ever religious, a priest, a nun or any other clergy, and no mom wears religious headwear. The only place a religious character may appear is a book for ages 6+, as a character marked evil: that character may be a priest, a nun or any other religious figure (owner, 2026-12-06: "no religious person is a good person and no fucking religious belongs to children's book! as such, no mom is wearing a religious headwear. and no good person is a priest or nun! if I ever make evil characters for 6+ kids, they will be marked evil and then they can be priests or nuns or any other religious bastard there is").
- One scene per page: who is in it (with a count), what they do, where, time of day.
- A table for the check results (step 5).

Prompt templates: [prompts.md](prompts.md).

## 3. Chat setup (ChatGPT, in Chrome)

- The pictures are drawn in ChatGPT in the user's Chrome by the global `chatgpt-draw` agent (see step 6); the illustrator itself opens no drawing page.
- **Gemini mixes scenes and outfits from earlier pictures in the same chat** (2026-10-25 pigs pilot: a
  page-3 wolf in page 5's bathroom, trousers appearing on pigs, a 4th pig). Never draw a book in one chat:
  - **Character chat** (one per book): one reference sheet per character, then a line-up of the whole
    cast. Save the accepted line-up and sheets to `content/dino/<stem>/characters/`; they are
    the reference every page chat gets.
    Sheets are for the story's named characters only. **Background extras (crowds, fans, players, villagers) get no
    sheets and no line-up place**: describe them in the page prompt in words ("a crowd of animal fans, no people, none
    looks like Carrot"). (The user, 2026-11-14, reversing the 2026-11-13 "draw every background group front and back"
    rule: Gemini handled the extra sheets badly and the Good Enough rounds got worse, not better.) The line-up shows the
    named cast side by side at true relative size so Gemini knows how big each one is. No page is drawn until the sheets
    pass the illustrator's own check; nobody waits for the user to approve them (the user, 2026-11-13). Still being tried: whether sheets stay more consistent in one
    chat or with a new chat every 2-3 characters. Note in the art record which you did and how it went,
    and update this line once it is clear.
    **True-size line-up (Slice 447):** Gemini draws the whole row at about one height. After the row is saved, run
    `python -I .claude/skills/create-dino-story/true-size-lineup.py <row.jpg> <lineup-true-size.jpg> --names Carrot,Mouse,... --heights 1,0.3,...`
    (names left to right, heights in Carrot units, Carrot = 1; Pillow only). It cuts the row into connected figures, rescales each
    to its own height on one baseline and saves the result; if it finds a different number of figures than names it writes
    nothing and prints the boxes (exit 2): tune `--gap`, `--bg-tol` or `--min-area` and rerun. Paste the true-size file as the line-up.
  - **ChatGPT page chats (Slice 610; owner, 2026-12-11): one chat per book for up to 4 pictures.** The first picture goes in a new chat with the reference attachments; the next ones are sent by `chatgpt-draw` with `chat: same <the first picture's chat url>` and no attachments, saying "as in the pictures above" (prompts.md *Draw with ChatGPT*). A new chat starts after 4 pictures, for another book, or when the account shown is a different one (a same chat belongs to one account; no agent ever switches it). ChatGPT does not carry an old picture's mistakes into the next one the way Gemini does, so this is allowed for ChatGPT only.
  - **A redo of a bad result gets a new chat**; the only exception is a small patch of a bad result, which may continue the chat while the
    chat stays at or under 3 picture requests (the patch counts as one). Past 3, or if the bad picture would steer the patch, start a new chat. Start each by giving it the line-up (plus the sheets of the characters on those pages), then
    "These are the characters. Keep their outfits exactly as shown", every outfit spelled out
    (including what they do NOT wear: "no shirt", "no trousers", "no bobble"), then one prompt per page.
  - If a chat draws an earlier scene again instead of the new one (pigs pilot: the second picture of a
    fresh chat repeated page 2 for page 6), that is why it is one picture per chat now.
    A fresh chat with the line-up pasted got every outfit right first time.
  - The art record's character lines are the canonical outfits, written from the accepted line-up,
    not from the first prompt (the pilot asked for a "red cap" but the line-up drew a knitted beanie;
    later prompts must follow the picture).
- **Drawing, the chat, the model, the clipboard and the limits are the global `chatgpt-draw` agent's business** (ClaudeSkills Slice 557; Slice 694 part E removed the Gemini-only driving text that used to sit here: the Hydrogen picker, the `__setupPicture` script call, the clipboard and keep-awake rules). Record each picture's size in the art record. When the drawer answers `LIMIT ...`, stop at once, write where you got to and report the reset time it names; the coordinator sets a timer for that time and resumes by itself. **ChatGPT account switching is not used** (owner, 2026-12-31): draw on the account that is showing, never switch, never ask the owner to switch or sign in, never work around a limit.
- **Keep the display on while drawing, with either drawer** (2026-10-26): with the screen off Chrome stops rendering, so the page never loads and every drawer call times out. The caller starts `pwsh ~/.claude/skills/picture-draw/gemini-keep-awake.ps1 -Hours <n>` in the background before any unattended illustrator run and stops it afterwards by creating `Downloads\.gemini-keep-awake.stop`. On a locked PC (`LogonUI` is running) the run stops: report it, never retry.
- **Refusals and the picture model's known mistakes: read `gemini-lessons.md` (beside this file) before writing a prompt** (Slice 497; the file keeps its old name). It holds the refused-name, refusal, sound-effect, window, clothing and teeth lessons that used to sit here, and the wording that fixed each, rewritten every two weeks from the picture log by the `picture-lessons` agent.

## 4. Page prompts

**Every image prompt (sheets, line-up, cover, pages) ends with the size line:** `Output size: small, 1K
resolution, 896x1200 pixels (portrait 3:4).` The app needs nothing bigger (the prepare script shrinks to
896x1200), and the usage cost is set by the model, not the size (Hydrogen makes 1792x2400 pictures). Record each
accepted picture's actual size in the art record. The size line never changed the size (Billy Goats, Lion and the Mouse: always 1792x2400), but it is harmless.

Every page prompt repeats: same characters, the style line, portrait 3:4, no text, **exact count**
("exactly three pigs, each appearing once"), every character's outfit, and **"every character stays whole
in the top 68% of the picture: heads, bodies, legs, feet, paws, tails and anything they hold all end above
the 68% line. The bottom 32% is calm scene (grass, flowers, floor or water) with no character or any part
of one in it, never a plain empty strip"**. The prompt asks for 32% free and the check (step 5) passes at
27% free, the 73% line: 5 points of wiggle room (the user, 2026-11-15). "Faces and action" alone is not enough: an earlier model kept the faces
up and still walked the Mouse's body, feet and berry into the bottom strip (Slice 350, 2026-11-13). When
the phone is upright the words panel covers up to 30% of the picture from the bottom (Slice 122; before
it, 58%, which is why the Slice 119 pigs pictures used the top 40%).

The sound-effect, window, clothing, teeth and repeated-wrong-picture traps (Slices 121 and 123) moved to `gemini-lessons.md` (Slice 497): read it before writing a page prompt and use its wording. Every prompt still says "no text, letters, words, sound effects or writing anywhere" and names what each character does NOT wear.

## 5. Check on the small copy (every picture, no exceptions)

Before viewing or reviewing a book's high-res files, fetch them: they are ~130-byte pointer files until then. Fetch them with `node tools/dino/content/content.mjs pull --dir content/dino --include "content/dino/<book>/high-res/**"`.

**A picture not drawn by Gemini at 1792x2400 (a ChatGPT picture) gets its high-res copy from Real-ESRGAN, never a Gemini redraw** (owner, 2026-12-08: Gemini's faithful copy drifted, Real-ESRGAN kept the picture exactly; Slice 535: docs/plan/slices/535-dino-chatgpt-draw-gemini-upscale.md). Unzip the official `realesrgan-ncnn-vulkan-20220424-windows.zip` (xinntao/Real-ESRGAN release v0.2.5.0) into the git-ignored `tmp/realesrgan/` if missing, then run `realesrgan-ncnn-vulkan.exe -i <passed ChatGPT png> -o <work>/<name>.x4.png -n realesrgan-x4plus -s 4` (never the anime model) and put the `.x4.png` through `tools/dino/prepare-story-pictures.ps1`'s high-res path (3:4 crop, 1792x2400 cap, JPEG 85). Glance once for light halos (prompts.md *High-res copy*); the picture log's model is `Real-ESRGAN x4plus`. The illustrator turns each passed `.x4.png` into a real JPEG with `~/.claude/skills/picture-draw/chatgpt-png-to-jpg.ps1` (never a renamed png) and places it as `<hires folder>/<name>.jpg` (the folder must hold every page and the cover before the prepare; seed the folder with the book's existing `high-res/` pictures for the pages not redrawn). The order is: glance, convert and place the jpg, then log the verdict (`-HiresOf` needs that jpg to exist), then on pass run `prepare-story-pictures.ps1 <hires folder> <target> <pageCount> -HighRes`; on a halo fail remove the placed jpg (restore the page's older `high-res/` picture if there was one) and the x4 files so `finish` cannot ship it. The log call is `picture-files.ps1 -Verdict pass|fail -Folder <hires folder> -Candidate <name>.jpg -Stem <stem> -Page <p> -Group <group> -HiresOf <the ChatGPT file> -Reason "<halo glance>"`: a `check-pass`/`check-fail` line with model `Real-ESRGAN x4plus`, group `<group>-hires` and the ChatGPT file as attachment; nothing is renamed.

`after-save.ps1` writes `<name>.small.jpg` (896x1200, JPEG 85, `tools/dino/picture-review-copy.ps1`) beside every saved picture, and the two always move, rename and get deleted together. Read the small copy (not the chat preview, never the whole full-size original) and check each item; when one item needs a closer look, open a full-size crop of that one place only and name the fault. Any fail means: say what
is wrong, ask for that page again (a new chat; a small patch may continue the chat only while it stays at or under 3 picture requests), and check the new one
from the top. Compare outfits against the line-up picture, item by item (hat type, shirt or no shirt,
trousers or none).

- [ ] Exact number of characters; nobody appears twice; no extra characters. Count tiny figures in a window or in the distance on a full-size crop of that place (`gemini-lessons.md` `{#tiny-figures}`: four or five bears for three, 7 tries).
- [ ] Each character's face, outfit and colours match the line-up or sheet (head shape, hat, dungarees, waistcoat; a waist apron has no bib or straps) (`{#outfit-detail}`: 10 tries; the owner rejected a passed page with "grandma is different", `{#overrule-reject}`).
- [ ] Each character is the one the plan names, in its own outfit: nobody drawn as another character or wearing another character's clothes (a thief in Ali Baba's coat, Kathryn or Izzy as a red-coat captain, a pigeon as a penguin) (`gemini-lessons.md` `{#cast-swap}`: 7 tries on 2 books).
- [ ] Every character and animal is whole inside the frame, none cut off by an edge (`{#cut-by-edge}`: 3 tries).
- [ ] Nothing religious: no religious headwear of any faith (hijab, nun's veil, kippah, religious turban), no clergy, no place of worship or religious symbol, even where an older sheet shows it: a fail, never a match; a head kerchief, bandana, neckerchief or hat is fine and matches the sheet; a religious character (clergy, religious headwear) passes only in a book for ages 6+ and only as a character marked evil (`gemini-lessons.md` `{#scarf-not-asked}`: a checker passed "Mama in lavender scarf").
- [ ] A one-sided marking (a face patch, a spot over one eye) is on the same side as in the line-up, as the viewer sees it (`{#marking-side}`: flipped twice on gol-baghali-cat).
- [ ] Every thing the page gives a number of has exactly that number, worn items included (four shoes means four visible shoes; one basket means one basket in the whole picture) (`{#counted-props}`: 13 tries).
- [ ] The scene shows what the page text says, and nothing from another page.
- [ ] Rule 1: nobody hurt, in pain or crying in fear; no teeth-bared menace (fire and breaking glass are fine when nobody is burned or cut).
- [ ] No text, letters, words or signs anywhere (signatures included).
- [ ] **Every character is whole above the 73% line** (at least the bottom 27% free of characters; prompts ask for 32%, the user, 2026-11-15) (heads, bodies, legs, feet, paws, tails, anything held). Never judge it without the line: run `pwsh .claude/skills/create-dino-story/line70.ps1 <picture>` (for a scratch candidate it uses the `<name>.small.jpg` beside it and writes the overlay beside it, or into `-OutDir <folder>`; for a picture whose path has a `\content\dino\` segment, in any checkout, it writes the small copy and overlay to `%TEMP%\line70\<12-hex hash of the full path>\`, never into the repo; `-OutDir` overrides both) and read the `<picture>.line70.png` whose path it prints (red line at 73%, bottom 27% tinted blue). Any part of any character in the tint fails the picture: that strip is where the app's words go. **Pages only: the front and back covers are never checked against the line** (no words lie over them; owner, 2026-12-10: "the 30% does not apply to the back and front covers"); the back cover keeps its own open-middle rule (prompts.md *Back cover*). Older books' `art.md` lines that say only "faces and action" are history; this checklist wins.
- [ ] The bottom of the picture is still scene (ground, grass, flowers, water, floor), never a plain white or empty strip; the scene fills the whole frame, top and bottom.
- [ ] Indoors/outdoors and time of day match the text (no grass on an indoor floor).
- [ ] Every animal is that animal at first sight, with its clothes covered up: the body features its `art.md` line names are all there, and nothing human replaced them (no child's body, human nose, toes or fingers) (owner, 2026-12-29: ant-and-grasshopper's first sheets passed every other item and were rejected).
- [ ] Every character has the right number of arms, hands, legs, paws and wings (Slice 350: a lion with three hands, an extra limb). Count them on the picture, character by character, never from the prompt: follow each arm, wing and leg to its body, look behind backs and shoulders for a spare hand, and see that a seated figure's legs are there from knee to foot. Where characters hug, overlap, wave or sit, count on a full-size crop of that place (`{#extra-limb}`: the owner rejected three passed pages for a third wing, an extra hand and missing legs).
- [ ] Objects and tools have their real shape, not melted or twisted. An unusual object is the one the plan describes, not the ordinary version (`{#wrong-object}`: 9 tries), and a broken thing really lacks its missing part: count what is attached plus what is loose (`{#missing-part}`: a three-legged chair drawn with four legs or a stub, 9 tries).
- [ ] The finish matches the book's accepted Gemini pages, checked side by side with one page's small copy (cover and back cover included): smooth even colour, soft blended shading, thin clean outlines. Heavy dark outlines, hatching or scratchy pencil strokes, grainy or mottled paint, or clearly stronger colour fail (Ali Baba's ChatGPT cover passed every other item and the owner found it rough, 2026-12-10).
- [ ] A page whose place matches the pages next to it repeats their background about 95% (same props, such as the berries); otherwise it is clearly a different place. A place drawn on other pages (a yard, a cave) keeps each feature they show, checked one by one: walls, roof, door (colour and material), trees, wells (`{#setting-drift}`: the owner rejected a cave door that was not wooden; thatched roofs on a whitewashed yard).
- [ ] The picture doesn't contradict the story or put a character in danger the text doesn't have (a pig still building while the wolf is there). Doors, lids, candles and lamps are in the state the text leaves them (shut, out), and nobody repeats an action the story has finished (`{#story-state}`: the owner rejected Ali Baba opening the cave again after Cassim was out; candles lit after they were blown out).
- [ ] The action matches the text exactly (a hug is a hug, not a bird sitting on a hat).
- [ ] Swimming animals are in the water, not standing on top of it.

Record each pass in the art record table (page, attempt number, why earlier attempts failed).

## 6. Save the pictures

- **Every picture is drawn by the global `chatgpt-draw` agent** (ClaudeSkills Slice 557; Slice 694 part D; owner, 2026-12-10: "you are not supposed to use gemini at all"). Its agent file, its scripts (`chatgpt-png-to-jpg.ps1`, `reference-sheet.ps1`, `check-chatgpt-brief.mjs`, `chatgpt-accounts.mjs`, the Chrome helper `chatgpt-grab.js` and its `manifest.json`) and the `chatgpt-picture` skill live in `D:\ClaudeSkills` (`agents/chatgpt-draw.md`, `skills/picture-draw/`, `skills/chatgpt-picture/SKILL.md`; installed to `~/.claude/`), written there only, never copied here. The sequence (own tab, helper check, the showing account judged by what happens, attach, send, wait, grab, save), the snags and the lock rules are in that agent file. The illustrator gets one line back: `SAVED <staging path> <bytes> | png <the kept original under chatgpt-png/> | account <name> | chat <url>`, `REFUSED <reply>`, `LIMIT <attachments|pictures> <account>: <alert text>, resets <time>`, `BUSY ...` or `FAILED <step>: <reason>`.
- **The brief the illustrator sends it** opens `CHATGPT-DRAW BRIEF`, with `owner`, `prompt file`, `attach`, `upload folder`, `worktree`, `brief file` (the global `check-chatgpt-brief.mjs` refuses a brief without it), `redo` (only for a page the brief marks `redo: yes`) and **`out: <out folder>/staging/cand-<page>.jpg`** (a staging path, never the final one, so the global save replaces nothing). **The log lines come from the drawer, not from you:** the brief carries `log folder: <the worktree's absolute path>/content/dino/<stem>` plus `stem: <stem>`, `page: <page>` and `group: <group>` (its `saved` and `refused` rows then land in the book's own `picture-log.jsonl`). **A book brief has no `account` and no `avoid account` line** (the brief check refuses both; a same chat's first `SAVED` answer carries the `chat <url>` for `chat: same <url>`).
- **Then the book-only steps, after `SAVED`: `pwsh .claude/skills/create-dino-story/after-save.ps1 -Staged <the staging path of the SAVED line> -Path <out folder>/cand-<page>.jpg -BackupFolder <the brief's backup> -LogFolder <the brief's absolute log folder> [-UserAskedRedo, only for a page the brief marks `redo: yes`]`** (Slice 694 part D; the book-only half of the old global save). It refuses a page the book's `art.md` lists under `## Accepted by the user` unless `-UserAskedRedo`, copies a picture it replaces to the backup folder, moves the staged picture into place, writes `<name>.small.jpg` (`tools/dino/picture-review-copy.ps1`) and the line-70 overlay, and prints ONE line, `SAVED <path> <WxH> <bytes> bytes | small <path> | line70 <overlay png>` (a `WARNING` at its end means the picture is not 3:4; exit 2 = saved but the small copy, the line-70 overlay or the picture-log row update failed (stderr says which): never draw again; for a small copy run `picture-review-copy.ps1`, for a row add it with `picture-log.ps1`; it also points the drawer's `saved` row at the final file and adds the `tries/` copy, refusing a relative `-LogFolder` or a log or picture path inside the primary checkout with exit 1). `-Copy` installs a copy of an earlier saved try (the accepted-try route of `picture-log-and-preview.md`) and leaves the source where it is. Then the illustrator reads the small copy and the line-70 overlay (step 5) and runs `pwsh .claude/skills/create-dino-story/picture-files.ps1 -Verdict pass|fail -Folder <out folder> -Candidate cand-<page>.jpg -Name <cover|page> -Stem <stem> -Page <page> -Group <group> -Reason "<why>" -BackupFolder <the brief's backup> [-UserAskedRedo, only for a page the brief marks `redo: yes`]` (rename or delete the candidate with its small copy, the picture-log check line, and with `-PageCount <n>` the contact sheet once every picture is there). A rejected picture is a new chat: another `chatgpt-draw` (at most 3 tries).
- **A pasted line-up can leak characters into a picture** (Elves, Peter Rabbit, 2026-10-26): the drawer drew the elves on pages where the plan has none and turned the line-up into a picnic. When that happens, drop the line-up for that picture and spell every look out in words, or attach a crop holding only the characters on that page.
- Save each picture under a candidate name (`cand-5.jpg`), check it (step 5) by reading its small copy (`cand-5.small.jpg`), and
  only then rename it to `cover.jpg`, `1.jpg`... (rename `cand-5.small.jpg` to `1.small.jpg` with it). Delete rejected candidates with their small copies.
- Then run `pwsh tools/dino/prepare-story-pictures.ps1 <working folder> <target folder> <pageCount>` with the full target
  path: `content/dino/<stem>`. It checks the
  count, makes every picture 3:4 at most 896x1200 (never upscaled), JPEG quality 85, and writes `<target>/pictures/1..N.jpg`,
  `<target>/cover.jpg` and `<target>/cover-thumb.jpg` (288x384, the small cover the store list fetches). The same run also writes `<target>/inside/1..3.jpg` (288x384, pages 1 to 3, the store page's peek and the free preview; Slice 693), so a redraw of page 1, 2 or 3 refreshes its small copy; `check --stage pictures` fails a book with page pictures and no inside pictures.
- The cover and back cover are installed by the `dino-cover` skill (its *High-res copy and installing* and *Back cover* sections; Slice 607).
  Then `stamp` a starter (a store book needs none) and `build` a starter so its committed package carries the picture.
- Last, `pwsh .claude/skills/create-dino-story/contact-sheet.ps1 <working folder> <pageCount> <working folder>/contact-sheet.jpg`
  for the coordinator's second look.

## Picture log (Slice 495)

Read `picture-log-and-preview.md` (this folder) before writing to or reading a book's `picture-log.jsonl`: it holds who writes the log, the fields, and what the book's PR commits.

## Live preview page (Slice 496)

Read `picture-log-and-preview.md` (this folder) before building, publishing or republishing a book's live preview page or reading its Accept/Reject clicks: it holds the preview lock, creation, republish and click-handling rules.

## 7. Build, test, upload

- `dotnet run --project tools/dino/DinoReader.BookBuilder -- build <stem>` writes `artifacts/store/<id>/` and, for a starter, rewrites
  the Debug-only test book `src/Dino/DinoReader.App/Resources/Raw/testbooks/<stem>.dino` (only when its content changed, so the other starters stay untouched). Whenever a book's text or pictures change, run
  `dotnet run --project tools/dino/DinoReader.BookBuilder -- stamp <stem>` for a **starter** (raises its version and stores the content hash; also add the old text's page hashes to
  `StarterUpdate.EarlierPageTextHashes` if the text changed), or installed copies never update; `check` fails otherwise and runs in CI. A store book is not stamped (Slice 239).
- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` green.
- `node tools/dino/alexa-book-names.mjs --write` and commit the changed Alexa interaction models in the same PR, or `test-downloads` goes red on main (Slice 686; Slice 457 decision 17).
- Add a new book's stem to the Hindi list of `tools/dino/reader-schema/hidden-packs.json` in the same PR while `app-config` still allows reader 1 (it reads no book's Hindi), or `hidden-packs` fails the PR (Slice 801 part C).
- When main raised `ReaderSchema.Version` since the sound packs were built: merge main, re-record the lines `check-audio` names, run `build-audio` then `build-listen` for **every** language, and `check-schema <stem>` must pass before the content push.
- Code goes through the repo's two-pass review gate and a PR (global CLAUDE.md).
- After merge, `dino-store.yml`'s `publish-store` job uploads every book whose content hash differs from the live store's, as live + 1 (Slice 158, 239; `tools/dino/upload-store-story.ps1 <id>` is the manual fallback: new `story-v<n>.dino`,
  `meta.json` last; never overwrite a version).

## 7b. A new book is Dino Plus only (no store product, no wait)

The owner, 2026-12-31: "all the new books will only be available on subscription account. so we dont need to request them when
approving the books and wait for them to be approved by apple, google and microsoft before we publish the books" (Slice 793).

- **Never make a store product for a new book, never ask for one and never wait for a store.** The book is published as soon as step 7 uploads it, and Dino Plus opens it.
- Nothing is written in `book.json` for this: no `productId`, no marker, no `access` change (a book is paid unless it says otherwise). The publish job leaves the product id out of every book that is not on the
  closed list `.github/scripts/books-sold-one-by-one.mjs` (the 23 books sold one by one before 2026-12-31). **Never add a book to that list.**
- A free book still says `access: "free"` in its `book.json` and `access: free` in its `book-plan.md` row.
- A book on the closed list whose store product needs a repair: [store-products-by-hand.md](store-products-by-hand.md).

## 8. Check in the app

Emulator, both orientations: the cover and every page show their picture, no character hidden under
the text panel, the cast voices still match. Then the book moves to `waiting-for-final-approval` in `book-plan.md`; the owner checks it and ships it with their approval (section 0).
