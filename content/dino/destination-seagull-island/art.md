# Destination Seagull Island: art record

Store story (stem `destination-seagull-island`, version 1, added 2026-12-15), ages 3-5, author Ashkan Sirous, credit "A picture book
from Dino: Kids Books & Stories" (the owner's own book: not free to share, no `retold`). `storyBy`: Ashkan Sirous (the owner's own story,
written with the owner in chat on 2026-12-15; `docs/books/destination-seagull-island/original.md`). Paid, like the other Seagull books.

**Series: Captain Kathryn and Seagull**, book 4, after *X Marks the Treasure*, *Love from Seagull Island* and *Happy Birthday Seagull*.
The cast lines below are copied from `love-from-seagull-island/art.md` so the cast looks the same across the series.

**Why this book (owner, 2026-12-15):** a second-generation child (Seagull) visits her parents' home island, meets her relatives, gets
the love she deserves and comes home again. It covers a long flight (boredom, games, books, drawing), shyness with many new relatives
(normal, and they love her no matter what), and sadness at leaving (their own home, ship and friends; they will come back, the
relatives will visit, and they keep in touch by video call).

**Status (2026-12-15): `illustrating` (all 14 translations written; characters accepted by the owner, see below; pages next).** The English is the owner's approved text, word for word (owner, 2026-12-15: "good.
approved"); the writer changed only the format. Farsi only (`translations/fa.json`); the other 13 languages wait for `text-approved`.
No pictures, sheets or audio exist: every page and both covers need a new picture.

**18 pages** (the owner's maximum). Pages 4, 11, 12 and 18 are over the skill's ~60-word guide (57, 73, 80, 68 words): the owner's
approved text, kept as it is.

## Text approved by the owner

- **English text, all 18 pages (2026-12-15):** the owner, in chat: "good. approved". Change a word only if the owner names a page.

## Gentle story (rule 1, Decision 130)

- **The flight:** a big, friendly aeroplane; take-off ("Whoosh! up, up, up!") and landing ("bump, bump!") are happy moments, nobody is
  scared. No pilot or crew drawn; the other passengers are friendly animals (owner, 2026-12-15).
- **Shyness (pages 8-10):** Seagull hides behind Kathryn's leg and then in Grandma's arms; nobody pushes her. Grandma: "It's okay to feel
  shy ... Take all the time you need." The cousin's gentle ball roll brings her out.
- **Bee game (page 11):** the callback to *Love from Seagull Island*: a tickly pretend sting "as soft as a feather"; Grampy's "Help,
  help!" is giggled, and Granny's rescue is a cuddle. No fire, firefighter or hose this time.
- **Kissing game (page 12):** Grandpa's kisses on the cheek, beak and wingtip; Seagull laughs and runs to Grandma's wing. Playful only.
- **The party (page 14):** the stew is "warm", served on the table; no stove, oven, flame, steam or cooking in any picture. The fish is a
  cooked dish on a platter (no live fish, nothing being caught).
- **Leaving (pages 15-18):** "Seagull's eyes filled with tears" is the owner's text: draw big shiny eyes with at most one small tear and a
  soft, wistful face; never sobbing, an open crying mouth or distress. Comfort comes at once (Polly's cuddle, the friends at home, the
  big goodbye hug, the promise to come back, video calls), and the book ends on Seagull smiling.
- Nothing religious anywhere (no headwear of any faith, clergy, place of worship, prayer or symbol). Pancake Polly's polka-dot kerchief
  is tied on top of her head as on her sheet; Auntie Seagull wears a yellow headband, never a head covering.
- No weapons, skulls, cannons or baddies (book 1's pirate rules still hold).

## Why everyone does what they do

Seagull Island is far, far away and the ship would take forever, so they fly (page 3; *Love from Seagull Island* already said the island
is much too far for wings). Seagull is bored on the long flight, so Polly's bag of crayons, a storybook and a matching game fills it
(page 6). Seagull is shy because she has seen her relatives only on video calls, never so many at once (page 8); she knows Grandma, so she
asks to hide in her arms (page 9). Grampy's bee game is the one they played on the ship (page 11, *Love from Seagull Island*). They go
home because they have their own home, ship and friends, who miss Seagull (page 16; the friends of *Happy Birthday Seagull*). The ending
pays back page 6 (Seagull drew Seagull Island on the way there; on the way home she will draw them all) and *Love from Seagull Island*'s
video calls.

## Refrains and sound words

- "lots and lots" (pages 4 and 7); "on and on and on" (page 5); "round and round" (pages 11 and 14); "Again! Again!" (page 13);
  "a great big hug" (page 17, as in the earlier books); "the whole wide world" (page 14, the series' phrase).
- Seagull's "Squawk! Squawk!" (page 3) as in every book of the series.
- Sound words: Whoosh, bump, bump, Bzzz, bzzz, bzzz, Mwah! No ALL-CAPS.

## Speakers and animals

Speakers (each tag a bare capitalised name, spelled the same everywhere): Kathryn, Seagull, Pancake Polly, Grandma Seagull, Grandpa
Seagull, Granny Seagull, Grampy Seagull, Cousin Seagull. Inside quotes and narration the short forms (Grandma, Grandpa, Granny, Grampy)
are used; every tag uses the full name. `dump-sentences --lang en` gives every quote to the right speaker (checked 2026-12-15).

Tags that are not "X said:" (the builder's English speech verbs include "whispered" and "giggled", `EnglishRules.cs`):

- page 8 `Seagull whispered:` and page 11 `Grampy Seagull giggled:` cast Seagull and Grampy Seagull as written (*Love from Seagull
  Island* uses `Grampy Seagull giggled:` the same way).
- page 7 `Everybody said:` ("Welcome, Seagull!"): "Everybody" is an indefinite pronoun to the builder, so the line is narration and the
  narrator reads it, as *Happy Birthday Seagull*'s "everybody sang" and *Love from Seagull Island*'s "they said together". No cast entry
  (there is no chorus voice in the app). For the premade audio it can be re-voiced as one character with an `as` line in
  `audio-cast.json` (to settle at the voice pick; suggested: leave it with the narrator).
- `Cousin Seagull said:` (pages 10 and 13) is one speaker: the same little cousin on both pages (see Characters).

Uncle Seagull, Auntie Seagull, the other three cousins, Muffin the Puffin, Bobby Breadcrumbs, Izzy and Billy never speak: no cast entry,
not in `characters`. Muffin, Bobby Breadcrumbs, Izzy and Billy are only named (page 16), never drawn.

Animals (Slice 152, Decision 157): the six speaking gulls (Seagull, Granny, Grampy, Grandma, Grandpa and Cousin Seagull) are in
`notAnimals`, cast like people with no bird sound after their lines, as in *Love from Seagull Island*. Kathryn and Pancake Polly are
people (`being: Pirate`). The five other gulls carry `being: Person` (`AuthoredVoiceTests` needs a kind for a no-animal character except
the names on its kindless list, where "Seagull" is); it steers only the voice fallback, never the pictures.

## Voices (Slice 156; `book.json` `cast`)

Kept exactly from the series: Seagull `duckling2` (Female, Child, Bright + Bouncy; `Child`, as in *Love from Seagull Island* and *Happy
Birthday Seagull*), Kathryn `princess`, Pancake Polly `bee`, Granny Seagull `hen`, Grampy Seagull `bear`. New:

- **Grandma Seagull = `mummy`** (Kind Mummy, af_sarah, "warm and kind"): the kindest grown-up woman's voice left; Female, Old, Warm + Soft.
  Its base voice differs from Granny's (af_aoede), Seagull's (af_kore) and Polly's, who share pages 9-12 with her. (`granny` is a
  narrator voice and cannot be a speaker.)
- **Grandpa Seagull = `giant`** (Friendly Giant, am_santa, "big, deep and slow"): an older, jolly man's voice for the kissing game, not
  Grampy's bm_daniel; Male, Old, Warm + Booming.
- **Cousin Seagull = `puppy`** (Playful Puppy, am_liam, "bouncy and bright"): a little boy; Male, Child, Bouncy + Bright. Not
  `puppy2` or `piglet`, which Billy and Bobby Breadcrumbs have in *Happy Birthday Seagull*.

No two characters share a roster id; no default voice. Premade audio (Gemini TTS), from the series' picks: narrator Hali, Seagull Cleo,
Kathryn Kore, Pancake Polly Sulafat, Granny Seagull Gacrux, Grampy Seagull Sadaltager, and the two picked in *Love from Seagull Island*
"for a later book": Grandma = Vindemiatrix, Grandpa = Orus. Cousin Seagull and the "Welcome, Seagull!" reader were picked
(see Decisions below). `audio-cast.json` written 2026-12-15.

### Decisions (owner, 2026-12-15)

Voice picks: Grandma Seagull Vindemiatrix, Grandpa Seagull Orus, Cousin Seagull Laomedeia, and "Welcome, Seagull!" read by Hali told to sound like a whole happy crowd (a `lines` entry in `audio-cast.json`).

## Names in the Farsi (2026-12-15; glossary `docs/books/fa-glossary.md`)

Seagull «مُرغ دریایی» (marked in this book; the earlier series books write it unmarked), Kathryn «کاتْرین», Pancake Polly «پُولی
پَنکِیکی», Granny / Grampy Seagull «مامان‌بزرگ / بابابزرگ مُرغ دریایی» (short «مامان‌بزرگ»، «بابابزرگ»), Grandma / Grandpa Seagull
«مادرجون / آقاجون مُرغ دریایی» (short «مادرجون»، «آقاجون»; *Love from Seagull Island*'s second pair), Seagull Island «جزیره‌ی مُرغای
دریایی», Uncle Seagull «عمو مُرغ دریایی», Auntie Seagull «خاله مُرغ دریایی», Cousin Seagull «پسرعمو کوچولو», Muffin the Puffin «مافین
پافین کوچولو», Bobby Breadcrumbs «بابی خُرده‌نون», Izzy «ایزی», Billy «بیلی». Title: «سفر به جزیره‌ی مُرغای دریایی».

## Style

Children's picture book illustration, soft watercolour and coloured pencil, warm gentle colours, simple rounded shapes, no text or letters
anywhere. Portrait 3:4.

## Characters

From `love-from-seagull-island/art.md`, word for word, except Pancake Polly's head wear, written as her sheet shows it:

- **Captain Kathryn:** a grown-up woman, the pirate captain and the biggest character: tall, big and round, cheerful, with
  round rosy cheeks, freckles and a wide smile. Long curly copper-red hair in one thick plait over her shoulder. A **big black
  tricorn pirate hat with a gold edge**, wide and flat enough on top for Seagull to sit on (no skull, crossbones or feather).
  A long red coat with big gold buttons, a white shirt, a wide sky-blue sash, dark-blue trousers, black boots. Her prop: a
  brass telescope, tucked in her sash when she is not using it. Never an eyepatch, hook, peg leg, sword or pistol. Draw her
  round and jolly, never as a joke about her size. Tells her apart: the only tricorn hat and the only red coat. In this book she
  also carries the three tickets (pages 1-3).
- **Seagull:** a white seagull, her body about as wide as Kathryn's hat: white head and body, soft grey wings with black wing
  tips and little white spots, a yellow beak with a small red spot, pink-orange webbed feet, round friendly eyes. Her prop: a
  small blue-and-white striped neckerchief tied at her neck. She is the smallest gull but one (only Cousin Seagull is smaller) and the
  only one with the blue-and-white striped neckerchief.
- **Pancake Polly:** a grown-up woman, the ship's cook: as tall as Kathryn but thin. Pale freckled skin, blonde hair in a high
  bun with a white kerchief with red polka dots tied on top of her head (as her sheet shows it), a light-green dress with the sleeves
  rolled up, a white apron with one big front pocket, brown shoes. Her prop: a wooden spatula in her apron pocket; in this book also
  her big brown carpet bag (pages 6 and 18). Tells her apart: the polka-dot kerchief and apron.
- **Granny Seagull:** a seagull about one and a half times Seagull's size, softer and fluffier: white head and body with a few
  silvery-grey feathers on the crown, soft grey wings with black wing tips, yellow beak with a small red spot, pink-orange webbed feet,
  kind crinkly eyes. A **lilac knitted shawl** round her shoulders and **a pink flower with a yellow centre tucked above one eye**. Her
  prop: a small lilac handbag on a thin strap (pages 7 and 17 only). Tells her apart: lilac shawl and pink flower; never a neckerchief,
  glasses, hat or cap.
- **Grampy Seagull:** the biggest gull with Grandpa, a little taller than Granny: white head and body, soft grey wings with black wing
  tips, yellow beak with a small red spot, pink-orange webbed feet, a **fluffy white tuft of feathers sticking out at the side of his cap**
  and bushy white "eyebrow" feathers, twinkly eyes. A **brown flat cap** and a **bottle-green knitted waistcoat** with three round
  wooden buttons. Tells him apart: flat cap and green waistcoat; never a neckerchief, glasses or bow tie.
- **Grandma Seagull:** a seagull the size of Granny Seagull: smooth white head (no tuft) and body, soft grey wings with black wing
  tips, yellow beak with a small red spot, pink-orange webbed feet. A **sky-blue cardigan with a slightly darker edge** and **one string
  of round white pearl beads** at her neck. Tells her apart from Granny: blue cardigan and pearls, no shawl, no flower. In this book she
  also wears a **white apron with blue checks** over the cardigan on page 14 only (her stew).
- **Grandpa Seagull:** a seagull the size of Grampy Seagull: smooth white head, soft grey wings with black wing tips, yellow beak with
  a small red spot, pink-orange webbed feet. **Round black-rimmed glasses** and **a red bow tie**, no hat. Tells him apart from Grampy:
  glasses and red bow tie, no cap, no waistcoat.

New in book 4 (never speaking, except Cousin Seagull):

- **Uncle Seagull:** a grown-up seagull the size of Grampy, the same white, grey and black-tipped feathers, yellow beak with a red spot,
  pink-orange feet. A **straw sun hat with a sky-blue band**. His prop: a small woven basket of shiny shells (page 13 only; he carries
  nothing on other pages). Tells him apart: the only straw hat; no glasses, bow tie, cap or waistcoat.
- **Auntie Seagull:** a grown-up seagull the size of Granny, the same feathers. A **sunny-yellow headband with a small bow at the side**
  and **a necklace of big round orange wooden beads**. No prop. Tells her apart: the yellow headband and orange beads; no shawl, flower,
  cardigan or pearls.
- **The cousins: exactly 4**, every one a young seagull with the family's feathers (white head and body, grey wings, black wing tips,
  yellow beak with a red spot, pink-orange feet):
  - **Cousin Seagull** (the one who speaks): a little boy, the smallest gull of the book (about two thirds of Seagull's height), extra
    fluffy. A **yellow knitted beanie with a red pompom**. His prop: the **red ball** (pages 10 and 13). Tells him apart: the smallest,
    the only beanie.
  - **The girl cousin with the bow:** a little girl, Seagull's size. A **big purple bow** on top of her head.
  - **The boy cousin in the jumper:** a little boy, a head taller than Seagull. A **red knitted jumper**.
  - **The big girl cousin:** the biggest cousin, about Granny's height but slimmer. A **pink tutu skirt** round her middle.
  None of the cousins wears a neckerchief, glasses, a cap or a shawl.
- **The plane passengers (pages 4-6 and 18; the text's "people" are drawn as animals, owner, 2026-12-15):** exactly 4, always in the
  same seats: a **brown rabbit mum in a green cardigan** with her **baby bunny** on her lap (seats across the aisle), a **woolly white
  sheep** with a ball of pink knitting (the row in front, the top of her head and her knitting seen over the seat back), and a **big
  sleepy brown bear in a blue jumper** (the row behind, dozing). No birds, no people, no pilot or cabin crew. They sit and smile; they
  never have a line.

Sizes, small to big: Cousin Seagull; Seagull and the girl cousin with the bow; the boy cousin in the jumper; Granny, Grandma, Auntie and
the big girl cousin; Grampy, Grandpa and Uncle Seagull; then the people, Pancake Polly and Kathryn, about three times a grown-up gull's
height.

The only birds in the book are the 11 gulls above. No other gulls or birds anywhere, no other people.

Character sheets: reuse `love-from-seagull-island/characters/` (`seagull.jpg`, `granny.jpg`, `grampy.jpg`, `grandma.jpg`, `grandpa.jpg`,
`lineup.jpg`) and book 1's Kathryn and Polly (`x-marks-the-treasure/characters/lineup.jpg`, `happy-birthday-seagull/characters/kathryn.jpg`).
New sheets: `uncle.jpg`, `auntie.jpg`, `cousins.jpg` (the four cousins together), `passengers.jpg` (the four animals), and a new
`lineup.jpg` of the 13 at true size (the 11 gulls, Kathryn and Polly; not the passengers).

## Places and things (the same in every picture)

Place sheets (new for this book; none drawn yet):

1. **`place-plane-cabin.jpg`**: inside the big aeroplane, seen along one row: three soft blue seats in a row (window, middle, aisle), a big
   round-cornered window by the window seat with fluffy white clouds below and blue sky above, fold-down tray tables, cream walls and
   round overhead lockers. No screens, signs, numbers or writing. Pages 4, 5, 6, 18 (day light on 4-6, golden afternoon light on 18).
   Seats: Seagull at the window, Kathryn in the middle, Pancake Polly on the aisle (Seagull sits on a cushion so she can see out).
2. **`place-house-inside.jpg`**: Grandma and Grandpa Seagull's cosy living room on Seagull Island: whitewashed walls, a wooden floor with
   a round blue-and-white rag rug, a big soft yellow sofa, a low wooden table, a window looking out to the sea, and the **round blue front
   door** on the left wall. Pages 8, 9, 10, 12, 15, 16.
3. **`place-garden-beach.jpg`**: outside the house: a **little white cottage with a round blue door** on a grassy cliff top (the cottage
   of *Love from Seagull Island*'s back cover and phone screen), clumps of pink sea pinks, a low stone wall, a sandy path down to a small
   beach and calm sea. Pages 7, 11, 13, 14, 17.
4. **`place-seagull-room.jpg`** (not on the caller's list; the text puts pages 1-3 in "Seagull's room"): Seagull's little cabin on
   Kathryn's ship: curved honey-brown wooden walls, one round porthole with morning sun, Seagull's round twig nest lined with soft white
   feathers on a low wooden shelf, a small blue rug and a normal-height wooden door, taller than Kathryn. Pages 1-3 and the back cover.

Things:

- **The tickets:** three shiny gold paper tickets, plain, no writing or numbers (pages 1-3).
- **The aeroplane:** a big round friendly white aeroplane with a sky-blue stripe, seen only from inside (its window) except as a small
  shape in the sky; no writing, numbers or logos.
- **Polly's bag and its games (page 6):** a brown carpet bag; a box of fat crayons; a storybook whose open page shows a little orange crab
  in a sailor's hat (no words); matching cards with simple pictures (shells, starfish, boats), no letters or numbers.
- **The red ball:** a soft round red ball (pages 10 and 13).
- **The party table (page 14):** a long wooden table on the grass in front of the cottage, a blue-and-white checked tablecloth, round
  strings of little electric bulb lights (never candles, lanterns with flames or a fire); a big blue pot of vegetable stew (no steam), a
  platter with a cooked fish dish, and Granny's **sea-berry cake**: the series' round golden sponge topped with deep blue-purple berries
  on a blue plate (*Love from Seagull Island*).
- **The suitcases:** two big round suitcases, one red, one sky-blue (Kathryn's and Polly's), and Seagull's small yellow one (pages 7, 15,
  17).

## Picture plan

Every page: the bottom 32% is scene, every character whole above 68% (the scene there is the rug, the floor, the grass, the seats or the
sand, never a plain empty strip). No text, letters, words, numbers, sound effects or writing anywhere ("Squawk!", "Whoosh", "Bzzz",
"Mwah" and "Welcome" are never drawn in; nothing written on tickets, the plane, the book, the cards or the cake). No fire, flames, smoke
or steam in any picture. No pilot or cabin crew. Every picture is new.

| Page | One action (who, count, where, when) | Picture |
| --- | --- | --- |
| Cover | Series design (`dino-cover` skill, Mode 1): Seagull (1) on Kathryn's hat, Kathryn and Pancake Polly (2) waving, in front of the white cottage on Seagull Island with Grandma, Grandpa, Granny and Grampy Seagull (4) waving back; a small white aeroplane in the sky. 7 characters | new |
| 1 | Early morning, Seagull's room on the ship: Kathryn (1) tiptoes in on her toes, smiling, three gold tickets hidden behind her back (the viewer sees them); Seagull (1) still asleep in her nest. 2 characters | new |
| 2 | Morning, same room: Seagull (1) sits up in her nest rubbing one eye with a wingtip; Kathryn (1) kneels beside the nest, beaming, holding the three tickets fanned out. 2 characters | new |
| 3 | Morning, same room: Seagull (1) flaps up out of her nest with joy, wings wide; Kathryn (1) holds all three gold tickets fanned out in one raised hand; Pancake Polly (1), just inside the door (a normal-height cabin door, taller than Kathryn), points at the tickets and smiles. 3 characters | new |
| 4 | Late morning, plane cabin: Seagull (1) at the window seat presses her wingtips and beak to the window, eyes wide with wonder at the fluffy clouds below; Kathryn and Pancake Polly (2) smile beside her; the 4 passengers in their seats. 3 characters + 4 passengers | new |
| 5 | Afternoon, plane cabin: Seagull (1) slumps sideways across her cushion with a long, bored sigh, feet in the air; Kathryn (1) pats her wing kindly; Pancake Polly (1) dozes on the aisle seat; the bear passenger snores. 3 characters + 4 passengers | new |
| 6 | Afternoon, plane cabin, tray tables down with crayons, the storybook and a drawing of an island: Seagull (1) holds up two matching cards in triumph; Pancake Polly (1) claps, her open carpet bag at her feet; Kathryn (1) laughs. 3 characters + 4 passengers | new |
| 7 | Afternoon, the garden path at the white cottage: the round blue door is wide open and the whole family crowds in it waving: Grandma, Grandpa, Granny, Grampy, Uncle and Auntie Seagull and the 4 cousins (10); on the path Kathryn, Pancake Polly (2) with the suitcases and Seagull (1) on Kathryn's hat. 13 characters | new |
| 8 | Afternoon, the living room: the family (10, as on page 7) rush forward with wings open for a hug; Seagull (1) hides behind Kathryn's (1) leg, peeking out shyly; Pancake Polly (1) smiles beside them. 13 characters (the family may be partly behind one another, every face visible) | new |
| 9 | Afternoon, the living room by the sofa: Grandma Seagull (1) holds Seagull (1) in a big, soft hug; Seagull peeks out from under her wing with a small smile; Kathryn and Pancake Polly (2) watch warmly; the others sit quietly on the sofa in the background (Grandpa, Granny, Grampy, Uncle, Auntie and 3 cousins, 8). Cousin Seagull is not on this page. 12 characters | new |
| 10 | Afternoon, the living room rug: Cousin Seagull (1) gently rolls the red ball across the floor; it stops at Grandma Seagull's (1) feet; Seagull (1), still in Grandma's wings, peeks down at it, curious. 3 characters (the others are out of this picture) | new |
| 11 | Late afternoon, on the grass in the garden: Seagull (1) buzzes in a loop round Grampy Seagull (1) like a bee, wings a blur, tapping his tummy with a wingtip; Grampy flings his wings up, giggling; Granny Seagull (1) swoops in from the side, wings wide for a cuddle. 3 characters. Each gull has exactly two wings and two feet | new |
| 12 | Evening, the living room by the sofa: Seagull (1) runs laughing to Grandma Seagull (1), who lifts one wing like a cape to hide her; Grandpa Seagull (1) follows with a puckered beak, eyes twinkling behind his glasses. 3 characters | new |
| 13 | Another sunny day, the garden above the beach: hide-and-seek: Cousin Seagull (1) points with joy at Seagull (1), who peeks out from behind a big clump of sea pinks; the red ball lies in the grass at Cousin Seagull's feet; the other 3 cousins (3) run in laughing; Uncle Seagull (1), small and far off in the upper half of the picture, stands on the beach near the horizon holding up a shiny shell. 6 characters | new |
| 14 | Night, the party table in front of the cottage under the strings of bulb lights: Granny Seagull (1) sets down the sea-berry cake; Seagull (1) sits at the table, wings up with delight; Grandma (in her apron), Grandpa, Grampy, Uncle, Auntie, the 4 cousins (9), Kathryn and Pancake Polly (2) around the table smiling. 13 characters. No candles, flames or steam | new |
| 15 | Next morning, the living room: Kathryn and Pancake Polly (2) close the two big suitcases on the rug; Seagull (1) sits on her small yellow suitcase, big shiny eyes and one small tear, a soft sad face. 3 characters | new |
| 16 | Same morning, the living room, close up: Pancake Polly (1) kneels and gives Seagull (1) a gentle cuddle, talking softly; Seagull leans into her, wistful but calmer. 2 characters | new |
| 17 | Morning, the garden path by the round blue door, suitcases beside it: the whole family (10: Grandma, Grandpa, Granny, Grampy, one Uncle Seagull, one Auntie Seagull and the 4 cousins; the text's plural words stay, but only one uncle and one auntie are drawn) folds Seagull (1) into one great big group hug, wings round her, everyone smiling; Kathryn and Pancake Polly (2) stand close, smiling. 13 characters | new |
| 18 | Golden late afternoon, plane cabin: Seagull (1) at the window looks out at the pink-gold clouds with a small smile; Kathryn (1), in the middle seat, hugs Seagull; Pancake Polly (1) leans across from the aisle seat with her arms round both of them; the 4 passengers in their seats, the bear asleep. 3 characters + 4 passengers | new |
| Back cover | Bedtime mood (`dino-cover` skill), back home that night in Seagull's room on the ship: along the bottom edge Seagull (1) asleep in her nest, Kathryn and Pancake Polly (2) kneeling low beside the nest, tucking her in; all three stay small along the bottom edge and the middle third stays clear for the credits; the curved wooden wall fills the calm middle third, and in its top corner Seagull's crayon drawing of the whole family on Seagull Island is pinned up (simple childlike gull shapes, no text); moonlight through the porthole. 3 characters, no words | new |

Check (dino-storytelling section 4):

- [x] Every page's picture differs from its neighbours (place, action or who is there).
- [x] No page needs two pictures.
- [x] Every character, whole (feet, tails and held things included), and the action fit in the top 68% of a 3:4 portrait picture (the prompt asks for 32% free at the bottom; the picture check passes at 27%).
- [x] Each character's look is fixed in the line-up, not invented per page.

Notes for the illustrator:

- Eleven gulls look alike: the outfits tell them apart (Seagull's striped neckerchief; Granny's lilac shawl and flower; Grampy's flat cap
  and green waistcoat; Grandma's blue cardigan and pearls; Grandpa's glasses and red bow tie; Uncle's straw hat; Auntie's yellow headband
  and orange beads; the cousins' beanie, purple bow, red jumper and pink tutu) and so do the sizes. Paste the new line-up on every page.
- Pages 7, 8, 14 and 17 hold 13 characters: name each with its count in the prompt; every face must be visible.
- Pages 1-3 are one room in a row: same porthole, nest and door; tell them apart by the action (asleep, waking, jumping for joy).
- Pages 4, 5, 6 and 18 are one cabin: same seats and the same 4 passengers in the same places; tell them apart by the light and action.
- Pages 15 and 16 are the same morning: tell them apart by who is with Seagull and the closeness of the view.
- Ask in every prompt for "no weapons, no swords, no cannons, no skulls or crossbones, no eyepatch, no fire or flames", "no other birds",
  "no pilot or cabin crew" (plane pages), "no religious clothing or symbols" and "no text, letters, words, numbers or writing anywhere".

## Listening page (owner has not answered yet)

page: https://claude.ai/artifact/F6ATLCAeLmhfCWJB7qmJ3Z (2026-12-15; Gemini TTS batch clips; Grandma, Grandpa, Cousin Seagull, who reads "Welcome, Seagull!")

## Setup notes (2026-12-15, ChatGPT only, account "ashkan s", no ChatGPT limit hit)

- Reused by copy (not redrawn): `seagull`, `granny`, `grampy`, `grandma`, `grandpa` (love-from-seagull-island) and `kathryn`
  (happy-birthday-seagull). Pancake Polly has no sheet of her own; she is drawn from the line-up.
- New sheets: `uncle`, `auntie`, `cousins` (exactly 4), `passengers` (exactly 4 animals), `lineup` (13: Polly and Kathryn on top, 7 gulls
  in the middle, 4 gulls at the bottom) and the place sheets `place-plane-cabin`, `place-house-inside`, `place-garden-beach`,
  `place-seagull-room`.
- Chats: A (uncle, auntie, cousins, passengers), B (line-up tries), C (the 4 place sheets).
- Line-up: try 1 failed (one row of 13 cropped, stray straw hats, wrong Grampy and Grandpa outfits, missing figures); try 2 drew Grandma
  with glasses (only Grandpa has them) and Polly and Kathryn at ~1.6x a gull; try 3 failed (cropped, Polly missing); try 4 passed.
  Polly and Kathryn are ~2x a grown-up gull's height, not the planned 3x: page prompts must say they are three times a gull's height.
- Two `LIMIT usage check` answers were a stale Claude usage reading (older than 15 minutes), not a ChatGPT limit.
- Place sheets: the cottage door and the house door are arched, not fully round (the same on both); `place-seagull-room` has an
  unasked small gingham bed corner at the bottom left.
## Characters accepted by the owner

- **2026-12-15:** the owner, on the review page https://claude.ai/artifact/8UY9Y1mpzrQa8RvoHYN6gh: "good. approved". Accepted: `characters/`
  `lineup`, `uncle`, `auntie`, `cousins`, `passengers`, `place-plane-cabin`, `place-house-inside`, `place-garden-beach`,
  `place-seagull-room`, and the reused `seagull`, `granny`, `grampy`, `grandma`, `grandpa`, `kathryn`. Do not redraw them unless the
  owner names one. Page prompts say Polly and Kathryn are about three times a grown-up gull's height (the line-up shows ~2x).

## Check results

Pages 1-18, drawn 2026-12-15 in ChatGPT (account "ashkan s" for pages 1-4 and 10-12, "elinsoft support" after); every page has a
Real-ESRGAN hires copy with a clear halo glance. Full per-try table: the picture log `docs/books/destination-seagull-island/picture-log.jsonl`
(33 rows, `check-pass` / `check-fail`). Passed on try 1: pages 1, 3, 5, 6, 7, 11, 13 (third draw), 18; try 2: 2, 4, 8, 9, 10, 15, 17;
try 3: 12, 16; try 4: 14. Typical fails: figures below the 73% line, a merged gull, a missing character, an unconfirmed send.

Known flags (accepted, small): page 1 boot ~0.7 pt under the line; page 2 boot tip 1-2 pt under; page 3 Kathryn's boots ~4 pt under;
page 4 small blue patch on Kathryn's sleeve (needs a crop to judge); page 5 Seagull's feet not clearly in the air; page 7 **Seagull's
small yellow suitcase is missing** (art.md lists it for pages 7, 15 and 17); page 9 the wing under Grandma's wing looks spotted.
Covers: drawn with the dino-cover skill (2026-12-15); the front cover and back cover passed the reviewer.
Review (2026-12-15/16): pages 2-6, 10 and 15-18 went back for redraws after the reviewer, then pages 4, 10, 11 and 18 again after the owner's rejects; the app copies in `pictures/` were rebuilt from the accepted redraws.

## Accepted by the user

The owner, 2026-12-16, on the live preview page: "all good. accepted" (the whole set as the page then showed it: front cover, pages 1-18 and the back cover). Earlier single clicks on the same page, 2026-12-15, accepted pages 1, 2, 3, 5, 6, 7, 8, 9, 12, 13, 14, 15, 16, 17 and the back cover; page 6 was re-accepted on its blue-sky redraw. Accepted files: `cover.jpg`, `pictures/1.jpg`, `pictures/2.jpg`, `pictures/3.jpg`, `pictures/4.jpg`, `pictures/5.jpg`, `pictures/6.jpg`, `pictures/7.jpg`, `pictures/8.jpg`, `pictures/9.jpg`, `pictures/10.jpg`, `pictures/11.jpg`, `pictures/12.jpg`, `pictures/13.jpg`, `pictures/14.jpg`, `pictures/15.jpg`, `pictures/16.jpg`, `pictures/17.jpg`, `pictures/18.jpg`, `back-cover.jpg`.
