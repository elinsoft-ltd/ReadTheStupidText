# The Fisherman and the Jinni: art record

Store story (stem `fisherman-and-jinni`, id `1c186e2a1c7b4a75ababca528035d5fd`, `"version": 1`, added 2026-12-17), ages **6-9**
(owner, 2026-12-17; the app has two bands, 1-5 and 6-9). Author "Traditional", credit "Retold traditional tale · free to share". `storyBy`: `"traditional"`, `retold: true` (an
anonymous tale of *One Thousand and One Nights*; nobody wrote it). Retold from Burton's English, *The Book of the Thousand Nights and a Night*,
Vol. 1 (1885); the source text, where it came from and why it is public domain everywhere are in `docs/books/fisherman-and-jinni/original.md`.

**Status (2026-12-18): pictures drawn and reviewed.** English text and the Farsi translation (`translations/fa.json`, with the speaker-first line entries
written by `speaker-first-lines`) are written for the owner to read; the other 13 languages and `titles.json` wait for the owner's approval of
the English and Farsi. **All 18 pages, the front cover and the back cover are drawn and passed the independent review on 2026-12-18.** Owner rules applied: no jar in any picture after the Jinni is out of it (owner, 2026-12-18; page 13, the kick, still shows the jar and its lid in flight by design); the Jinni has a happy face from page 14 on.

**18 pages**, about 30-60 words each (a book for 6-9, which may run up to 26 pages).

## Gentle story (rule 1, Decision 130) and nothing religious

**Owner order (2026-12-17): the story follows Burton except where a rule forces a change** (rule 1: nobody hurt, killed, cooked, burned or
drowned, no threats of it; nothing religious; 18 pages of at most 60 words). Fire near a character is allowed. Every change and the rule
behind it is in `docs/books/fisherman-and-jinni/original.md`, *What the Dino book changed*. In short: the jinni's death threats are cut
(rule 1), so he only grumbles and refuses any reward; Solomon, his seal, prayers and oaths are cut
(nothing religious), so the jinni only says he was shut in the jar and thrown into the sea long ago; the dead donkey in the first cast is a
boot (rule 1, a dead animal); the fish are not fried (rule 1, the fish are characters, and in Burton they speak in the pan) and swim in the
Sultan's pond instead; the tales inside the tale do not fit 18 pages. Everything else is Burton's: the four casts a day, the pitcher of mud,
the broken pots and glass, the diving for the stuck net, the cucumber-shaped brass jar worth ten gold pieces, the knife on the lead lid, the
jinni's head in the clouds, his promises of riches and three wishes, "it wouldn't hold your hand or your foot", "not until I see you inside
with my own eyes", the fisherman's "back into the sea you go", the jinni's "I was only joking" and his promise to help, the kick, the laugh,
"follow me", the lake of four-coloured fish the same day, "once a day", the ground opening, the clay bowl carried on his head, and four
hundred gold coins. **Nothing religious:** no Solomon, seal ring, holy name, prayer or oath, no clergy, no domes or minarets, no crescent
moon.

## Why everyone does what they do

- **The Fisherman** is poor, old, patient and clever. He throws his net four times a day and no more (Burton). The jinni promised riches to
  whoever freed him, but now gives him nothing, not even a thank-you, so the fisherman tricks him back into the jar (Burton's trick; in
  Burton the reason is the death threat, cut by rule 1) and only lets him out once he says thank you and promises to help.
- **The Jinni** is very grumpy after 1,800 years shut in a jar: he promised riches, then three wishes, and nobody came, so now he will give
  nothing (Burton, without the threat). He climbs back in to prove he fitted, begs, says thank you, promises no more grumbling and to help, laughs, and
  pays the fisherman back with the secret lake.
- **The Sultan** has never seen such fish; he is delighted, keeps them alive in his pond and pays well.
- **The Fisherman's wife and three children** appear on pages 1 and 18 and never speak.

## Refrains and sound words

- The net refrain, word for word on pages 2, 3, 4 and 15: `Swish! In went the net. Heave-ho, heave-ho! Out it came.` Page 5 keeps the first
  three pieces, then the net is stuck and he dives for it (Burton); page 15 adds `with four fish inside`.
- `"Oh, barnacles! Still no fish!" said the Fisherman.` on pages 2, 3 and 4 (three steps, the fourth cast different).
- `four times a day, and no more` (page 1) echoes in the last line, `once a day, and no more` (page 18). Page 4 ends `He had one last
  throw left for the day.` The lake cast (page 15) is the same day, as in Burton.
- Sound words: `Pop!` (6, 11, 13), `Whoosh!` (6, 10, 13), `Plop!` (13), `Uh-oh` (13), `Swish, swish` (18), `Hmph!` (7, 8).
  Farsi uses its own: «شششش!» (the net's swish) and «شالاپ‌شالاپ» (the wading; never «شَلَپ»), «هِی بکش، هِی بکش!», «پُق!», «ووووش!», «تُلُپ!», «شششش... شششش» (the waves' swish, owner 2026-12-17); Hmph is «اَه!» on
  page 7 and «پِه!» on page 8.

## Speakers and animals

Speakers (`book.json` `characters`): Fisherman, Jinni, Sultan. The parser reads "said the Fisherman" as Fisherman (as `ali-baba`'s "said the
Captain"); `dump-sentences` (2026-12-17) gives every quote to the right one. All three are people or a person-like being, so all three are in
`notAnimals` (the name "Fisherman" holds the word "fish", so it must not be cast as an animal); none needs an `animals` entry. The wife, the
children and the four fish never speak and are not in the cast.

## Voices (Slice 156; `book.json` `cast`)

All three are male; no two share an id.

- **Fisherman:** `bear` ("Grandpa Bear", deep, old and kind), for the patient old fisherman. Male, old, person; warm, sly (he plays the trick).
- **Jinni:** `giant` (big, deep and loud), for the huge, grumbling, boastful jinni who is never frightening. Male, old (1,800 years), being
  `Giant` (the nearest `CharacterBeing`: huge and magical, not a person); gruff, booming.
- **Sultan:** `knight` (a bright, steady grown man), for the cheerful Sultan with one line. Male, adult, person; bright, bold.

Not yet heard in any language: listen to the Farsi cast first.

## Names in the Farsi (glossary, `docs/books/fa-glossary.md`)

The Fisherman is «ماهیگیر», the Jinni «غول» (never «جن» or «عفریت»: «جن» is a scary spirit of belief, «عفریت» is Arabic and bookish; Farsi
children know a genie as «غول»), the Sultan «سُلطان» (marked). The brass jar is always «کوزه‌ی مسی» («کوزه»), the clay pot of mud always «تُنگ»
(«تُنگ» marked, or it reads tang; «گِل» marked, or it reads gol, a flower), the bowl the fish ride in «کاسه‌ی گِلی», the broken pots «سفالِ
شکسته» (never «کوزه», which is the jinni's jar). The lead lid is «درِ سُربی» (marked), the lake «دریاچه‌ی پنهان» (never «قایمکی», owner 2026-12-17). The trick is «کَلَک» (glossary). The
story opens with «یکی بود، یکی نبود». Suggested Farsi title for `titles.json` (written after `text-approved`): «ماهیگیر و غول». Listen first
to: «تُنگ», «گِلی», «غول», «پِه» and «تُلُپ».

## Style

Children's picture book illustration, soft watercolour and coloured pencil, warm gentle colours, simple rounded shapes, no text or letters
anywhere. Portrait 3:4.

## Characters

**Nothing religious and nothing from a film.** No turban, skullcap, veil, headscarf or any religious clothing or symbol on anyone; no
crescent moon, dome, minaret or star symbol anywhere. Original looks only, nothing from Disney's *Aladdin* or any genie film: the Jinni is
**not blue, not bald, has no topknot or ponytail, no gold wristbands, no smoky tail when he stands** (he has two legs and big bare feet), and
there is no lamp, flying carpet or curly-toed slipper.

- **Fisherman:** a thin, weathered man of about fifty (old to the children, not a grandfather), the smallest grown-up; warm sun-browned skin, a
  kind smile with laugh lines, a **short salt-and-pepper beard** and short salt-and-pepper hair. A **wide-brimmed woven straw sun hat**, a **faded sky-blue knee-length tunic with two patches** (a yellow one on the left
  shoulder, a brown one on the right knee of the tunic), a **plain rope belt**, white trousers **rolled up to the knees**, **barefoot**. Prop:
  his **brown rope fishing net** (a round cast net with little round grey weights on its edge). A small **knife**
  (wooden handle) on page 6. On page 17 a **clay bowl** (terracotta, wide and shallow) carried on his head.
- **Jinni:** enormous: about **five times the Fisherman's height**, "his head touched the clouds", "legs as long as ship masts" (on every
  page he and the Fisherman both stay whole, so the Fisherman is drawn small at his feet; low wisps of cloud round the Jinni's head on page
  7). **Smooth lavender-purple skin**, **big bushy white eyebrows**, a **long curly white beard** to his chest, **wild curly white hair** (not
  bald), **a very big long nose** ("as big as a trumpet", funny, not scary), **no teeth showing**, a grumpy frown until page 13 (then a big
  laugh).
  Bare-chested under a **short open mustard-yellow sleeveless vest**, a **wide orange sash**, **baggy teal-green trousers** gathered at the
  ankles, **big bare feet**. No hat, no jewellery, no wristbands. When he comes out of or goes into the jar, he is **lavender-purple smoke**
  (the same colour as his skin) joined to the jar's mouth.
- **Sultan:** a plump, cheerful man of about forty-five, a head taller than the Fisherman; a round face, a **curly black moustache** and no
  beard, a **small gold crown with three points and red stones**, a **long deep-red robe with gold trim** and a gold sash, plain red slippers.
  Prop: a **brown leather bag of gold coins** tied with string (four hundred coins).
- **The brass jar:** yellow brass, **shaped like a big cucumber** (long, rounded, about as long as the Fisherman's arm), a **dull grey lead
  lid** (plain, no seal, no marks or letters).
- **The Fisherman's wife** (pages 1 and 18, never speaks): a kind woman of about forty-five, **bare-headed**, black hair in a **bun tied
  with a yellow ribbon**, a **green dress** and a **white apron**.
- **The three children** (pages 1 and 18, never speak): a **girl of about twelve** with two black plaits and a red dress; a **boy of about nine**
  with short curly black hair and an orange tunic; a **little girl of about six** with one small pigtail and a yellow dress. All barefoot on
  page 1; on page 18 each wears **new brown shoes**.
- **The four fish** (pages 15-17): about the size of a hand, **one white, one red, one blue, one yellow**, with round eyes and flowing fins;
  always alive and swimming.

## Places (the same in every picture)

- **The beach:** a sandy cove with calm turquoise sea and a few round rocks; on a low dune the **little whitewashed mud-brick hut with a flat
  roof and a blue wooden door** and **two palm trees** beside it; **no boat** (in Burton he fishes from the shore and wades in). Pages 1-13 (2-13 at the water's edge, the hut small in the back), 18, back cover.
- **The wild land:** a wide, empty, wild plain of dry grass and rocks; behind, small, a town of **flat-roofed whitewashed houses** (no domes,
  no towers). Page 14.
- **The secret lake:** a round, very still, bright blue lake ringed by **four tall rocky mountains**, reeds at the edge, smooth stones on a
  pebbly shore. Pages 14 (ahead), 15 and 16.
- **The palace garden:** a sunny garden courtyard with a **round turquoise-tiled pond** and a small low fountain in its middle, rose bushes
  and orange trees, the palace's pale wall with **pointed arched windows** behind (no domes, no towers, no writing or patterns with letters).
  Page 17.

## Picture plan

Every page: **the bottom 32% is scene, every character whole above 68%** (sand, shallow water, the path, the pebbly lake shore or the garden
paving, never a plain empty strip). No text, letters, words, sound effects or writing anywhere ("Swish", "Pop", "Whoosh", "Thump", "Plop" are
never drawn). Fire near a character is allowed (owner, 2026-12-17); none is planned. Nobody wears a turban, veil or headscarf. Every
picture is new.

| Page | One action (who, count, where, when) | Picture |
| --- | --- | --- |
| Cover | Owner's pick (2026-12-18): the old idea 4 redrawn. One Fisherman at the left; the Jinni only as the smoke face rising from a small golden jar with its lid off; the title only, no author line | new |
| 1 | Early morning, the beach: the Fisherman (1) walks down from the hut towards the sea, his net over his shoulder; at the blue door his wife (1) and three children (3) wave. 5 characters | new |
| 2 | Morning, the water's edge: the Fisherman (1), shin-deep in the sea, holds up his net with one soggy old boot dangling seaweed in it, a fed-up face. 1 character | new |
| 3 | Morning, the water's edge: the Fisherman (1) kneels on the wet sand by his net and frowns into a big clay pot full to the top with sand and mud; the soggy old boot lies on the sand behind him. 1 character | new |
| 4 | Morning, on the sand: the Fisherman (1) sits and carefully picks broken pots and bits of broken glass out of his net, shaking his head. 1 character | new |
| 5 | Late morning, the shallows: the Fisherman (1), dripping wet from his dive, stands knee-deep and holds up the cucumber-shaped yellow brass jar with its grey lead lid, beaming; the wet net over his arm. 1 character | new |
| 6 | Late morning, on the sand: the Fisherman (1) leans back, his knife in one hand and the grey lead lid in the other, as lavender-purple smoke pours out of the brass jar and curls up into the sky, into the Jinni's (1) grumpy head, shoulders and arms (from the waist down he is still smoke joined to the jar). 2 characters | new |
| 7 | Late morning, the beach: the Jinni (1), whole and enormous, low wisps of cloud round his head, the Fisherman tiny beside his feet, frowns and points one great big finger down at the brass jar on the sand (his eyes bright, like two lamps); the Fisherman (1) holds his straw hat on and looks up. The lid lies on the sand beside the jar. 2 characters | new |
| 8 | Late morning, the beach: the Jinni (1) stands with his arms folded and his nose in the air; the Fisherman (1) smiles up at him, one hand held open. Jar and lid on the sand. 2 characters | new |
| 9 | Late morning, the beach: the Fisherman (1) points at the little brass jar on the sand and looks up at the Jinni (1) with a sly smile; the Jinni, hands on hips, glares down at the jar in disbelief. The Fisherman holds the lid behind his back. 2 characters | new |
| 10 | Late morning, the beach: the Jinni (1), proud, turns into lavender smoke from the waist down and swirls into the mouth of the brass jar; his head and arms are still there; the Fisherman (1) waits with the lid ready. 2 characters | new |
| 11 | Late morning, the water's edge: the Fisherman (1) holds the lidded brass jar up over the waves with both hands, as if about to throw it, a stern face; the jar wobbles; one tiny wisp of lavender smoke at the rim. The Jinni is not seen. 1 character | new |
| 12 | Late morning, the beach: the Fisherman (1) sits on the sand beside the quiet brass jar, one ear pressed to it, listening, eyebrows raised. 1 character | new |
| 13 | Noon, the beach: the Jinni (1), whole again and laughing, kicks the empty brass jar high out over the sea with one bare foot; the Fisherman (1), lid in hand, says "uh-oh" with a worried face. 2 characters | new |
| 14 | Early afternoon, the wild land: the Jinni (1) strides ahead, pointing on; the Fisherman (1) hurries behind with his net over his shoulder; the small town far behind them, and just ahead the bright blue lake ringed by four rocky mountains. 2 characters | new |
| 15 | Afternoon, the secret lake: the Jinni (1) stands waist-deep in the middle of the lake; on the pebbly shore the Fisherman (1) pulls in his net with four fish in it, one white, one red, one blue, one yellow. 2 characters | new |
| 16 | Afternoon, the lake shore: a wide crack has opened in the pebbly ground beside the Jinni (1), who stands whole on its edge, one big foot lifted to step in, smiling and waving; the Fisherman (1) stares, holding his net with the four fish. 2 characters | new |
| 17 | Late afternoon, the palace garden: the Sultan (1), eyes wide with delight, bends over the clay bowl that the Fisherman (1) has just lifted down from his head, the four fish swimming in it; the Sultan holds out the bag of gold coins; the tiled pond behind. 2 characters | new |
| 18 | Evening, outside the hut: the Fisherman (1), his wife (1) and the three children (3, new brown shoes) sit on a mat on the sand round a low cloth with bread, rice and figs; stars and a round moon above the sea. 5 characters | new |
| Back cover | Bedtime (`dino-cover`): night at the hut; the whitewashed hut wall with its blue door fills the middle third (calm, for the credits), sand to the bottom edge, a few stars and a round full moon (never a crescent) above the roof only. Owner-approved 2026-12-18: the Fisherman (1), small in the bottom-left corner, mends his net at the hut wall with palm trees beside; no jar, no Jinni, no text. 1 character | new |

### Picture-plan checklist (`dino-storytelling` section 4)

- [x] Every page's picture differs from its neighbours (place, action or who is there).
- [x] No page needs two pictures.
- [x] Every character, whole (feet, tails and held things included), and the action fit in the top 68% of a 3:4 portrait picture (the prompt asks for 32% free at the bottom; the picture check passes at 27%).
- [x] Each character's look is fixed in the line-up, not invented per page.

Notes for the checklist: pages 2-5 are all one man with a net at the sea, so each differs by what is in the net (boot, pot of mud,
broken pots and glass, the brass jar) and by his pose (standing in the sea, kneeling, sitting, dripping from his dive). Pages 7-9 are the
same two on the beach: the Jinni pointing down at the jar, the Jinni with arms folded, the Fisherman pointing at the jar. The Jinni is drawn at about five times the Fisherman's height, the
Fisherman small, so both fit whole above the 68% line; on pages 6 and 10 he is part smoke, which is the story, not a cut-off body; on page 16
he stands whole on the edge of the opened ground.

## Check results

Sheets and places drawn (setup, 2026-12-17, ChatGPT, account name unreadable; files in `characters/`):

- `sheet-fisherman.jpg` (pages 1-18): pass. The net reads as a hanging net, not a round cast net (minor).
- `sheet-jinni.jpg` (pages 3-13, 15-18): pass. Skin reads lilac-pink rather than strong lavender-purple (judgement call).
- `sheet-sultan.jpg` (pages 17-18): pass.
- `sheet-family.jpg` (wife, girl, boy, little girl; pages 1-2, 18): pass. No headscarf.
- `lineup.jpg`: pass. True relative size (Jinni 5 times the Fisherman), so the cast is small beside him. The jar is a tall vase shape, not cucumber-long (minor).
- `place-beach.jpg` (pages 1-13, 18, back cover): pass. Flat-roofed hut, blue door, two palms, no boat.
- `place-lake.jpg` (pages 14-16): pass. Four mountains, reeds, pebbly shore, no buildings.
- Not sheeted: the wild land (page 14) and the palace garden (page 17) are single-page places; the brass jar and the four fish are described in the page prompts.

Page pictures (ChatGPT, group g1, 2026-12-18): pages 1-18 all passed on the small copy and line-70 overlay; each has a Real-ESRGAN x4plus high-res copy with a clear halo glance (picture log: `docs/books/fisherman-and-jinni/picture-log.jsonl` holds every try).
- Failed or lost tries: p4 first try send UNCONFIRMED (not resent); p6 generic refusal, then a try with feet/jar below the line (check-fail), passed on retry; p10 and p14 not drawn in 150 s (new chat each); p13 same-chat send UNCONFIRMED (new chat); p15 six tries (UNCONFIRMED, timed out, attach error, not ready, then try 5 check-fail with the Fisherman's feet at about 80%, try 6 passed); p17 two `LIMIT usage check` stops on a stale usage reading (nothing sent), passed on the next try.
- Redo round (2026-12-18): the independent reviewer failed pages 5, 6, 7, 8, 9, 10, 13, 14, 16 (Jinni too small, jar and lid not the line-up's, harsher Fisherman face). Each was redrawn with the line-up, sheet and place sheet as references and a size sentence in the prompt; old pictures kept as `<n>-v1.jpg`; all passed on the small copy and line-70 overlay, each with a new high-res copy. Jinni scales reached (Fisherman = 1): p7 about 3.5, p8 about 2.8, p9 about 2.6, p13 about 3.4 (leg raised), p14 and p16 about 2.5; half-smoke Jinni upper body p6 about 2, p10 about 1.8. ChatGPT could not give a clear 5x with the whole Jinni above the red line (it enlarges the Fisherman instead), so the 5x of the plan is not reached; the coordinator decides. Page 15 (about 2.5) was not redrawn and matches the redrawn scale.

Covers (2026-12-18): front cover and back cover drawn and reviewed as in the plan table; `cover.jpg`, `cover-thumb.jpg`, `back-cover.jpg` and the `high-res/` copies are in the book folder.

**KNOWN open item for the owner's final review (2026-12-18): the Jinni's size.** The plan is a Jinni about 5 times the Fisherman's height on pages 5-10 and 13-16. ChatGPT could not draw 5x with the whole figure above the 73% line (it enlarges the Fisherman instead), so the Jinni is drawn about 1.7 to 3.5 times the Fisherman's height. Final measures: p6 about 1.6, p7 about 3.5, p8 about 2.9, p9 about 2.6, p10 about 1.8, p13 about 3.4, p14 about 2.7, p15 about 1.7-2.5, p16 about 2.7 (these supersede the earlier figures above). The owner decides whether to accept this or relax the line for those pages. Page 13 (the kick) still shows the jar and the lid in flight, by design.
