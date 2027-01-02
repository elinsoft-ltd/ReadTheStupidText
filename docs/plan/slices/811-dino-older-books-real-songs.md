### Slice 811 — Dino: the singing in six older books is really sung

**Product:** Dino

**Goal:** the sung verses of six books that are already live are ElevenLabs songs in all 22 languages, as in the newer books, instead of lines read by Google's voice.

**Owner, 2027-01-01:** asked "should The Ant and the Grasshopper, The North Wind and the Sun, Golbaghali Kitten, Jack and the Beanstalk, Happy Birthday Seagull and X Marks the Treasure! get real ElevenLabs songs in all 22 languages?", he answered "yes".

**Touches:** `tools/dino/premade-audio/songs.py`, `tools/dino/premade-audio/test_songs.py`, `tools/dino/premade-audio/README.md`, `content.lock` (the six books in the private content store), `.claude/skills/create-dino-story/SKILL.md` (*Sung lines*)

**Waits for:** none

**Untried:** the plan's monthly cap on music minutes (Creator 62) may refuse some of the 374 songs (about 51 minutes, after the songs made earlier this month); a line with no song keeps Google's voice.

**Analytics:** none: the same pages play other sound files, nothing new to see or tap.

- [x] 1. Probe: the Farsi and English songs are made first; a refusal stops the run and names how many songs are left.
- [x] 1b. A verse that was read as two clips is one piece: its first sentence end becomes a comma in English (`"Heave-ho, off we go, one more grain before the snow!"`), and each translation keeps its own words and punctuation, joined. No narration changes.
- [x] 2. X Marks the Treasure!, pages 5, 12 and 16: the three short lines of Izzy, Billy and Pancake Polly are one verse, "everybody sang" (the wording Happy Birthday Seagull already has in every language), because three separate clips would be three unrelated tunes.
- [x] 3. `songs.py list` prints the lyrics one row per line of the verse under `[Verse]` and ends the prompt with "Sings the lines once each ...". Clip names do not change, so the songs of the newer books stay. (A verse sent as one row had its first line sung three times and the second left out: Hans in Luck.)
- [x] 4. The songs are made, added, and every language rendered, with listening tracks; `check-audio` prints no gap.
- [x] 4b. The six books' reader lists are written again with the current builder (`reader-fields`). The publishing run after the merge of PR #3011 (53227476899, 2027-01-02) refused all six as `<book>/record`: their pack records were built before Slice 806 and listed readers 2 and 3, the run's builder finds 1, 2 and 3. No clip, track, version, hash or size changed. Proof: the publisher's own `buildAudioPacks` on the six books, 22 languages each, leaves every record as it is.
- [x] 5. The books are live with the songs (2027-01-02: run 53252015537 after PR #3061 succeeded; the live story list shows the committed pack version and size for all six books in all 22 languages).

**Tool gap found by 4b, not built:** no pull-request check compares a pack record's reader fields with what the publishing run will write (`check-audio-record.mjs` looks at file names only, and `check-schema` passes an old record without reader 1), so a book whose packs were built before a builder change is held back only after the merge, with a message that blames its clips. Until then: run `reader-fields <stem>` on the current `main` before a book's content push.

*Plan-cleanup check 2027-01-02: still no such check (`git grep reader-fields origin/main -- .github` finds nothing outside tests). It is an *Outstanding work* line, not work of this slice.*

**Review (medium, 2027-01-01):** 0 important, 4 small, not fixed: `songs.py` gives "!!", "?!", a closing quote, an abbreviation or "..." its own lyrics row (none of the 704 shipped sung texts has one); *Sung lines* step 4 does not say that parallel sessions share the credit and that `songs.py add` runs one at a time; *Touches* leaves out `fa-glossary.md`.

**Review of the books (medium, 2027-01-02):** 3 important, all fixed: the whole Farsi and Arabic lines of Ant page 5 and X Marks the Treasure! pages 5, 12 and 16 were written again for the joined verses (`speaker-first-lines`), and `StoreStoryTests` no longer expects Izzy in the cast, since she speaks no line now. Small, not fixed: «گم‌شده» is written with a half-space in the two sung verses of X Marks the Treasure! and as one word elsewhere in the book.

**Tool gaps found while making the songs, not built:** `check --stage text` passes when a piece has no translation; the first `render_all.py` after `songs.py add` leaves sung lines out until a second run; `songs.py add` takes about 4 seconds a song (396 took 25 minutes); in Farsi and Arabic a sung line right after another paragraph of the same speaker moves "X sang." in front of both.

**Songs accepted:** the owner listened to all six books in Farsi and English on 2027-01-01; eight Farsi songs were made again with their vowels marked (Golbaghali Kitten's white, red, green and wet shoes, the birthday song, the three of X Marks the Treasure!), then: "its as good as it gets. approved all."

**Settled, not remade:** the songs of The Crow and the Pitcher, The Emperor's New Clothes and The Man, the Boy and the Donkey were sent the old one-row way. The owner listened to all of them in Farsi and English on 2027-01-01: "yes I can hear them all."

**Left as they are:** Jack page 11 (the Giant whispers there), the two short calls on page 5 of Happy Birthday Seagull, and the lines of two or three words in Little Red Riding Hood, The Elves and the Shoemaker and Freddy and the Slipper.
