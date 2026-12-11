# Gemini prompt templates for Dino books

**A ChatGPT picture (every page, cover and back cover) never uses `<STYLE>` below:** it uses *Draw with ChatGPT* at the end of this file (owner, 2026-12-08; Slice 535 *Style*).

`<STYLE>` = `Children's picture book illustration, soft watercolour and coloured pencil, warm gentle
colours, simple rounded shapes, no text or letters anywhere.`
`<SIZE>` = `Output size: small, 1K resolution, 896x1200 pixels (portrait 3:4).` It ends **every** prompt that
asks for a picture. It does not change the size Gemini returns or the usage cost (the model sets both; SKILL.md step 4), but it is harmless.


## Character reference sheet (one per character)

```
Children's picture book character reference sheet, <STYLE> Plain white background.
<Name>: <species, size, build>, <clothes and colours>, <prop>. Full body shown from front, side and
back, plus three small expressions: <calm>, <happy>, <surprised>. Friendly and gentle, suitable for
children aged 1-9. <SIZE>
```

## Line-up

```
Children's picture book character line-up, <STYLE> Plain white background. Standing side by side, full
body, facing forward: <Name 1> (<short look>), <Name 2> (<short look>), ... <Relative sizes, e.g. "Wolf
is about twice the height of the pigs">. Each character appears exactly once. <SIZE>
```

## Cover

```
Make the book cover. <STYLE> Portrait 3:4. The characters, with their outfits: <Name 1: look, what
they wear and do NOT wear>, <Name 2: ...>. Exactly <k> characters. <Scene: the main characters together, the story's key
place>. <Villain, if any, shown silly not scary>. <FULL BLEED> <SIZE>
```

The bottom-strip rule (prompt 32%, check 27%) never applies to a front or back cover: no words lie over them, so characters may
stand anywhere, feet in the bottom strip included (owner, 2026-12-10: "the 30% does not apply to the back and front covers").

`<FULL BLEED>` = `One continuous full-bleed picture from edge to edge, the same scene running to the bottom edge: no border, frame,
vignette, white margin, blank paper, seam or separate band.` (`gemini-lessons.md` `{#full-bleed}`: seams, bands, postcard insets and
vignettes on 8 books; this wording passed on elves pages 1 and 3, freddy pages 8, 9 and 12, ugly-duckling pages 2, 4, 5, 6 and 12.)

## Back cover (Slice 359; full scene, owner 2026-12-02)

One picture per book, no words in it; the reader lays the credits over its middle. Paste the line-up and the
book's place sheet. **The back cover is a whole picture, never half a picture** (owner, 2026-12-02, Golbaghali
Kitten: "the image should not be half! it should have a proper background"): a real place from the book fills it
edge to edge (a house, a wall, a door, a tree, a window, a room), with no empty sky, plain wash or faded half.
The credits need a calm middle, not an empty one: the middle third is quiet background (a house wall, a big tree
trunk, a hillside, a tablecloth), never a character and never busy detail. The characters are small and sit in a
corner or along one edge. The user liked three moods (2026-11-13): **bedtime** (fits a story's end), **frame**
(funny) and **picnic**; pick the one that fits the book, always as a full scene.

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

Four-legged animals stay on four legs (a "walking away" sample had the Lion upright on two legs). The bottom-strip
rule (prompt 32%, check 27%) does not apply to a back cover. **Check on the small copy:** no blank sky, wash or
faded area covers more than about a quarter of the picture, and no character is in the middle third.

## Page

```
Page <n>. <STYLE> Portrait 3:4, no text or letters anywhere. Characters on this page, outfits exactly
as in the pasted picture: <Name: look, what they wear and do NOT wear>. Scene: <time of
day, place>. <Who does what, with each character's outfit in brackets>. <Who is NOT on this page>.
Exactly <k> <characters>, each appearing once, from left to right: 1. <Name, where>; 2. <Name, where>; ...
<MARKINGS> <COUNTED PROPS> Jars, sacks, shop fronts and signs are blank, with no labels or lettering.
Nobody is hurt or in danger. Every character stays
whole in the TOP 68% of the picture: heads, bodies, legs, feet, paws, tails and anything they hold all
end above the 68% line. The bottom 32% is calm scene (<grass, flowers, floor or water>) with no
character or any part of one in it, never a plain empty strip. <FULL BLEED> <SIZE>
```

- **Left to right** (`gemini-lessons.md` `{#extra-copy}`): a numbered place for each character stopped extra copies (little-red-hen
  page 6, ugly-duckling cover and pages 8 and 13).
- `<MARKINGS>`, only for a character with a one-sided marking (`{#marking-side}`): name the side as the viewer sees it, e.g. `Golbaghali's
  face: black patch on the viewer's left, orange on the viewer's right, as in the pasted picture.` (gol-baghali-cat page 9 tries 6
  and r10 1, after a flipped try).
- `<COUNTED PROPS>`, for every thing the page has a number of (`{#counted-props}`): the number, and for worn items a pose that shows them all,
  e.g. `Exactly one basket. She wears exactly four white shoes, one on each paw, all four visible (side view, standing).` (gol-baghali-cat
  page 1 try 7, page 2 try 12, page 7 try 4; red-riding-hood page 8).
- Blank labels (`{#written-words}`): passed on freddy page 14 and gol-baghali-cat page 12.

## Words-only page (after a "can't edit images" refusal)

`gemini-lessons.md` `{#refusal-attached}`: a prompt with a picture attached was refused 9 times on gol-baghali-cat (7 on `elinsoftuk`), and a
refused chat stays refused. Start a **new chat with nothing attached** (no line-up, no place sheet, no opener paste) and send this;
it passed five times after a refusal (gol-baghali-cat page 2 try 12, page 9 tries 4, 6 and r10 1, back cover bc2). Every look comes
from the line-up and sheets, written out in full, since Gemini has no picture to copy.

```
Page <n> of a children's picture book. <STYLE> Portrait 3:4. Characters, drawn exactly as described: <Name: species, colours
and markings with sides as the viewer sees them, size, build, what they wear and do NOT wear, prop>; <Name 2: ...>. Scene: <time of
day, place, written out as on the place sheet>. <Who does what>. Exactly <k> <characters>, each appearing once, from left to right:
1. <Name, where>; ... <COUNTED PROPS> Nobody is hurt or in danger. No text, letters, words, sound effects or writing anywhere. Every
character stays whole in the TOP 68% of the picture: heads, bodies, legs, feet, paws, tails and anything they hold all end above the
68% line. The bottom 32% is calm scene (<ground>) with no character or any part of one in it. <FULL BLEED> <SIZE>
```

## Fresh page chat opener (first message of every page chat, with the line-up pasted)

```
These are the characters for a children's picture book (the pasted picture is the cast). Keep their
outfits exactly as shown: <Name 1: what they wear, and what they do NOT wear, e.g. "no shirt, no
trousers, no bobble">; <Name 2: ...>; <Name 3: ...>. Same style every time: <STYLE> I will ask for
one picture in this chat.
```

Then send the Cover or Page template as the next message. One picture per new chat; a small patch of a bad result may continue that chat while it stays at or under 3 picture requests (the user's rule, Slice 350 decisions); if the bad picture would steer the patch, start a new chat instead. As in SKILL.md.

## Fix (after a failed check)

```
Almost: <what is wrong, concretely>. Please redo page <n> keeping everything else: <restate the
scene, the count and every outfit>. <SIZE>
```

## Restart (Gemini mixed scenes)

Do not argue in the same chat. One prompt per chat is the rule (Slice 350), and no chat ever gets more than 3 picture requests. Start a **new chat**, paste the line-up, send the opener above, then:

```
Draw a single picture. <STYLE> Portrait 3:4. <Full scene description from scratch, every character
with outfit, the count, indoor/outdoor, the top-68% rule: every character whole above the 68% line, feet and tails included, the bottom 32% only scene.> <SIZE>
```

## Draw with ChatGPT (every page, cover and back cover)

Owner, 2026-12-08, twice (Slice 535 *Style*). The goal is continuity: the new picture must look like another page of
the same book by the same illustrator, with the same characters and the same finish. Write the prompt as an art
director's brief to that illustrator, not as a list of style words. What went wrong before, and is not to be repeated:

- **Medium words** ("soft watercolour and coloured pencil", "transparent watercolour washes", "coloured-pencil
  lines") made ChatGPT paint grainy, mottled, scratchy watercolour. Describe the finished page's *rendering*
  (smooth even colour, soft blended shading, clean thin outlines, almost no texture), never a medium.
- **One small reference strip** (line-up, place and page squeezed into 2048x454) left Seagull about 130 px tall and
  the style page 340 px wide: too small for faces, eyes or proportions, so ChatGPT invented its own versions.
- **Shouting and long "do not" lists** (EXACTLY, HIGHEST PRIORITY, ten negatives) do not make it copy better.
- **A copy of a copy** (Ali Baba cover, owner 2026-12-10: "it has rough painting"): an r4 cover prompt used medium
  words, and the next prompt attached that rough ChatGPT cover as "the cover painting to keep, keep its painting style".
  The accepted cover came out with heavy dark outlines and pencil hatching, unlike every Gemini page. The cover and the
  back cover follow this template like any page: Image 1 is always an owner-accepted **Gemini** page, never a ChatGPT
  picture, and an earlier cover is never attached as a style or "keep" reference; describe its design (title banner,
  frame, who stands where) in words.

**Before writing the prompt, check:**

1. **References, as separate full-size images** (never one combined sheet), in this order:
   Image 1, the style page: one accepted page of this book from `high-res/` in which this picture's main characters
   are large and clear. Then one image per character in the picture: its own sheet `characters/<name>.jpg`.
   Last, the place sheet `characters/place-<name>.jpg` if the scene is at a known place. At most 6 images in all. With
   more than 4 characters, the minor ones come from `characters/lineup.jpg` (full size), and **tell the owner first**
   that those characters cannot be held as closely.
2. **Contradictions and impractical layout:** a rule that leaves a character's head smaller than about 1/12 of the
   picture height (for example "everyone in the bottom fifth") loses the face. Resolve it before writing (a bigger
   band, fewer characters) and tell the owner what you changed.
3. **Nothing the references and the picture plan don't support:** no invented props, clothes, expressions or
   lighting.
4. **No repeats:** each instruction once.

```
This is a new page for an existing children's picture book. Paint it the way the book's own illustrator would: it must sit next to the other pages with no visible change in the characters or in the finish.

The attached images and what each one is for:
- Image 1 is a finished page of this book. Match its finish: smooth, even colour with soft blended shading, clean thin outlines, almost no paper texture. Do not copy its scene.
- Images 2 to <k> are the character sheets for <names, in order>. Copy each character's design from its sheet: face shape and features, eye shape and placement, head-to-body proportions, silhouette, clothing cut and details, colours and accessories. Do not restyle, simplify, beautify or exaggerate them. Take only their design from the sheets; take the finish from Image 1.
- Image <k+1> is the setting, <place>. Use its <the details that matter>.
Character fidelity and finish fidelity matter equally. Where my words and the images differ, the images win.

Sizes: <relative sizes, e.g. Seagull is about as wide as Kathryn's hat>.

The picture: portrait 3:4, full-bleed to every edge. <Who is where, doing what, with which expression, from the picture plan. The text-area rule: pages, every character whole above the 68% line and the bottom 32% only scene; front cover, none (characters may stand anywhere); back cover, the open middle only.>

Keep out: other people or animals; text or writing of any kind; borders or frames; anyone hurt; teeth showing<; page-specific bans>.
```

## High-res copy (a passed ChatGPT picture; no prompt, no Gemini)

Owner, 2026-12-08 (Slice 535): a passed ChatGPT picture (about 1086x1448) is enlarged locally by Real-ESRGAN, never redrawn by Gemini
(Gemini's faithful copy dropped a scarf and changed a head and an eye). There is no copy prompt file. Unzip the official
`realesrgan-ncnn-vulkan-20220424-windows.zip` (xinntao/Real-ESRGAN release v0.2.5.0) into the git-ignored `tmp/realesrgan/` when missing, then:

```
tmp/realesrgan/realesrgan-ncnn-vulkan.exe -i <passed ChatGPT png> -o <work>/<name>.x4.png -n realesrgan-x4plus -s 4
```

Never the anime model. It takes about a minute per picture. Glance once at the `.x4.png` for light halos around outlines (the only known flaw;
flat areas come out slightly smoother, which is fine): a clear halo fails the copy, and the ChatGPT picture stays the picture. Then
`tools/dino/prepare-story-pictures.ps1 -HighRes` (3:4 crop, 1792x2400 cap, JPEG 85) makes the book's `high-res/<page>.jpg`.
