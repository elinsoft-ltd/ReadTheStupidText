# Farsi glossary for Dino books

The `dino-story-writer` uses this list for every Farsi translation, and adds to it in the same round (owner,
2026-11-30: "any name in the story, should be added to the glossary so it would be read correctly").

- **Names** (people, animals, places) are written with their vowel marks, the same way on every page of every book.
  The voice cannot guess an unmarked name: it misreads «سندباد». The vowels follow how Farsi speakers say the name,
  never the English or Arabic spelling (Sinbad is «سَندباد», Sandbād).
- **Words** are everyday Farsi, never an Arabic or bookish word a child doesn't say. A word the owner corrects goes
  in the words table with the word it replaces.
- **A word the voice says wrong while its spelling is right** goes into `tools/dino/premade-audio/say-words.json` the same turn, never into one book's `say`; its book spelling stays (README there). **Another spelling never fixes a word the voice keeps getting wrong** (eight spellings of «شالاپ» failed, Slice 809): the word gets a kept recording there and is cut into the line.
- **A word forbidden in every book** also gets an entry in `fa-forbidden.json` in the same round (the book check reads that file, not this one).

## Names

| English | Farsi (as written in the book) | Sounds like | Books |
|---|---|---|---|
| Sinbad | سَندباد | Sandbād | sinbad-and-the-roc (owner, 2026-11-30: "sandbaad is how it is read in farsi", not Sindbād) |
| Hasan | حَسَن | Hasan | sinbad-and-the-roc |
| Roc (the giant bird) | رُخ | Rokh | sinbad-and-the-roc |
| Baghdad | بَغداد | Baghdād | sinbad-and-the-roc, ali-cogia |
| Freddy (the fox) | فِرِدی | Feredi | freddy-and-the-slipper; unmarked «فردی» was read "fari" (owner, 2026-12-20: "the names should have been in the glossary and should have been written with proper pronounciation") |
| Jack | جَک | Jak | jack-and-the-beanstalk (marked 2026-12-20 under the same rule) |
| Ant (the ant who speaks) | مورچه | Murcheh | ant-and-grasshopper (no short vowel to mark; the ants together are «مورچه‌ها»; Grasshopper calls her «مورچه جون») |
| Grasshopper | مَلَخ | Malakh | ant-and-grasshopper ("grasshopper's promise" is «قولِ مَلَخی») |
| Pancake Polly | پُولی پَنکِیکی | Poli Pankeyki | love-from-seagull-island, x-marks-the-treasure (marked there 2026-12-20; short «پُولی»). x-marks-the-treasure writes it joined, «پُولی‌پَنکِیکی»: with a space the voice stops in the middle, "Polly, pancaky" (owner, 2026-12-20: "its one word") |
| Kathryn | کاتْرین | Kātrin | love-from-seagull-island, x-marks-the-treasure (marked there 2026-12-20) |
| Golbaghali (the cat) | گُل‌باقالی | Gol-bāghāli | gol-baghali-cat (one word with a zero-width non-joiner, as the cat's name; English spelling "Golbaghali", owner 2026-12-01) |
| Ali Baba | عَلی‌بابا | Ali Bābā | ali-baba (one word with a zero-width non-joiner, as Farsi writes the tale's name) |
| Morgiana | مَرجانه | Marjāneh | ali-baba (the name Farsi tellings of the tale use; never «مورگیانا») |
| Cassim | قاسِم | Ghāsem | ali-baba (the Farsi form of Galland's Cassim) |
| Kamal (a thief) | کَمال | Kamāl | ali-baba |
| Pistachio (Ali Baba's donkey) | پِسته | Pesteh | ali-baba |
| the Captain (of the Forty Thieves) | رئیس دزدها | Ra'is-e dozdhā | ali-baba (Morgiana calls him «آقای رئیس» in her quote) |
| Baba Mustafa (the old cobbler) | بابا مُصطَفی | Bābā Mostafā | ali-baba (the cobbler is «پینه‌دوز»; no ezafe after the name: «بابا مُصطَفی، پیرمردِ پینه‌دوز») |
| the chief of the town guards | داروغه | Dārugheh | ali-baba (owner, 2026-12-07; his men are «نگهبان‌ها») |
| Seagull (the series' heroine) | مُرغ دریایی | Morgh-e daryāyi | destination-seagull-island (marked from this book on; love-from-seagull-island and happy-birthday-seagull write it unmarked); the same word for a seagull («این مُرغ دریایی کوچولو») |
| Seagull Island | جزیره‌ی مُرغای دریایی | Jazire-ye morghā-ye daryāyi | destination-seagull-island (spoken plural «مُرغای», as love-from-seagull-island) |
| Granny Seagull / Grampy Seagull (the mum's parents) | مامان‌بزرگ مُرغ دریایی / بابابزرگ مُرغ دریایی | Māmān-bozorg / Bābā-bozorg | love-from-seagull-island, destination-seagull-island (short «مامان‌بزرگ»، «بابابزرگ») |
| Grandma Seagull / Grandpa Seagull (the dad's parents) | مادرجون مُرغ دریایی / آقاجون مُرغ دریایی | Mādar-jun / Āghā-jun | love-from-seagull-island, destination-seagull-island (short «مادرجون»، «آقاجون»; must differ from Granny and Grampy). Two of them together are written with both names in full: «مادرجون مُرغ دریایی و آقاجون مُرغ دریایی», «مامان‌بزرگ مُرغ دریایی و بابابزرگ مُرغ دریایی», never «مادرجون و آقاجون مُرغ دریایی» (the voice reads Āghā-jun-e, an ezafe; owner, 2026-12-15). A line that starts with «آقاجون مُرغ دریایی» may be read as a call, «آقاجون! مُرغ دریایی...»: put a word before it («بعد آقاجون مُرغ دریایی ...»; owner, 2026-12-15, page 12) |
| Uncle Seagull | عمو مُرغ دریایی | Amu | destination-seagull-island (plural «عموها») |
| Auntie Seagull | خاله مُرغ دریایی | Khāle | destination-seagull-island (plural «خاله‌ها») |
| Cousin Seagull (the little boy cousin who speaks) | پسرعمو کوچولو | Pesar-amu kuchulu | destination-seagull-island ("a little cousin" is «یه پسرعموی کوچولو»; the cousins together are «پسرعموها و دخترخاله‌ها», Farsi has no one word for cousin) |
| Muffin the Puffin | مافین پافین کوچولو | Māfin, pāfin-e kuchulu | happy-birthday-seagull («مافین، پافین کوچولو»), destination-seagull-island |
| Bobby Breadcrumbs | بابی خُرده‌نون | Bābi Khorde-nun | happy-birthday-seagull (written unmarked there), destination-seagull-island |
| Izzy / Billy | ایزی / بیلی | Izi / Bili | happy-birthday-seagull, destination-seagull-island |
| Donkey (the musician) | اُلاغ | Olāgh | bremen-town-musicians; called by name it is «اُلاغ جون» («چی می‌بینی، اُلاغ جون؟»), never a bare «اُلاغ!», which is a Farsi insult |
| Dog (the musician) | سَگ | Sag | bremen-town-musicians |
| Cat (the musician) | گُربه | Gorbeh | bremen-town-musicians (Donkey calls her «سبیلوی پیر», "old whisker-cleaner") |
| Rooster (the musician) | خُروس | Khorus | bremen-town-musicians |
| Red-comb (Donkey's name for Rooster) | تاج‌قِرمِز | Tāj-ghermez | bremen-town-musicians |
| Bremen (the town) | بْرِمِن | Bremen (b-re-men: a sukun on the ب, so the first syllable is "Bre") | bremen-town-musicians (a town musician is «نوازنده‌ی شهر»); never «بِرمِن», which is read "Ber-men" (owner, 2026-12-17) |
| the Robber (the robber sent back) | دُزده | Dozdeh | bremen-town-musicians |
| the Captain (of the robbers) | رئیس دزدها | Ra'is-e dozdhā | bremen-town-musicians, as in ali-baba; the Robber calls him «رئیس!» |
| the Fisherman | ماهیگیر | Māhigir | fisherman-and-jinni |
| the Jinni | غول | Ghul | fisherman-and-jinni (never «جن», a scary spirit of belief, or «عفریت», Arabic and bookish; Farsi children know a genie as «غول»; "a jinni" in the narration is «یه غول») |
| the Sultan | سُلطان | Soltān | fisherman-and-jinni |
| Ali Cogia | خواجه عَلی | Khāje Ali | ali-cogia (Galland's "Cogia" is the Persian «خواجه», the و silent; in Farsi the title comes first, never «عَلی خواجه» (owner, 2026-12-17); always the two words together, no ezafe between them) |
| Bahram (Ali Cogia's greedy friend) | بَهرام | Bahrām | ali-cogia |
| Shirin (Bahram's wife) | شیرین | Shirin | ali-cogia |
| Babak (the boy who plays judge) | بابَک | Bābak | ali-cogia |
| Tara (the girl, the pretend olive seller) | تارا | Tārā | ali-cogia |
| the King (in place of the Caliph) | پادشاه | Pādeshāh | ali-cogia |
| Cairo | قاهِره | Ghāhere | ali-cogia |
| India | هِند | Hend | ali-cogia |
| Egypt | مِصر | Mesr | ali-cogia («اَهرامِ مِصر», the pyramids) |
| the Nile | رودِ نیل | Rud-e Nil | ali-cogia (the river is «رودِ نیل» with its ezafe; «نیل» has no short vowel to mark) |
| the jar (of olives) | خُمره | Khomre | ali-cogia (spoken ezafe «خُمره‌ی زیتون»; «خُمره‌ت» for "your jar") |
| Damascus | دَمِشق | Dameshgh | ali-cogia (fatha on the «د», kasra on the «م»; never «دِمَشق» "Demeshgh", owner, 2026-12-17) |
| Mosul | موصِل | Mosel | ali-cogia |
| Persia | ایران | Irān | ali-cogia (the plain Farsi name of the country, no vowel mark needed) |
| the vizier | وزیر | Vazir | ali-cogia (the King's helper; «وزیرش» "his vizier") |
| the servant | خدمتکار | Khedmatkār | ali-cogia |
| the inn | کاروان‌سرا | Kārvānsarā | ali-cogia (an old travellers' inn; plain Farsi, never «مسافرخونه» here) |
| the lamp | چراغ | Cherāgh | ali-cogia |
| Crow (the thirsty crow) | کَلاغ | Kalāgh | crow-and-pitcher (the same word as in fox-and-crow, another crow; never «زاغ») |
| the pitcher | کوزه | Kuzeh | crow-and-pitcher (title «کَلاغ و کوزه»; no short vowel to mark) |
| the Man (the father) | بابا | Bābā | man-boy-and-donkey (what a child calls him; never the stiff «مَرد») |
| the Boy (his son) | پسر کوچولو | Pesar kuchulu | man-boy-and-donkey |
| the Donkey | اُلاغ | Olāgh | man-boy-and-donkey (as in bremen-town-musicians; the Boy calls him «اُلاغ جون») |
| Grandpa (one of the old men on the road) | پیرمرد | Pir-mard | man-boy-and-donkey (first «یکی از پیرمردا»; not «بابابزرگ», he is not the Boy's) |
| the Townsman | آقاهه | Āghāhe | man-boy-and-donkey (first «یه آقایی») |
| the Emperor | پادشاه | Pādeshāh | emperors-new-clothes (the tale's usual Farsi name is «لباس جدید پادشاه»; never «امپراتور» here; people talking to him say «قُربان») |
| the Minister | وزیر | Vazir | emperors-new-clothes («وزیرِ پیر», "the old Minister"; as in ali-cogia) |
| the Councillor | مُشاوِر | Moshāver | emperors-new-clothes (the voice reads "mooshavir"; every line with it has a `say` with «مُشآوِر», the owner's pick, 2026-12-30) |
| Snip (the tall trickster) | چیک | Chik | emperors-new-clothes (from «چیک چیک», the sound of scissors) |
| Snap (the short trickster) | چاک | Chāk | emperors-new-clothes (the two together: «چیک و چاک») |
| Dad (in the crowd) | بابا | Bābā | emperors-new-clothes |
| Crow | کَلاغ | Kalāgh | fox-and-crow (the everyday word; never «زاغ» or «زاغک», the bookish word of the schoolbook poem; Fox's sweet talk calls her «کَلاغ جون», his good morning «کَلاغ خانوم») |
| Fox (the sly fox) | روباه | Rubāh | fox-and-crow (no short vowel to mark; the same word as in gingerbread-man) |
| the Queen of all the Birds | مَلِکه‌ی همه‌ی پرنده‌ها | Maleke-ye hame-ye parande-hā | fox-and-crow (marked so the voice says "maleke", queen) |
| the North Wind | بادِ شُمال | Bād-e shomāl | north-wind-and-sun (the spoken "shomāl", with the damma) |
| Boreas | بورِئاس | Bore'ās | north-wind-and-sun (the North Wind's name in Greek myth) |
| Phoebus | فِبوس | Febus | north-wind-and-sun (the Sun's name in Greek myth) |
| Iris | ایریس | Iris | north-wind-and-sun (the rainbow in Greek myth) |
| the Sun (the character) | خورشید | Khorshid | north-wind-and-sun (no short vowel to mark; the «و» is silent) |
| the Traveller | مُسافِر | Mosāfer | north-wind-and-sun |
| Hans | هانس | Hāns | elves-and-shoemaker, hans-in-luck (no short vowel to mark; two different men; the title is «هانسِ خوش‌شانس») |
| the Master (Hans's employer) | اَرباب | Arbāb | hans-in-luck |
| the Rider | سَوارکار | Savārkār | hans-in-luck |
| the Farmer | کِشاوَرز | Keshāvarz | hans-in-luck |
| the Butcher | قَصّاب | Ghassāb | hans-in-luck |
| the Boy (the lad with the goose) | پسره | Pesare | hans-in-luck (first «یه پسره»; a lad, not «پسر کوچولو») |
| the Grinder (the travelling scissors-grinder) | چاقوتیزکُن | Chāghu-tiz-kon | hans-in-luck (one word with no space, after the street call of the knife-sharpener; his grindstone is «سنگِ چاقوتیزکُنی») |
| the Mayor (the head of an old village) | کَدخُدا | Kadkhodā | hans-in-luck |
| the Fisherman (another one) | ماهیگیر | Māhigir | fisherman-and-his-wife (the same word as in fisherman-and-jinni, another man; title «ماهیگیر و زَنِش») |
| Ilsabil (the Fisherman's wife) | ایلْزابیل | Ilzābil | fisherman-and-his-wife (sukun on the «ل»; German says the s as z; "good Ilsabil" in the verse is «ایلْزابیلِ نازنین») |
| the Flounder | ماهی | Māhi | fisherman-and-his-wife («یه ماهیِ پَهنِ گُنده» when he is caught; children don't know «کَفشَک‌ماهی»; never «سفره‌ماهی», a ray) |
| the Boy (who looks after the sheep) | چوپان کوچولو | Chupān kuchulu | boy-who-cried-wolf (no short vowel to mark; the title is «چوپانِ دروغگو», the tale's name in Iran, with the kasra) |
| the Wolf | گُرگ | Gorg | boy-who-cried-wolf (marked from this book on; three-little-pigs and red-riding-hood write it unmarked) |
| the Farmer | کِشاورز | Keshāvarz | boy-who-cried-wolf |
| the Baker | خانوم نونوا | Khānum Nunvā | boy-who-cried-wolf |
| the Old Man (of the village) | پیرمرد | Pir-mard | boy-who-cried-wolf |
| the villagers | مَردُمِ روستا | Mardom-e rustā | boy-who-cried-wolf |
| the little lamb | بَرّه کوچولو | Barre kuchulu | boy-who-cried-wolf |
| the Girl (with the magic pot) | دُختَر کوچولو | Dokhtar kuchulu | magic-porridge-pot (no ezafe between the two words; "a little girl" is «یه دُختَر کوچولوی مهربون») |
| Mother (the Girl's mum) | مامان | Māmān | magic-porridge-pot («مامانِش» "her mother"; no short vowel to mark in «مامان») |
| the Old Woman (in the forest) | پیرزَن | Pir-zan | magic-porridge-pot (first «یه پیرزَن») |
| the little pot | دیگ کوچولو | Dig kuchulu | magic-porridge-pot (no ezafe, as a name; "a magic pot" is «یه دیگِ جادویی», which is also the book's title) |
## Words

| English | Use | Never | Why |
|---|---|---|---|
| sat someone down ("neshund") | نِشوند («نِشوند پشتِ سرِش») | an unmarked «نشوند» | unmarked it can read "nashavand"; it must be "neshund" (review, man-boy-and-donkey page 7, 2026-12-29; not yet heard) |
| shook himself dry ("tekund") | تِکوند («خودِشو تِکوند») | an unmarked «تکوند» | marked so the voice says "tekund" (review, man-boy-and-donkey page 14, 2026-12-29; not yet heard) |
| clip-clop (hooves) | «تَلَق تُلوق» | an unmarked «تلق تلوق» | marked so the voice says talagh tolugh; rhymes with «شُلوغ» (writer, man-boy-and-donkey, 2026-12-29; not yet heard) |
| Hee-haw! (a donkey) | «عَرعَر!» | an unmarked «عرعر» | the everyday word, as «عَرعَر کرد» in bremen-town-musicians (writer, man-boy-and-donkey, 2026-12-29; not yet heard) |
| "People will always talk" | the saying «دَرِ دروازه رو می‌شه بست، ولی دَهَنِ مردمو نمی‌شه!» | a word-for-word copy | the Farsi saying with the same meaning (writer, man-boy-and-donkey, 2026-12-29; not yet heard) |
| upside down | کَلّه‌پا | an unmarked «کله‌پا» | same word as «کَلّه», which was read "kole" (writer, man-boy-and-donkey, 2026-12-29; not yet heard) |
| sailor | ملوان | بحری | «بحری» is not Farsi (owner, 2026-11-30) |
| grill, barbecue ("manghal") | مَنقَل | منقل | unmarked it is read "monghal"; it must be "manghal" (owner, 2026-12-20, freddy-and-the-slipper pages 7, 8 and 9) |
| spit ("tof"; "spat it out" is "tofesh kard") | تُف، «تُفِش کرد بیرون» | تف، تفش | unmarked «تفش» is read "tafash"; it must be "tof" (owner, 2026-12-20, freddy-and-the-slipper page 10) |
| stew ("khoresht") | خورِشت | خورش | «خورش» was read "khorshid"; "khoresht" is the better word (owner, 2026-12-20, freddy-and-the-slipper page 14; also changed in destination-seagull-island) |
| "X marks the treasure!" (the map's cross) | «ضربدر جای گنج رو مشخص کرده!»; as the book's title «ایکس جای گنج رو نشون می‌ده!» | «... یعنی گنج» | "marks" is not «یعنی» (owner, 2026-12-20, x-marks-the-treasure title and page 2) |
| Yo ho, yo ho! (the pirates' song) | «یُ هُ، یُ هُ!» | «یو هو» | «یو هو» is read "yoo hoo"; it must be "yo ho" (owner, 2026-12-20, x-marks-the-treasure page 5; happy-birthday-seagull still writes «یو هو») |
| far, far away ("doore door") | دورِ دور | دور دور | without the kasra it is read "door door" (owner, 2026-12-20, x-marks-the-treasure page 6) |
| rustle, rustle (leaves, paper; "khesh khesh") | خِش خِش | خش خش | unmarked it is read "khosh khosh" or "khash khash"; always with the kasra (owner, 2026-12-21, jack-and-the-beanstalk page 5; x-marks-the-treasure fixed too; little-red-hen and ugly-duckling still write «خش خش») |
| hen (the bird, "morgh") | مُرغ, e.g. «مُرغ کوچولو» | مرغ | unmarked «مرغ کوچولوی» came out as a made-up word (owner, 2026-12-21, jack-and-the-beanstalk page 5) |
| "even X too" after a name ending in «ی» ("Shiri-am") | «حتی شیری‌اَم» | «حتی شیری هم» | read "shiram", the «ی» is lost (owner, 2026-12-21, jack-and-the-beanstalk page 4) |
| a spoken line whose English ends with a comma before "said X" | ends with a full stop in Farsi: «قدم به قدم.» | «قدم به قدم،» | in Farsi the speaker line comes first, so the spoken words end the sentence (owner, 2026-12-21: "sentence should not end with ,") |
| a word said on its own before «عزیزم» ("Stew, my dear!") | «خورِشتْ، عزیزم!» (sukun on the last letter and a comma) | «خورِشت، عزیزم!» | without the sukun the voice joins them: "khoreshte azizam" (owner, 2026-12-21, freddy-and-the-slipper page 14) |
| phoenix | قُقنوس | سیمرغ | the owner wants the real word, explained once: «قُقنوسی، مَلِکه‌ی همه‌ی پرنده‌ها» (owner, 2026-12-29, fox-and-crow page 8) |
| felt very silly | «خیلی احساسِ نادانی کرد» | «خیلی خجالت کشید» | «خجالت کشید» is "was embarrassed", a wrong translation (owner, 2026-12-29, fox-and-crow page 13) |
| "You should save some too!" (advice to a friend) | «تو‌اَم بهتره ذخیره کنی!» | «تو هم یه‌کم جمع کن!» | said the way people speak: "to'am behtare zakhire koni" (owner, 2026-12-29, ant-and-grasshopper page 3) |
| scolding someone who had fun and did not think ahead | the saying «جیک‌جیکِ مَستونِت بود، فکرِ زِمِستونِت بود؟» | a word-for-word "you sang, now dance" | the Farsi saying carries the point: not thinking of the future, not the singing (owner, 2026-12-29, ant-and-grasshopper page 12) |
| a noun followed by its own "is ..." («روز درازه», "the day is long") | «روزْ درازه» (sukun on the noun's last letter) | «روز درازه» | without the sukun the voice joins them: "rooze deraze" instead of "rooz deraze" (owner, 2026-12-29, ant-and-grasshopper pages 2 and 5) |
| "sang X, so loud that ..." | «غول اون‌قدر بلند خوند، که همه‌ی پرنده‌ها ...» | «غول خوند، اون‌قدر بلند که ...» | word-for-word order is a bad Farsi sentence (owner, 2026-12-21, jack-and-the-beanstalk page 8) |
| head (spoken "kalle") | کَلّه («کَلّه‌ی قرمز پشمالو») | کله | without the marks the voice reads "kole"; it must be "kalle" (owner, 2026-12-20, freddy-and-the-slipper page 1) |
| Sir / Your Majesty (address to a king) | قُربان | قربان | the damma on the «ق» gives "ghorbaan" (owner, 2026-12-17) |
| hurrying, running back ("davoon davoon") | دَوون‌دَوون | دوون‌دوون | the vowel mark on each «د» gives "davoon"; without it the voice reads it wrong (owner, 2026-12-17) |
| himself / herself (spoken "khodesh") | خودِش | خودش | without the kasra the voice reads "khodash"; it must be "khodesh" (owner, 2026-12-17) |
| hidden, secret (a place: a lake, a cave) | پنهان («یه دریاچه‌ی پنهان بود») | «قایمکی» («دریاچه‌ی قایمکی») | "we say ye daryacheye penhan bood" (owner, 2026-12-17, fisherman-and-jinni) |
| Splash! (water, a net thrown in, wading) | «شالاپ» ("shaalaap"; doubled «شالاپ‌شالاپ»), in every book, cut in from a kept recording, never the voice's own take (`say-words.json`, Slice 809) | «شَلَپ» / «شلپ» in any spelling | "everywhere instead of saying شَلَپ you should use Shaalaap" (owner, 2026-12-17); corrected again on 2026-12-18 in three-little-pigs page 14, gingerbread-man page 9 and billy-goats-gruff page 9 |
| swish, swish (waves, a soft swishing sound) | «شششش... شششش» (a sound, not a word) | a made-up word such as «شُرشُر» | owner, 2026-12-17 (fisherman-and-jinni; the same mistake was in goldilocks) |
| your X / X you after a consonant (spoken "-et": "tooret", "dastet", "āzādet") | the kasra before «ت»: «تورِت»، «دستِت»، «خودِت»، «آزادِت کردم» | «تورت»، «دستت»، «خودت» | without the kasra the voice reads "-at" ("toorat"); it must be "-et" (owner, 2026-12-17). After a vowel («پات») or a silent «ه» («خُمره‌ت») no mark |
| "I did so!" (answering a doubt, "you never did") | «چرا!» then the plain claim: «چرا! جا شدم! نگاه کن!» | a word-for-word insist such as «جا شدم که شدم!» | not natural; Farsi answers a negative doubt with «چرا» (owner, 2026-12-17) |
| verb + "him / her / it" after a consonant (spoken "-esh": "biyaresh", "bordesh", "roshanesh kon") | the kasra before «ش»: «بیارِش»، «بردِش»، «فرستادِش»، «روشنِش کنه» | «بیارش»، «بردش» | without the kasra the voice reads "-ash" ("biyarash"); it must be "-esh" (owner, 2026-12-17). «ازش» and after a vowel need no mark |
| a rooster's crow, Cock-a-doodle-doo | قوقولی قوقول (ghooghooli ghooghool; "your crowing" «قوقولی قوقولت») | «قوقولی قوقو» | in every Dino book (owner, 2026-12-17, bremen-town-musicians) |
| a dog barked, barking | هاپ‌هاپ کرد (sag haap haap kard; after a noun with the comma: «سَگ، هاپ‌هاپ کرد») | «پارس کرد» | in every Dino book (owner, 2026-12-17, bremen-town-musicians) |
| tiptoe, tiptoed | پاورچین پاورچین | «رو نوکِ پا» | in every Dino book (owner, 2026-12-17, bremen-town-musicians) |
| a door or window flies open and bangs (bang, clack) | چارطاق وا شد و تَق‌تَق خورد به دیوارا; push «هُل دادن» (with the «ُ», never read as «هِل», cardamom) | «شیشه‌ها جرینگ‌جرینگ ریختن» when nothing breaks | bremen-town-musicians: the window swings open, nothing breaks (owner, 2026-12-18) |
| too soon, very soon | خیلی زود | «زیادی زود» | «زیادی زود» is not how people talk (owner, 2026-12-17, bremen-town-musicians) |
| any idiom or simile ("a face like three rainy days", "goes right through me", "scared out of our wits") | its meaning, said the way Farsi speakers say it: «با یه قیافه‌ی گرفته و دَمَغ»، «گوشمو کَر کرد»، «الکی می‌ترسیدیم» | a word-for-word copy («قیافه‌ی عینِ سه روزِ بارونی») | idioms and similes are translated by meaning, never word for word (owner, 2026-12-17, bremen-town-musicians); a tale's closing formula becomes the Farsi one («قصه‌ی ما به سر رسید، کلاغه به خونه‌ش نرسید») |
| lots and lots of people | یه عالَمه آدم | «کلی کلی آدم» | the owner's word for a crowd (destination-seagull-island, 2026-12-15); «کلی کلی پسرعمو» for cousins stayed |
| pillows | بالِشای (with its vowel mark) | an unmarked «بالشای» | unmarked the voice reads bālshā; it must be bāleshā (owner, 2026-12-15, destination-seagull-island) |
| a matching game (any game or thing kids know) | کارت‌بازی («بعدش کارت‌بازی کردن») | «بازی کارتای جفتی» | a game or thing a child knows gets the nearest everyday Farsi thing, never a word-for-word or a descriptive translation (owner, 2026-12-15, destination-seagull-island) |
| peek, peek out | سرک کشیدن («یواشکی به همه سرک کشید») | دید زدن (any form) | «دید زدن» is a negative phrase in Farsi, said of perverts (owner, 2026-12-15, destination-seagull-island) |
| Pancake Polly with another name and an object | a comma after the names: «کاتْرین و پُولی پَنکِیکی، مُرغ دریایی رو محکم بغل کردن» | «کاتْرین و پُولی پَنکِیکی محکم بغلش کردن» | with no comma and a pronoun object the voice split her name («پُولی، پَنکِیکی رو ...»; owner, 2026-12-15, destination-seagull-island) |
| stupid | خِنگ («خِنگه»، «خِنگَم») | an unmarked «خنگ» | the word a child would say; marked so the voice says kheng (writer, emperors-new-clothes, 2026-12-29; not yet heard) |
| no good at a job (an old tale's "unfit for his office") | «کارِشو بلد نیست»، «کارَمو بلد نیستم» | «لایقِ مقامش نیست» | what people say; the bookish phrase means nothing to a child (writer, emperors-new-clothes, 2026-12-29) |
| trickster, swindler | حُقّه‌باز | کلاهبردار | the word children know (writer, emperors-new-clothes, 2026-12-29; not yet heard) |
| the parade (a festive procession) | جَشن («جَشنِ بزرگ») | رژه | «رژه» is soldiers marching (writer, emperors-new-clothes, 2026-12-29) |
| shivered, went all shivery (from a fright or a bad feeling) | لَرزید («پادشاه یهو لَرزید») | «مورمورِش شد» | "wrong translation. it should say \"larzid\"" (owner, 2026-12-30, emperors-new-clothes page 25) |
| how lovely! ("bah bah") | «بَه‌بَه» (fatha on both «ب», in the written text, the spoken lines and song lyrics alike) | an unmarked «به‌به» | unmarked it is read and sung "be be": "should be read as \"bah bah\" it is being read as \"be be\"" (owner, 2026-12-30, emperors-new-clothes page 5; the song was missed the first time because only the spoken lines were fixed) |
| cleverer, meaning wiser (sees or says the truth) | داناتر («از همه‌ی ما داناتر بود») | «باهوش‌تر» | "\"daanaatar\" is correct" (owner, 2026-12-30, emperors-new-clothes, last page); «باهوش» stays for quick-witted |
| Open sesame! (the magic words) | «کُنجِد، باز شو!» (and «کُنجِد!» alone), the same on every page | an unmarked «کنجد»; a made-up «سِسامی» | the Farsi tellings of Ali Baba say «کنجد»; marked so the voice says konjed (ali-baba, 2026-12-06) |
| barley | جَو (with its vowel mark) | an unmarked «جو» | unmarked it reads «جو» (a stream); Cassim's "Open barley!" (ali-baba, 2026-12-06) |
| daisy | گُلِ مینا (with its vowel marks) | an unmarked «گل» | unmarked «گل» can read gel (mud); it must be gol (writer, ant-and-grasshopper, 2026-12-28; not yet heard) |
| fiddle | ویولُن («ویولُنِ کوچولو») | an unmarked «ویولن» | the word children know, marked so the voice says violon (writer, ant-and-grasshopper, 2026-12-28; not yet heard) |
| hazelnut | فَندُق | an unmarked «فندق» | marked so the voice says fandogh (writer, ant-and-grasshopper, 2026-12-28; not yet heard) |
| "that's ages and ages away!" | «کو تا زمستون!» | a word-for-word copy | what a Farsi speaker says for "a long way off yet" (writer, ant-and-grasshopper, 2026-12-28) |
| loan, lend, what I owe | قَرض («قَرض بدین»، «قَرض دادن»، «قَرضَمو پس بدم») | an unmarked «قرض» | marked so the voice says gharz, gharzamo (writer, ant-and-grasshopper, 2026-12-29; not yet heard) |
| trick | کَلَک (with its vowel marks, in every form: «کَلَکِ»، «کَلَکِت») | an unmarked «کلک» | unmarked the voice reads kolak; it must be kalak (owner, 2026-12-06, ali-baba) |
| a sound word straight after a noun | a comma between them: «سنگ، غُرُمب! پشت سرش بسته شد» | «سنگ غُرُمب» with no comma | with no comma the voice joins them as one phrase ("sange ghoromb"); the comma makes it "sang, ghoromb" (owner, 2026-12-06, ali-baba) |
| roll (a ball) | قِل داد (with its vowel mark) | an unmarked «قل» | unmarked the voice may read ghol; it must be ghel (destination-seagull-island, 2026-12-15) |
| vegetable stew | خورش سبزیجات | خورش سبزی | «خورش سبزی» reads as ghormeh sabzi; the owner meant a vegetable stew (destination-seagull-island, 2026-12-15) |
| Destination ... (a title) | سفر به ... («سفر به جزیره‌ی مُرغای دریایی») | مقصد | «مقصد» is a word a child doesn't say (destination-seagull-island, 2026-12-15) |
| scrub, rub (washing) | soft bubbly sound words: کف، حُباب، شالاپ («کف کف کف، شالاپ شالاپ شالاپ») | سابید، می‌سابه، بساب، سابیدن (any form of سابیدن) | "no! سابید is not cute in farsi! do not use the word" (owner, 2026-12-02, gol-baghali-cat) |
| clay pot (a jug of mud) | تُنگ، تُنگِ گِلی (with the vowel marks) | an unmarked «تنگ» or «گلی» | unmarked «تنگ» reads tang (narrow) and «گل» reads gol (a flower); it must be tong and gel (fisherman-and-jinni, 2026-12-17) |
| clay bowl (carrying the fish) | کاسه‌ی گِلی | an unmarked «گلی» | as above (fisherman-and-jinni, 2026-12-17) |
| lead lid | درِ سُربی | an unmarked «سربی» | unmarked it can read sarbi (fisherman-and-jinni, 2026-12-17) |
| brass jar (the jinni's jar) | کوزه‌ی مسی («کوزه») | «کوزه‌ی برنجی» | «برنج» is also rice; copper is what Burton's "yellow copper" jar is (fisherman-and-jinni, 2026-12-17) |
| please (begging) | خواهش می‌کنم | «تو رو خدا» | nothing religious in a book, not even in an everyday phrase (fisherman-and-jinni, 2026-12-17) |
| idioms and similes | translate by meaning with the phrase a Farsi speaker would say | word-for-word copy of the English | owner, 2026-12-17 |
| a big warm coat (an old tale's cloak) | پالتو | «کُت»، «ردا» | a thick winter coat is «پالتو» in everyday Farsi (north-wind-and-sun, 2026-12-28) |
| roared (the wind, a lion) | غُرّید («محکم‌تر فوت کرد و غُرّید:») | «داد زد» | «داد زد» is only "shouted": "roared means \"ghorrid\" not \"daad zad\"" (owner, 2026-12-29, north-wind-and-sun pages 5 to 7) |
| come off, take off (clothes: "dar biyād", "dar miyād") | «دَربیاد»، «دَرمیاد»، «دَربیاره» (fatha on the «د») | an unmarked «دربیاد» | the same verb as «دَراومده», which was read "der-" unmarked (north-wind-and-sun, 2026-12-28) |
| Squawk! (Seagull's call) | «اِسکواک!» (sounds like "Eskwāk"), in every book; three calls keep the line's punctuation: «اِسکواک! اِسکواک! اِسکواک!» or «اِسکواک، اِسکواک، اِسکواک.» | «قاق» (never, in any book) | "I dont like it that we translated Squawk to ghaagh! why not squawk like in english" and "Add a rule in your translation to call it squack allways" (owner, 2026-12-15, destination-seagull-island) |
| "can ever beat me" (the Hare's boast; spoken "bebare") | «هیچ‌کی نمی‌تونه از من بِبَره!» (marked for the voice) | an unmarked «ببره» | the voice reads "bebore"; it must be "bebare": "it is being read as \"bebore\"! but it should be \"bebare\"!" (owner, 2026-12-18, tortoise-and-hare page 1) |
| any sung line (`sing` in `audio-cast.json`) | every linking -e and every short vowel a singer could get wrong is marked before the song is made: «کفشِ سفیدم»، «کفشِ قِرمِزَم»، «کفشِ خیسِ من»، «گَنجِ گُم‌شُده»، «می‌خوایْم»، «تَوَلُّدِت مُبارَک» | an unmarked «کفش سفیدم»، «قرمزم»، «گنج گمشده»، «می‌خوایم»، «تولدت» | the ElevenLabs singer sang "kafsh sefidam", "kafesh", "ghermzam", "ganj gomshode", "mikhaayam" and "tovalod"; it must be "kafshe sefidam", "ghermezam", "ganje gom shode", "mikhaym", "tavallod" (owner, 2027-01-01, gol-baghali-cat, x-marks-the-treasure and happy-birthday-seagull) |
| "Night-night, everybody" (the linking -e after «شب») | «شبِ همه‌تون بخیر» (kasra marked) | an unmarked «شب همه‌تون بخیر» | the voice reads "Shab hamatoon"; it must be "Shabe hamatoon": "it is being read as \"Shab hamatoon\" but it should be \"Shabe hamatoon\"" (owner, 2026-12-18, gingerbread-man page 14) |
| Good Enough (the spoken title) | «به اندازه‌ی کافی خوب», no linking -e after «کافی» | «کافیِ» in any form before «خوب» | the voice said "be andazeye kafie khoob"; it must be "be andazeye kafi khoob": "it says \"be andazeye kafie khoob\" instead of \"be andazeye kafi khoob\"" (owner, 2026-12-18, good-enough, the spoken title); the plain spelling is right, the first clip was a bad render; no `spoken` `say` entry exists, the new clips are a fresh render of the plain text (Slice 688: "Clip 2" on the listening page, 2026-12-19; owner's "ok, approved. go live", 2026-12-20) |
| hopping, skipping out (on one foot) | «لِی‌لِی‌کنون» for the voice (goldilocks: «خرس کوچولو آخر از همه لی‌لی‌کنون رفت بیرون») | an unmarked «لی‌لی» | read "li li"; it must be "ley ley": "it should be read \"ley ley\" it is reading it as \"li li\"" (owner, 2026-12-18, goldilocks page 1; the file has «لی‌لی‌کنون», not «لیلی»; English "skipped out last") |
| Pitter-patter, pitter-patter, pitter-patter! (rain falling) | «شــــــش... شــــــش... شــــــش» (a long hushed sound, like the swish row above) | «شرشر، شرشر، شرشر!» | "replace it with شــــــش... شــــــش... شــــــش" (owner, 2026-12-18, goldilocks page 2) |
| came off (a chair leg: "its leg came off") | «دَراومده» (fatha on the «د») | an unmarked «دراومده» | the voice reads "deroomade"; it must be "daroomade": "it says \"payasham deroomade!\" it should say \"payasham daroomade!\"" (owner, 2026-12-18, goldilocks page 8: «پایه‌شم دراومده») |
| "Somebody has been ...-ing" (English "Somebody's been sleeping in my bed!") | the past-perfect with «بوده»: «یکی تو تخت من خوابیده بوده!»; the same for every "someone has been sitting / eating ..." line («یکی رو صندلی من نشسته بوده») | the plain «یکی تو تخت من خوابیده!» (it says someone is asleep now) | "wrong translation. It should say \"yeki too takhte man khabide boode!\"" (owner, 2026-12-18, goldilocks page 9, said twice: Papa and Mama Bear's lines; Baby Bear's "is sleeping, here she is" is a present line and stays «خوابیده، ایناهاش») |
| "I got caught in the rain, and your door was open" | «تو بارون گیر کردم و در خونه‌تون باز بود» | «بارون خیسم کرد، در خونه‌تونم باز بود» | "wrong translation. It should say \"too baroon gir kardam va dare khoonatoon baz bood\"" (owner, 2026-12-18, goldilocks page 10) |
| "Come back soon, with your mum!" | «با مامانت زود بیا پیشمون!» | «بازم بیا پیشمون، با مامانت!» | "wrong translation! should say \"ba mamanet zood bia pishemoon! \"" (owner, 2026-12-18, goldilocks page 14) |
| flap, flap (wings) | «پَر، پَر، پَر!»; flew off «پَر زد و رفت» (with the fatha) | «پِر، پِر»، «پِر زد» | the verb is "par zadan", from «پَر», wing or feather (fox-and-crow, 2026-12-28) |
| tickle, "That tickles!" | «قِلقِلَک» (with its vowel marks, in every form: «قِلقِلَک داد»، «قِلقِلَکم میاد») | an unmarked «قلقلک» | the voice reads "gholgholak"; it must be "ghelghelak": "it is being read as \"gholgholak\" but it should be read as \"ghelghelak\"" (owner, 2026-12-18, review page of batch 2, page 10, found in billy-goats-gruff page 10: «ها ها ها! قلقلکم میاد!»; the word also stands in destination-seagull-island and love-from-seagull-island) |
| thirsty ("teshne") | تِشنه («تِشنَمه»، «تِشنه‌تر»، «تِشنه‌ش نبود») | an unmarked «تشنه» | marked so the voice says teshne, teshname (writer, crow-and-pitcher, 2026-12-29; not yet heard) |
| a sip, a gulp; Gulp, gulp, gulp! | یه قُلُپ؛ «قُلُپ، قُلُپ، قُلُپ!» | an unmarked «قلپ» | marked so the voice says gholop (writer, crow-and-pitcher, 2026-12-29; not yet heard) |
| necessity is the mother of invention | the saying «احتیاج، مادرِ اختراعه» | a word-for-word copy | the Farsi saying itself; the comma keeps the voice from joining «احتیاجِ مادر» (writer, crow-and-pitcher, 2026-12-29; not yet heard) |
| she didn't stop, wouldn't give up | «وِل‌کُن نبود» | «نایستاد» | what people say of somebody stubborn; marked so the voice says vel-kon (writer, crow-and-pitcher, 2026-12-29; not yet heard) |
| sly, cheeky | «ناقُلا» (with its vowel mark) | an unmarked «ناقلا» | the voice reads "naaghela"; it must be "naaghola": "should be read \"naaghola\" it reads \"naaghela\"" (owner, 2026-12-29, fox-and-crow page 5) |
| "her lovely voice", said as "ghashangesho" | text «صدای قشنگِشو», with the spoken spelling «قشنگه‌شو» in the book's `audio-cast.json` (`say`) | the kasra alone | the voice reads "ghashangasho" even with the kasra: "it still reads it wrong. It reads it as "ghashangasho" instead of "ghashangesho"" (owner, 2026-12-29, fox-and-crow page 10) |
| swap | عَوَض کردن («بیا عَوَض کنیم!») | an unmarked «عوض» | marked so the voice says avaz (writer, hans-in-luck, 2026-12-31; not yet heard) |
| "Lucky, lucky me!" (Hans's refrain) | «شانسو بِبین، شانسو بِبین! خوش‌شانس‌تر از من نیست رو زمین!», the same on every page | a word-for-word copy | rhymes bebin / zamin (writer, hans-in-luck, 2026-12-31; not yet heard) |
| something is not right here | the saying «یه کاسه‌ای زیرِ نیم‌کاسه‌ست» | a word-for-word copy | what a Farsi speaker says (writer, hans-in-luck, 2026-12-31; not yet heard) |
| your fortune is made | «نونِت تو روغَنه» | a word-for-word copy | the Farsi saying (writer, hans-in-luck, 2026-12-31; not yet heard) |
| clumsy | دست‌وپاچُلُفتی | «ناشیانه» | the word people say (writer, hans-in-luck, 2026-12-31; not yet heard) |
| Hup, hup! (to a horse) | «هِی، هِی!» | an unmarked «هی» | marked so the voice says hey (writer, hans-in-luck, 2026-12-31; not yet heard) |
| wheelbarrow | فُرغون | an unmarked «فرغون» | marked so the voice says forghun (writer, hans-in-luck, 2026-12-31; not yet heard) |
| to milk ("I milk") | «گاوَمو می‌دوشَم» | an unmarked «گاومو می‌دوشم» | marked so the voice says gāvamo mi-dusham (writer, hans-in-luck, 2026-12-31; not yet heard) |
| a cup (of tea) | «یه فِنجون چای» | an unmarked «فنجون» | marked so the voice says fenjun (writer, hans-in-luck, 2027-01-01; not yet heard) |
| to fine somebody | «جَریمه‌ت می‌کنن» | an unmarked «جریمه» | marked so the voice says jarime (writer, hans-in-luck, 2027-01-01; not yet heard) |
| hut | کُلبه («کُلبه‌ی دَرب‌وداغون», "tumbledown") | an unmarked «کلبه» | marked so the voice says kolbe, darb-o-dāghun (writer, fisherman-and-his-wife, 2026-12-30; not yet heard) |
| cottage (small and pretty) | «خونه‌ی نُقلی» | کلبه | «کُلبه» is the poor hut; a sweet little house is «نُقلی», marked so the voice says noghli (writer, fisherman-and-his-wife, 2026-12-30; not yet heard) |
| castle, then a bigger palace | قصر, then کاخ | the same word for both | the castle grows into a palace (writer, fisherman-and-his-wife, 2026-12-30) |
| Emperor (above a King) | اِمپِراتور | an unmarked «امپراتور» | needed where the book also has a King («پادشاه»); marked so the voice says emperātor (writer, fisherman-and-his-wife, 2026-12-30; not yet heard) |
| Husband! (a wife calling him) | «شوهر جون» | «ای شوهر» | playful, the way people tease (writer, fisherman-and-his-wife, 2026-12-30; not yet heard) |
| "She wants her way, and always will" | «می‌گه حرف، حرفِ منه، همین!» | a word-for-word copy | what a Farsi speaker says of someone who always gets her way; rhymes with «نازنین» (writer, fisherman-and-his-wife, 2026-12-30; not yet heard) |
| "We'll be content" | «همین برامون بَسّه» | «راضی خواهیم بود» | what people say; marked so the voice says bas-se (writer, fisherman-and-his-wife, 2026-12-30; not yet heard) |
| "We'll think about that" (and meaning no) | «حالا بذار فکرامو بکنم» | a word-for-word copy | what people say (writer, fisherman-and-his-wife, 2026-12-30) |
| his/her owner, "she has it" (saahebesh) | text «صاحبِش», with the spoken spelling «صاحبش» (no vowel mark) in the book's `audio-cast.json` (`say`) | the marked word sent to the voice: «صاحبِش», «صاحِبِش» | the voice misread the marked word; "It should read \"saahebesh\"", and "take 3 is right" for the unmarked one (owner, fisherman-and-his-wife pages 7 and 11, 2027-01-01) |
| "This won't end well!" | «این کار آخر و عاقبت نداره!» | a word-for-word copy | the Farsi idiom (writer, fisherman-and-his-wife, 2026-12-30) |
| go, give in the "that he go / give" form (spoken "bere, beri, bedam, bede") | بِره، بِری، بِدَم، بِده | unmarked «بره»، «بری»، «بدم»، «بده» | unmarked they can read as «بَرّه» (lamb) and «بَده» (is bad) (review, fisherman-and-his-wife pages 3, 5, 21, 24, 2026-12-31; not yet heard) |
| parlour, sitting room | «اتاقِ پذیرایی» | «مهمون‌خونه» | «مهمون‌خونه» is also an inn (review, fisherman-and-his-wife page 9, 2026-12-31) |
| ran off as fast as he could | «دِ برو که رفتی!» | «با عجله دوید» | the Farsi idiom; marked so the voice says de boro (writer, fisherman-and-his-wife, 2026-12-30; not yet heard) |
| "Wolf! Wolf!" (the boy's cry) | «آی گُرگ! آی گُرگ!» | a bare «گرگ! گرگ!» | how people in Iran tell this tale (writer, boy-who-cried-wolf, 2026-12-30; not yet heard) |
| "There is no wolf!" (what wolf?) | «گُرگ کجا بود!» | «گرگی وجود نداره!» | what people say for "what wolf?"; it is a laugh, not a question (writer, boy-who-cried-wolf, 2026-12-30; not yet heard) |
| puff, puff, puff (running uphill) | هِن‌هِن‌کُنون | an unmarked «هن‌هن‌کنان» | the spoken word, marked so the voice says hen-hen-konun (writer, boy-who-cried-wolf, 2026-12-30; not yet heard) |
| (so that they) hear | بِشنَوَن («صداشو بِشنَوَن») | «بشنون» | marked so the voice says beshnavan (review, boy-who-cried-wolf page 3, 2026-12-31; not yet heard) |
| Aoooo! (a wolf's howl) | «عووووو!» | «زوزه!» | the sound itself; the tag is «زوزه کشید» (writer, boy-who-cried-wolf, 2026-12-30; not yet heard) |
| lonely, "I was lonely", "I'm lonely!" (the feeling) | «احساسِ تنهایی کردن»: «احساسِ تنهایی می‌کردم»، «من احساسِ تنهایی می‌کنم!» | «تنها بودم»، «من این‌جا تنهام!» | owner, boy-who-cried-wolf pages 15 and 18, 2026-12-31: "wrong translation"; «تنها» only says nobody is there |
| "Who wants to come and sit with me?" | «کی میاد پیشِ من؟» | «کی میاد پیشِ من بشینه؟» | owner, boy-who-cried-wolf page 18, 2026-12-31 |
| "Cook, little pot, cook!" / "Stop, little pot!" (the magic words) | «بِپَز، دیگ کوچولو، بِپَز!» / «بَسّه، دیگ کوچولو، بَسّه!», the same on every page | an unmarked «بپز» or «بسه»; «بَسّه» anywhere else in that book | "enough" is what people say to make something stop, and the two lines sound like a pair; marked so the voice says bepaz, bas-se (writer, magic-porridge-pot, 2026-12-31; not yet heard) |
| porridge (sweet) | فرنی | شوربا، حلیم | the word of goldilocks, spelled the same way (writer, magic-porridge-pot, 2026-12-31) |
| bubble, bubble, plop! (something cooking in a pot) | «قُل، قُل، تالاپ!» | an unmarked «قل» | marked so the voice says ghol, not ghel (writer, magic-porridge-pot, 2026-12-31; not yet heard) |
| "My tummy is rumbling!" | «شِکَمَم داره قار و قور می‌کنه!» | a word-for-word copy | what people say of a hungry tummy; marked so the voice says shekamam (writer, magic-porridge-pot, 2026-12-31; not yet heard) |
| as quiet as a mouse | «ساکتِ ساکت، جیکِشم درنمی‌اومد» | «ساکت مثلِ موش» | the Farsi idiom (writer, magic-porridge-pot, 2026-12-31; not yet heard) |
| "what trouble they were all in!" | «چه دَردِسَری!» | «چه بِریز و بِپاشی!» | «بِریز و بِپاش» is lavish spending; marked so the voice says dardesar (review, magic-porridge-pot page 14, 2026-12-31; not yet heard) |
