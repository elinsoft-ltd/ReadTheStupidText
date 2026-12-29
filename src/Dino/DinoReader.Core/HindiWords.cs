using Sirous.Reading.Application.Reading;

namespace DinoReader.Core;

/// <summary>The Hindi words <see cref="HindiNames"/> reads a speaker by. Compared by <see cref="Devanagari.Fold"/>, so a missing nukta or a मां for माँ changes nothing.</summary>
internal static class HindiWords
{
    /// <summary>The word after the one who did it: शेर ने.</summary>
    public const string Agent = "ने";

    /// <summary>"Then": what follows it in a clause is another part (शेर आया तो चूहा बोला); said twice, the second only stresses.</summary>
    public const string Then = "तो";

    /// <summary>Words inside a clause after which somebody else may be the subject: तो, फिर, जब, तब.</summary>
    public static readonly IReadOnlySet<string> Joiners = Folded(Then + ", फिर, जब, तब, तभी");

    /// <summary>Endings of "while doing" and "to do" forms (काँपता, दहाड़ने): such a word is no name. कर and ते are ruled out apart.</summary>
    public static readonly IReadOnlyList<string> VerbForms = ["ता", "ती", "ना", "ने", "नी"];

    /// <summary>"Having done" words that take no object, so they only say how something is said (टिंकू हँसकर बोला). Not every word in कर: शंकर is a name.</summary>
    public static readonly IReadOnlySet<string> Manners = Folded("हँसकर, मुस्कुराकर, मुस्कराकर, खिलखिलाकर, डरकर, घबराकर, रोकर, चिल्लाकर, चौंककर, शरमाकर, गरजकर, गुर्राकर, दहाड़कर, फुसफुसाकर, काँपकर, हाँफकर");

    /// <summary>"How much" words before a manner word (खूब हँसकर): no name.</summary>
    public static readonly IReadOnlySet<string> Degrees = Folded("खूब, ज़रा, तनिक, काफ़ी, बेहद, मंद, थोड़े");

    /// <summary>"While making" a sound: काँव-काँव करता कौआ.</summary>
    public static readonly IReadOnlySet<string> Making = Folded("करता, करती, करते");

    /// <summary>The respectful word after a name (दादी जी), written on it too (दादीजी).</summary>
    public const string Honorific = "जी";

    public const string MaleTitles = "राजा, महाराजा, महाराज, राजकुमार, बादशाह, सुल्तान, सम्राट, वज़ीर, मंत्री, पापा, पिता, बाबूजी, अब्बा, दादा, दादू, नाना, नानू, "
        + "चाचा, मामा, ताऊ, फूफा, मौसा, भैया, भाई, लड़का, बेटा, बच्चा, आदमी, बूढ़ा, किसान, व्यापारी, सौदागर, सिपाही, सरदार, डाकू, चोर, "
        + "मछुआरा, लकड़हारा, शिकारी, दर्ज़ी, मोची, सेठ, साधु, पंडित, बाबा, ख्वाजा, काज़ी, जिन्न, दानव, राक्षस, जादूगर, बौना";

    public const string FemaleTitles = "रानी, महारानी, राजकुमारी, मलिका, बेगम, माँ, मम्मी, अम्मा, अम्मी, माता, दादी, नानी, चाची, मामी, मौसी, बुआ, ताई, दीदी, "
        + "बहन, लड़की, बेटी, बच्ची, औरत, बुढ़िया, परी, चुड़ैल, डायन, मछुआरिन, जादूगरनी";

    public const string MaleNames = "राम, श्याम, मोहन, सोहन, राजू, रमेश, सुरेश, गोपाल, कृष्ण, अर्जुन, रोहन, रोहित, राहुल, अमन, आरव, विवान, कबीर, अली, "
        + "कासिम, पीटर, टॉम, जॉन, जैक, जॉर्ज, फ़्रेडी, हैंस, हैंसेल, मोगली, अलादीन";

    public const string FemaleNames = "सीता, गीता, रीता, मीना, मीरा, राधा, नेहा, पूजा, प्रिया, अनाया, आन्या, रिया, दीया, तारा, मरजीना, शीरीन, "
        + "मैरी, लूसी, एलिस, एमा, ऐना, एना, गोल्डीलॉक्स, सिंड्रेला, ग्रेटा, ग्रेटेल, कैथरीन";

    // Who a children's story is about besides people and the animals of AnimalSoundTables.
    private const string Creatures = "लोमड़ी, लोमड़, हाथी, हथिनी, बंदर, बंदरिया, कछुआ, गिलहरी, चींटी, चींटा, मछली, मगरमच्छ, साँप, हिरण, हिरन, हिरनी, सियार, गीदड़, बाघ, चीता, ऊँट, गैंडा, जिराफ़, ज़ेबरा, "
        + "चमगादड़, मकड़ी, तितली, घोंघा, केकड़ा, ऑक्टोपस, व्हेल, डॉल्फ़िन, पेंगुइन, डायनासोर, ड्रैगन, अजगर, नेवला, साही, गधा, खच्चर, सीगल, रोबोट, ट्रोल, भूत";

    // Animal words that are always "she" in Hindi grammar, so the verb agrees with them (लोमड़ी बोली).
    private const string FemaleCreatures = "लोमड़ी, हथिनी, बंदरिया, गिलहरी, चींटी, मछली, हिरनी, मकड़ी, तितली, गाय, बिल्ली, बकरी, भेड़, बत्तख, मुर्गी, चिड़िया, मधुमक्खी, चुहिया, शेरनी, घोड़ी, गौरैया, बछिया";

    private const string PronounList = "मैं, मैंने, हम, हमने, तू, तूने, तुम, तुमने, आप, आपने, वह, वो, वे, यह, ये, उसने, उन्होंने, इसने, इन्होंने, जिसने, जिन्होंने, किसने, किसी, किसीने, "
        + "कोई, कौन, जो, सबने, सब, सभी, सभीने, दोनों, दोनोंने, तीनों, चारों, लोग, लोगों, खुद, स्वयं, अपने, अपना, अपनी, उसे, उन्हें, उसका, उसकी, उसके, उनका, उनकी, उनके, "
        + "इसका, इसकी, इसके, इनका, इनकी, इनके, मेरा, मेरी, मेरे, हमारा, हमारी, हमारे, तेरा, तेरी, तेरे, तुम्हारा, तुम्हारी, तुम्हारे, आपका, आपकी, आपके, मुझे, हमें, तुम्हें, "
        + "उस, इस, उन, इन, जिस, जिन, किस, एक, दूसरों, औरों";

    private const string PostpositionList = "से, को, का, की, के, में, पर, तक, द्वारा, लिए, साथ, पास, वाला, वाली, वाले";
    private const string ParticleList = "भी, ही, तो, जी";
    private const string AndList = "और, तथा, एवं, या";
    private const string ConjunctionList = AndList + ", कि, लेकिन, मगर, किंतु, परंतु, क्योंकि, जबकि, इसलिए";
    private const string NegationList = "नहीं, न, ना, मत";
    private const string ManyList = "दोनों, तीनों, चारों, पाँचों, छहों, सातों, सब, सभी, सारे, सारी, कई, कुछ, अनेक, बहुत, दो, तीन, चार, पाँच, छह, सात, आठ, नौ, दस, बाकी, हर";

    // Words that stand where a name can but never are one: openers, adverbs, times, what is said, how somebody is.
    private const string NotNameList = "फिर, तब, तभी, अब, अभी, जब, जैसे, वैसे, ऐसे, ऐसा, ऐसी, इतना, इतनी, इतने, कैसे, कैसा, क्यों, क्या, कब, कहाँ, यहाँ, वहाँ, इधर, उधर, यही, वही, बस, हाँ, अरे, ओह, वाह, हाय, "
        + "आज, कल, परसों, दिन, रात, सुबह, शाम, दोपहर, बार, समय, वक्त, पल, देर, क्षण, आखिर, आखिरकार, अचानक, एकाएक, शायद, सच, सचमुच, झूठ, ज़रूर, "
        + "दोबारा, दुबारा, लगातार, हमेशा, कभी, सीधे, सीधा, सीधी, एकदम, ठीक, सही, उल्टा, अलविदा, नमस्ते, धन्यवाद, शुक्रिया, हिंदी, "
        + "धीरे, धीमे, ज़ोर, जल्दी, झट, झटपट, झटसे, तुरंत, फ़ौरन, चुपचाप, चुप, हौले, प्यार, गुस्से, गुस्सा, खुशी, खुश, दुखी, उदास, डर, हैरान, हैरानी, "
        + "साफ़, ऊँचा, ऊँची, ऊँचे, मीठा, मीठी, मीठे, मोटा, मोटी, मोटे, पतला, पतली, पतले, प्यारा, प्यारी, प्यारे, चालाक, होशियार, भूखा, भूखी, भूखे, प्यासा, थका, थकी, "
        + "छोटा, छोटी, छोटे, बड़ा, बड़ी, बड़े, नन्हा, नन्ही, नन्हे, मँझला, मँझली, मँझले, पहला, पहली, पहले, दूसरा, दूसरी, दूसरे, तीसरा, तीसरी, तीसरे, चौथा, चौथी, चौथे, आखिरी, अगला, अगली, अगले, "
        + "अकेला, अकेली, अकेले, पुराना, पुरानी, पुराने, नया, नयी, नई, नए, लाल, काला, काली, काले, सफ़ेद, भला, भली, भले, बेचारा, बेचारी, बेचारे, शरारती, बहादुर, समझदार, सुंदर, "
        + "बात, बातें, कहानी, जवाब, सवाल, उत्तर, आवाज़, हुआ, हुई, हुए, हो, है, हैं, था, थी, थे, थीं, गया, गई, गए, रहा, रही, रहे, कर, करके, होकर, "
        + "आगे, पीछे, ऊपर, नीचे, अंदर, बाहर, सामने, बीच, ओर, तरफ़, बाद, इसीलिए, बल्कि, सिर्फ़, केवल, बिल्कुल, थोड़ा, थोड़ी, ज़्यादा, ने, "
        + "श्री, भीड़, आँख, आँखें, सिर, मुँह, हाथ, पेड़, घर, दरवाज़ा, जंगल, पानी, खाना, पूँछ";

    public static readonly HashSet<string> Pronouns = RuleSets.Set(PronounList);
    public static readonly HashSet<string> NotNames = RuleSets.Set(NotNameList);

    /// <summary>Words that say what the noun before them is to the sentence; a noun with one is never who speaks (खरगोश से, खरगोश को).</summary>
    public static readonly IReadOnlySet<string> Postpositions = Folded(PostpositionList);

    /// <summary>The ones said mostly of somebody (टिंकू को, टिंकू का), less of how something is done (प्यार से).</summary>
    public static readonly IReadOnlySet<string> OfPeople = Folded("को, का, की, के");

    /// <summary>Words that may stand between a name and what follows it: शेर भी बोला.</summary>
    public static readonly IReadOnlySet<string> Particles = Folded(ParticleList);

    public static readonly IReadOnlySet<string> And = Folded(AndList);
    public static readonly IReadOnlySet<string> Conjunctions = Folded(ConjunctionList);
    public static readonly IReadOnlySet<string> Negations = Folded(NegationList);

    /// <summary>More than one of the noun that follows; nobody in particular speaks.</summary>
    public static readonly IReadOnlySet<string> Many = Folded(ManyList);

    /// <summary>Every word that is never a speaker's name.</summary>
    public static readonly IReadOnlySet<string> Never =
        Folded(string.Join(',', PronounList, NotNameList, PostpositionList, ParticleList, ConjunctionList, NegationList, ManyList));

    /// <summary>A clause with one of these has its own subject, whoever the last one was about.</summary>
    public static readonly IReadOnlySet<string> SubjectPronouns = Folded("मैं, मैंने, हम, हमने, तू, तूने, तुम, तुमने, आप, आपने, वह, वो, वे, यह, ये, उसने, उन्होंने, इसने, इन्होंने, जिसने, जिन्होंने, "
        + "किसने, किसी, किसीने, कोई, कौन, जो, सबने, सब, सभी, सभीने, दोनों, दोनोंने, तीनों, चारों, लोग, लोगों");

    /// <summary>Family words: दादी सीगल is somebody else than सीगल.</summary>
    public static readonly IReadOnlySet<string> Kin = Folded("पापा, पिता, अब्बा, दादा, दादू, नाना, नानू, चाचा, मामा, ताऊ, फूफा, मौसा, भैया, भाई, बेटा, बच्चा, माँ, मम्मी, अम्मा, अम्मी, माता, "
        + "दादी, नानी, चाची, मामी, मौसी, बुआ, ताई, दीदी, बहन, बेटी, बच्ची, कज़िन");

    /// <summary>Said of in the plural out of respect, so बोले is one person here and several anywhere else.</summary>
    public static readonly IReadOnlySet<string> Respected = Folded("पापा, पिता, बाबूजी, अब्बा, दादा, दादू, नाना, नानू, चाचा, मामा, ताऊ, फूफा, मौसा, भैया, माँ, मम्मी, अम्मा, अम्मी, माता, दादी, नानी, चाची, मामी, मौसी, बुआ, "
        + "ताई, दीदी, राजा, महाराजा, महाराज, बादशाह, सुल्तान, सम्राट, वज़ीर, मंत्री, रानी, महारानी, मलिका, बेगम, सेठ, साधु, पंडित, बाबा, ख्वाजा, काज़ी");

    /// <summary>What is done to the noun before it (खरगोश देखकर): that noun is not who speaks.</summary>
    public static readonly IReadOnlySet<string> Takes = Folded("देखकर, लेकर, पकड़कर, उठाकर, छोड़कर, सुनकर, कहकर, खाकर, पाकर, मारकर, बुलाकर, ढूँढकर, सोचकर, देखते, देखके, देख, सुन, लेते, पकड़ते, उठाते, ढूँढते, खाते, बुलाते");

    /// <summary>Size and order words that tell two of a kind apart (छोटा बिली, बड़ा बिली), with the words that mean the same under one kind.</summary>
    public static readonly IReadOnlyDictionary<string, (int Family, string Kind)> Contrasts = Table<(int, string)>(
        ("छोटा, छोटी, छोटे, नन्हा, नन्ही, नन्हे", (1, "small")),
        ("मँझला, मँझली, मँझले, मझला, मझली, मझले", (1, "middle")),
        ("बड़ा, बड़ी, बड़े", (1, "big")),
        ("पहला, पहली, पहले", (2, "first")),
        ("दूसरा, दूसरी, दूसरे", (2, "second")),
        ("तीसरा, तीसरी, तीसरे", (2, "third")),
        ("चौथा, चौथी, चौथे", (2, "fourth")));

    /// <summary>The saying verbs of one word. Those with a gender end as the speaker does (शेर बोला); the others need ने (शेर ने कहा).</summary>
    public static readonly IReadOnlyDictionary<string, HindiVerb> Verbs = Table(
        ("बोला, चिल्लाया, फुसफुसाया, गरजा, गुर्राया, गिड़गिड़ाया, बड़बड़ाया, बुदबुदाया, मिनमिनाया, मिमियाया, कहता, बोलता, पूछता, चिल्लाता, फुसफुसाता", new HindiVerb(Gender.Male)),
        ("बोली, बोलीं, चिल्लाई, चिल्लायी, चिल्लाईं, फुसफुसाई, फुसफुसायी, फुसफुसाईं, गरजी, गुर्राई, गिड़गिड़ाई, बड़बड़ाई, बुदबुदाई, मिनमिनाई, मिमियाई, कहती, बोलती, पूछती, चिल्लाती, फुसफुसाती", new HindiVerb(Gender.Female)),
        ("बोले, चिल्लाए, चिल्लाये, फुसफुसाए, फुसफुसाये, गरजे, गुर्राए, बड़बड़ाए, कहते, बोलते, पूछते, चिल्लाते", new HindiVerb(Gender.Unknown, Respect: true)),
        ("कहा, पूछा, पुकारा, समझाया, बताया, सोचा, गाया", new HindiVerb(Gender.Unknown, NeedsAgent: true)),
        // Only before a quote (शेर हँसा, “…”): after one it is as often the listener who laughs.
        ("हँसा, मुस्कुराया, मुस्कराया", new HindiVerb(Gender.Male, Reaction: true)),
        ("हँसी, हँसीं, मुस्कुराई, मुस्कराई, मुस्कुराईं", new HindiVerb(Gender.Female, Reaction: true)));

    private static readonly IReadOnlyDictionary<string, Gender> Helpers = Table(
        ("उठा, पड़ा, बैठा, रहा, लगा", Gender.Male), ("उठी, पड़ी, बैठी, रही, लगी, उठीं, पड़ीं, रहीं, लगीं", Gender.Female), ("उठे, पड़े, रहे, लगे", Gender.Unknown));

    // The last word of a clause that agrees with who it is about (शेर आया, लोमड़ी चली गई). The plurals say nothing of one character.
    private static readonly IReadOnlyDictionary<string, Gender> Endings = Table(
        ("था, गया, आया, रहा, लगा, चला, भागा, दौड़ा, उठा, बैठा, रुका, निकला, सोया, पहुँचा, लौटा, मुड़ा", Gender.Male),
        ("थी, गई, गयी, आई, आयी, रही, लगी, चली, भागी, दौड़ी, उठी, बैठी, रुकी, निकली, सोई, पहुँची, लौटी, मुड़ी", Gender.Female));

    private static readonly IReadOnlySet<string> SayingStems = Folded("बोल, कह, पूछ, चिल्ला, गा, कहने, बोलने, पूछने, चिल्लाने, गाने, पुकारने");
    private static readonly IReadOnlySet<string> Answers = Folded("जवाब दिया, उत्तर दिया, आवाज़ दी, आवाज़ लगाई, हाँक लगाई, कह दिया, कह डाला");

    private static readonly IReadOnlySet<string> Titles = Folded(MaleTitles + ", " + FemaleTitles + ", कज़िन");
    private static readonly IReadOnlyList<string> Animals = AnimalWords();
    private static readonly IReadOnlySet<string> Kinds = Folded(string.Join(',', Creatures, FemaleCreatures, string.Join(',', Animals)));
    private static readonly IReadOnlyDictionary<string, Gender> Genders = Table(
        (MaleTitles + ", " + MaleNames, Gender.Male), (FemaleTitles + ", " + FemaleNames + ", " + FemaleCreatures, Gender.Female));

    private static readonly IReadOnlyDictionary<string, string> Spellings =
        RuleSets.List(string.Join(',', MaleTitles, FemaleTitles, "कज़िन", MaleNames, FemaleNames, Creatures, FemaleCreatures, string.Join(',', Animals)))
            .DistinctBy(Devanagari.Fold).ToDictionary(Devanagari.Fold, StringComparer.Ordinal);

    /// <summary>Whether a word is a title, a name or an animal of the lists here.</summary>
    public static bool IsListed(string key) => Spellings.ContainsKey(key);

    public static string? ListedSpelling(string key) => Spellings.GetValueOrDefault(key);

    /// <summary>An animal or a creature: one word many characters of a story can share.</summary>
    public static bool IsKind(string key) => Kinds.Contains(key);

    public static bool IsTitle(string key) => Titles.Contains(key);

    public static Gender TableGender(string key) => Genders.GetValueOrDefault(key);

    public static Gender EndingGender(string key) => Endings.GetValueOrDefault(key);

    /// <summary>A saying verb of two words: बोल उठा, कहने लगी, जवाब दिया, आवाज़ लगाई.</summary>
    public static HindiVerb? TwoWordVerb(string first, string second)
    {
        if (Answers.Contains($"{first} {second}")) return new HindiVerb(Gender.Unknown, NeedsAgent: true);
        if (!SayingStems.Contains(first) || !Helpers.TryGetValue(second, out Gender gender)) return null;
        return new HindiVerb(gender, Respect: gender == Gender.Unknown);
    }

    /// <summary>Whether the word after a saying verb makes it something else: कहा गया and कहा जाता are "was said", कहते हुए is "while saying".</summary>
    public static bool UnmakesVerb(string next) => next is "गया" or "जाता" or "हुए" or "हुआ" or "हुई";

    private static List<string> AnimalWords() =>
        AnimalSoundWords.For(AppLanguages.Code(AppLanguage.Hindi)).Entries.SelectMany(e => e.Names).ToList();

    private static HashSet<string> Folded(string commaSeparated) =>
        RuleSets.List(commaSeparated).Select(Devanagari.Fold).ToHashSet(StringComparer.Ordinal);

    private static Dictionary<string, T> Table<T>(params (string Words, T Value)[] rows) =>
        rows.SelectMany(row => Folded(row.Words).Select(word => (Word: word, row.Value)))
            .DistinctBy(p => p.Word).ToDictionary(p => p.Word, p => p.Value, StringComparer.Ordinal);
}

/// <summary>A saying verb: whose ending it carries, whether the speaker needs ने, whether the form is plural or respectful (बोले), whether it only reacts (हँसा).</summary>
internal readonly record struct HindiVerb(Gender Speaker, bool NeedsAgent = false, bool Respect = false, bool Reaction = false);
