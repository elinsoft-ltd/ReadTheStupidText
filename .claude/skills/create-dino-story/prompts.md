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

- **A cast too wide for one row** (`gemini-lessons.md` `{#cut-by-edge}`: line-ups of 12 and 13 came out cropped, with characters missing): ask
  for `one PORTRAIT 3:4 sheet in <two or three> rows, a clear margin of at least 6 percent at every edge, none cut off, none touching
  another, all drawn at ONE shared scale` and list each row left to right (passed twice after that failure, destination-seagull-island
  line-up tries 2 and 4).

## Cover and back cover (moved to the `dino-cover` skill, Slice 607)

The front cover (title and author on it, series design or 5 ideas) and the back cover (prompt, moods, checks) are written in
`.claude/skills/dino-cover/SKILL.md`. The bottom-strip rule (prompt 32%, check 27%) never applies to a front or back cover.
Only the shared pieces stay here:

`<FULL BLEED>` = `One continuous full-bleed picture from edge to edge, the same scene running to the bottom edge: no border, frame,
vignette, white margin, blank paper, seam or separate band.` (`gemini-lessons.md` `{#full-bleed}`: seams, bands, postcard insets and
vignettes on 8 books; this wording passed on elves pages 1 and 3, freddy pages 8, 9 and 12, ugly-duckling pages 2, 4, 5, 6 and 12.)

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

Then send the Page template as the next message (a cover or back cover: `dino-cover` skill). One picture per new chat; a small patch of a bad result may continue that chat while it stays at or under 3 picture requests (the user's rule, Slice 350 decisions); if the bad picture would steer the patch, start a new chat instead. As in SKILL.md.

## Fix (after a failed check)

```
Almost: <what is wrong, concretely>. Please redo page <n> keeping everything else: <restate the
scene, the count and every outfit>. <SIZE>
```

- **A near miss on size or position** (`gemini-lessons.md` `{#below-line}`, `{#back-cover-too-big}`: feet under the line, or back-cover
  people rising into the middle): name the one change as a camera move, everything else unchanged, e.g. `Redraw the SAME picture
  with only one change: make the whole scene a little smaller and higher in the frame (the camera pulled further back), so every
  character's feet end clearly above the 68% line, with the ground continuing to the bottom edge.` It passed twice after that
  failure (ali-baba cover try 2, back cover try 9). On a page add where the feet go, as a number well above the line: `the feet rest on
  the ground at about 58% of the picture height, high up in the picture` (passed on destination-seagull-island pages 4 and 6 and
  fisherman-and-jinni page 15 after "above the 68% line" or 65% had failed). Only for size or position: a finish complaint never sends the failed picture back
  as a reference (*Draw with ChatGPT*, "A copy of a copy").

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
  back cover follow this template like any page: panel 1 is always an owner-accepted **Gemini** page, never a ChatGPT
  picture, and an earlier cover is never attached as a style or "keep" reference; describe its design (title banner,
  frame, who stands where) in words.

**Before writing the prompt, check:**

1. **References, put on ONE labelled sheet** (Slice 610: free accounts allow only a few file attachments a day, so a picture uses one):
   build it with `pwsh ~/.claude/skills/picture-draw/reference-sheet.ps1 <out folder>/refsheet-<page>.jpg <files in the order below>`
   (panel numbers 1, 2, 3 ... above each picture, at most 2048 px on the long side) and attach only that sheet (the out folder must exist; the brief's `attach` is the sheet, copied into the `upload folder`). A sheet of 5 panels gives
   each about 650 px, enough for the sheets' faces; more than 4 characters still means the minor ones come from the line-up and the owner is told. Panels, in this order:
   Panel 1, the style page: one accepted page of this book from `high-res/` in which this picture's main characters
   are large and clear. Then one image per character in the picture: its own sheet `characters/<name>.jpg`.
   Last, the place sheet `characters/place-<name>.jpg` if the scene is at a known place. At most 6 panels in all. With
   more than 4 characters, the minor ones come from `characters/lineup.jpg`, and **tell the owner first**
   that those characters cannot be held as closely.
2. **Contradictions and impractical layout:** a rule that leaves a character's head smaller than about 1/12 of the
   picture height (for example "everyone in the bottom fifth") loses the face. Resolve it before writing (a bigger
   band, fewer characters) and tell the owner what you changed.
3. **Nothing the references and the picture plan don't support:** no invented props, clothes, expressions or
   lighting.
4. **No repeats:** each instruction once.
5. **An unusual object or garment** (`gemini-lessons.md` `{#wrong-object}`, `{#outfit-detail}`, `{#missing-part}`): the model draws the
   ordinary version (a violin for a nutshell fiddle, a bib apron for a waist apron, a whole chair for a broken one). Describe its shape in
   plain geometry with the parts it does not have ("a straight-sided cup standing upside down, a flat top as wide as its base, no brim, no
   taper"); for a garment say what it covers and what stays bare ("covering only the front of her lower body, no bib, no shoulder straps,
   her chest bare fur"). When an accepted page or sheet shows it right, add that picture as one of the at most 6 panels: "Panel <n> shows
   <the object>. Draw exactly this one." After one failure on it, always add the panel.
6. **A pose, or a place that is on other pages** (`{#action-not-drawn}`, `{#setting-drift}`): write the pose so the eye can check it, what
   hides what and what shows between two things ("tucked behind the raised wing, only her face and one wingtip peeking out"); name the
   place's fixed features with the wrong version they drift to ("a plain plank door with no window, hinged on the right").

**One chat per book, up to 4 pictures (Slice 610; owner, 2026-12-11).** The prompt below goes in the first message of the book's chat, with the attachments. The next pictures of the same book (up to 4 in the chat, same account) are sent in that chat with `chat: same <url>` in the `chatgpt-draw` brief and no attachments: the opening and the "attached images" block are replaced by "Another page for the same book, as in the pictures above (same characters, same finish as the first picture and the attached references). Match them exactly." and the rest (Sizes, The picture, Keep out) is written as below, each instruction once. A new chat (with the attachments again) starts after the 4th picture, for another book, or when the account shown is a different one (no agent switches it). Gemini keeps one prompt per chat.

```
This is a new page for an existing children's picture book. Paint it the way the book's own illustrator would: it must sit next to the other pages with no visible change in the characters or in the finish.

The one attached image is a reference sheet: panels side by side, each with its number written above it. What each panel is for:
- Panel 1 is a finished page of this book. Match its finish: smooth, even colour with soft blended shading, clean thin outlines, almost no paper texture. Do not copy its scene.
- Panels 2 to <k> are the character sheets for <names, in order>. Copy each character's design from its sheet: face shape and features, eye shape and placement, head-to-body proportions, silhouette, clothing cut and details, colours and accessories. Do not restyle, simplify, beautify or exaggerate them. Take only their design from the sheets; take the finish from panel 1.
- Panel <k+1> is the setting, <place>. Use its <the details that matter>.
Do not draw the sheet itself, its numbers or its panel layout.
Character fidelity and finish fidelity matter equally. Where my words and the images differ, the images win.

Sizes: <relative sizes, each smaller character against a part of the bigger one's body, never only a ratio, e.g. Seagull is about as wide as Kathryn's hat; Cat's head reaches only the height of Dog's knee>.

The picture: portrait 3:4, full-bleed to every edge. <Who is where, doing what, with which expression, from the picture plan. With more than four characters or look-alikes: "Exactly <k> different characters: 1 <Name, own mark, where>; 2 <Name, own mark, where>; ...". For small counted things: "exactly <n> <buttons> in one straight row, evenly spaced, never touching, nothing covering them". The text-area rule: pages, every character and everything standing on the ground whole above the 68% line, the feet at about 58% of the picture height, and the bottom 32% only scene, painted with the same detail, colour and light as the ground around the characters, never a flat, pale or grey strip; covers are not drawn from this template's picture line: use the `dino-cover` skill's title-block line and back-cover rules.>

Keep out: other people or animals; text or writing of any kind; borders or frames; anyone hurt; teeth showing<; page-specific bans>.
```

Why these words (`gemini-lessons.md`, 2026-12-30): the 58% feet line is `{#below-line}` (39 failed tries; with a number of 62% or less 3 of
61 page tries broke the line, with no number 25 of 201), the body-part sizes `{#character-size}`, the numbered cast and the button row
`{#counted-props}`, the painted bottom `{#full-bleed}`. The 58% is only where to aim; the check stays at the 73% line.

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
