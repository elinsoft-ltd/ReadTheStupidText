using Sirous.Reading.Application.Reading;

namespace DinoReader.Core;

/// <summary>
/// The animal and sound words of every language (Slice 117), one table each in the format <see cref="AnimalSoundWords"/> reads:
/// <c>Animal|names|Sound|other spellings</c>. The words are machine-drafted, like the rest of Dino's strings, and wait for a native-speaker read.
/// </summary>
internal static class AnimalSoundTables
{
    public static string TableOf(AppLanguage language) => language switch
    {
        AppLanguage.French => French,
        AppLanguage.Spanish => Spanish,
        AppLanguage.Portuguese => Portuguese,
        AppLanguage.Russian => Russian,
        AppLanguage.Persian => Persian,
        AppLanguage.Arabic => Arabic,
        AppLanguage.Chinese => Chinese,
        AppLanguage.Japanese => Japanese,
        AppLanguage.Danish => Danish,
        AppLanguage.Finnish => Finnish,
        AppLanguage.Swedish => Swedish,
        AppLanguage.Norwegian => Norwegian,
        AppLanguage.Dutch => Dutch,
        AppLanguage.German => German,
        AppLanguage.Italian => Italian,
        AppLanguage.Polish => Polish,
        AppLanguage.Ukrainian => Ukrainian,
        AppLanguage.Korean => Korean,
        AppLanguage.Romanian => Romanian,
        AppLanguage.Turkish => Turkish,
        AppLanguage.Hindi => Hindi,
        _ => English,
    };

    private const string Hindi = """
        Owl|उल्लू|हू हू!|हू
        Rooster|मुर्गा, मुर्गे|कुकड़ूँ कूँ!|कुकड़ूँ, कुकड़ू
        Goat|बकरी, बकरा, बकरे, मेमना, मेमने|मे मे!|मे
        Sheep|भेड़, भेड़ा|बाँ बाँ!|बाँ
        Cow|गाय, बछड़ा, बछड़े, बछिया, बैल|मूँ!|मूँ
        Cat|बिल्ली, बिल्ला, बिल्ले, बिलौटा|म्याऊँ!|म्याऊँ, म्याऊं
        Dog|कुत्ता, कुत्ते, कुतिया, पिल्ला, पिल्ले|भौं भौं!|भौं, भौ, वूफ़
        Duck|बत्तख, बतख, बत्तख़|क्वैक क्वैक!|क्वैक
        Pig|सूअर, सुअर|ऑइंक ऑइंक!|ऑइंक, घुरघुर
        Hen|मुर्गी, चूज़ा, चूज़े|कुकड़ कुकड़!|कुकड़
        Horse|घोड़ा, घोड़े, घोड़ी, टट्टू|हिनहिन!|हिनहिन
        Frog|मेंढक, मेढक|टर्र टर्र!|टर्र
        Mouse|चूहा, चूहे, चुहिया|चूँ चूँ!|चूँ
        Lion|शेर, शेरनी, सिंह|दहाड़!|दहाड़
        Bee|मधुमक्खी, भौंरा, भौंरे|भिन भिन!|भिन, भिनभिन
        Wolf|भेड़िया, भेड़िये, भेड़िए|आऊऊऊ!|आऊऊऊ, आऊऊ, आऊ
        Bird|चिड़िया, पक्षी, पंछी, गौरैया|चीं चीं!|चीं, चींचीं
        Rabbit|खरगोश, ख़रगोश|
        Bear|भालू, रीछ|गुर्र!|गुर्र
        """;

    // "İnek" is listed with its Turkish capital too: the word match ignores case without a culture, which never matches İ to i.
    private const string Turkish = """
        Owl|baykuş, puhu|Hu hu!|uhu, hu
        Rooster|horoz|Ü ürü üü!|üürü, ürü
        Goat|keçi, oğlak, teke|Meee!|mee, me
        Sheep|koyun, kuzu, koç, kuzucuk|Beee!|be, bee
        Cow|inek, İnek, buzağı, dana, boğa, öküz|Möö!|mö, möö
        Cat|kedi, kedicik, pisi, tekir|Miyav!|miyav, miyavlar
        Dog|köpek, köpekçik, enik, kuçu|Hav hav!|hav, havlar
        Duck|ördek, ördekçik, badi|Vak vak!|vak, vakvak
        Pig|domuz, domuzcuk|Oink!|oink, hork
        Hen|tavuk, civciv, piliç|Gıt gıt gıdak!|gıt, gıdak, cik
        Horse|at, tay, midilli, kısrak|İhihi!|ihihi, kişner
        Frog|kurbağa, kurbağacık|Vrak vrak!|vrak, vırak
        Mouse|fare, farecik|Cik cik!|cik, ciik
        Lion|aslan, arslan, yavru aslan|Aaarrr!|aarr, kükrer
        Bee|arı, arıcık|Vız vız!|vız, vızz
        Wolf|kurt, kurtçuk|Auuu!|auu, ulur
        Bird|kuş, kuşçuk, serçe|Cik cik cik!|cik, cıvıl
        Rabbit|tavşan, tavşancık|
        Bear|ayı, ayıcık|Grr!|grr, homur
        """;

    private const string English = """
        Owl|owl, owlet|Hoo hoo!|hoot, hoo
        Rooster|rooster, cockerel|Cock-a-doodle-doo!|cockadoodledoo
        Goat|goat|Meeeh!|maa
        Sheep|sheep, lamb, lambkin|Baa!|baa
        Cow|cow, calf, bull, ox|Moo!|moo
        Cat|cat, kitten, puss, tomcat|Meow!|miaow, mew, meow
        Dog|dog, puppy, pup, hound|Woof!|arf
        Duck|duck, duckling|Quack!|quack
        Pig|pig, piglet, hog|Oink!|oink
        Hen|hen, chicken, chick|Cluck!|cluck, bawk
        Horse|horse, pony, foal, stallion|Neigh!|whinny, neigh
        Frog|frog, toad, froglet|Ribbit!|ribbit, croak
        Mouse|mouse, mice|Squeak!|squeak, eek
        Lion|lion, lioness|Roar!|roar, grr
        Bee|bee, bumblebee|Buzz buzz!|buzz, bzz
        Wolf|wolf|Aooo!|howl, awoo, ahoo
        Bird|bird, birdie|Tweet tweet!|tweet, chirp, cheep
        Rabbit|rabbit, bunny|
        Bear|bear|Grr!|growl, grr
        """;

    private const string French = """
        Owl|hibou, chouette|Hou hou !|hou
        Rooster|coq|Cocorico !|cocorico
        Goat|chèvre, chevreau, bouc|Mêê !|mê, mé, mèè
        Sheep|mouton, agneau, brebis, bélier|Bêê !|bê, bé, bèè
        Cow|vache, veau, taureau, boeuf, bœuf|Meuh !|meuh
        Cat|chat, chatte, chaton, minou|Miaou !|miaou, miaule
        Dog|chien, chienne, chiot, toutou|Ouaf !|ouaf, wouf
        Duck|canard, canne, caneton|Couac couac !|couac
        Pig|cochon, cochonnet, porcelet, porc, goret|Groin groin !|groin, grouik
        Hen|poule, poulet, poussin|Cot cot !|cot, cotcotcodet
        Horse|cheval, poney, poulain, jument, étalon|Hiii !|hennit, hihi
        Frog|grenouille, crapaud, têtard|Coa coa !|coa, croa
        Mouse|souris|Couic !|couic
        Lion|lion, lionne, lionceau|Grrr !|grr, rugit
        Bee|abeille, bourdon|Bzzz !|bzz, bzzz
        Wolf|loup, louve, louveteau|Aouuu !|aou, ahou
        Bird|oiseau, oisillon, moineau, pinson|Cui cui !|cui, piou, cuicui
        Rabbit|lapin, lapine, lapereau|
        Bear|ours, ourse, ourson|Grrr !|grr
        """;

    private const string Spanish = """
        Owl|búho, lechuza, mochuelo|¡Uhu uhu!|uhu
        Rooster|gallo|¡Quiquiriquí!|quiquiriqui, kikiriki
        Goat|cabra, cabrito, chivo|¡Meee!|mee
        Sheep|oveja, ovejita, cordero, corderito, borrego, carnero|¡Beee!|bee
        Cow|vaca, ternero, becerro, toro|¡Muuu!|muu
        Cat|gato, gata, gatito, gatita, minino|¡Miau!|miau, miauu
        Dog|perro, perra, perrito, cachorro|¡Guau!|guau, guauu
        Duck|pato, pata, patito|¡Cuac!|cuac
        Pig|cerdo, cerdito, cochinito, puerco, lechón|¡Oink!|oink, gruñe
        Hen|gallina, pollo, pollito|¡Coc coc!|coc, cloc, cococo
        Horse|caballo, caballito, potro, yegua, poni|¡Iiiih!|relincha
        Frog|rana, ranita, sapo|¡Croac!|croac, cruac
        Mouse|ratón, ratoncito, rata|¡Iiik!|squic
        Lion|león, leoncito|¡Grrr!|grr, ruge
        Bee|abeja, abejorro|¡Zzzum!|zum, bzz, zzz
        Wolf|lobo, loba, lobito|¡Auuu!|auu
        Bird|pájaro, pajarito, gorrión, petirrojo|¡Pío pío!|pio, pío, pip
        Rabbit|conejo, coneja, conejito, conejita|
        Bear|oso, osa, osito, osezno|¡Grr!|grr, gruñe
        """;

    private const string Portuguese = """
        Owl|coruja, mocho, bufo|Hu hu!|hu, uh
        Rooster|galo|Cocoricó!|cocorico
        Goat|cabra, cabrito, bode|Méé!|meh
        Sheep|ovelha, ovelhinha, cordeiro, carneiro, borrego|Béé!|bé
        Cow|vaca, bezerro, touro, boi|Muuu!|mu, muu
        Cat|gato, gata, gatinho, gatinha|Miau!|miau, miado
        Dog|cachorro, cachorrinho, cão, cadela|Au au!|au, aú, ão
        Duck|pato, pata, patinho, patinha|Quá quá!|qua, quá
        Pig|porco, porquinho, leitão, porca|Oinc oinc!|oinc
        Hen|galinha, frango, pintinho|Có có có!|có
        Horse|cavalo, cavalinho, égua, potro, pônei|Ihhh!|ih, ihh, relincha
        Frog|sapo, sapinho, rã, perereca|Croac!|croac, coaxa
        Mouse|rato, ratinho, camundongo, ratazana|Quic quic!|quic, ziu
        Lion|leão, leoa, leãozinho|Grrr!|grr, ruge
        Bee|abelha, abelhinha, zangão|Zum zum!|zum, bzz
        Wolf|lobo, loba, lobinho|Auuu!|au, auu
        Bird|pássaro, passarinho, pardal|Piu piu!|piu, pip
        Rabbit|coelho, coelha, coelhinho, coelhinha|
        Bear|urso, ursa, ursinho, ursinha|Grr!|grr, rosna
        """;

    private const string Russian = """
        Owl|сова, совушка, филин|У-гу!|угу, ух
        Rooster|петух, петушок|Ку-ка-ре-ку!|кукареку
        Goat|коза, козочка, козёл, козел, козлёнок, козленок, козлик|Ме-е!|ме, мее
        Sheep|овца, овечка, баран, барашек, ягнёнок, ягненок|Бе-е!|бе, бее
        Cow|корова, коровка, телёнок, теленок, бык, бычок, тёлка|Му-у!|му, муу
        Cat|кот, кошка, котёнок, котенок, котик, киса, мурка|Мяу!|мяу, мур
        Dog|собака, собачка, пёс, пес, щенок, пёсик|Гав!|гав, гаф
        Duck|утка, утёнок, утенок, уточка, селезень|Кря-кря!|кря
        Pig|свинья, свинка, поросёнок, поросенок, хрюша, кабан|Хрю-хрю!|хрю
        Hen|курица, курочка, цыплёнок, цыпленок, наседка|Ко-ко-ко!|ко, кудах
        Horse|лошадь, лошадка, конь, жеребёнок, жеребенок, пони, кобыла, жеребец|И-го-го!|иго, иии
        Frog|лягушка, лягушонок, жаба, квакушка|Ква-ква!|ква
        Mouse|мышь, мышка, мышонок|Пи-пи!|пи, пищит
        Lion|лев, львица, львёнок, львенок|Рррр!|рр, ррр, рычит
        Bee|пчела, пчёлка, шмель|Ж-ж-ж!|жж, жжж
        Wolf|волк, волчица, волчонок|У-у-у!|уу, ууу, воет
        Bird|птица, птичка, воробей, воробушек, снегирь|Чик-чирик!|чирик
        Rabbit|кролик, крольчиха, крольчонок, зайчик, заяц|
        Bear|медведь, медведица, медвежонок, мишка|Рр!|рр, ррр, рычит
        """;

    private const string Persian = """
        Owl|جغد|هوهو!|
        Rooster|خروس|قوقولی قوقو!|قوقولیقوقو, قوقولی
        Goat|بز, بزغاله|مع مع!|مع, مئ
        Sheep|گوسفند, بره, میش, قوچ|بع بع!|بع, بعبع
        Cow|گاو, گوساله|ماا!|مااا
        Cat|گربه, بچه گربه, گربهٔ|میو!|میو, میومیو
        Dog|سگ, توله, توله سگ|هاپ هاپ!|هاپ, واق
        Duck|اردک, جوجه اردک|قات قات!|قات, قاقا
        Pig|خوک, بچه خوک|خرخر!|
        Hen|مرغ, جوجه|قدقد!|
        Horse|اسب, کره اسب, کره‌اسب, مادیان|ویهه!|
        Frog|قورباغه|قورقور!|قورقور, ورور
        Mouse|موش|جیک!|جیک, جیرجیر
        Lion|شیر|غرررر!|غرر, غرش
        Bee|زنبور|ویز ویز!|ویز, وزوز
        Wolf|گرگ|اووو!|اوو, عوعو
        Bird|پرنده, گنجشک, پرستو|جیک جیک!|جیک, چهچه
        Rabbit|خرگوش|
        Bear|خرس|غرغر!|غر, غرش
        """;

    private const string Arabic = """
        Owl|بومة, بوم|هوهو!|
        Rooster|ديك|كوكوكو!|كوكوكو, قوقو
        Goat|ماعز, تيس|ميع!|ميع, ماع
        Sheep|خروف, نعجة, كبش|ماع!|ماع, باع
        Cow|بقرة, عجل, عجلة, ثور|موو!|
        Cat|قطة, قط, هرة, هر|ميااو!|مياو, مواء, ميو
        Dog|كلب, كلبة, جرو|هاو هاو!|هاو, هوهو
        Duck|بطة, بط|كواك!|كواك, بطبط
        Pig|خنزير, خنوص|غرغر!|غرغر, نخر
        Hen|دجاجة, دجاج, كتكوت, فرخ|كوك كوك!|كوك, قوقة
        Horse|حصان, فرس|إيهيهي!|ايهيهي, صهيل
        Frog|ضفدع, ضفدعة|نق نق!|نق, نقنق
        Mouse|فأر, فأرة, فار|صي صي!|صي, صيصي
        Lion|أسد, لبؤة, شبل|غررر!|غرر, زئير
        Bee|نحلة, نحل, دبور|زززز!|زز, طنين
        Wolf|ذئب, ذئبة|أوووو!|اوو, عواء
        Bird|طائر, عصفور, عصفورة, طير, بلبل|زق زق!|زق, زقزقة
        Rabbit|أرنب, أرنبة|
        Bear|دب, دبة, دبدوب|غررر!|غرر
        """;

    private const string Chinese = """
        Owl|猫头鹰|咕咕!|咕咕
        Rooster|公鸡, 大公鸡|喔喔喔!|喔喔, 咯咯哒
        Goat|山羊|咩咩!|咩
        Sheep|羊, 小羊, 绵羊, 羊羊|咩!|咩
        Cow|牛, 小牛, 奶牛, 公牛, 牛牛|哞!|哞
        Cat|猫, 小猫, 猫咪, 咪咪|喵!|喵
        Dog|狗, 小狗, 狗狗|汪汪!|汪
        Duck|鸭, 小鸭, 鸭子, 鸭鸭|嘎嘎!|嘎
        Pig|猪, 小猪, 猪猪|哼哼!|哼
        Hen|母鸡, 小鸡, 鸡|咯咯!|咯咯, 咯哒
        Horse|马, 小马, 马儿|嘶!|嘶, 咴咴
        Frog|青蛙, 蛙, 蛤蟆, 蟾蜍|呱呱!|呱
        Mouse|老鼠, 小老鼠, 鼠|吱吱!|吱
        Lion|狮子, 狮|吼!|吼, 嗷
        Bee|蜜蜂, 小蜜蜂, 蜂|嗡嗡!|嗡
        Wolf|大灰狼, 灰狼, 狼|嗷呜!|嗷呜, 嗷
        Bird|小鸟, 鸟儿, 鸟, 麻雀, 燕子|叽叽喳喳!|叽叽, 喳喳, 啾啾
        Rabbit|兔子, 小兔, 兔|
        Bear|熊, 小熊, 大熊|呜!|呜呜, 吼
        """;

    private const string Japanese = """
        Owl|ふくろう, フクロウ, 梟|ホーホー!|ホーホー
        Rooster|おんどり, 雄鶏|コケコッコー!|コケコッコ
        Goat|やぎ, ヤギ, 山羊|メェー!|メェ, めえ
        Sheep|ひつじ, ヒツジ, 羊, 子羊|メェー!|メェ, めえ
        Cow|牛, うし, ウシ, 子牛, 乳牛|モー!|モー, もー
        Cat|猫, ねこ, ネコ, こねこ, 子猫, ニャンコ|ニャー!|ニャ, にゃ
        Dog|犬, いぬ, イヌ, 子犬, こいぬ, わんこ|ワン!|ワン, わん
        Duck|あひる, アヒル, 鴨, カモ|ガーガー!|ガー
        Pig|豚, ぶた, ブタ, 子豚, こぶた|ブーブー!|ブー, ぶう
        Hen|にわとり, ニワトリ, ひよこ, ヒヨコ, めんどり, 鶏|コッコッコ!|コッコ, こっこ
        Horse|馬, うま, ウマ, 子馬, こうま, ポニー|ヒヒーン!|ヒヒン, ひひん
        Frog|かえる, カエル, 蛙|ゲロゲロ!|ゲロ, げろ
        Mouse|ねずみ, ネズミ, 鼠|チューチュー!|チュー, ちゅう
        Lion|ライオン, らいおん|ガオー!|ガオ, がお
        Bee|みつばち, ミツバチ, 蜂|ブンブン!|ブン, ぶん
        Wolf|おおかみ, オオカミ, 狼|アオーン!|アオ, あお
        Bird|ことり, 小鳥, すずめ, スズメ, 雀, とり, トリ, 鳥|ピヨピヨ!|ピヨ, チュン, ぴよ
        Rabbit|うさぎ, ウサギ, 兎|
        Bear|くま, クマ, 熊|ウォー!|ウォ, ガオ
        """;

    private const string Danish = """
        Owl|ugle, ugleunge|Uhu uhu!|uhu, hu
        Rooster|hane|Kykeliky!|kykeliky
        Goat|ged, gedekid, gedebuk|Mæh!|mæ, mæh
        Sheep|får, lam, vædder|Mæh!|mæ, mæh, bæ
        Cow|ko, kalv, tyr, okse|Muh!|mu, muh
        Cat|kat, killing, kattekilling, misser|Miav!|mjau
        Dog|hund, hvalp, vovse|Vov!|vov, vuf
        Duck|and, ælling, andemor|Rap rap!|rap, kvak
        Pig|gris, grisling, pattegris, svin|Øf øf!|øf, oink
        Hen|høne, kylling, hønsemor|Kluk kluk!|
        Horse|hest, pony, føl, hoppe, hingst|Vrinsk!|vrinsk, vrinsker
        Frog|frø, tudse, haletudse|Kvak!|kvak
        Mouse|mus|Pip!|pip
        Lion|løve, løvinde, løveunge|Brøl!|brøl, grr
        Bee|bi, bie, humlebi|Sum sum!|bzz
        Wolf|ulv, ulvehvalp|Uuuuh!|uh, uuh, uuu
        Bird|fugl, spurv, rødhals|Pip pip!|kvit
        Rabbit|kanin, kaninunge, hare|
        Bear|bjørn, bjørnunge, bamse|Grr!|grr, brum
        """;

    private const string Finnish = """
        Owl|pöllö, pöllönen, huuhkaja|Huu huu!|huu
        Rooster|kukko|Kukkokiekuu!|kukkokiekuu, kukkoo
        Goat|vuohi, kili, pukki|Mää!|
        Sheep|lammas, karitsa, oinas|Mää!|
        Cow|lehmä, vasikka, sonni, härkä|Ammuu!|
        Cat|kissa, kisu, kisuli, kissanpentu|Miau!|miau, mau
        Dog|koira, koiranpentu, koiruli|Hau!|hau, hauh
        Duck|ankka, ankanpoikanen|Kvaak!|kvaak, kvak
        Pig|sika, porsas, possu|Röh!|röh, röhrö, nyyh
        Hen|kana, kananpoika, tipu|Kot kot!|kotkot
        Horse|hevonen, poni, varsa, hepo, tamma|Hirnu!|hirnuu
        Frog|sammakko, rupikonna, konna|Kvaak kvaak!|kvaak, kurr
        Mouse|hiiri, hiirulainen|Piip!|piip, pii
        Lion|leijona, leijonanpentu|Ärrr!|ärr, örr, karjuu
        Bee|mehiläinen, kimalainen|Pörrr!|pörr, bzz, sirr
        Wolf|susi, sudenpentu|Auuu!|au, auu, uuu
        Bird|lintu, linnunpoika, varpunen, lintunen|Piip piip!|piip, tsirp, viserrys
        Rabbit|kani, pupu, jänis|
        Bear|karhu, karhunpentu, nalle|Grr!|grr, örr
        """;

    private const string Swedish = """
        Owl|uggla, ugglan|Tu-hu!|tuhu, hoo
        Rooster|tupp, tuppen, hane|Kuckeliku!|kuckeliku
        Goat|get, killing, bock|Mäh!|mäh, mä
        Sheep|får, lamm, bagge|Bää!|bää, bä
        Cow|ko, kalv, tjur, oxe|Mu!|mu, muu
        Cat|katt, kisse, kattunge|Mjau!|
        Dog|hund, valp, vovve|Voff!|voff, vov
        Duck|anka, ankunge, andunge|Kvack!|kvack
        Pig|gris, spädgris, svin|Nöff!|nöff, grymt
        Hen|höna, kyckling|Kackel!|
        Horse|häst, ponny, föl, märr, hingst|Gnägg!|gnägg, gnäggar
        Frog|groda, padda, grodyngel|Kvack!|kvack, kvaack
        Mouse|mus, musunge|Pip!|pip
        Lion|lejon, lejoninna, lejonunge|Rooar!|rooar, rrr, rytande
        Bee|bi, humla|Surr!|surr, bzz
        Wolf|varg, vargunge|Ooouuu!|ou, oou, ooouu
        Bird|fågel, fågelunge, sparv|Pip pip!|pip, kvitter, tvit
        Rabbit|kanin, kaninunge, hare|
        Bear|björn, björnunge, nalle|Grr!|grr, brum
        """;

    private const string Norwegian = """
        Owl|ugle, ugleunge|Uhu uhu!|uhu, hu
        Rooster|hane|Kykeliky!|kykeliky
        Goat|geit, kje, geitebukk, bukk|Mæ!|mæ, mæh
        Sheep|sau, lam, vær|Bæ!|bæ, bæh
        Cow|ku, kalv, okse, tyr|Mø!|mø, muh
        Cat|katt, kattunge, pus, kisse|Mjau!|mjau, mjauu
        Dog|hund, valp, vov|Voff!|voff, vov
        Duck|and, andunge|Kvakk!|kvakk, kvakk
        Pig|gris, purke, svin, grisunge|Nøff!|nøff, nøf
        Hen|høne, kylling, hønemor|Kakkel kakkel!|kakkel, kluk
        Horse|hest, ponni, føll, hoppe, hingst|Vrinsk!|vrinsk
        Frog|frosk, padde|Kvekk!|kvekk, kvakk
        Mouse|mus, musunge|Pip!|pip
        Lion|løve, løvinne, løveunge|Brøl!|brøl, grr
        Bee|bie, humle|Summ!|summ, bzz
        Wolf|ulv, ulvevalp|Uuuuu!|uuu, uuuh
        Bird|fugl, fugleunge, spurv|Pip pip!|pip, kvitre, kvitter
        Rabbit|kanin, kaninunge, hare|
        Bear|bjørn, bjørnunge, bamse|Grr!|grr, brum
        """;

    private const string Dutch = """
        Owl|uil, uiltje, steenuil|Oehoe!|oehoe, hoe
        Rooster|haan, haantje|Kukeleku!|kukeleku
        Goat|geit, geitje, bok, bokje|Mèè!|meh
        Sheep|schaap, schaapje, lam, lammetje|Mê!|bè
        Cow|koe, koetje, kalf, stier, os|Boe!|
        Cat|kat, katje, poes, poesje, kater, kitten|Miauw!|miauw, mauw, miau
        Dog|hond, hondje, pup, puppy|Woef!|woef, waf
        Duck|eend, eendje|Kwak!|kwak
        Pig|varken, varkentje, biggetje, zwijn|Knor!|knor, oink
        Hen|kip, kippetje, kuiken, hen|Tok tok!|
        Horse|paard, paardje, pony, veulen, merrie, hengst|Hinnik!|
        Frog|kikker, kikkertje, pad, kikvors|Kwaak!|kwaak, kwak
        Mouse|muis, muisje|Piep!|piep
        Lion|leeuw, leeuwin, leeuwtje|Grrr!|grr, brul
        Bee|bij, bijtje, hommel|Zoem!|zoem, bzz
        Wolf|wolf, wolfje|Auuu!|auu
        Bird|vogel, vogeltje, mus, mees, roodborstje|Tjilp!|tsjilp
        Rabbit|konijn, konijntje, haas|
        Bear|beer, berenjong, beertje|Grr!|grr, brom
        """;

    private const string Polish = """
        Owl|sowa, sówka, puchacz, sowy, sowę|Hu hu!|uhu, hu
        Rooster|kogut, kogucik, koguta|Kukuryku!|kukuryku, kukuriku
        Goat|koza, kózka, koziołek, kozy, kozę|Meee!|mee, me
        Sheep|owca, owieczka, baranek, baran, owce, owieczki, jagnię|Beee!|be, bee
        Cow|krowa, krówka, cielę, byk, krowy, krowę, cielaczek|Muu!|mu, muuu
        Cat|kot, kotek, kotka, kicia, kocur, koty, kota, kotkę|Miau!|miau, miauczy
        Dog|pies, piesek, szczeniak, psa, psy, pieska, szczeniaczek|Hau hau!|hau, szczeka, woof
        Duck|kaczka, kaczuszka, kaczątko, kaczor, kaczki, kaczkę|Kwa kwa!|kwa, kwak
        Pig|świnia, świnka, prosię, prosiaczek, wieprz, świnie, świnkę|Chrum!|chrum, chrumka
        Hen|kura, kurka, kurczak, kurczątko, kury, kurę, kurczaczek|Ko ko ko!|ko, kko, pi
        Horse|koń, konik, kucyk, klacz, źrebak, konia, konie|Ihaha!|iha, ihaha, rży
        Frog|żaba, żabka, ropucha, kijanka, żaby, żabę|Kum kum!|kum, rechocze
        Mouse|mysz, myszka, myszki, myszkę, myszy|Pi pi!|pi, piii
        Lion|lew, lwica, lwiątko, lwa, lwy|Rrr!|ryk, grr, ryczy
        Bee|pszczoła, pszczółka, trzmiel, pszczoły, pszczołę|Bzzz!|bzz, bzyk
        Wolf|wilk, wilczyca, wilczek, wilka, wilki|Auuu!|auu, wyje
        Bird|ptak, ptaszek, wróbel, rudzik, ptaki, ptaszka, wróbelek|Ćwir ćwir!|ćwir, ćwierka, ćwir ćwir
        Rabbit|królik, króliczek, zając, zajączek, króliczka|
        Bear|niedźwiedź, miś, niedźwiadek, niedźwiedzica, niedźwiedzie, misia|Grr!|grr, warczy
        """;

    private const string Italian = """
        Owl|gufo, civetta, barbagianni, allocco, gufetto|Uu uu!|uuu, ihu
        Rooster|gallo, galletto|Chicchirichì!|chicchirichi, cocoricò
        Goat|capra, capretta, capretto, caprone|Beee!|bee, mee
        Sheep|pecora, pecorella, agnello, agnellino, montone, pecore, agnelli|Bee!|beee, bela
        Cow|mucca, vacca, vitello, toro, bue, mucche, vitellino|Muu!|muuu
        Cat|gatto, gatta, gattino, gattina, micio, micia, gatti|Miao!|miao, miagola
        Dog|cane, cagnolino, cucciolo, cagnolone, cani, cuccioli|Bau bau!|bau, abbaia, woof
        Duck|anatra, anatroccolo, papera, paperotto, anatre|Qua qua!|qua, quack
        Pig|maiale, porcellino, porco, maialino, suino, maiali|Oink!|oink, grugnisce
        Hen|gallina, pulcino, pollo, pollastro, galline, pulcini|Coccodè!|coccodè, coccode, pio
        Horse|cavallo, cavalla, pony, puledro, stallone, cavalli|Iiih!|iii, nitrisce, hiii
        Frog|rana, ranocchio, rospo, girino, rane|Cra cra!|cra, gracida
        Mouse|topo, topolino, sorcio, topi|Squit!|squit, piip
        Lion|leone, leonessa, leoncino, leoni|Roar!|ruggito, grr, ruggisce
        Bee|ape, bombo, ape operaia, api|Bzzz!|bzz, bzzz
        Wolf|lupo, lupa, lupetto, lupi|Auuu!|auu, uhuu
        Bird|uccello, uccellino, passero, pettirosso, uccelli, passerotto|Cip cip!|cip, cinguetta, pio
        Rabbit|coniglio, coniglietto, coniglia, conigli|
        Bear|orso, orsa, orsetto, orsacchiotto, orsi|Grr!|grr, ringhia
        """;

    private const string Korean = """
        Owl|부엉이, 올빼미|부엉부엉!|부엉, 부엉부엉
        Rooster|수탉|꼬끼오!|꼬끼오, 꼬끼오꼬끼오
        Goat|염소|메에!|메에, 메에메에, 매애, 매애매애
        Sheep|양|매애!|매애, 매애매애
        Cow|소, 암소, 송아지, 황소, 젖소|음매!|음매, 음매음매
        Cat|고양이, 야옹이|야옹!|야옹, 야옹야옹, 냐옹, 냐옹냐옹
        Dog|개, 강아지, 멍멍이|멍멍!|멍, 멍멍, 컹컹
        Duck|오리|꽥꽥!|꽥, 꽥꽥
        Pig|돼지|꿀꿀!|꿀, 꿀꿀
        Hen|암탉, 닭, 병아리|꼬꼬댁!|꼬꼬, 꼬꼬댁, 삐약, 삐약삐약
        Horse|말, 조랑말, 망아지|히힝!|히힝, 히힝히힝
        Frog|개구리, 두꺼비, 올챙이|개굴개굴!|개굴, 개굴개굴
        Mouse|쥐, 생쥐|찍찍!|찍, 찍찍
        Lion|사자|어흥!|어흥, 어흥어흥
        Bee|벌, 꿀벌|윙윙!|윙, 윙윙, 붕붕
        Wolf|늑대|아우우!|아우, 아우우
        Bird|새, 참새, 지빠귀|짹짹!|짹, 짹짹
        Rabbit|토끼, 산토끼|
        Bear|곰|크앙!|크앙, 크앙크앙, 으르렁, 으르렁으르렁
        """;

    private const string Ukrainian = """
        Owl|сова, совеня, пугач, сич|Ух-ху!|уху, ух
        Rooster|півень, півник, когут|Ку-ку-рі-ку!|кукуріку
        Goat|коза, козеня, козел, козлик, козенятко|Ме-е!|ме, мее
        Sheep|вівця, овечка, баран, баранець, ягня, ягнятко|Бе-е!|бе, бее
        Cow|корова, корівка, теля, бик, бичок, телятко|Му-у!|му, муу
        Cat|кіт, кішка, кошеня, котик, киця, мурка, кошенятко|Няв!|няв, мур, мяу
        Dog|собака, собачка, пес, цуценя, песик, цуцик|Гав!|гав, гав-гав
        Duck|качка, каченя, качечка, селезень|Кря-кря!|кря
        Pig|свиня, свинка, порося, хрюша, кабан, поросятко|Хрю-хрю!|хрю, рох, хрюкає
        Hen|курка, курочка, курча, квочка, курчатко|Ко-ко-ко!|ко, кудкудак
        Horse|кінь, конячка, коник, лошатко, лоша, поні, кобила|І-го-го!|іго, ііі
        Frog|жаба, жабеня, жабка, квакушка|Ква-ква!|ква
        Mouse|миша, мишка, мишеня|Піп-піп!|піп, пищить
        Lion|лев, левиця, левеня|Р-р-р!|рр, ррр, рик
        Bee|бджола, бджілка, джміль|Дз-з-з!|дзз, дззз, дзижчить
        Wolf|вовк, вовчиця, вовченя|У-у-у!|уу, ууу, виє
        Bird|птах, пташка, горобець, пташеня, снігур|Чик-чирик!|чирик
        Rabbit|кролик, крільчиха, кроленя, зайчик, заєць|
        Bear|ведмідь, ведмедиця, ведмежа, ведмедик, мишко|Р-р!|рр, ррр, ричить
        """;

    private const string Romanian = """
        Owl|bufniță, bufnița, cucuvea, cucuveaua, buha, huhurez, huhurezul|Uhu-hu!|uhu, hu
        Rooster|cocoș, cocoșul, cocoșel, cocoșelul|Cucurigu!|cucurigu
        Goat|capră, capra, ied, iedul, țap, țapul, iezișor, iezișorul|Mee!|me, meee
        Sheep|oaie, oaia, miel, mielul, mielușel, mielușelul, berbec, berbecul, oiță, oița|Bee!|be, beee
        Cow|vacă, vaca, vițel, vițelul, taur, taurul, bou, boul, văcuță, văcuța|Muu!|mu, muuu
        Cat|pisică, pisica, pisoi, pisoiul, motan, motanul, pisicuță, pisicuța, mâță, mâța|Miau!|miau, miaună
        Dog|câine, câinele, cățel, cățelul, cuțu, dulău, dulăul|Ham ham!|ham, lătrat
        Duck|rață, rața, rățușcă, rățușca, boboc, bobocul, rățoi, rățoiul|Mac mac!|mac, măcăne
        Pig|porc, porcul, purcel, purcelul, purceluș, purcelușul, scroafă, scroafa, porcușor, porcușorul|Guiț!|guiț, groh
        Hen|găină, găina, găinușă, găinușa, pui de găină, puiul de găină, puișor de găină, puișorul de găină, cloșcă, cloșca|Cot cot!|cot, cotcodac
        Horse|cal, calul, căluț, căluțul, mânz, mânzul, iapă, iapa, ponei, poneiul|Ni ha ha!|niha, nechează
        Frog|broască, broasca, broscuță, broscuța, mormoloc, mormolocul, brotac, brotacul|Oac oac!|oac
        Mouse|șoarece, șoarecele, șoricel, șoricelul, șoricuț, șoricuțul|Chiț chiț!|chiț, chițăie
        Lion|leu, leul, leoaică, leoaica, pui de leu|Rrr!|raaa, grr, rage
        Bee|albină, albina, albinuță, albinuța, bondar, bondarul|Bzzz!|bzz, bâzâie
        Wolf|lup, lupul, lupoaică, lupoaica, lupișor, lupișorul|Auuu!|auu, urlă
        Bird|pasăre, pasărea, păsărică, păsărica, vrabie, vrabia, vrăbiuță, vrăbiuța, gaiță, gaița|Cip cirip!|cip, cirip
        Rabbit|iepure, iepurele, iepuraș, iepurașul, iepuroaică|
        Bear|urs, ursul, ursuleț, ursulețul, ursoaică, ursoaica, moș martin|Mor mor!|mor, mormăie
        """;

    private const string German = """
        Owl|eule, uhu, käuzchen, waldkauz|Uhu!|uhu, schuhu
        Rooster|hahn, gockel, güggel|Kikeriki!|kikeriki
        Goat|ziege, zicklein, geiß, ziegenbock, bock|Mäh!|meh, mä
        Sheep|schaf, lamm, lämmchen, widder, schäfchen|Mäh!|bäh, määh
        Cow|kuh, kalb, stier, ochse, bulle, kälbchen|Muh!|muh
        Cat|katze, kater, kätzchen, mieze, miezekatze|Miau!|miau, maunz
        Dog|hund, welpe, hündchen, wauwau|Wau wau!|wau, wuff
        Duck|ente, entchen, erpel, entlein|Quak!|quak, quack
        Pig|schwein, ferkel, schweinchen, sau, borstentier|Grunz!|grunz, oink
        Hen|huhn, henne, küken, hühnchen|Gack gack!|gack, glucks
        Horse|pferd, pony, fohlen, stute, hengst|Wieher!|wieher, iah
        Frog|frosch, kröte, fröschlein, laubfrosch|Quak!|quak, quaak
        Mouse|maus, mäuschen, mäuse|Piep!|piep, quiek
        Lion|löwe, löwin, löwenkind|Brüll!|brüll, grr
        Bee|biene, hummel, bienchen|Summ!|summ, bzz
        Wolf|wolf, wölfe|Auuu!|auu, uhuu
        Bird|vogel, vögelchen, spatz, meise, rotkehlchen|Piep piep!|piep, zwitscher, tschilp
        Rabbit|hase, kaninchen, häschen, häsin|
        Bear|bär, bärenkind, teddy, bärchen|Brumm!|brumm, grr
        """;
}
