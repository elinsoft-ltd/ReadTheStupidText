# Ali Cogia and the Jar of Olives: art record

Store story (stem `ali-cogia`, id `1aa47428a14a45bb9ce7d1935639d874`, `"version": 1`, added 2026-12-17), ages **6-9** (owner, 2026-12-17, changed from 1-5: too early for children to understand that friends can betray them; the app has two bands, 1-5 and 6-9; up to 26 pages allowed).
Author "Traditional", credit "Retold traditional tale · free to share". `storyBy`: `"traditional"`, `retold: true` (a *Nights* tale with no
author, first printed by Antoine Galland in 1717 in volume 11 of his *Mille et une Nuits*). Retold from Galland's French and Andrew Lang's
English in *The Arabian Nights Entertainments* (1898); the source text, where it came from and why it is public domain everywhere are in
`docs/books/ali-cogia/original.md`.

**Status (2026-12-17): `transcribed`, second draft.** English text and the Farsi translation (`translations/fa.json`, with the
speaker-first line entries written by `speaker-first-lines`) are written for the owner to read; the other 13 languages wait for the owner's
approval of the English and Farsi. `titles.json` is written already (titles only), because `check --stage text` needs it for a store book.
**Pictures (2026-12-18): all 18 pages, the cover and the back cover are drawn** (character sheets, line-up and places are in `characters/`) and
**passed the independent review 2026-12-17/18**; the review's two redraws were pages 3 and 8, now passing. The cover is the owner's pick,
idea 4 (see the plan line below); the back cover is owner-approved.

**18 pages.**

## Following the tale (owner, 2026-12-17)

The book follows Lang's tale scene by scene and changes only what a rule forces ("dont change stories on your own unless it breaks my
rules"). Fire near characters is fine (owner, 2026-12-17), so the merchant's lamp is back. Left out because a rule forces it: the dream,
the pilgrimage to Mecca and the Mosque, the cadi and the oath, the title "Caliph" (he is "the King"), and the hanging and the children's
"hang him" (rule 1); "he must be dead" is "I bet he's never coming back". In place of the hanging, Bahram confesses and gives back every
coin, as he confesses in Lang. The full list, kept and restored: `docs/books/ali-cogia/original.md`, *What the Dino book changed*.

## Why everyone does what they do

- **Ali Cogia** is a merchant with no wife or child. He hides his thousand gold coins under the olives because nobody would look there, and
  leaves the jar with his friend because he trusts him. When the gold is gone he first wonders whether his old friend could really have
  taken it, then offers to let it be a loan; only when Bahram denies everything does he write to the King.
- **Bahram** is Ali Cogia's friend, also a merchant: not wicked, just greedy. Seven years pass, he thinks Ali Cogia is never coming back,
  finds the gold by chance, lies awake all night and swaps the olives. When the fresh olives give him away he says sorry and gives back
  every coin.
- **Shirin** is Bahram's wife, the honest one: she wanted olives but says no at once when they are Ali Cogia's.
- **The King** wants to be fair; as he often does, he walks the town at night in plain clothes with his vizier and his servant, hears the
  children's game through an open door, hides in a dark corner to watch, and has the clever boy brought to judge the real case.
- **Babak** is a clever boy who has heard the grown-ups talk about the jar (on page 11 everybody in Baghdad is talking about it). He plays
  the judge in the moonlit courtyard of his home and works it out: olives stay good three years at the most, so these cannot be seven
  years old.
- **Tara** is one of the children; with a smaller boy she plays the olive seller who knows how long olives stay good.
- The vizier, the servant, the boy who plays Ali Cogia, the smaller boy, the other children, the other merchants, the two olive merchants,
  Babak's mum and the camel never speak.

## Refrains and sound words

- `seven whole years` on pages 4, 5, 13 and 17, the same words each time (Farsi «هفت سالِ تموم» every time).
- `Clink, clink, clink!` on pages 2 (the coins go in) and 6 (the coins tumble out), the same both times (Farsi «جیلینگ، جیلینگ، جیلینگ!»).
- `the olive sellers` on pages 13 and 14 (Farsi «زیتون‌فروش»).
- Sound words: `Plip, plop, plip, plop!` (9, the olives tipped out; Farsi «تِلِپ، تُلُپ، تِلِپ، تُلُپ!»), `Crunch, crunch!` (17; «قِرچ، قِرچ!»),
  `Mmm` (5 and 13; «اوم»). In Farsi a sound word straight after a noun gets a comma before it.

## Speakers and animals

Speakers (`book.json` `characters`): Ali Cogia, Bahram, Shirin, King, Babak, Tara. All six are people, so all six are in `notAnimals`; none
needs an `animals` entry. The parser reads "The King ... said:" as King. Every tag names its speaker first in the sentence ("Babak pointed at
them and said:", "In his dark corner, the King smiled at his vizier and said:"), so the first name the parser finds is the speaker's. No
name is said twice in a row. Nobody who does not speak is in the cast.

## Voices (Slice 156; `book.json` `cast`)

Genders on purpose: Ali Cogia, Bahram, the King and Babak are male; Shirin and Tara are female. No two share a roster id.

- **Ali Cogia:** `knight` (a warm, steady grown man, the hero, as Ali Baba). Male, adult, person; warm, bright.
- **Bahram:** `troll` (gruff and a bit sly, a greedy friend who is never frightening). Male, adult, person; gruff, sly.
- **Shirin:** `mummy` (a warm, soft grown woman; she is the honest wife). Female, adult, person; warm, soft.
- **King:** `bear` ("Grandpa Bear", deep and kind; old, warm, booming): a kind old king. Male, old, person; warm, booming.
- **Babak:** `piglet` (a bright young boy's voice for the clever boy judge). Male, child, person; bright, bold.
- **Tara:** `bunny` (a bright, bouncy little girl). Female, child, person; bright, bouncy.

Not yet heard in any language: listen to the Farsi cast first.

## Names in the Farsi (glossary, `docs/books/fa-glossary.md`)

Every name is written with its vowel marks, the same on every page: Ali Cogia «خواجه عَلی» (Galland's "Cogia" is the Persian «خواجه»; in Farsi the title comes first, owner 2026-12-17),
Bahram «بَهرام», Shirin «شیرین», Babak «بابَک», Tara «تارا», the King «پادشاه»; Baghdad «بَغداد», Cairo «قاهِره», Egypt «مِصر», the Nile
«رودِ نیل», Damascus «دَمِشق», Mosul «موصِل», Persia «ایران», India «هِند». The jar is always «خُمره» («خُمره‌ی زیتون»), the inn
«کاروان‌سرا», the lamp «چراغ», the vizier «وزیر», the servant «خدمتکار». The children's game is «قاضی‌بازی» and the judge «قاضی» (the
everyday Farsi word; owner to confirm, the other choice is «داور»). The story opens with «یکی بود، یکی نبود». Farsi title (`titles.json`):
«خواجه عَلی و خُمره‌ی زیتون». Listen first to: «خواجه عَلی» (Khāje Ali, the و silent), «خُمره», «موصِل», «تِلِپ، تُلُپ» and «قِرچ».

## Style

Children's picture book illustration, soft watercolour and coloured pencil, warm gentle colours, simple rounded shapes, no text or letters
anywhere. Portrait 3:4.

## Characters

**Nothing religious and no scarf of any kind** (as Ali Baba, owner 2026-12-02 and 2026-12-06): no headscarf, veil, shawl, kerchief,
bandana or turban; no skullcap, prayer cap, kufi, kippah or any religious clothing or symbol; no mosque, dome with a crescent, minaret or
any place of worship in the town. Men wear tall brimless Persian felt hats; women and girls are bare-headed, with plaits or a bun and
ribbons; the boys are bare-headed. Everyone looks Persian, old Baghdad: original looks only, nothing from Disney's *Aladdin* (no genie, no
magic lamp, no flying carpet, no curly-toed slippers, no fez with a tassel).

- **Ali Cogia:** a kind man of about fifty, medium height, a **short grey-streaked black beard**, warm brown skin, smile lines. A **tall
  brimless rust-brown felt Persian hat**, a **long sky-blue coat with yellow embroidery** at the collar and cuffs, a **wide orange sash**,
  wide cream trousers, brown boots. His prop: **the jar**, a big round clay jar glazed **turquoise**, waist-high on him, with a round wooden
  lid. On page 8 his coat is dusty from travel. Tells apart from Bahram: grey-streaked beard, blue coat, rust hat.
- **Bahram:** the same height as Ali Cogia but **round and plump**, clean-shaven chin with a **big curly black moustache, ends twirled up**,
  no beard; a **short brimless dark-purple felt cap**, a **mustard-yellow coat** with a **green sash** over his round middle, brown
  trousers, brown slippers. His props: a **big iron key** (pages 3 and 8) and a **lumpy brown cloth sack** tied with string (pages 7 and 18).
  On pages 17-18 his cheeks are red.
- **Shirin:** Bahram's wife, a little shorter than him, slim, kind face; bare-headed, **black hair in a bun with a red ribbon**; a **rose-pink
  dress** with a **white apron** (page 5 only).
- **The King:** an old man, tall and gentle, a **long white beard**, a **small gold crown** with three rounded points (no symbols on it), a
  **deep red robe with gold trim**. Prop: a carved wooden throne with red cushions (pages 11, 16-18). On pages 12 and 15 he wears **plain
  clothes**: a **plain brown cloak over a grey coat and a plain brown felt cap**, no crown; his long white beard is how you know him.
- **The vizier** (pages 12, 15, never speaks): the King's helper, a tall thin man of about forty, a **neat pointed black beard**, a **tall
  brimless dark-green felt hat** and a **dark-green coat**; on the night walk a **plain grey cloak** over it. Tells apart from the merchants:
  thin, pointed beard, green.
- **The servant** (pages 12, 15, never speaks): a young, broad-shouldered man, clean-shaven, a **short brimless tan felt cap**, a **plain
  tan tunic** with a brown belt.
- **Babak:** a boy of about ten, the tallest of the children; bare-headed, **curly black hair**, bright eyes, a big grin; a **green tunic**
  with a brown belt, blue trousers, brown sandals. On pages 16-18 he wears his **best clothes**: an **embroidered emerald-green coat with
  gold buttons** over the tunic, curls combed. His prop on page 18: a **small red velvet purse** of gold coins, tied with a gold cord.
- **Tara:** a girl of about eight; bare-headed, **one thick black plait with a big orange bow**; a **lilac dress** to the shins, brown sandals.
- **The boy who plays Ali Cogia** (pages 12-14, never speaks): a boy of about nine, **short straight black hair**, a **yellow tunic** with a
  **blue sash**. On page 13 his hands are curved round an imaginary jar (nothing in them).
- **The smaller boy** (pages 12-14, never speaks): a round-faced boy of about six, **short spiky hair**, a **red tunic**.
- **The two other children** (pages 12-14, never speak): a girl with a **short black bob** in a **sky-yellow dress**, and a girl with **two
  short plaits with white ribbons** in a **mint-green dress**.
- **The other merchants** (page 10, never speak): three men in tall brimless felt hats: an old man with a white beard in grey, a
  round-cheeked man in a brown coat, a young man with a thin moustache in a teal coat.
- **The two olive merchants** (pages 16-17, never speak): an **old man with a short white beard**, tall brimless **olive-green felt hat**,
  **olive-green coat**; and a **bald middle-aged man with bushy grey eyebrows** and no beard, a **short brimless brown felt cap**, a **rust
  coat**. Each carries a small wooden tasting spoon.
- **Babak's mum** is in the text (page 16) but not drawn.
- **The camel:** sandy brown, gentle, a **red and gold blanket** on its back (pages 1 and 4).

## Places (the same in every picture)

- **The lane:** a sunny lane of old Baghdad, sand-coloured mud-brick houses with flat roofs and arched wooden doors, a palm tree, pigeons on
  the roofs. Bahram's shop has a **green door** and baskets of dates and figs outside. Pages 1, 8, 10 and the back cover.
- **Ali Cogia's room:** a cosy room with rugs on the floor and walls, a low table, a wide window. Page 2.
- **Bahram's shop, inside:** shelves of sacks, baskets and jars, a wooden counter, the turquoise jar in a back corner. Pages 3, 6 (night,
  lit by a **small clay oil lamp** with one steady little flame, set on the shelf beside the jar) and 7 (early morning light from the open
  door).
- **Bahram's home:** a small room with cushions on a rug and a low window, evening light. Page 5.
- **The inn room:** a plain whitewashed room upstairs in an old travellers' inn, a narrow wooden bed, Ali Cogia's travel bags, a big brass
  tray on the floor. Page 9.
- **The palace hall:** a bright hall with tiled walls in blue and white patterns (flowers and leaves only, no writing), tall arched windows,
  the King's carved wooden throne on a low step with red cushions. Pages 11, 16, 17, 18 and the cover.
- **The moonlit courtyard:** the walled courtyard of Babak's home at night, a full moon, mud-brick walls, a lemon tree, a low stone bench
  where Babak sits as judge, an **open wooden door** in the wall to the dark lane. Pages 12-15. Just outside that door, in the lane, a
  **dark corner** in shadow where the King hides (pages 12 and 15).

## Picture plan

Every page: **the bottom 32% is scene, every character whole above 68%** (the scene there is the lane's dusty ground, the rugs on the floor,
the shop's floorboards, the palace tiles or the courtyard's paving, never a plain empty strip). No text, letters, words, sound effects or
writing anywhere ("Clink", "Plip", "Crunch" are never drawn; the King's letter on page 11 is shown from the back, blank). No weapons.
Nobody wears a scarf, veil, shawl, bandana or turban. Every picture is new.

| Page | One action (who, count, where, when) | Picture |
| --- | --- | --- |
| Cover | **Owner's pick, idea 4 (2026-12-18):** the big turquoise jar with olives spilling out and one gold coin, tiny Ali Cogia (1) and Bahram (1) at its base, title only. (The earlier plan, the palace hall with Babak holding up an olive, was idea 5 and is not used.) | new |
| 1 | Morning, the lane: Ali Cogia (1) ties bundles of goods onto his camel's back, then stops, a finger on his chin, thinking. 1 character plus the camel | new |
| 2 | Morning, Ali Cogia's room: Ali Cogia (1) pours green olives from a basket into the turquoise jar, gold coins glinting under them at the bottom. 1 character | new |
| 3 | Day, inside Bahram's shop: Bahram (1) holds out a big iron key to Ali Cogia (1), who hugs the heavy turquoise jar in both arms. 2 characters | new |
| 4 | Day, sunny desert by the river Nile: Ali Cogia (1) rides his camel past the great pyramids, a small sailing boat on the river behind. 1 character plus the camel | new |
| 5 | Evening, Bahram's home: Bahram (1) and Shirin (1) sit on cushions talking; Bahram points towards the door with a sly grin; Shirin holds up her hand to say no. 2 characters | new |
| 6 | Night, inside Bahram's shop, a small clay oil lamp glowing on the shelf: Bahram (1) tips the turquoise jar over a plate; a few rotten olives and shining gold coins tumble onto it; his eyes go round. 1 character | new |
| 7 | Early morning, inside Bahram's shop: Bahram (1) pours fresh shiny green olives from a market basket into the turquoise jar; a lumpy brown sack sits tied at his feet. 1 character | new |
| 8 | Morning, the lane at Bahram's green door: Bahram (1), with a big smile, holds out the big iron key to Ali Cogia (1, dusty from travel). 2 characters | new |
| 9 | Day, the inn room: Ali Cogia (1) kneels by the brass tray heaped with tipped-out olives and peers into the empty turquoise jar, his mouth an O. 1 character | new |
| 10 | Day, the lane at Bahram's green door: Bahram (1) stands with his arms folded and chin up; Ali Cogia (1) holds out both open hands to him; the other merchants (3) gather round, shaking their heads. 5 characters | new |
| 11 | Day, the palace hall: the King (1) on his throne reads a letter carefully (its blank back to us); Ali Cogia (1) stands before him, hands together, waiting. 2 characters | new |
| 12 | Night, full moon, the lane by the courtyard's open door: in the dark corner, the King (1, plain clothes), the vizier (1, grey cloak) and the servant (1) peep through the open door; inside, in the moonlit courtyard, Babak (1) stands with one arm raised and Tara (1), the boy who plays Ali Cogia (1), the smaller boy (1) and the two other children (2) gather round him. 9 characters | new |
| 13 | Night, the moonlit courtyard, closer: Babak (1) sits on the stone bench like a judge and pretends to pop an olive into his mouth; the boy who plays Ali Cogia (1) kneels and pretends to set an imaginary jar at his feet (his hands curved round nothing); Tara (1), the smaller boy (1) and the two other children (2) watch, giggling. 6 characters (the King not shown) | new |
| 14 | Night, the moonlit courtyard: Tara (1) holds up three fingers, the smaller boy (1) beside her; Babak (1) points at them, triumphant; the boy who plays Ali Cogia (1) and the two other children (2) clap. 6 characters | new |
| 15 | Night, the dark corner in the lane, the open door glowing with moonlight beside them (no children seen): the King (1, plain clothes) smiles and leans to whisper to the vizier (1), who nods; the servant (1) stands behind. 3 characters | new |
| 16 | Morning, the palace hall: Babak (1, best clothes) sits on a red cushion beside the throne; the King (1) on the throne; Ali Cogia (1) carries in the turquoise jar; Bahram (1) and the two olive merchants (2) walk in behind him. 6 characters | new |
| 17 | Morning, the palace hall, closer: the King (1) tastes an olive from the open turquoise jar; the two olive merchants (2) taste too, with their wooden spoons; Babak (1) points at the jar; Ali Cogia (1) watches; Bahram (1), at the side, goes red as pomegranates. 6 characters | new |
| 18 | Morning, the palace hall: the King (1) puts a small red velvet purse into Babak's (1) hands; Ali Cogia (1) hugs the lumpy brown sack of his gold, smiling; Bahram (1) stands with his head bowed, sorry. 4 characters | new |
| Back cover | **Owner-approved (2026-12-18):** a calm Baghdad courtyard, no domes or towers, no text. | new |

Check (dino-storytelling section 4):

- [x] Every page's picture differs from its neighbours (place, action or who is there).
- [x] No page needs two pictures.
- [x] Every character, whole (feet, tails and held things included), and the action fit in the top 68% of a 3:4 portrait picture (the prompt asks for 32% free at the bottom; the picture check passes at 27%).
- [x] Each character's look is fixed in the line-up, not invented per page.

The last item is ticked for the plan: every look is fixed in the character lines above, and the illustrator draws one line-up from them
(Ali Cogia, Bahram, Shirin, the King in his robe and in plain clothes, the vizier in his coat and in his grey cloak, the servant, Babak in
his tunic and in his best clothes, Tara, the boy who plays Ali Cogia, the smaller boy, the two other children, the other merchants, the two
olive merchants, the camel, the turquoise jar) before any page.

Notes for the illustrator:

- **No scarves, turbans, veils or religious anything.** In this setting the picture models add them, and mosques and minarets, by default:
  every prompt says "nobody wears a headscarf, veil, turban, shawl, scarf or bandana; the men wear tall brimless Persian felt hats as described
  (the King a small gold crown, in plain clothes a plain brown felt cap); no skullcap, prayer cap or any religious clothing or symbol; no
  mosque, dome or minaret; the women and girls are bare-headed, with plaits or a bun". Check every picture for it.
- **The lamp (page 6)** is a small clay oil lamp with one steady little flame, standing on the shelf; fire near a character is fine (owner,
  2026-12-17). Nobody is burned; nothing else is on fire.
- Pages 12-15 share the moonlit courtyard and the dark corner outside its open door: 12 the King's party peeping in at the children; 13
  closer, the pretend olive and the imaginary jar, no King; 14 three fingers and clapping; 15 only the King, the vizier and the servant in
  the corner. The King hides to watch, as in the tale; he is a kind old man smiling, never scary. Pages 16-18 share the palace: 16 the
  arrival, 17 the tasting, 18 the purse.
- Page 18 is gentle: Bahram is ashamed, never scared; nobody grabs him; no guards.
- Counts: ask for "exactly N characters, each appearing once" with the table's count; the camel is counted apart ("plus the camel").

## Check results

| Picture | Try | Result |
| --- | --- | --- |
| sheet-ali-cogia-bahram | 1, 2 | fail: tall brimless hat drawn as a short tapered fez cone |
| sheet-ali-cogia-bahram | 3 | pass: straight-sided felt cup hat (wording "a straight-sided felt cup standing upside down, flat top as wide as its base, no brim, no taper, no tassel", never the word "fez") |
| sheet-king-vizier-servant | 1 | pass: straight-sided hats, King's crown, disguises right, nothing religious, no text |
| sheet-babak-tara-shirin | 1 | pass (Babak in best clothes is on sheet-children) |
| sheet-children | 1 | pass: Babak in best clothes, bare-headed, no text |
| lineup | ChatGPT whole row | fail: figures cut by both edges, characters missing, tapered hats; a 6-adult row also drew the wrong cast |
| lineup | composed | pass: the 12 figures cut from the accepted sheets and set side by side at true relative heights (Ali Cogia 100) |
| place-lane | 1 | pass: green shop door with date and fig baskets, no people, no text, nothing religious; three small pigeons on roofs |
| place-shop | 1 | pass: turquoise jar in back corner, small lit clay lamp on a shelf, no people, no text |
| place-palace | 1 | pass: blue-and-white tiles with flowers and leaves only, carved throne with red cushions, no people, no text, nothing religious |
| place-courtyard | 1 | pass: full moon, lemon tree, stone bench, open wooden door onto the dark lane, no people, no text |
| pages 1, 2, 4, 5, 6, 7, 9, 10, 11, 12, 13, 14, 15, 17, 18 | final | passed the independent review 2026-12-18 |
| page 3 | redrawn | the review's first redraw; now passes the independent review 2026-12-18 |
| page 8 | redrawn | the review's second redraw; now passes the independent review 2026-12-18 |
| cover | idea 4 | owner's pick; passed the independent review 2026-12-18 |
| back cover | final | owner-approved; passed the independent review 2026-12-18 |

Reviewer's non-blocking note: on page 1 the baskets by Bahram's green door hold red round fruit, where pages 8 and 10 show dates and figs.
Not redrawn; left as is unless the owner asks.

## Sheets and places drawn in ChatGPT (setup, 2026-12-17)

In `characters/`: `sheet-ali-cogia-bahram.jpg`, `sheet-king-vizier-servant.jpg`, `sheet-babak-tara-shirin.jpg`, `sheet-children.jpg`, `lineup.jpg`
(composed from the sheets at true relative heights), `place-lane.jpg` (pages 1, 8, 10, back cover), `place-shop.jpg` (3, 6, 7),
`place-palace.jpg` (11, 16, 17, 18, cover), `place-courtyard.jpg` (12-15). Panel 1 of every reference sheet was the Ali Baba book's
`place-street.jpg` as a style page (no accepted Ali Cogia page existed yet).
