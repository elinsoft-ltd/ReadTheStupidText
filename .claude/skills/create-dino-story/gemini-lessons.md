# Gemini lessons for Dino pictures (Slice 497)

The known Gemini mistakes and the prompt wording that fixes each. `create-dino-story` step 3 and 4 point here; the `picture-lessons`
agent (`.claude/skills/picture-lessons/SKILL.md`) rewrites the *Lessons from the logs* section every two weeks from
`content/dino/*/picture-log.jsonl`. The *Moved lessons* section is the older hand-written notes, moved here unchanged in meaning from
SKILL.md; the agent may fold them into the logs section once the data backs them, never drop one without data against it.

Hard rules no lesson weakens: nobody is hurt; nothing religious (a head kerchief, bandana, neck wear or hat is fine); a picture the owner accepted is never touched; at most two
illustrators run at once.

Last run: 2026-12-30T03:05:16Z
Lines read: ali-baba=188, ali-cogia=106, ant-and-grasshopper=138, billy-goats-gruff=30, bremen-town-musicians=149, destination-seagull-island=160, elves-and-shoemaker=7, fisherman-and-jinni=148, freddy-and-the-slipper=7, gingerbread-man=79, gol-baghali-cat=64, goldilocks=223, good-enough=17, happy-birthday-seagull=115, jack-and-the-beanstalk=7, lion-and-mouse=4, little-red-hen=7, love-from-seagull-island=3, north-wind-and-sun=102, red-riding-hood=7, three-little-pigs=17, tortoise-and-hare=19, town-mouse-country-mouse=9, ugly-duckling=7, x-marks-the-treasure=4

## Lessons from the logs

Three runs so far. **2026-12-02**: 54 tries (`gol-baghali-cat`) plus the `art.md` notes of 15 books. **2026-12-16**: 130 tries, mostly
`ali-baba` and `happy-birthday-seagull`. **2026-12-30**: 425 newly counted tries on 12 books; 18 more were saved with no verdict yet
(`unchecked`) and are not counted. Since 2026-12-08 every picture is drawn by ChatGPT (Slice 535), so the newest lessons are ChatGPT's;
the title stays "Gemini lessons". Entries seen in the newest run come first, roughly by how often. Each starts with a stable slug in
braces that other files cite; keep it when a run rewrites or reorders the entries. "Seen once" means a note, not a rule. One failed try
can count under several entries.

**Counts, 2026-12-30 run** (from the log's verdict events): 425 tries, 311 passed, 104 failed, 10 refused. By model: ChatGPT 404 (297
passed, 97 failed, 10 refused), not written 21 (14 passed, 7 failed). By account, as written in the log: `unknown` 367 (86 failed, 8
refused), not written 21 (7 failed), `ashkan s` 18 (5 failed, 1 refused), `elinsoft support` 18 (6 failed, 1 refused), `ashkan s` with
an address 1 (passed). 388 of the 425 tries name no account, so no fault here can be tied to one. Failed by book: goldilocks 35,
destination-seagull-island 18, ant-and-grasshopper 14, north-wind-and-sun 11, fisherman-and-jinni 7, gingerbread-man 5, ali-cogia,
billy-goats-gruff and bremen-town-musicians 4 each, good-enough and three-little-pigs 1 each, tortoise-and-hare 0. 21 tries have no
prompt written. **Owner overrules:** no accept of a failed try, 4 rejects of a passed one (`{#overrule-reject}`; `collect.mjs` lists 3,
the fourth is destination-seagull-island page 10 try 1, whose one try number holds a check-fail and later check-passes).
**Counts, 2026-12-16 run:** 130 tries, 80 passed, 38 failed, 12 refused; ChatGPT 81 (24 failed, 3 refused), Hydrogen 37 (12 failed, 9
refused), not written 12 (2 failed); 9 tries overruled.

1. {#below-line} **A character below the 73% line (pages).** Still the most common fault. This run: 39 tries on 10 books
   (destination-seagull-island 11, goldilocks 9, north-wind-and-sun 6, fisherman-and-jinni 4, gingerbread-man 3, ant-and-grasshopper 2,
   one each on billy-goats-gruff, bremen-town-musicians, good-enough and three-little-pigs); 8 in the 2026-12-16 run, 10 before it.
   Things count too: chair and table legs, a carpet bag, suitcases, a jar base. **"Above the 68% line" alone is not enough: say where
   the feet are, as a lower number.** What passed after the failure: "the feet rest on the floor at about 57% of the picture height, high
   up in the picture" (destination-seagull-island page 4 try 4, after 65% failed), "at about 58%" (its page 6 try 4, after 65% failed),
   "at about 58% of the way down, never lower than 64%" (fisherman-and-jinni page 15 try 4), "never lower than 60%" (its page 15 try 2),
   "at about 52%, never lower than 58%" (goldilocks page 11 try 3), "at about 55%" (good-enough page 5 try 2). A rough text search of
   this run's page prompts agrees: with no such number 25 of 201 tries broke the line, with 63-66% 6 of 27, with 50-62% 3 of 61. It is in
   the ChatGPT template and in *Fix* now. Also passed: the figure's height as a share of the picture ("only one third of the picture
   height", north-wind-and-sun page 2 try 2), and "smaller and higher up" on a redraw (billy-goats-gruff page 10 try 2, goldilocks page
   14 try 2, gingerbread-man page 9 try 2); those words failed once (destination-seagull-island page 16 try 2), so add the number. The
   camera pulled further back still holds (ali-baba cover try 2, back cover try 9). The line stays (hard rule). **Covers are not checked
   against the line** (owner, 2026-12-10, on ali-baba cover try 12).
2. {#counted-props} **A fixed number of things or characters comes out wrong.** This run: 12 tries. Buttons 5 (north-wind-and-sun page 3
   try 3 and pages 7, 10 and 11 try 1; ant-and-grasshopper line-up try 1), characters 5 (ant-and-grasshopper page 15 try 2,
   bremen-town-musicians page 11 try 1, destination-seagull-island page 9 try 1, page 14 try 1, page 17 try 4), other 2 (its page 6 try 1,
   ali-cogia page 2 try 1). Earlier: 7 and 13 tries. What passed for small things: the row described and nothing over it, "exactly four
   round red buttons in one straight row, evenly spaced with clear green coat between them, never touching or overlapping", "no hand or bag
   covers a button" (north-wind-and-sun pages 7, 10 and 11, each try 2). What passed for a crowd: a numbered list of different
   individuals, each with its own mark, "11 different individuals: 1 Granny (lilac shawl, pink flower), 2 Grandma (cardigan, pearls) ..."
   (destination-seagull-island page 14 try 2), or the count by rows with the missing one named (its page 17 try 5). Both are in the ChatGPT
   template now. When a sheet panel shows someone who is not in the scene, say so: "ignore the miller on that sheet: he is not in this
   scene" (bremen-town-musicians page 11 try 2, seen once).
3. {#outfit-detail} **A garment drawn as its more usual version, or an extra item on a character.** New as an entry. This run: 10 tries:
   Mama Bear's waist apron with a bib and straps (goldilocks pages 7 and 13 try 1, back cover tries 1 and 2), too many flowers (page 10 try
   2), daisies on a dress (page 5 try 3), lost apron straps (ant-and-grasshopper page 11 try 3), an extra neckerchief (its page 15 try 2),
   coat and hat details (north-wind-and-sun page 3 try 1, page 11 try 1). What passed: what the garment covers and what stays bare, "tied at
   the waist, covering only the front of her lower body, with no shoulder straps and no bib, so her chest and tummy are bare honey fur"
   (goldilocks pages 7 and 13 try 2). "No bib and no straps" failed twice on the back cover; it passed once a panel showed the garment right
   (try 3), see `{#wrong-object}`.
4. {#wrong-object} **An unusual object drawn as the ordinary one.** New. This run: 9 tries: a hazelnut-shell fiddle as a violin or banjo
   (ant-and-grasshopper grasshopper sheet try 1, back idea 2 try 1, page 14 try 1), a whole wheat ear for one grain (its ant sheet try 1,
   line-up B try 1), straight felt hats as tapered fezzes (ali-cogia sheet A tries 1 and 2, line-up try 1), a tall jar as a flared vase
   (fisherman-and-jinni page 7 try 2). What passed: the shape in plain geometry plus the parts it does not have, "a straight-sided cup
   standing upside down, a perfectly flat top as wide as its base, no brim, no taper" (ali-cogia sheet A try 3, after "nearly cylindrical,
   not a tapered fez" had failed), "not a shop violin ... half of a hazelnut shell ... a short plain twig as the neck"
   (grasshopper sheet try 2), "no tuning pegs, no scroll and no carved head" (page 14 try 2). **A reference panel that shows the object
   right** passed after words had failed: Baby's chair (goldilocks page 5 try 4, page 8 try 6) and the apron (its back cover try 3). A panel
   with few words failed once (ant-and-grasshopper page 14 try 1), so use both. In the ChatGPT checks before a prompt now.
5. {#missing-part} **A broken thing drawn whole: the missing part comes back.** New, one book. This run: 9 tries, all goldilocks: Baby's
   three-legged chair with four legs, a stub, or only two (page 5 tries 1, 2, 7; page 8 tries 2, 3, 4, 5; page 12 tries 4, 12). What
   passed: a picture of that same chair as a panel, plus the sum "three legs on the chair plus one loose makes four in the whole picture,
   never five" (page 5 try 4, page 8 try 6, which added "NO leg and NO stub at its front-left corner, clear bare rug beneath it"). Naming
   the legs corner by corner without the panel is mixed (passed page 5 try 8, failed page 8 try 2 and page 12 try 4). Patching the last
   picture failed three times running (page 8 tries 3, 4, 5): start a new chat with the panel. Check line added.
6. {#tiny-figures} **Too many tiny figures in the distance.** New, one page. This run: 7 tries, all goldilocks page 6: four or five
   figures in the window for three bears (tries 2, 3, 5, 6, 10, 11, 12). What passed: the figures named one by one, each with its own
   clothes, and drawn larger: "side by side, seen from the front, each clearly a bear with round ears" (try 4), "a bigger window, the
   path shown larger, in single file: in front Papa ..., behind him Mama ..., last Baby" (try 7). Patching only a small window with "exactly
   THREE, no more and no fewer" failed (tries 11 and 12). Check line sharpened.
7. {#action-not-drawn} **The pose or position the text needs is not drawn.** New. This run: 6 tries: Seagull not in or behind Grandma's
   wing (destination-seagull-island page 10 try 1, page 12 try 1), an empty aisle seat (its page 18 try 2), Goldilocks still in the
   doorway (goldilocks page 3 try 3), hands clasped (its page 10 try 3), the chasers on the wrong bank (gingerbread-man page 7 try 2). What
   passed: the position as something the eye can check, "tucked right behind that raised wing, with only her smiling face and one wingtip
   peeking out" (destination-seagull-island page 12 try 2), "her hips fully on that seat's cushion, its seat back directly behind her"
   (its page 18 try 3), "a full body-length away from the doorstep, so that wet path and grass show between her shoes and the doorstep"
   (goldilocks page 3 try 4). In the ChatGPT checks before a prompt now.
8. {#extra-limb} **A wrong number of legs, arms or wings.** New as an entry (the check line is older). This run: 4 failed tries
   (billy-goats-gruff page 12 tries 1 and 2, ant-and-grasshopper line-up B try 1 and grasshopper-1 try 1), and **the check missed three
   that the owner rejected** (`{#overrule-reject}`). "Exactly two wings" and "exactly two arms and two hands" were already in two of those
   prompts. What passed, each seen once: nobody waves, "all four hooves on the ground, in side view", in a new prompt with the sheet
   (billy-goats-gruff page 12 try 3; the same ban as a follow-up drew the old picture again); where each arm is, "exactly 4 women's arms in
   the whole picture, no spare hand behind Polly; Kathryn's second arm rests in her own lap" (destination-seagull-island page 18 try 4);
   trays folded away and "two shins go straight down into her two tall black boots" for a seated figure (its page 4 try 4). Check line
   sharpened.
9. {#character-size} **A character too small or too big next to the others.** This run: 5 tries (bremen-town-musicians page 4 try 1,
   fisherman-and-jinni page 7 try 2 and cover try 1, destination-seagull-island page 16 try 2, ant-and-grasshopper line-up try 1).
   Earlier: happy-birthday-seagull page 10 try 5, gol-baghali-cat pages 1, 7, 10, 11. A ratio alone ("a third of Dog's height") failed.
   What passed: the smaller one's head against a part of the bigger one's body, "sitting, her head reaches only about the height of Dog's
   knee" (bremen-town-musicians page 4 try 2), "his head only reaches the height of the Jinni's KNEE" (fisherman-and-jinni page 7 try 3); on
   a cover, the small one as a share of the picture ("one tenth of the picture height", its cover try 2). The template's "Sizes:" line asks
   for it now.
10. {#finish-drift} **Rough, fuzzy or too strong paint against the book's other pages.** New as an entry. This run: 4 failed tries
    (goldilocks page 3 try 3, page 5 try 5, page 12 try 10; destination-seagull-island page 2 try 1) and one owner reject after a pass
    (its page 11 try 1, "rough not smooth"). What passed, each seen once: naming the surface that went wrong, "paint the armchair, chairs,
    walls, floor and rug as smooth, clean wood, cloth and leather" (goldilocks page 5 try 6), and two finished pages as finish panels (its
    page 12 try 11).
11. {#cut-by-edge} **A character cut off by the picture's edge.** This run: 4 tries: line-ups of 12 or 13 characters (ali-cogia line-up try
    1, destination-seagull-island line-up tries 1 and 3, both asked for as landscape) and its page 2 try 1. Earlier: 3 tries. What passed
    for a large cast: a PORTRAIT 3:4 sheet in two or three rows, "a clear margin at every edge, none cut off, none touching another, all at
    ONE shared scale" (destination-seagull-island line-up tries 2 and 4), now in the *Line-up* template; or the row put together from the
    accepted sheets at true size (ali-cogia).
12. {#setting-drift} **A place drawn on other pages comes out different.** This run: 3 tries: a window in a plain door
    (ant-and-grasshopper back idea 2 try 1), the door leaf on the wrong side (its page 11 try 4), a rope rail for a post-and-rail
    (billy-goats-gruff page 10 try 1). Earlier: 6 tries on ali-baba. What passed: the fixed features named one by one with the wrong
    version they drift to, "plain upright planks with one brass knob and no window at all" (back idea 2 try 2), "hinged on the RIGHT side
    of the doorway ... no door leaf on the left side" (page 11 try 5), "WHITEWASHED house wall, never tan or brown mud" (ali-baba back
    cover try 2). Three passes, so it is in the ChatGPT checks before a prompt now.
13. {#full-bleed} **A seam, band, frame, vignette or white margin instead of one full picture.** This run: 3 tries, all a flat, pale or
    grey floor at the bottom (gingerbread-man page 3 try 1, bremen-town-musicians page 11 try 1, goldilocks page 11 try 1). Earlier: 8
    books. What passed: the bottom painted like the rest, "the same warm golden-honey wooden planks, with the same warm light and
    saturation as the floor around the characters (never grey, pale, washed out)" (gingerbread-man page 3 try 2), "painted with the same
    wood-grain detail and warm light as the rest of the room, never a flat empty area" (bremen-town-musicians page 11 try 2). In the
    ChatGPT template now.
14. {#chatgpt-no-picture} **ChatGPT answers without a picture.** New. This run: 10 refusals. Usage limit 3 (destination-seagull-island
    page 5, gingerbread-man pages 2 and 7: the drawer's `LIMIT` case, not a prompt fault). Our own mistake 2: a placeholder was sent
    instead of the prompt (bremen-town-musicians page 8 try 3, goldilocks back idea 1), so ChatGPT asked what to do with the picture. The
    other 5 were one-offs ("Image unavailable", "What would you like me to do with this image?", "Which image do you like more?"): the next
    try passed on ant-and-grasshopper line-up A, north-wind-and-sun page 1, ali-cogia page 3 and bremen-town-musicians page 8. Do not
    reword the plan for these; send the same request again.
15. {#scarf-not-asked} **A scarf the plan did not ask for.** This run: 2 tries (a red scarf, destination-seagull-island page 10 try 1; a
    blue neckerchief on Ant, ant-and-grasshopper page 15 try 2, gone after "remove the blue neckerchief", try 3). Since 2026-12-06 only
    religious headwear fails (owner); a head kerchief, bandana or neck scarf is fine when the sheet has one, and an extra one the plan did
    not ask for is a consistency fault. Earlier: elves-and-shoemaker cover, happy-birthday-seagull pages 12 and 13, and gol-baghali-cat
    page 1 try 3, which the checker **passed** with "Mama in lavender scarf" (the owner rejected it). It has its own fail line in the check
    list.
16. {#cast-swap} **A character drawn as someone else, or in another character's outfit.** This run: 2 tries on
    destination-seagull-island: a second straw-hat gull instead of Grandpa (page 9 try 1), Granny and Grandma merged into one (page 14
    try 1; fixed by the numbered list in `{#counted-props}`). Earlier: 7 tries on ali-baba and happy-birthday-seagull. What passed: naming
    who is NOT in the picture and what nobody wears (ali-baba page 9 try 3, seen once); the outfit fixes as a numbered list on a redraw
    with the right pages attached (ali-baba page 18 try 5, seen once). Read a "do NOT wear" line against the sheet before sending
    (happy-birthday-seagull page 16 try 4 banned the tricorn and red coat Kathryn does wear).
17. {#back-cover-too-big} **Back-cover characters too big, rising into the middle.** This run: billy-goats-gruff back cover try 1; it
    passed with "no taller than one eighth of the picture height" and "none of them reaching above the 80% line from the top" (try 2, seen
    once). Earlier: 7 tries (ali-baba, happy-birthday-seagull), fixed by redrawing with the camera pulled further back (ali-baba back
    cover try 9). The back-cover rules live in the `dino-cover` skill, which this run may not change.
18. {#teeth} **Fangs or teeth in an open animal mouth.** New, seen once (the hissing Cat, bremen-town-musicians page 15 try 4), though the
    prompt already said no teeth, no fangs, a plain pink mouth; the next try passed with that wording kept. Look at a full-size crop of an
    open mouth. See also the moved lesson on a "villain".
19. {#overrule-reject} **Owner overrule, reject** (the check passed a try the owner refused). This run, 4, all
    destination-seagull-island: page 4 try 2 "kathryn is missing her legs" (the check had said "both legs and black boots on floor"), page
    10 try 1 "grandma is different", page 11 try 1 "Grampy has 3 wings and the painting technique is rough not smooth" (the check had said
    "two wings and feet each"), page 18 try 3 "there is an extra hand behind polly" (the check said nothing about hands). Two of the
    notes repeat what the prompt asked for, so the limb line in the check list now asks for a count on the picture, and the outfit line
    for the face against the sheet. Earlier: ali-baba page 7 try 1 (`{#setting-drift}`) and page 17 try 1 (`{#story-state}`),
    gol-baghali-cat back cover try 1 ("the image should not be half!").
20. {#overrule-accept} **Owner overrule, accept** (the owner took a try the check failed). None this run. Earlier, 8: near misses on the
    73% line (happy-birthday-seagull page 10 try 7 and page 16 try 6, gol-baghali-cat page 11 try 4), 6 forest men for 7 (ali-baba page 2
    try 3), outfit faults (its page 18 try 4), and covers (happy-birthday-seagull back cover try 3, ali-baba back cover try 12 and cover
    try 12: "the 30% does not apply to the back and front covers"). The line itself is a hard rule and stays; the cover exemption is in
    the check list.
21. {#story-state} **The picture shows a moment the text has passed or not reached.** Not seen this run. Earlier: 4 tries (ali-baba page 7
    try 2, page 17 try 1; happy-birthday-seagull page 17 tries 2 and 3) and lit candles on its cover. What passed: a redraw naming the one
    state to change, "make it SHUT, exactly as in the second picture" (ali-baba page 7 try 3).
22. {#refusal-error} **Hydrogen "I encountered an error" / "I'm having a hard time" refusals.** Not seen this run (Gemini is not used).
    Earlier: 9 on ali-baba, on four account spellings. A retry on the same account passed (pages 1, 11, 14), or a Pro account (page 13).
23. {#refusal-attached} **"Can't edit images" refusals with a picture attached (Gemini).** Not seen this run. Earlier: 9 refusals on
    gol-baghali-cat, 7 on `elinsoftuk`; a new chat with nothing attached and every look in words passed five times (*Words-only page*).
    **ChatGPT is the other way round** (seen on one account): ali-baba cover tries 7, 8, 9, written as words-only requests, were refused.
    On ChatGPT keep the reference sheet attached.
24. {#extra-copy} **An extra copy of a character.** Seen this run only as wrong counts (`{#counted-props}`, `{#tiny-figures}`). Earlier:
    notes on 8 books. What passed: each character in its own named place, left to right (little-red-hen page 6 try 5, ugly-duckling cover
    try 3, pages 8 and 13).
25. {#written-words} **Written words on things.** Not seen this run. Earlier: shop signs, jar and sack labels, the prompt's own "no X"
    list. What passed: "jars with blank labels", "no sign".
26. {#marking-side} **Markings on the wrong side of the face.** Not seen this run. Earlier: gol-baghali-cat page 9 try 5 and the back
    cover; the side named from the viewer passed.
27. {#wrong-place} **A prop from another page, or a thing the model keeps drawing wrongly.** Not seen this run. Earlier: gol-baghali-cat
    page 4 try 1, page 8 try 2; lit candles three times on the happy-birthday-seagull cover. Rule: name what is NOT in the scene yet, and
    leave out an object the model keeps drawing wrongly when the story does not need it.
28. {#place-of-worship} **A place of worship in the background.** Not seen this run. Earlier: town-mouse-country-mouse cover idea 1 try 1
    (a church spire), seen once. The check list fails it; when a village or town is in the scene, add "no church, mosque, temple, spire,
    dome or tower" to the page-specific bans.
29. {#empty-scene} **The characters left out: a copy of the attached place.** Not seen this run. Earlier: ali-baba page 17 try 2, seen
    once. What passed: "Draw a NEW scene with people" first, each person placed and sized, and "A picture of an empty cave is WRONG"
    (try 3).

## Moved lessons (from SKILL.md steps 3 and 4)

- **Gemini refuses some well-known character names** ("third-party content providers"; Gingerbread Man, 2026-10-26): describe the character instead of naming it ("the biscuit boy, a small boy-shaped biscuit figure ..."). The filter is also flaky: a scene that passed once was refused three times in a row afterwards; wait and retry later rather than rewording the plan.
- **Refusal tips (Gingerbread Man, 2026-10-26):** scenes with only one or two characters were refused far more than scenes with three or more, so add small background characters to a one- or two-character scene (pages 7-10 gained the four chasers); call water "a calm stretch of water", never "river"; on a refusal use "Try again" from the Redo menu under the answer (up to twice) before rewording; pasting no line-up and describing every look in words also got through when pasted-line-up chats were refused.
- **Sound effects and written words (16-page pigs, Slice 123):** Gemini writes sound effects into a scene ("tink tink" on a knocked door), so say "no text, letters, words, sound effects or writing anywhere".
- **Windows and faces (Slice 123):** a window with crossbars multiplies the faces behind it (four pigs in four panes), so ask for "one wide window with a single pane" and name who stands where, left to right.
- **Clothes on a character who wears none (Billy Goats Gruff, Slice 121):** Gemini dresses a character it thinks should be clothed once they move (ragged trousers on a Troll who wears only a waistcoat, whenever he stamped or sat), so every prompt with that character names what they do NOT wear ("no trousers, no shorts, nothing below the waistcoat").
- **Teeth on a "villain" (Billy Goats Gruff, Slice 121):** it gives the villain teeth or fangs, so say "mouth closed or smiling, no teeth showing".
- **A wrong picture repeats:** a chat that drew a wrong picture tends to repeat it when asked again: redo it in a fresh chat.
