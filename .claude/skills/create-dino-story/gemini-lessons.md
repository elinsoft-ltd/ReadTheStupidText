# Gemini lessons for Dino pictures (Slice 497)

The known Gemini mistakes and the prompt wording that fixes each. `create-dino-story` step 3 and 4 point here; the `picture-lessons`
agent (`.claude/skills/picture-lessons/SKILL.md`) rewrites the *Lessons from the logs* section every two weeks from
`content/dino/*/picture-log.jsonl`. The *Moved lessons* section is the older hand-written notes, moved here unchanged in meaning from
SKILL.md; the agent may fold them into the logs section once the data backs them, never drop one without data against it.

Hard rules no lesson weakens: nobody is hurt; nothing religious (a head kerchief, bandana, neck wear or hat is fine); a picture the owner accepted is never touched; at most two
illustrators run at once.

Last run: 2026-12-16T03:05:33Z
Lines read: ali-baba=188, billy-goats-gruff=7, elves-and-shoemaker=7, freddy-and-the-slipper=7, gingerbread-man=7, gol-baghali-cat=64, goldilocks=7, good-enough=7, happy-birthday-seagull=115, jack-and-the-beanstalk=7, lion-and-mouse=4, little-red-hen=7, love-from-seagull-island=3, red-riding-hood=7, three-little-pigs=6, tortoise-and-hare=4, town-mouse-country-mouse=9, ugly-duckling=7, x-marks-the-treasure=4

## Lessons from the logs

Two runs so far. **2026-12-02** (first run): 54 logged tries from `gol-baghali-cat` plus the `art.md` notes of 15 books (2026-10-26
to 2026-12-02). **2026-12-16**: 130 newly counted tries, almost all from `ali-baba` (65) and `happy-birthday-seagull` (18), plus one
cover verdict for each of 15 older books; 43 more tries were saved but have no verdict yet (`unchecked`, mostly happy-birthday-seagull
first tries) and are not counted. Since 2026-12-08 every page, cover and back cover is drawn by ChatGPT (Slice 535), so the newest
lessons are mostly ChatGPT's; the title stays "Gemini lessons". Entries are ordered by how often they happen. Each starts with a stable
slug in braces that other files cite; keep it when a run rewrites or reorders the entries. "Seen once" means a note, not a rule.

**Counts, 2026-12-16 run** (from the log's verdict events): 130 tries, 80 passed, 38 failed, 12 refused. By model: ChatGPT 81
(54 passed, 24 failed, 3 refused; one written as `chatgpt`), Hydrogen 37 (16 passed, 12 failed, 9 refused), not written 12 (10 passed,
2 failed). By account, as written in the log: `ashkansirous` 21 (10 failed, 6 refused), `ashkan s` 15 (8 failed), `Elinsoft` 10
(9 failed), `ashkan.sirous` 7 (4 failed, 2 refused), `U:/1/` 7 (1 failed, 3 refused), `elinsoft-2` 5 (all passed), `u/1` 4 (1 failed),
`U:/1` 3 (1 refused), `owner-pro` 2 (1 failed), one each for `u1-pro`, `u/1 (Pro)`, `U:/1/ (Pro)`, `U:/1/ (Pro, attached pictures)`
(1 failed), `ashkan-s`, `User`; no account 50 (3 failed). The account is written in several spellings (`U:/1`, `U:/1/`, `u/1`,
`ashkan s`, `ashkan-s`), so per-account counts are rough. `Elinsoft`'s 9 failures are all happy-birthday-seagull pages 10, 16 and 17
(crowded seven- to eleven-character pages), so they say more about those pages than the account. 52 tries have no prompt written.
**Owner overrules:** 9 tries (10 rows): 7 accepts of a try the checker or reviewer failed, 2 rejects of a passed try (see
`{#overrule-accept}` and `{#overrule-reject}`). Earlier run: 54 tries, all model `(unknown)`, 2 overrules.

1. {#below-line} **A character below the 73% line (pages).** This run: 8 page tries (ali-baba page 1 try 1, page 2 try 1, page 12
   try 1, page 13 try 5, all Hydrogen; happy-birthday-seagull page 10 tries 5, 6, 7 and page 16 try 6, ChatGPT on `Elinsoft`).
   Earlier: 10 log tries on gol-baghali-cat and most fails in both Hydrogen seagull books. Since the line exists (2026-11-15), both
   models, every account. Who: standing adults, kneeling poses, animals' legs (Pistachio's hooves), the small characters at the front
   of a crowd (Muffin, Bobby). What passed after it: the tall character further back or behind something (happy-birthday-seagull page 14
   try 3), the main character about a quarter of the picture's height (gol-baghali-cat page 1 try 7, page 10 try 4); for a near miss,
   the same picture redrawn "a little smaller and higher in the frame" or "with the camera pulled further back so everything is
   smaller", everything else unchanged (ali-baba cover try 2, back cover try 9: twice, so it is now in `prompts.md` *Fix*). The owner
   took three near misses (feet 1-4 points under the line, `{#overrule-accept}`); the line stays (hard rule). **Covers are not
   checked against the line** (owner, 2026-12-10, on ali-baba cover try 12: "the 30% does not apply to the back and front covers");
   three cover verdicts in this run (ali-baba cover tries 1, 6 and the reviewer's fail of try 12) still used it, so they are not
   counted as this mistake.
2. {#cast-swap} **A character drawn as someone else, or in another character's outfit.** This run: 7 tries, both models: ali-baba
   page 9 tries 1 and 2 (a thief in Ali Baba's red patched coat and grey hat; Hydrogen), page 18 try 4 (Ali Baba in a plain smock and
   crumpled hat, Morgiana in closed shoes; ChatGPT, reviewer), happy-birthday-seagull page 10 try 4 (Bobby the pigeon and Muffin the
   puffin drawn as penguins), try 5 (Izzy replaced by a red-coat tricorn captain), try 6 (Kathryn replaced by a red-coat pirate captain),
   page 16 try 5 (Bobby missing, a seventh puffin instead; Polly without her kerchief). The happy-birthday-seagull ones are crowded pages
   with more characters than the reference sheet has panels (the minor ones come from the line-up only, prompts.md *Draw with ChatGPT*).
   What passed: naming who is NOT in the picture and what nobody wears, "Ali Baba is NOT in this picture: nobody wears his red patched
   coat or his grey hat" (ali-baba page 9 try 3, seen once); the outfit fixes written as a numbered list on a redraw of the same
   picture with the right pages attached (ali-baba page 18 try 5, seen once). Also once: the prompt itself was wrong (happy-birthday-seagull
   page 16 try 4 said "no tricorn, no red coat" for Kathryn, who wears both): read a "do NOT wear" line against the sheet before sending.
   Check line added (SKILL.md step 5, illustrator).
3. {#counted-props} **A fixed number of things or characters comes out wrong.** This run: 7 tries: ali-baba page 2 tries 1 and 3
   (4, then 6 forest men for 7; the owner accepted try 3), page 13 tries 1 and 3 (2-3 mules for 4, one hidden behind Ali Baba);
   happy-birthday-seagull page 10 try 4 (3 presents for 4), page 16 try 5 (a character missing), page 17 try 7 (10 plates for 11).
   Earlier: 13 log tries (gol-baghali-cat shoes, baskets, bowls) and notes on 4 books. What passed: the count said with the pose that
   shows them all (gol-baghali-cat page 1 try 7, page 2 try 12); this run's passes (ali-baba page 13 try 6, happy-birthday-seagull page
   17 try 8) have the wording past the logged part of the prompt, so no new wording. The Page template names each counted prop with its
   number.
4. {#back-cover-too-big} **Back-cover characters too big, rising into the middle.** This run: 7 tries, all ChatGPT: ali-baba back
   cover tries 5, 6, 8, 10 (feet at 52%, 41%, 31%, 40% where the cover brief asked for under 30%; house too large), try 12 (the middle
   text space taken; the owner accepted it), happy-birthday-seagull back cover tries 3 and 4 (Seagull's top at 36% and 47%). ChatGPT
   draws the people at page size whatever the brief says. What passed: redrawing the same picture "with the camera pulled further back and
   looking down more, so everything is smaller" (ali-baba back cover try 9), and a fresh brief after it (tries 7, 11, 13); see
   `{#below-line}` for the same fix on pages. The back-cover rules live in the `dino-cover` skill, which this run may not change: the
   lesson is recorded here.
5. {#setting-drift} **A place drawn on other pages comes out different.** This run: 6 tries, ali-baba only: the yard on page 15 try 1
   (thatched roof, cloth lids, no blue door), page 16 try 1 (thatched mud house, well, woodpile, plain door), page 18 try 3 and the back
   cover try 1 (yard not as on pages 14-16), the cave on page 9 try 1 (round cave door missing) and page 7 try 1 (cave door not wooden,
   "the scene has changed": owner reject after a checker pass). Both models; both Hydrogen yard fails were with the place sheet attached.
   What passed: the place's fixed features named one by one with the wrong version they drift to, "a smooth WHITEWASHED house wall, never
   tan or brown mud, a FLAT roof with round wooden beam ends, a BLUE wooden door, the FIG TREE with big lobed leaves" (ali-baba back
   cover try 2); pages 15 and 16 passed on try 2 but the logged prompt stops before the scene. Seen with clear wording once: a rule, not a
   template change yet. Check line sharpened (SKILL.md step 5).
6. {#refusal-error} **Hydrogen "I encountered an error" / "I'm having a hard time" refusals.** This run: 9 Hydrogen refusals on
   ali-baba (pages 1, 2 twice, 11, 13 twice, 14, 18 twice) on four account spellings (`ashkansirous` 3, `U:/1/` 3, `ashkan.sirous` 2,
   `U:/1` 1), all with pictures pasted. Not tied to one account. What passed: a retry on the same account (page 1 try 3, page 11
   try 2, page 14 try 2 with a shorter "keep only Morgiana's outfit" line), or a Pro account (page 13 try 6 on `u1-pro`); page 18 passed
   only on ChatGPT. Differs from `{#refusal-attached}` ("can't edit images"): no rewording needed, retry first.
7. {#story-state} **The picture shows a moment the text has passed or not reached.** This run: 4 tries: ali-baba page 7 try 2 (cave door
   open, the text says the rock shut; reviewer), page 17 try 1 (Ali Baba lifting the bar to open the door again though Cassim is already
   out: owner reject after a checker pass), happy-birthday-seagull page 17 tries 2 and 3 (candles lit; on page 17 they are out). Earlier:
   lit candles three times on the happy-birthday-seagull cover (`{#wrong-place}`). What passed: a redraw of the same picture naming the one
   state to change, "make it SHUT, exactly as in the second picture" (ali-baba page 7 try 3), and a fresh brief for page 17 (try 8).
   Check line sharpened: doors, lids, candles and lamps in the state the text leaves them.
8. {#cut-by-edge} **A character or animal cut off by the picture's edge.** This run: 3 tries: ali-baba page 13 try 1 (a mule cut by the
   right edge), happy-birthday-seagull page 17 tries 2 and 6 (Kathryn cut by the left edge, on the eleven-character party page). What
   passed: page 17 try 8 (framing fixed; the wording is past the logged part of the prompt). Check line added.
9. {#extra-copy} **An extra copy of a character.** Not seen this run. Earlier: notes on 8 books (two dogs, two Jacks, extra puffins,
   swans, elves). What passed: each character in its own named place, left to right (little-red-hen page 6 try 5, ugly-duckling cover
   try 3, pages 8 and 13). The Page template places each character left to right.
10. {#full-bleed} **A seam, band, frame, vignette or white margin instead of one full picture.** Not seen this run. Earlier: 8 books.
    What passed: "one continuous full-bleed picture ... no border, no vignette, no blank paper" (`<FULL BLEED>` in `prompts.md`).
11. {#refusal-attached} **"Can't edit images" refusals with a picture attached (Gemini).** Not seen this run. Earlier: 9 refusals on
    gol-baghali-cat, 7 on `elinsoftuk`; a new chat with nothing attached and every look in words passed five times (*Words-only page*).
    **ChatGPT is the other way round** (this run, seen on one account): ali-baba cover tries 7, 8, 9 on `ashkansirous`, written as
    words-only requests, were refused ("Please upload the book's existing page illustrations or a reference image", then "the
    image-generation request did not complete") even after "do not ask me for reference images"; the next tries attached pictures. On
    ChatGPT keep the reference sheet attached.
12. {#character-size} **A character too small or too big next to the others.** This run: happy-birthday-seagull page 10 try 5 (Bobby
    as big as Seagull; he is the smallest bird), seen once. Earlier: gol-baghali-cat pages 1, 7, 10, 11. Rule: say each character's
    size against another one (prompts.md *Draw with ChatGPT* "Sizes:" line) and the main character's height as a share of the picture.
13. {#written-words} **Written words on things.** Not seen this run (the cover titles are asked for). Earlier: shop signs, jar and sack
    labels, the prompt's own "no X" list. What passed: "jars with blank labels", "no sign".
14. {#marking-side} **Markings on the wrong side of the face.** Not seen this run. Earlier: gol-baghali-cat page 9 try 5 and the back
    cover; the side named from the viewer passed.
15. {#wrong-place} **A prop from another page, or a thing the model keeps drawing wrongly.** Not seen this run as a prop from another
    page. Earlier: gol-baghali-cat page 4 try 1, page 8 try 2; lit candles three times on the happy-birthday-seagull cover (fixed only by
    leaving the cake out; lit again on page 17, `{#story-state}`). Rule: name what is NOT in the scene yet, and leave out an object the
    model keeps drawing wrongly.
16. {#scarf-not-asked} **A scarf the plan did not ask for.** Since 2026-12-06 only religious headwear fails (owner); a head kerchief,
    bandana or neck scarf is fine when the sheet has one, and an extra one the plan did not ask for is a consistency fault, not a rule
    break. Not seen this run (the opposite once: Polly's kerchief left off, `{#cast-swap}`). Earlier: elves-and-shoemaker cover,
    happy-birthday-seagull pages 12 and 13, and gol-baghali-cat page 1 try 3, which the checker **passed** with "Mama in lavender
    scarf" (the owner rejected it). It has its own fail line in the check list.
17. {#place-of-worship} **A place of worship in the background.** This run: town-mouse-country-mouse cover idea 1 try 1 (a church spire
    in the distant village; ChatGPT), seen once; the next try passed. The check list already fails it; when a village or town is in the
    scene, add "no church, mosque, temple, spire, dome or tower" to the page-specific bans.
18. {#empty-scene} **The characters left out: a copy of the attached place.** This run: ali-baba page 17 try 2 (an empty cave, the
    page 8 cave copied without people; ChatGPT with a finished page attached), seen once. What passed: "Draw a NEW scene with people"
    first, each person placed and sized, and "A picture of an empty cave is WRONG" (try 3).
19. {#overrule-accept} **Owner overrule, accept** (the owner took a try the check failed). This run, 7: happy-birthday-seagull page 10
    try 7 (Muffin's and Bobby's feet at 75% and 77%: "ok"), page 16 try 6 (feet about 1% under the line: "16c is ok"), the back cover
    try 3 (characters into the middle third), ali-baba page 2 try 3 (6 forest men for 7), page 18 try 4 (reviewer's outfit faults), the
    back cover try 12 (middle not clear: "it is fine! I accepted it"), the cover try 12 (reviewer's line fail and the Captain not the
    tallest: "the 30% does not apply to the back and front covers; the Captain's height: it is fine"). Earlier: gol-baghali-cat page 11
    try 4 (a shoe tip over the line). So: the owner takes a near miss on the 73% line (three times now) and a count off by one in a
    crowd; the line itself is a hard rule and stays, and the cover exemption is already in the check list.
20. {#overrule-reject} **Owner overrule, reject** (the check passed a try the owner refused). This run, 2: ali-baba page 7 try 1 ("the
    cave door is not wooden. wrong impression also the scene has chaged", `{#setting-drift}`) and page 17 try 1 ("what is ali-baba
    doing with that rod! cassem is out so he shouldnt be opening the door again", `{#story-state}`). Both now have a sharper check line.
    Earlier: gol-baghali-cat back cover try 1 ("the image should not be half!"), fixed in the back-cover prompt. Two more owner rejects
    this run were about the plan, not the drawing (ali-baba cover try 1: add the thieves, drop the donkey; back cover try 1: "Why would
    the girl sleep with the donkey!"): not a model mistake.

## Moved lessons (from SKILL.md steps 3 and 4)

- **Gemini refuses some well-known character names** ("third-party content providers"; Gingerbread Man, 2026-10-26): describe the character instead of naming it ("the biscuit boy, a small boy-shaped biscuit figure ..."). The filter is also flaky: a scene that passed once was refused three times in a row afterwards; wait and retry later rather than rewording the plan.
- **Refusal tips (Gingerbread Man, 2026-10-26):** scenes with only one or two characters were refused far more than scenes with three or more, so add small background characters to a one- or two-character scene (pages 7-10 gained the four chasers); call water "a calm stretch of water", never "river"; on a refusal use "Try again" from the Redo menu under the answer (up to twice) before rewording; pasting no line-up and describing every look in words also got through when pasted-line-up chats were refused.
- **Sound effects and written words (16-page pigs, Slice 123):** Gemini writes sound effects into a scene ("tink tink" on a knocked door), so say "no text, letters, words, sound effects or writing anywhere".
- **Windows and faces (Slice 123):** a window with crossbars multiplies the faces behind it (four pigs in four panes), so ask for "one wide window with a single pane" and name who stands where, left to right.
- **Clothes on a character who wears none (Billy Goats Gruff, Slice 121):** Gemini dresses a character it thinks should be clothed once they move (ragged trousers on a Troll who wears only a waistcoat, whenever he stamped or sat), so every prompt with that character names what they do NOT wear ("no trousers, no shorts, nothing below the waistcoat").
- **Teeth on a "villain" (Billy Goats Gruff, Slice 121):** it gives the villain teeth or fangs, so say "mouth closed or smiling, no teeth showing".
- **A wrong picture repeats:** a chat that drew a wrong picture tends to repeat it when asked again: redo it in a fresh chat.
