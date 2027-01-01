---
name: dino-cover
description: Make the front cover (with the book's title and the author's name) and the back cover of a Dino Reader book. A series book (Captain Kathryn and Seagull) reuses the series design; any other book gets 5 front-cover ideas (and 1-2 back-cover ideas) DRAWN as small sketches on the review page, written and drawn by the coordinator from the accepted text with no ask to the owner, who only picks a number; then only the picked idea is drawn and finished. Use when the user says "make a cover", "cover for <book>", "redo the cover", "back cover", or when create-dino-story reaches the cover. Slice 607.
---

# Dino covers (front and back)

`create-dino-story` makes the pages and the book's internals; **every cover is made here** (owner, 2026-12-11: "the front cover should be elegant and it is fine to have a text in it, there is no need for it to have 30% empty in the bottom. It matters that it has the main characters of the story in it and a good way to present the name of the book and the author's name"). The illustrator's `pages` groups no longer draw a cover or back cover; the coordinator starts a cover run (this skill, through `dino-story-illustrator`/`chatgpt-draw` as for any picture) when the pages are accepted or when the owner asks.

## Rules for every front cover

- It may carry text: the **title** and the **author's name** (`author` in `book.json`), laid out as part of the design. Spell both exactly as `book.json` has them. The pages' bottom-strip rule (prompt 32%, check 27%) never applies to a cover (owner, 2026-12-10 and 2026-12-11).
- It shows the story's **main characters, large**, in a scene from the story (the key place), faces clear, nobody cut off. No bottom third left empty.
- The **lettering fits the story's mood** and reads well on its background (contrast checked on the small copy). The owner's examples: the Harry Potter covers (Bloomsbury: a scene from the story, the title lettering carries the mood, colours easy on the eye), *Project Hail Mary* (a letter of the title drawn as a shape from the story: the A as the alien's triangle), *Guardians of the New Moon* and *Where the Dragon Waits* (main characters large, hand-lettered title).
- Elegant: one title treatment, at most two typefaces, no extra words (no tagline, age, store name or logo), no border or frame around the picture (full bleed, prompts.md `<FULL BLEED>`).
- Safety rules of the illustrator agent still hold (nothing religious, nobody hurt, no teeth showing).

## Mode 1: series book, reuse the series design (no ideas round)

A book of a series gets the series cover design, only the scene and the title change. **Never show ideas for a series book.**

**Captain Kathryn and Seagull** (the owner's series: `x-marks-the-treasure`, `happy-birthday-seagull`, `love-from-seagull-island`, later books). The design is the *Happy Birthday Seagull* cover (`content/dino/happy-birthday-seagull/cover.jpg`, accepted by the owner 2026-12-07, "good. use them for happy birthday seagull"; read from that file, not from memory):

- **Title:** on a **navy-blue ribbon banner with swallow-tail ends**, across the top of the picture, set in **gold/cream serif capitals** (small caps look: first letter of each word larger), with a thin lighter outline on the banner. The title is the book's title exactly.
- **A small white seagull** (flat, simple) sits above the banner's centre, wings spread; the mast flag of the ship shows the same small white seagull on a blue pennant.
- **Author:** `Ashkan Sirous` in **navy serif capitals**, centred at the very bottom between **two thin navy lines** (a short rule each side), over the deck.
- **Scene:** sunny day on the pirate ship's wooden deck with the harbour village behind; the book's main characters stand large in a row across the lower two thirds, Seagull at the top of the group (on Kathryn's hat or in front), others from the book's cast as in the story; the ship's mast, sail and bunting behind. Bright, easy colours, the same finish as the book's pages.
- Not carried over: the party props (balloons, bunting, presents) belong to that book; take the scene's props from the new book's own picture plan.

The cover prompt asks for this layout in words (see *The prompt*); the Happy Birthday cover is never attached as an image (prompts.md *Draw with ChatGPT*: an earlier cover is never a style or "keep" reference). The title/author text is checked against `book.json` letter by letter.

A new series gets its design recorded here (a new subsection with the same elements: title treatment, emblem, author line, scene) the first time its cover is accepted.

## Mode 2: any other book, 5 ideas drawn as sketches

**Ideas are drawn, never listed (owner, 2026-12-18: "you will generate the 5 ideas, not ask me with random text! you have all the info to do it when I accept the text").** The owner is never asked to invent an idea, and never has to read a text list and choose from it. The coordinator writes the ideas from the accepted text and draws them.

**When they start:** at `story-approved`, in parallel with the Farsi audio, the `setup` sheets and (later) the translations; the same turn the owner accepts the text. The coordinator needs nothing more from the owner: it has `story.md`, the cast lines in `art.md` and the picture plan. The sketches are ready on the review page when the owner reviews the Farsi audio and the characters.

**Author line:** the `author` from `book.json` when it names a person (`Aesop`, `Brothers Grimm`, `Hans Christian Andersen`, `Ashkan Sirous`, ...); when it is `Traditional`, the cover carries **no author line** at all, only the title (owner, 2026-12-11, Slice 611).

**Several books at once** (Slice 611): one preview page for all of them, a section per book, filled in book by book as its sketches are drawn; picks are handled per book.

1. **The coordinator writes 5 front ideas and 1-2 back ideas** (read `story.md`, the cast lines in `art.md` and the picture plan). Each front idea differs in more than colour: the scene (which moment, which characters large), the title lettering (style, colour, where it sits, any shape from the story worked into a letter) and the palette. One line each: scene, lettering, colours. A back idea is the open-middle scene and mood of the back cover (*Back cover* below).
2. **They are drawn as small sketch pictures** (ChatGPT only; the illustrator's mode `cover-ideas`, one `chatgpt-draw` per sketch, `Output size: small`; the 73% line check is not needed for sketches; the book's own finish from the accepted sheets, with the real title and author in the front ones). Started together with the Farsi audio, never after it, within the cap of two illustrators at once (they do not count as the book in `illustrating`).
3. **Where the owner sees them:** on the book's private review page (`create-dino-story`, *Who does what*), a **Covers** row: the 5 front sketches numbered 1-5 with the idea line under each, the 1-2 back sketches beside them, one pick per book (a number 1-5, and a back number when there are two) and a note field; the click rules in `create-dino-story` apply. The owner never types an idea.
4. **The pick unblocks the final cover.** Only the picked idea is drawn at full size and finished (prompt, checks, high-res copy, install below), the back cover likewise. The rest are dropped; their lines stay in the book's `art.md` under the cover row so the choice is on record. A refine request goes back to one new sketch of that idea, never a new 5.
5. **A book needs its picked cover before `waiting-for-final-approval`:** with no pick there is no cover run and the book cannot reach that state. A pick given before the pages are done lets the cover run start at once, within the cap.

## The prompt (ChatGPT, `prompts.md` *Draw with ChatGPT* template)

Use the *Draw with ChatGPT* template with these cover changes: panel 1 of the one reference sheet (`~/.claude/skills/picture-draw/reference-sheet.ps1`, prompts.md check 1; Slice 610) is an accepted **Gemini** page of the book (never a ChatGPT picture, never an earlier cover), then one panel per main character, then the place sheet; attach only that sheet; the picture line is the idea's scene plus a **title block** instead of the usual "no text":

```
The cover of the book: <Who is where, doing what, expression, from the idea or the series design. Main characters large, faces clear, nobody cut off; no bottom area is kept empty.> Lettering: the title "<TITLE>" <where, in which style and colour, e.g. gold serif capitals on a navy ribbon banner across the top>, and the author's name "<AUTHOR>" <where and style>. Spell both exactly, letter for letter; no other words, letters or numbers anywhere.
```

and `Keep out:` drops "text or writing of any kind" for "any text other than the title and the author's name". Everything else (full bleed to every edge via `<FULL BLEED>`, finish words not medium words, relative sizes, size line) is as in the template. The old line "front cover: none (characters may stand anywhere)" stays.

**One ChatGPT chat per book, up to 4 pictures (Slice 610; owner, 2026-12-11).** The front cover, the back cover and the book's pages share the book's chat (`prompts.md` *Draw with ChatGPT*, `create-dino-story` SKILL.md): the first picture of the book carries the attachments, the next ones (up to 4 in all, same account) are sent with `chat: same <url>`, no attachments, and say "as in the pictures above". The illustrator keeps the count and the chat url from each `SAVED` line; a new chat with the attachments starts after the 4th picture, or when the account shown is a different one (no agent switches it).

## Checks (on the small copy; a fail is a new chat)

- [ ] Characters match their sheets (face, outfit, size, count; each once) and are large; the scene fits the story.
- [ ] **Title and author spelled exactly** as `book.json`, nothing else written; read the letters one by one (ChatGPT garbles letters: a wrong or fused letter is a fail). Lettering contrast reads on its background; nothing crosses the title.
- [ ] The finish matches the book's accepted pages side by side with one page's small copy (smooth even colour, soft blended shading, thin clean outlines; heavy outlines, hatching, grain or stronger colour fail; Ali Baba's cover, 2026-12-10). Full bleed, no seam, frame or band.
- [ ] Series book: the series design's elements are all there (title banner colour and serif capitals, small white seagull above, author between two lines at the bottom).
- [ ] Safety rules of the illustrator agent; no one hurt, no teeth showing.
- [ ] The bottom-strip line (`line70.ps1`) is **not** run on a cover.

## High-res copy and installing

A ChatGPT cover gets its high-res copy from Real-ESRGAN x4plus, exactly as `create-dino-story` SKILL.md and `prompts.md` *High-res copy* say (glance for halos, `~/.claude/skills/picture-draw/chatgpt-png-to-jpg.ps1`, `picture-files.ps1 -Verdict ... -Candidate <name>.jpg -Page cover -HiresOf <png>`; the log page id is `cover`). Then:

- **First, in a worktree whose `content/dino` is the shared read-only link:** `node tools/dino/content/content.mjs pull --own --dir content/dino --include "content/dino/<stem>/**"` (this book's media only); without it every write below is refused. Afterwards `content.mjs push --dir content/dino` sends the files (the caller pushes, never an agent).
- `pwsh tools/dino/prepare-story-pictures.ps1 <hires folder> content/dino/<stem> <pageCount> -HighRes` (the folder holds every page and the cover) makes `content/dino/<stem>/cover.jpg` (3:4, at most 896x1200, JPEG 85), `cover-thumb.jpg` (288x384) and `high-res/cover.jpg`. With a Gemini cover: `prepare-story-pictures.ps1 <working folder> <target> <pageCount>` as for pages.
- Log `installed` for `cover` once the owner accepts (`picture-files.ps1`/`picture-log.ps1 add ... -Event installed`) and write the acceptance (file, size, date, the owner's words) in the book's `art.md` the same turn.

## Back cover (same rules as before the move)

One picture per book, **no words in it**, drawn **after** the front cover. The reader lays the credits over its middle. A **whole picture, never half a picture** (owner, 2026-12-02): a real place from the book fills it edge to edge with no empty sky, plain wash or faded half; the **middle third is calm background** (a house wall, a big tree trunk, a hillside, a tablecloth), never a character and never busy detail; the characters are small and sit in a corner or along one edge. The owner liked three moods (2026-11-13): **bedtime** (fits a story's end), **frame** (funny) and **picnic**; pick the one that fits the book.

The prompt and its three mood samples moved here from `create-dino-story/prompts.md` (*Back cover prompt* below). Paste the line-up and the book's place sheet. It is drawn with `prompts.md` *Draw with ChatGPT* like any picture (panel 1 an accepted Gemini page, the line-up and place sheet as the next panels of the one reference sheet; the back cover's "no text" ban stays).

**The credits card is bigger than a third (measured in the app on an upright phone, 2026-12-29):** it covers about 25% to 77% of the picture's height and the middle 80% of its width. So every face sits **below 78%** or above 22% of the height, never only outside the middle third. (The Ant and the Grasshopper's back cover had the Grasshopper's face behind the card, The North Wind and the Sun's part of the Traveller.)

**Check on the small copy:** no blank sky, wash or faded area covers more than about a quarter of the picture; no character in the middle third and no face between 22% and 78% of the height; each character whole and as drawn in the book (outfit, size, kind); props and places as the book has them (a chest the size and fullness of the book's, a troll whole, a duckling small and not a swan); four-legged animals stay on four legs; no words anywhere. The bottom-strip rule does not apply.

**Install (Slice 359; run `pull --own --dir content/dino` first when `content/dino` is the shared link, see *High-res copy and installing*):** `content/dino/<stem>/back-cover.jpg` (app size) and `content/dino/<stem>/high-res/back-cover.jpg` (a file of the private content store: put the high-res picture as `back-cover.jpg` in the same `<hires folder>` as the pages and the cover, and `prepare-story-pictures.ps1 ... -HighRes` writes it at 3:4, at most 1792x2400, JPEG 85; never the untouched original, because `check` refuses a high-res picture over 1.5 MB). Make the app copy through `prepare-story-pictures.ps1`: copy the picture twice into an empty scratch folder as `cover.jpg` and `1.jpg`, run it with page count 1 and a scratch target, and copy that target's `cover.jpg` to `content/dino/<stem>/back-cover.jpg`. Then `stamp` a starter (a store book needs none) and `build` a starter so its committed package carries the picture. `check` fails a book without `back-cover.jpg`. A redraw gets a new chat; at most 3 tries, then report the best.

### Back cover prompt

```
The pasted pictures are the cast and a place from a children's picture book: keep them exactly as shown.
<Name 1: look, what they wear and do NOT wear>, <Name 2: ...>. Draw a new picture-book illustration for the
back cover of the book. <STYLE> Portrait 3:4. Exactly <k> characters, each appearing once, no other animals or
people, normal numbers of arms, hands, legs and paws. Nobody is hurt; no teeth showing. No text, letters,
numbers, words, signs or writing anywhere. IMPORTANT LAYOUT: a full, finished scene that fills the whole picture
from edge to edge, with real background everywhere (no empty sky, no plain wash, no faded or blank area). The
middle third of the picture is calm, simple background such as a plain house wall or a big tree, with no
character and no small busy detail, because text will be laid over it. The characters are small and only in a
corner or along one edge, as described. <FULL BLEED> <SCENE> <SIZE>
```

`<SCENE>`, one of (swap in the book's characters, place and props):

- **Bedtime:** Scene: the evening after, an epilogue in the book's home place. The house (wall, door, window, a
  small tree or vine) fills the picture, the paving or grass runs to the bottom edge, and a soft dusk sky with a
  few small stars and a pale crescent moon shows only above the roof, never more than the top quarter. The
  characters are asleep, curled up small in the bottom-left or bottom-right corner, wholly inside the bottom
  fifth.
- **Frame:** Scene: a gentle daytime frame, an epilogue in the book's main outdoor place. Two trees stand at the
  left and right edges with a prop from the story hanging between their branches across the top; a meadow,
  riverbank or garden fills the space between them down to the bottom edge, its middle a calm stretch of grass
  or water. The characters peek in from the left and right edges, half behind the trees.
- **Picnic:** Scene: a warm afternoon, an epilogue after the story. A garden, hillside or courtyard from the book
  fills the picture, a tree or a wall behind; at the very bottom edge the characters sit small on a checked
  picnic blanket sharing a treat, wholly inside the bottom fifth.

`<FULL BLEED>` and `<SIZE>` are the definitions in `create-dino-story/prompts.md` (*Cover* keeps `<FULL BLEED>`).
