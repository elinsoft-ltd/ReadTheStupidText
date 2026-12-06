# Ali Baba and the Forty Thieves: art record

Store story (stem `ali-baba`, id `8b223ff191e94e13b4940d45f21ed7ad`, `"version": 1`, added 2026-12-06), ages **8-10** (`book-plan.md`). Author
"Traditional", credit "Retold traditional tale · free to share". `storyBy`: `"traditional"`, `retold: true` (a tale Galland wrote down from Hanna
Diyab's telling and printed in 1717 in his *Mille et une Nuits*; no known author). Retold from Galland's French and Andrew Lang's English
retelling in *The Blue Fairy Book* (1889); the source text, where it came from and why it is public domain everywhere are in
`docs/books/ali-baba/original.md`.

**Status (2026-12-06): `transcribed`.** English text and the Farsi translation (`translations/fa.json`, with the speaker-first line entries
written by `speaker-first-lines`) are written for the owner to read; the other 13 languages and `titles.json` wait for the owner's approval of
the English and Farsi. No pictures or character sheets yet: **every page, the cover and the back cover need a new picture.**

**18 pages** (one action each, `dino-storytelling` skill; `StoreStoryTests.MaxPages` is 18).

## Gentle story (rule 1, Decision 130)

In the classic Cassim is killed and cut into four by the thieves, a cobbler sews the body together, two thieves are beheaded for failing,
Morgiana (a slave) pours boiling oil into 37 jars and kills every robber inside, and later dances with a dagger and stabs the Captain, then is
married to Ali Baba's son; Ali Baba keeps the gold. **None of that is here. Nobody is hurt, killed, cut, burnt or carries a weapon.** Cassim
forgets the magic words and is stuck in the cave until Ali Baba lets him out by moonlight. The coins falling from his too-full sacks lead the
thief Kamal to the house (greed brings the trouble). Morgiana, Ali Baba's clever daughter (not a slave), copies the chalk X onto every door
and picks up the trail of coins; the Captain finds the house anyway: he sees Cassim, jingling with gold, knock at Ali Baba's door (in Galland he
studies the house himself). Fetching her own oil from the store room, Morgiana sees the first jar's lid wobble, peeks in, answers the whispering jars "Not yet!" in the oil seller's gruff voice, and ties every lid down with rope; each lid has an air hole, so the
thieves are only stuck. In the morning Ali Baba sends them, jars and mules and all, out of the town gate; far over the hills the Captain unties
the lids and they never come back; the jar of oil goes with him (nobody keeps the guest's oil). The whole town takes back what the thieves
took, Ali Baba and Morgiana give back every coin they have, and Cassim says sorry.
The ending is a calm evening party under the stars. Full list of changes: `docs/books/ali-baba/original.md`, *What the Dino book changed*.

## Why everyone does what they do

- **Ali Baba** is poor and kind. He hides because forty riders are a lot of strangers; he takes just one coin "to show at home" because the
  treasure is not his; he tells his brother because he is kind (as in Lang: "more out of kindness than fear"); he goes looking for Cassim
  because he is his brother. He welcomes the oil seller because he is kind to strangers, and does not know who it is.
- **Morgiana** is the cleverest girl in town. She keeps the secret ("Shh!"), sees that a chalk X on the door is a thieves' trick and makes it
  useless, and picks up the coins so the trail is gone. She peeks into the first jar only because its lid wobbles as she passes on her way
  to fetch her own oil; when it whispers she thinks fast: she answers like the Captain and ties the lids so nobody can come out, with air
  holes so nobody is hurt. She is cheered at the end and makes honey cakes for everyone with her own oil.
- **Cassim** is Ali Baba's big, greedy brother. He takes ten donkeys and twenty sacks because he wants it all ("All mine, all mine!"),
  forgets the word because he is thinking only of gold, loads the sacks onto his donkeys and goes with Ali Baba to show Morgiana his gold
  (so the coin trail leads to Ali Baba's house), and at the end sees what his greed did and gives everything back with a sorry.
- **The Captain** wants the stolen gold back and his secret kept; he is grumpy and sly, never cruel. When the chalk crosses fool him he
  sees Cassim, jingling with gold, knock at Ali Baba's door, then comes back as an oil seller. When the trick fails he leads the
  mules away and the thieves leave for good.
- **Kamal** is the Captain's young helper thief, more silly than bad: he follows the coins, draws the X, gets lost among the X-doors ("Um,
  all of them?") and asks "Is it time yet?" from his jar.
- **Pistachio** (Ali Baba's donkey, never speaks), the other thieves, the mules and the townspeople never speak.

## Refrains and sound words

- `"Open sesame!"`, word for word, on pages 2 (the Captain), 3 (Ali Baba), 6 (Cassim), 8 (Ali Baba) and 17 (Ali Baba). Cassim's wrong words
  on page 7 (`"Open barley! Open wheat! Open rice pudding?"`, Galland's "Orge, ouvre-toi") and his `"Sesame! That's the word!"` on page 8.
- The jar whispers, after Galland's « Est-il temps ? » / « Pas encore, mais bientôt »: `"Is it time yet?" whispered Kamal.` and
  `"Not yet!" whispered Morgiana.` (page 13).
- Sound words, each said once on its page: `Clip-clop, clip-clop!` (1), `Rumble, rumble!` (2 and 3, the same both times), `Plink, plink,
  plink!` (9), `Swish, swish, swish!` (10), `Mmmf!` (15). Farsi uses its own: «تَق تَق», «غُرُمب», «جیرینگ», «ویژ» (see `translations/fa.json`).

## Speakers and animals

Speakers (`book.json` `characters`): Ali Baba, Captain, Cassim, Morgiana, Kamal. All five are people, so all five are in `notAnimals`; none
needs an `animals` entry. The parser reads "said the Captain" as Captain. Pistachio the donkey, the other thieves, the mules and the
townspeople never speak and are not in the cast.

## Voices (Slice 156; `book.json` `cast`)

Genders on purpose: Ali Baba, Cassim, the Captain and Kamal are male; Morgiana is female. No two share a roster id.

- **Ali Baba:** `knight` (a warm, steady grown man, the hero). Male, adult, person; warm, bright.
- **Captain:** `troll` (a gruff, grumbly baddie voice that is never frightening). Male, adult, person; gruff, sly.
- **Cassim:** `giant` (big, deep and loud, for the big, greedy brother). Male, adult, person; gruff, booming.
- **Morgiana:** `princess` (a bright, bold young girl). Female, young, person; bright, bold.
- **Kamal:** `fox` (a quick, sly young helper). Male, young, person; whispery, sly: he is the one character who mostly whispers (pages 9
  and 13), so a whisper slot fits him.

`dump-voices` suggested the Captain on `giant` (with being Giant), Morgiana on `mummy` and Kamal on `princess`; overridden because the Captain
is a man of ordinary size, Morgiana is a girl, not a mother, and Kamal is a boy. Text review (2026-12-06): the Captain moved from `wolf` to
`troll` (wolf is an animal voice and shares Kamal's base voice) and Cassim from `troll` to `giant`. Not yet heard in any language: listen
to the Farsi cast first.

## Names in the Farsi (glossary, `docs/books/fa-glossary.md`)

Every name is written with its vowel marks, the same on every page: Ali Baba «عَلی‌بابا», Morgiana «مَرجانه» (Marjāneh, the name Farsi
tellings use), Cassim «قاسِم», Kamal «کَمال», Pistachio «پِسته»; the Captain is «رئیس دزدها». "Open sesame!" is «کُنجِد، باز شو!» every time.
Cassim's wrong words are «جَو، باز شو! گندم، باز شو! شیربرنج، باز شو؟» (barley marked «جَو» so it is not read «جو», a stream). Jars are
«خُمره». The story opens with «یکی بود، یکی نبود». Suggested Farsi title for `titles.json` (written after `text-approved`): «عَلی‌بابا و چهل
دزد». Listen first to: «کُنجِد», «جَو», «غُرُمب» and «مَرجانه».

## Style

Children's picture book illustration, soft watercolour and coloured pencil, warm gentle colours, simple rounded shapes, no text or letters
anywhere. Portrait 3:4.

## Characters (canonical until a line-up is accepted; then rewrite from the line-up)

**Nobody ever wears a scarf of any kind (owner, 2026-12-02): no headscarf, veil, shawl, kerchief, bandana or turban.** No hat or clothing that reads as religious: no skullcap, prayer cap, kufi, kippah, turban, veil, or any religious clothing or symbol. Men wear
brimmed hats (never a skullcap, round cap or fez); women and girls are bare-headed, with plaits or a bun and ribbons. Original looks only: nothing from Disney's *Aladdin* or
any Ali Baba film (no fez with a tassel, no curly-toed slippers, no genie, no flying carpet, no lamp, no palace, no sabres or daggers).

- **Ali Baba:** a slim man of about forty, a kind smile, a **short, neat black beard**, warm brown skin. A **sand-coloured knee-length tunic
  with two patches** (one blue on the right elbow), a **green cloth belt**, brown baggy trousers, simple brown sandals, and a **brimmed
  brown felt hat**. His prop: a **bundle of sticks tied with rope** on his back (pages 1-3); from page 4 the one gold coin.
- **Morgiana:** his daughter, a girl of about eleven, a head shorter than him; bright, quick eyes, warm brown skin, **two long black plaits
  with yellow ribbon bows**, bare-headed. A **bright orange dress** to the shins with a **sky-blue apron**, brown sandals. Her props: a stick
  of white chalk and a small cloth pouch for the picked-up coins (page 10), her own little clay oil jug (13), a coil of rope (14), a plate of
  honey cakes (18).
- **Cassim:** Ali Baba's big brother, a **big, round man, a head taller and twice as wide** as Ali Baba; a **bushy black beard and big
  curly moustache**, rosy cheeks. A **rich purple robe with shiny gold buttons**, a wide gold belt, red pointed shoes (not curly), and a
  **wide-brimmed purple hat with a gold band**. Gold rings on his fingers. Props: bulging plain cloth sacks (pages 6-8, 17).
- **Cassim's ten donkeys (never speak):** plain brown donkeys with **no blankets** (Pistachio's green blanket tells him apart), at most four
  shown, the line going off the edge. Page 8.
- **The Captain:** a **tall, lean man**, taller than Ali Baba but much thinner than Cassim; a **pointed black beard**, thick bushy eyebrows, a
  sly half-smile, never teeth. A **red waistcoat** over a black shirt, black baggy trousers, black boots and a **wide-brimmed black hat** with
  a low crown. **No weapon of any kind.** **Disguise** (pages 12-15): the same red waistcoat under a **long plain brown cloak** (a cloak,
  never a scarf), a **floppy orange wide-brimmed hat** pulled low and a **fake curly grey beard** over his own; on page 16 the disguise is
  gone (the fake beard dangles from his hand).
- **Kamal:** a **small, skinny young thief**, shorter than Ali Baba; big ears, a **thin curly moustache**, a cheeky grin. A grey tunic,
  patched brown trousers, bare feet, and a **floppy peaked green cap** (the only green cap among the thieves: it tells him apart). No weapon.
- **The other thieves (never speak):** men of different shapes, beards and heights in **dark grey and brown tunics** and **brimmed brown
  hats** (never green); no masks, no weapons, no scarves. Shown at most about eight at once; the rest are "behind the dust cloud" or inside
  their jars.
- **Pistachio (Ali Baba's donkey, never speaks):** a small, soft grey donkey with a white muzzle, big ears, and a **pale pistachio-green
  saddle blanket**. Pages 1, 3, 4, 18, cover and back cover.
- **The mules and the jars:** sturdy brown mules, two **big round terracotta clay jars** on each (a jar is as tall as Morgiana), each jar
  with a **round wooden lid**; from page 14 every lid is tied down with rope crossing over it and has **one small round air hole** in the
  middle. The last jar is a little different: it has a dark oily drip on its side.
- **Townspeople (pages 16-18, never speak):** a baker woman (round, rosy, grey bun with a flower in it, yellow dress, bare-headed), an old
  man with a white beard and a brown brimmed hat, a boy in a red tunic, a woman with black plaits in a teal dress. No scarves or veils on anyone.

## Places (the same in every picture)

- **The forest and the big rock:** a sunny wood of tall leafy trees and a path; a **huge, smooth grey rock** at the foot of a hill with bushes
  round it. When open, a **round stone door rolls aside** showing a warm golden glow inside. No carving, symbols or writing on the rock.
  Pages 1-3, 8, cover.
- **The cave:** a big round cave lit by a **sunbeam from a hole in the roof**; **heaps of gold coins**, open chests of colourful jewels and
  rolls of shiny silk (red, blue, green), cloth sacks. No weapons, skulls or bones. Pages 4, 6, 7, 17.
- **Ali Baba's house:** a small whitewashed mud-brick house with a flat roof and a **blue wooden door**; inside one cosy room with a low
  table, cushions and a wide window. Page 5.
- **The street:** a narrow lane of whitewashed houses, each with a **wooden door of its own colour** (Ali Baba's is blue); pigeons on the
  roofs. The chalk mark is **two crossed white chalk lines, as big as a hand**, the only mark ever drawn; no letters. Pages 9-11.
- **The yard:** Ali Baba's walled courtyard behind his gate, a fig tree, a stone bench, the back door of the house and a small wooden
  store-room door in the corner. Pages 12-15 and 18,
  back cover.
- **The town gate:** a big arched mud-brick gate in the town wall, the road leading out to rolling golden hills. Page 16.

## Picture plan

Every page: **the bottom 32% is scene, every character whole above 68%** (the scene there is path, grass, cave floor with coins, the lane's
cobbles or the yard's paving, never a plain empty strip). No text, letters, words, sound effects or writing anywhere ("Rumble", "Plink",
"Swish", "Mmmf" are never drawn; the chalk mark is two crossed lines, never a letter). No weapons, no fire, flames, lamps or candles, no blood,
no skulls. Nobody wears a scarf, veil, shawl, bandana or turban. Every picture is new.

| Page | One action (who, count, where, when) | Picture |
| --- | --- | --- |
| Cover | Sunny morning at the big rock: the round stone door stands rolled aside with a warm golden glow and a few glinting coins inside; Ali Baba (1) and Morgiana (1) peek in side by side, smiling in wonder, Pistachio (1) peeking over their shoulders. 3 characters | new |
| 1 | Morning, the forest path: Ali Baba (1), his bundle of sticks on his back, climbs a tall tree; Pistachio (1) looks up at him from the path; far down the path a small dust cloud. 2 characters | new |
| 2 | Morning, at the big rock: the Captain (1) stands before the rock with one hand raised as the round door rolls open; seven thieves (7, Kamal among them in his green cap) carry sacks behind him; their horses wait half hidden in a dust cloud behind them; at the left edge Ali Baba (1) peeks out of the leaves of a tree. 9 characters plus the horses in the dust | new |
| 3 | Late morning, at the big rock: Ali Baba (1) stands before it, both hands cupped round his mouth, as the round door rolls open; Pistachio (1) peeks out from behind him. 2 characters | new |
| 4 | Late morning, inside the cave: Ali Baba (1) holds up one gold coin between finger and thumb, mouth open in a "wow", among heaps of gold, jewel chests and silk rolls in the sunbeam; Pistachio (1) peeks in at the open door behind. 2 characters | new |
| 5 | Evening, inside Ali Baba's house, glow of sunset through the window: Ali Baba (1) holds the gold coin out on his open palm; Cassim (1) leans in, eyes as round as plates; Morgiana (1) beside them, a finger on her lips. No lamp. 3 characters | new |
| 6 | Morning, inside the cave: Cassim (1) shovels gold coins into a sack with both arms, a greedy grin, jewels poking out of his pockets, bulging sacks all round him. 1 character | new |
| 7 | Afternoon, inside the cave, the round door shut behind: Cassim (1) sits on his pile of bulging sacks, arms folded, cheeks puffed in a grumpy huff. 1 character | new |
| 8 | Night, moonlight, at the big rock: the round door stands open; Cassim (1), laughing with relief, heaves a bulging sack onto the back of one of his donkeys; Ali Baba (1) beside the door, smiling; a line of Cassim's plain brown donkeys (4 shown, sacks already on their backs, the line going off the edge) waits on the path. 2 characters plus 4 donkeys | new |
| 9 | Morning, the lane outside Ali Baba's blue door: Kamal (1) draws two big crossed chalk lines on the door, a sly grin; behind him a trail of gold coins on the cobbles leads up to it. 1 character (pigeons on the roof as scenery) | new |
| 10 | Morning, the lane: Morgiana (1) draws the same crossed chalk lines on a neighbour's yellow door; behind her every door down the lane already has its chalk cross, and the cobbles are clear of coins; a small cloth pouch of picked-up coins hangs from her apron. 1 character (pigeons on the roofs as scenery) | new |
| 11 | Night, the moonlit lane: the Captain (1, his own clothes) scratches his head under his wide-brimmed black hat; Kamal (1) shrugs with both palms up; every door has a chalk cross. 2 characters | new |
| 12 | Evening, at Ali Baba's gate: the Captain in his disguise (1: floppy orange hat, fake curly grey beard, brown cloak) bows politely; Ali Baba (1) welcomes him with open arms; behind them a line of mules (4 shown, 2 big jars each, the line going off the edge). 2 characters plus 4 mules | new |
| 13 | Night, moonlight, the yard: Morgiana (1) lifts the lid of the first big jar a little and peeks in, her other hand cupped to her mouth to answer; her own little oil jug stands at her feet; inside the dark jar only the top of Kamal's (1) green cap shows; the store-room door behind her. 2 characters (the other jars stand closed around them) | new |
| 14 | Night, moonlight, the yard: Morgiana (1) ties a rope tight over the wooden lid of a big jar; a row of jars stands behind her, every lid already tied, each with one small air hole; a coil of rope at her feet. 1 character | new |
| 15 | Midnight, moonlight, the yard: the Captain in his disguise (1) stands among the jars, arms flung out, mouth open in surprise, as the tied jars wiggle and wobble; Morgiana (1), hands on hips, and Ali Baba (1) stand in the open back door of the house. 3 characters | new |
| 16 | Morning, the town gate: Ali Baba (1) points out through the gate; the grumpy Captain (1, his own clothes and wide-brimmed black hat, the fake beard dangling from his hand) leads the line of mules (3 shown) with tied jars out onto the road; Morgiana (1) and the baker woman (1) and the boy in red (1) watch from beside the gate. 5 characters plus 3 mules | new |
| 17 | Day, inside the cave: Cassim (1), head bowed in a sorry face, tips a bulging sack back onto the cave's big heap of gold, coins pouring out; Ali Baba (1) smiles with a hand on his shoulder; Morgiana (1) beside them; behind, the old man (1) carries out a rolled rug and the woman in teal (1) a silver pot. 5 characters | new |
| 18 | Evening, dusk, the yard, the first stars coming out: Morgiana (1) passes round a plate of honey cakes; Ali Baba (1) raises a cup and cheers; Cassim (1) and the baker woman (1) smile on the stone bench; Pistachio (1) nibbles a cake. No lamps or lanterns. 5 characters | new |
| Back cover | Bedtime style (`prompts.md`), an epilogue in Ali Baba's yard: the whitewashed house wall with its blue back door and the fig tree fills the picture, paving to the bottom edge, a soft dusk sky with a few small stars and a pale crescent moon only above the roof (top quarter); an empty plate with a few honey-cake crumbs rests on the stone bench by the wall; at the bottom-left corner Pistachio (1) lies asleep and Morgiana (1) sleeps leaning against him, both wholly inside the bottom fifth; the middle third is the plain wall, open for the credit lines. 2 characters, no words | new |

Check (dino-storytelling section 4):

- [x] Every page's picture differs from its neighbours (place, action or who is there).
- [x] No page needs two pictures.
- [x] Every character, whole (feet, tails and held things included), and the action fit in the top 68% of a 3:4 portrait picture (the prompt asks for 32% free at the bottom; the picture check passes at 27%).
- [x] Each character's look is fixed in the line-up, not invented per page.

The last item is ticked for the plan: every look is fixed in the character lines above, and the illustrator draws one line-up from them
(Ali Baba, Morgiana, Cassim, the Captain in his own clothes and in disguise, Kamal, two other thieves, Pistachio, a mule with two jars, the
four townspeople) before any page.

Notes for the illustrator:

- **No scarves, turbans or veils on anyone.** In this setting Gemini adds them by default: every prompt says "nobody wears a headscarf,
  veil, turban, shawl, scarf or bandana; the men wear brimmed hats as described (Kamal a floppy peaked cap); no skullcap, prayer cap, kufi, kippah, turban, veil, or any religious clothing or symbol; the women and girls are bare-headed, with plaits
  or a bun". Check every picture for it.
- **No weapons:** every prompt says "no swords, sabres, daggers, knives or weapons of any kind". The thieves are funny and a bit silly, never
  scary: "nobody is scared, a friendly picture-book scene".
- Pages 6 and 7 share the cave: 6 is greedy and busy (shovelling, sunbeam), 7 is still and grumpy (sitting, door shut, softer afternoon
  light). Pages 13-15 share the moonlit yard: one lid lifted (13), lids tied (14), the Captain and the wobbling jars (15).
- The thieves inside the jars are never seen after page 13 (on 13 only the top of Kamal's green cap shows inside the dark jar). The jars wobble (show little motion lines
  only if they are not letters); the lids are tied and each has one air hole.
- Pages 9-11: the chalk mark is "two crossed white chalk lines on the door", never the letter X or any other letter.
- Counts: ask for "exactly N characters, each appearing once" with the table's count; on page 2 the extra horses are "half hidden in a dust
  cloud" and on pages 12 and 16 the mules are counted apart ("plus N mules").
- Small scenes (pages 6, 7, 9, 10, 14): if Gemini refuses, add pigeons on the roofs or a sparrow in the fig tree as scenery, never another
  person.

## Check results

(none yet: no pictures drawn)
