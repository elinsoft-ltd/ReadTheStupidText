# The Bremen Town Musicians: art record

Store story (stem `bremen-town-musicians`, id `a3fd4f4e34644e82a14cd037b9aec402`, `"version": 1`, added 2026-12-17), ages **6-9**
(owner, 2026-12-17; the app has two bands, 1-5 and 6-9). Author "Brothers Grimm", credit "Retold from the Brothers Grimm · free to share" (the same credit lines as
`elves-and-shoemaker`). `storyBy`: `"Brothers Grimm"`, `retold: true`: the tale is KHM 27 of the Grimms' *Kinder- und Hausmärchen*
(tale 27 since 1819), read in the 1857 German and Margaret Hunt's 1884 English. The source text, where it came from and why it is public
domain everywhere are in `docs/books/bremen-town-musicians/original.md`.

**Status (2026-12-18): all 18 pages, the front cover and the back cover are drawn and passed the independent review (2026-12-18).** The
text, the Farsi translation and the other 13 languages are written (page 11's window line changed on 2026-12-18, see *Follows the Grimm
tale*). Character sheets, line-up and places are in `characters/`; print-size copies are in `high-res/` (LFS). The book waits for the
owner's final approval.

**18 pages** (a 6-9 book may run up to 26). Pages run 26-60 words.

## Follows the Grimm tale (owner, 2026-12-17)

The text follows Hunt's 1884 translation of the Grimms, scene by scene and line by line. It changes the source only where a rule forces
it (the owner: "dont change stories on your own unless it breaks my rules"), or where the owner asks; fire near the characters is allowed.
The owner's own wish (2026-12-18): the window is not broken; the animals push it open inwards so hard that it flies open and bangs
against the walls on both sides, and the noise frightens the robbers (the source has the glass clattering).
Kept from the source: the animals bursting in through the window, the robbers taking them for a ghost, the light put out, the cat on
the hearth by the warm ashes, the robber's candle and the match he holds to the cat's eyes (taking them for coals), the dog behind the
back door, the robber's report of a witch, a man by the door, a black monster and a judge, and the source's own last line. The changes,
each with its rule, are listed in `docs/books/bremen-town-musicians/original.md`, *What the Dino book changed*: nobody is to be killed,
drowned or cooked, nobody is scratched, bitten, kicked, stabbed or beaten, nothing religious, and a few lines cut for the 18-page,
60-word limits.

## Why everyone does what they do

- **Donkey** carried corn sacks to the mill for many years; now he is old and his master no longer wants to keep him. He runs off to be a
  town musician in Bremen. He asks each sad animal what is wrong and invites each one along; he is the biggest, so he looks in at the
  window and stands at the bottom of the tower.
- **Dog** is an old hound who can't hunt any more; his master doesn't want him. Donkey offers him the kettledrum. He thinks of bones with
  meat on them, sleeps behind the back door and jumps up barking at the Robber.
- **Cat** has worn-down teeth and would rather purr by the fire than chase mice; her mistress doesn't want her. She "understands night
  music". She sleeps on the hearth by the warm ashes; her glowing eyes are what the Robber takes for coals, and she springs at him
  spitting (never scratching).
- **Rooster** crows his loudest because a young rooster is coming and they say he is too old. From the treetop he sees the light; he
  sleeps on a roof beam and crows when the noise wakes him.
- **The Captain** leads the robbers. After midnight he thinks they ran too fast and sends one robber back. Never cruel; he looks like a (funny) robber: a floppy black hat, a scarf over his chin and neck, a big dagger in his belt and a bulging sack with a gold coin spilling out.
- **The Robber** (unnamed, as in the source) goes back alone, lights a candle with a match from the "coals", runs at every fright and tells
  the Captain a wildly wrong tale of a witch, a man, a monster and a judge.
- **Donkey's master** (page 1, never speaks) and **the other robbers** never speak.

## Sound words

Narrated as in the source ("Donkey brayed, Dog barked, Cat meowed and Rooster crowed", page 11; "Donkey kicked up his heels and brayed",
page 16). Rooster's only spoken sound is "Cock-a-doodle-doo!" (page 16). Farsi: «عَرعَر»، «هاپ‌هاپ کرد» (never «پارس کرد», owner 2026-12-17)، «میو»، «قوقولی قوقول» (owner, 2026-12-17; never «قوقولی قوقو»; one spelling,
with a space), the cat's spitting «فیش‌فیش‌کنون», the window banging open «تَق‌تَق» (it flies open «چارطاق وا شد»; page 11).

## Speakers and animals

Speakers (`book.json` `characters`): Donkey, Dog, Cat, Rooster, Captain, Robber.

- **Dog** (Dog), **Cat** (Cat) and **Rooster** (Rooster): the builder reads the animal from the name; no `animals` entry needed.
- **Donkey**: in `notAnimals`. There is no donkey kind in `AnimalKind`, so he is stored as none (no wrong "neigh" after his lines).
- **Captain** and **Robber**: people, in `notAnimals`.
- Donkey's master and the other robbers never speak and are not in the cast.

## Voices (Slice 156; `book.json` `cast`)

No two characters share an id; genders as in the source (the Grimms' cat is grammatically female in German, "die Katze"; the book's Cat is
female). All four animals are old, as in the tale.

- **Donkey:** `bear` ("Grandpa Bear": deep, kind and old), for the big, kind leader. Male, old, animal; warm, booming.
- **Dog:** `wolf` (a gruff canine voice), for the old hound. Male, old, animal; gruff, warm.
- **Cat:** `hen` (a soft old granny voice), for the old cat who would rather purr by the fire. Female, old, animal; soft, sly.
- **Rooster:** `knight` (a bold, bright grown man), for the proud old rooster. Male, old, animal; bold, bright.
- **Captain:** `troll` (a gruff, grumbly baddie voice that is never frightening), as the Captain in `ali-baba`. Male, adult, person;
  gruff, booming.
- **Robber:** `jester` (a young, silly male voice), for the jumpy robber who panics and tells a wild tale. Male, young, person; squeaky,
  whispery.

Not yet heard in any language: listen to the Farsi cast first.

## Names in the Farsi (glossary, `docs/books/fa-glossary.md`)

Every name is written with its vowel marks, the same on every page: Donkey «اُلاغ», Dog «سَگ» (the hound «سَگِ شکاری»), Cat «گُربه»,
Rooster «خُروس» (Donkey calls him «تاج‌قِرمِز», "Red-comb"), Bremen «بْرِمِن», the Robber «دُزده», the Captain «رئیس دزدها» (the Robber calls
him «رئیس!»), as in `ali-baba`. A town musician is «نوازنده‌ی شهر»; "my grey horse" is «اسبِ خاکستریِ من»; "old whisker-cleaner" is
«سبیلوی پیر». Idioms are translated by meaning (owner, 2026-12-17): "a face like three rainy days" «قیافه‌ی گرفته و دَمَغ», the
closing "the mouth ... is still warm" «قصه‌ی ما به سر رسید، کلاغه به خونه‌ش نرسید». The judge's call is «اون بدجنس رو بیارید پیش من!» (owner's wording, 2026-12-17). The story opens with «یکی بود، یکی
نبود». Farsi title in `titles.json`: «نوازنده‌های شهرِ بْرِمِن». Listen first to: «اُلاغ», «بْرِمِن», «دُزده», «تاج‌قِرمِز» and «فیش‌فیش‌کنون».

## Style

Children's picture book illustration, soft watercolour and coloured pencil, warm gentle colours, simple rounded shapes, no text or letters
anywhere. Portrait 3:4.

## Characters

Nothing religious anywhere (no religious headwear, clergy, place of worship or symbol). The four animals are old but lively and
friendly; they walk on four legs (the Rooster on two), never upright like people, and wear only what is listed.

- **Donkey:** an old grey donkey, the biggest of the four (Dog is about half Donkey's height); a white muzzle, a few grey whiskers on his chin,
  long ears with dark tips, a short dark mane, kind sleepy eyes. He wears a **faded red neckerchief** knotted at his neck. No saddle,
  no bridle, no bell.
- **Dog:** an old hound, **about half Donkey's height**; brown and white with a **grey muzzle**, long floppy brown ears, a long thin tail.
  A **worn green leather collar** (no tag, no writing). Prop: a big meaty bone on page 12.
- **Cat:** an old tabby, **about a third of Dog's height**; grey with darker stripes, a **white chest and white paws**, long white whiskers,
  bright **green eyes** that glow in the dark. A **small yellow ribbon bow** at her neck.
- **Rooster:** an old rooster, his body a little smaller than Cat's but taller with his comb; a **big red comb and wattle**, orange-gold
  neck feathers, a red-brown body, **dark green tail feathers with two grey ones** (he is old). No clothes.
- **Donkey's master (page 1, never speaks):** a plump man with rosy cheeks and a short brown beard, a **white flour-dusted apron** over a
  blue shirt, rolled sleeves, a **flat brown cap**. Seen small in the mill door.
- **The Captain:** the tallest robber; a **bushy black beard**, thick eyebrows, a big nose; a **wide-brimmed black hat with a floppy brim**,
  a **red jacket** with brass buttons, black trousers tucked into tall black boots. A **dark red scarf over his chin and neck** (pulled up below the nose, never covering the eyes), a **big dagger in his belt** (a picture-book dagger, never drawn out, no blood) and a **bulging brown sack over one shoulder with a gold coin spilling out**.
- **The Robber (sent back):** the smallest, skinniest robber, young; messy **ginger hair**, freckles, big ears; a **green knitted cap**, a
  patched brown jacket, baggy grey trousers and **boots too big for him**. He carries a **small dagger in his belt**, a **short wooden cudgel** and a **bulging sack with a gold coin spilling out**. The only green cap among the robbers: it tells him
  apart. Prop on page 15: one candle and one match.
- **The other robbers (3, never speak):** one round and bald with a black moustache in a grey jacket, one long and thin with a pointy
  brown beard in a mustard jacket, one stocky with a curly red beard in a blue jacket; brown or grey caps (never green, never a floppy
  black hat). Each carries a **bulging sack with a gold coin spilling out**; the round bald one and the stocky one also a **wooden cudgel**, the long thin one a **small dagger in his belt**. No masks. With the Captain and the Robber the gang is **five robbers**.

## Places (the same in every picture)

- **The mill:** a stone watermill with a wooden wheel by a stream, a red tiled roof, sacks by the door, a dirt road leading away over
  green hills. Page 1.
- **The country road:** a winding dirt road through green fields with wildflowers and a few trees, low stone walls. Pages 2-5 (2-3 with a
  big oak by the road, 4-5 with a field of tall grass).
- **The farmyard:** a wooden five-bar farm gate between stone posts, a farmhouse and a barn behind. Pages 6-7.
- **The forest:** tall dark trees, one **big spreading oak** with low branches. Page 8 (evening into night, moon), pages 14 and 17 (after
  midnight, the robbers among the trees, the house far off).
- **The robbers' house:** a small **half-timbered cottage** (white plaster, dark wooden beams) with a mossy roof, a front window with
  small glass panes, a front door and a **back door**, a small yard with a **heap of straw** and a wooden fence, deep in the forest. Inside:
  one big kitchen room with a long wooden table and benches (the table laid with a feast, sacks of gold coins, silver cups and plates; **daggers hung on the wall**), shelves with pots and jugs, a **stone hearth** with a heap of grey ashes
  glowing faintly orange, and roof **beams** overhead. Pages 9-13, 15, 16, 18, back cover.

## Picture plan

Every page: **the bottom 32% is scene, every character whole above 68%** (the scene there is road, grass, forest floor, the yard's
straw and earth or the kitchen's wooden floor, never a plain empty strip). No text, letters, words, sound effects or writing anywhere.
Robbers look like robbers (sacks of gold, daggers in belts, cudgels; never drawn out, never swung at anyone). Nobody is hurt, cut, burned or bitten; the robbers look silly and startled, never scary. Every picture is new.

| Page | One action (who, count, where, when) | Picture |
| --- | --- | --- |
| Cover | Made by the `dino-cover` skill from 5 ideas; **the owner picked idea 2 (2026-12-18): the tower of four animals (Donkey, Dog, Cat, Rooster) singing at night under a big moon, with the title and "Brothers Grimm" on it.** 4 characters | new |
| 1 | Morning, the mill: Donkey (1) trots away down the dirt road towards Bremen, head high and hopeful; his master (1) stands small in the mill door behind. 2 characters | new |
| 2 | Late morning, the country road by the big oak: Dog (1) lies by the road, tongue out, gasping; Donkey (1) bends his head down to him, curious. 2 characters | new |
| 3 | Midday, the country road: Donkey (1) and Dog (1) walk on side by side, Dog wagging his tail and looking up at Donkey. 2 characters | new |
| 4 | Early afternoon, the path by the tall grass: Cat (1) sits glumly in the middle of the path, ears down, "a face like three rainy days"; Donkey (1) and Dog (1) stop and look at her. 3 characters | new |
| 5 | Afternoon, the same path: Cat (1) trots after Donkey (1) and Dog (1), tail up, joining them. 3 characters | new |
| 6 | Late afternoon, the farmyard: Rooster (1) stands on top of the gate, chest out, beak wide open, crowing; Donkey (1), Dog (1) and Cat (1) look up at him from the road. 4 characters | new |
| 7 | Sunset, the road beyond the farm: the four friends walk away together towards the orange sunset, Rooster (1) hopping down from the gate behind Donkey (1), Dog (1) and Cat (1). 4 characters | new |
| 8 | Night, moonlight, the forest at the big oak: Donkey (1) and Dog (1) lie at its foot, Cat (1) on a low branch, Rooster (1) at the very top points a wing at a tiny warm light far away between the trees. 4 characters | new |
| 9 | Night, outside the robbers' house: Donkey (1) looks in at the brightly lit window (front hooves on the ground, head at the sill); Dog (1), Cat (1) and Rooster (1) wait behind him, Rooster looking up at Donkey. Through the window, small: robbers at a table full of food. 4 characters plus the robbers seen small through the window (5) | new |
| 10 | Night, outside the lit window: the animal tower, Donkey (1) with front hooves on the window ledge, Dog (1) on his back, Cat (1) on Dog, Rooster (1) on Cat's head; all four look at each other, ready. 4 characters | new |
| 11 | Night, the lit kitchen: the animal tower (4) bursts in through the window, mouths wide; the two window casements have swung open INWARDS and slammed against the wall on each side (whole, unbroken, every pane intact, a few cartoon motion lines at the hinges, no glass flying); the five robbers (5: the Captain holding his hat on his head, the Robber with his green cap on, three more) leap up from the table and run out of the door into the dark, arms up, startled and silly. 9 characters | new |
| 12 | Night, the kitchen lit by the hearth and a lamp on the table: Donkey (1), Dog (1), Cat (1) and Rooster (1) sit round the long table eating hungrily, Dog chewing a big meaty bone; behind them the window stands wide open inwards, both casements whole against the wall, no broken glass anywhere. 4 characters | new |
| 13 | Night, the house cut away like a doll's house, the light out, moonlight: Donkey (1) asleep on the straw in the yard, Dog (1) asleep behind the back door, Cat (1) curled asleep on the hearth by the warm, faintly glowing ashes, Rooster (1) asleep on a roof beam. 4 characters | new |
| 14 | After midnight, the forest, the dark house small and far off between the trees: the Captain (1) points towards it and sends the Robber (1) off; the other three robbers (3) peek from behind tree trunks. 5 characters | new |
| 15 | After midnight, the dark kitchen: the Robber (1), a candle in one hand, holds a match towards Cat's (1) two glowing eyes on the hearth, taking them for coals; Cat springs up at his face, spitting, back arched, tail puffed. Nobody touches yet; no flame touches anyone. 2 characters | new |
| 16 | After midnight, the moonlit yard: the Robber (1) runs across the yard past the straw heap, his green cap still on his head; Dog (1) barks from the back door, Donkey (1) kicks up his heels in the air and brays well behind him (never touching him), Rooster (1) crows from the roof. 4 characters | new |
| 17 | Night, the forest: the Robber (1), out of breath, waves his arms as he tells his tale; the Captain (1) and the other three robbers (3) listen with eyes as round as plates. 5 characters | new |
| 18 | Morning, the robbers' cottage in the sunny forest: Donkey (1), Dog (1), Cat (1) and Rooster (1) at home together by the door, happy and settled, the cottage behind them. 4 characters | new |
| Back cover | Made by the `dino-cover` skill; **owner-approved 2026-12-18** (dusk cottage, the four animals asleep on straw, no text). Mood **bedtime**: the robbers' cottage at dusk fills the picture (white plaster and dark beams, mossy roof; the plain cottage wall is the calm middle third), a few stars and a pale crescent moon above the roof; Donkey (1), Dog (1), Cat (1) and Rooster (1) asleep, curled up small together on the straw heap in the bottom-right corner. No robbers, no words. 4 characters | new |

Check (dino-storytelling section 4):

- [x] Every page's picture differs from its neighbours (place, action or who is there).
- [x] No page needs two pictures.
- [x] Every character, whole (feet, tails and held things included), and the action fit in the top 68% of a 3:4 portrait picture (the prompt asks for 32% free at the bottom; the picture check passes at 27%).
- [x] Each character's look is fixed in the line-up, not invented per page.

The last item is ticked for the plan: every look is fixed in the character lines above, and the illustrator draws one line-up from them
(Donkey, Dog, Cat, Rooster, Donkey's master, the Captain, the Robber and the three other robbers) before any page.

Notes for the illustrator:

- **The tower (pages 10, 11, cover):** Donkey stands on his back legs only as far as the window ledge needs (front hooves on the ledge);
  Dog stands on Donkey's back, Cat on Dog's back, Rooster on Cat's head. Everyone balanced and cheerful, nobody falling. Keep the tower
  whole above the 68% line by drawing it smaller and further back.
- **The window (pages 11, 12; owner, 2026-12-18):** nothing breaks. The window is a pair of casements hinged at the sides that open
  INWARDS into the kitchen; on page 11 they have flown open and banged against the wall on both sides (motion lines, no glass bits, no
  splinters), on page 12 they stand open, whole and unbroken. No animal or robber is hurt, nobody on the floor.
- **Fire (pages 8, 12, 13, 15):** a far-off lit window (8), a warm hearth and a table lamp (12), faintly glowing ashes by the sleeping cat
  (13), and the Robber's candle and match (15) are all fine; no flame ever touches a character, nothing burns.
- Pages 11, 14, 16, 17: the robbers are funny and startled (arms up, round eyes, hats and caps always on their heads), never terrified,
  crying or hurt. On page 16 Donkey's kick is in the air, well clear of the Robber.
- Counts: ask for "exactly N characters, each appearing once" with the table's count; on page 9 the robbers are tiny, seen through the
  window, and counted apart ("plus five small robbers seen through the window").

## Check results

Setup run, ChatGPT (account name not readable by the tool). All pictures are checked on their small copy or a whole-picture downscale; nothing religious, no rejected picture. (v1 robbers looked like ordinary farmers; redrawn 2026-12-17, see Redraw below.)

- `characters/sheet-donkey-dog.jpg`: pass.
- `characters/sheet-cat-rooster.jpg`: pass. Note: the Cat looks a bit young; the Rooster is drawn larger than the Cat because each has its own row.
- `characters/sheet-captain-robber-miller.jpg`: pass, redrawn 2026-12-17 (Captain with dark hat, red scarf over chin, dagger, sack of gold; youngest robber with dagger, cudgel, sack, no candle; miller plain; minor drift: hat dark brown, youngest's boots browner).
- `characters/sheet-robbers.jpg`: pass, redrawn 2026-12-17 (same three faces and clothes, each with a sack and a spilling coin; bald one a cudgel, thin one a dagger, stocky one a cudgel).
- `characters/lineup.jpg`: pass, redrawn 2026-12-17 (all ten characters, true relative size, 4:3 landscape).
- `characters/place-country-road.jpg`: pass (pages 2-5).
- `characters/place-farmyard.jpg`: pass (pages 6-7).
- `characters/place-forest-oak.jpg`: pass (pages 8, 14, 17; day, night, dawn).
- `characters/place-robbers-house-exterior.jpg`: pass (day and night). Note: the back door is not visible.
- `characters/place-robbers-house-interior.jpg`: pass, redrawn 2026-12-17 on try 2 (try 1 had no daggers on the wall): kitchen, feast table, silver cups, sacks of gold coins, four daggers on wall hooks, hearth with embers, two doors; day and night.

### Redraw (2026-12-17)

The owner said the robbers looked like ordinary farmers. Redrawn with sacks of gold, daggers and cudgels (weapons are allowed; no blood, nobody hurt): `sheet-robbers`, `sheet-captain-robber-miller`, `lineup`, `place-robbers-house-interior`. The v1 pictures are kept outside the repo as `*-v1.jpg` in the scratchpad folder `bremen-v1`.
- Not sheeted: the mill (page 1 only).

## Pictures, redraws and review (2026-12-18)

Drawn in ChatGPT through `chatgpt-draw` (log: `docs/books/bremen-town-musicians/picture-log.jsonl`, which records every try but no verdicts). All 18 pages, the cover (`cover.jpg`, `cover-thumb.jpg`) and the back cover (`back-cover.jpg`) passed the independent review on 2026-12-18; every page is checked on its small copy, nothing religious, nobody hurt. The print-size copies are in `high-res/`.

Redraw rounds on 2026-12-18 (pages 8, 9, 10, 11, 12, 14 and 15; the approved look of the other pages was kept):
- Pages 9, 10, 11, 12 and 14: **five robbers, each once** (Captain, Robber, three more), none doubled or missing.
- Pages 11 and 12: the window **swings inwards, both casements whole, every pane intact**, no broken glass (owner's wish).
- Pages 9 and 10: **Donkey has both front hooves on the sill** of the window.
- Cat's mouth is **plain pink, no teeth**.
- Page 15: the Robber is **beardless** (the Captain keeps the beard).
- **Boots stay above the 73% line**, every character whole above the bottom strip.

Non-blocking notes from the review (not redrawn):
- Page 14's chimney is plain stone where pages 9 and 10 show brick.
- Pages 1-5 reuse the same clover-and-daisy strip along the bottom.
- Page 15's wall shows two daggers where page 13 shows four.
