using System.Collections.Concurrent;
using Sirous.Reading.Application.Reading;

namespace DinoReader.Core;

/// <summary>
/// The small words <see cref="AnimalGuess"/> relies on, written for each language (Slice 125): the <em>links</em> that may stand between a name and its animal word
/// ("Pip <b>the</b> pig", "a pig <b>called</b> Pip"), the <em>cues</em> that introduce a group of names ("Their names <b>were</b> Pip, Pop and Pim"), and the plural endings an
/// animal word may carry. A language with no list simply guesses less: a missed guess is better than a wrong one (the grown-up can set the animal on the cast screen).
/// </summary>
internal static class AnimalGuessWords
{
    private static readonly string[] EnglishEndings = ["s", "es"];
    private static readonly string[] OtherEndings = ["s", "es", "en", "er", "ar", "ne", "n", "ner"];
    private static readonly string[] GermanEndings = ["e", "en", "n", "er", "s", "nen"];
    private static readonly string[] TurkishEndings = ["ler", "lar"];

    // Plural forms English does not make with an ending, and the animal each belongs to.
    private static readonly Dictionary<string, AnimalKind> EnglishIrregularPlurals = new(StringComparer.OrdinalIgnoreCase)
    {
        ["sheep"] = AnimalKind.Sheep,
        ["mice"] = AnimalKind.Mouse,
        ["wolves"] = AnimalKind.Wolf,
        ["calves"] = AnimalKind.Cow,
    };

    private static readonly IReadOnlyDictionary<string, AnimalKind> NoIrregularPlurals = new Dictionary<string, AnimalKind>();

    // Romanian plurals change the word itself (porc, porci; capră, capre) and no fallback ending finds them, so they are listed, with and without the article.
    // "lei" alone is left out (it is also the money). "pisoi", "ponei" and "rățoi" are singular and plural alike: they are also
    // entry names, so (like English "sheep") they make a group and still describe one character.
    private static readonly IReadOnlyDictionary<string, AnimalKind> RomanianPlurals = PluralsOf(
        (AnimalKind.Owl, "bufnițe bufnițele cucuvele cucuvelele huhurezi huhurezii"),
        (AnimalKind.Rooster, "cocoși cocoșii cocoșei cocoșeii"),
        (AnimalKind.Goat, "capre caprele iezi iezii iezișori iezișorii țapi țapii"),
        (AnimalKind.Sheep, "oi oile miei mieii mielușei mielușeii berbeci berbecii oițe oițele"),
        (AnimalKind.Cow, "vaci vacile viței vițeii tauri taurii boi boii văcuțe văcuțele"),
        (AnimalKind.Cat, "pisici pisicile pisoi pisoii motani motanii pisicuțe pisicuțele mâțe mâțele"),
        (AnimalKind.Dog, "câini câinii căței cățeii dulăi dulăii"),
        (AnimalKind.Duck, "rațe rațele rățuște rățuștele boboci bobocii rățoi rățoii"),
        (AnimalKind.Pig, "porci porcii purcei purceii purceluși purcelușii scroafe scroafele porcușori porcușorii"),
        (AnimalKind.Hen, "găini găinile găinușe găinușele cloști cloștile"),
        (AnimalKind.Horse, "cai caii căluți căluții mânji mânjii iepe iepele ponei poneii"),
        (AnimalKind.Frog, "broaște broaștele broscuțe broscuțele mormoloci mormolocii brotaci brotacii"),
        (AnimalKind.Mouse, "șoareci șoarecii șoricei șoriceii șoricuți șoricuții"),
        (AnimalKind.Lion, "leii leoaice leoaicele"),
        (AnimalKind.Bee, "albine albinele albinuțe albinuțele bondari bondarii"),
        (AnimalKind.Wolf, "lupi lupii lupoaice lupoaicele lupișori lupișorii"),
        (AnimalKind.Bird, "păsări păsările păsărele păsărelele vrăbii vrăbiile vrăbiuțe vrăbiuțele gaițe gaițele"),
        (AnimalKind.Rabbit, "iepuri iepurii iepurași iepurașii"),
        (AnimalKind.Bear, "urși urșii ursuleți ursuleții ursoaice ursoaicele"));

    // Hindi plurals change the vowel sign at the end (बिल्ली, बिल्लियाँ). The -े form of a masculine word (कुत्ते) is also its singular before a postposition,
    // so it is left out: it is an entry name in AnimalSoundTables and describes one animal.
    private static readonly IReadOnlyDictionary<string, AnimalKind> HindiPlurals = PluralsOf(
        (AnimalKind.Owl, "उल्लुओं"),
        (AnimalKind.Rooster, "मुर्गों"),
        (AnimalKind.Goat, "बकरियाँ बकरियां बकरियों बकरों मेमनों"),
        (AnimalKind.Sheep, "भेड़ें भेड़ों"),
        (AnimalKind.Cow, "गायें गायों बछड़ों बैलों"),
        (AnimalKind.Cat, "बिल्लियाँ बिल्लियां बिल्लियों"),
        (AnimalKind.Dog, "कुत्तों पिल्लों"),
        (AnimalKind.Duck, "बत्तखें बत्तखों बतखें बतखों"),
        (AnimalKind.Pig, "सूअरों सुअरों"),
        (AnimalKind.Hen, "मुर्गियाँ मुर्गियां मुर्गियों चूज़ों"),
        (AnimalKind.Horse, "घोड़ों"),
        (AnimalKind.Frog, "मेंढकों मेढकों"),
        (AnimalKind.Mouse, "चूहों"),
        (AnimalKind.Lion, "शेरों"),
        (AnimalKind.Bee, "मधुमक्खियाँ मधुमक्खियां मधुमक्खियों भौंरों"),
        (AnimalKind.Wolf, "भेड़ियों"),
        (AnimalKind.Bird, "चिड़ियाँ चिड़ियां चिड़ियों पक्षियों पंछियों"),
        (AnimalKind.Rabbit, "खरगोशों"),
        (AnimalKind.Bear, "भालुओं"));

    // The word sets are built once per language: the guess runs on every cast render and story analysis.
    private static readonly ConcurrentDictionary<AppLanguage, HashSet<string>> LinkSets = new();
    private static readonly ConcurrentDictionary<AppLanguage, HashSet<string>> CueSets = new();
    private static readonly ConcurrentDictionary<AppLanguage, HashSet<string>> ConjunctionSets = new();
    private static readonly ConcurrentDictionary<AppLanguage, HashSet<string>> PrepositionSets = new();

    private static AppLanguage Which(string? language)
    {
        return AppLanguages.TryParse(RuleSets.PrimaryCode(language), out AppLanguage parsed) ? parsed : AppLanguage.English;
    }

    /// <summary>The endings that make an animal word a plural in <paramref name="language"/>.</summary>
    public static string[] PluralEndings(string? language)
    {
        return Which(language) switch
        {
            AppLanguage.English => EnglishEndings,
            AppLanguage.German => GermanEndings,
            // Its plurals are listed (RomanianPlurals); an ending would only find other words ("porcar", a swineherd).
            AppLanguage.Romanian => [],
            AppLanguage.Hindi => [], // listed too (HindiPlurals)
            AppLanguage.Turkish => TurkishEndings,
            _ => OtherEndings,
        };
    }

    /// <summary>Whether the endings only ever make a plural (English "pigs"); elsewhere they can be a definite singular too (Swedish "grisen").</summary>
    public static bool EndingsAreOnlyPlural(string? language)
    {
        return Which(language) == AppLanguage.English;
    }

    /// <summary>The plural forms of <paramref name="language"/> that carry no ending, with their animal (English, Romanian and Hindi).</summary>
    public static IReadOnlyDictionary<string, AnimalKind> IrregularPlurals(string? language)
    {
        return Which(language) switch
        {
            AppLanguage.English => EnglishIrregularPlurals,
            AppLanguage.Romanian => RomanianPlurals,
            AppLanguage.Hindi => HindiPlurals,
            _ => NoIrregularPlurals,
        };
    }

    private static Dictionary<string, AnimalKind> PluralsOf(params (AnimalKind Kind, string Words)[] rows)
    {
        return rows.SelectMany(row => Set(row.Words).Select(word => (Word: word, row.Kind)))
            .ToDictionary(p => p.Word, p => p.Kind, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>The single words that may stand between a name and its animal word (articles and "called").</summary>
    public static HashSet<string> Links(string? language)
    {
        return LinkSets.GetOrAdd(Which(language), l => Set(l switch
        {
            AppLanguage.French => "le la les l un une appelé appelée nommé nommée",
            AppLanguage.Spanish => "el la los las un una llamado llamada",
            AppLanguage.Portuguese => "o a os as um uma chamado chamada",
            AppLanguage.Dutch => "de het een genaamd",
            AppLanguage.German => "der die das den dem ein eine einen namens genannt",
            AppLanguage.Italian => "il lo la i gli le l un uno una chiamato chiamata",
            AppLanguage.Polish => "zwany zwana zwane o imieniu",
            AppLanguage.Ukrainian => "званий звана зване називався називалася",
            AppLanguage.Korean => "라는 이라는",
            AppLanguage.Romanian => "un o numit numită",
            AppLanguage.Turkish => "bir adlı isimli",
            AppLanguage.Hindi => "नाम नामक",
            AppLanguage.Danish => "en et den det kaldet",
            AppLanguage.Swedish => "en ett den det kallad",
            AppLanguage.Norwegian => "en et den det kalt",
            AppLanguage.English => "the a an called named",
            _ => string.Empty,
        }));
    }

    /// <summary>The words that say "the names are ..." between a plural animal word and a list of names.</summary>
    public static HashSet<string> Cues(string? language)
    {
        return CueSets.GetOrAdd(Which(language), l => Set(l switch
        {
            AppLanguage.French => "appelés appelées appelaient étaient sont noms",
            AppLanguage.Spanish => "llamados llamadas llamaban eran son nombres",
            AppLanguage.Portuguese => "chamados chamadas chamavam eram são nomes",
            AppLanguage.Dutch => "heetten heten genaamd waren zijn namen",
            AppLanguage.German => "hießen heißen genannt waren sind namen namens",
            AppLanguage.Italian => "chiamati chiamate chiamavano erano sono nomi",
            AppLanguage.Polish => "nazywali nazywały nazywano zwani zwane byli były są imiona imionami",
            AppLanguage.Ukrainian => "звані називалися називались були є імена",
            AppLanguage.Korean => "이름은 이름이 이름을",
            AppLanguage.Romanian => "numiți numite chemau erau sunt nume",
            AppLanguage.Turkish => "adları isimleri adlarıydı isimleriydi",
            AppLanguage.Hindi => "नाम थे थीं",
            AppLanguage.Danish => "hed hedder kaldet var navne",
            AppLanguage.Swedish => "hette heter kallade var namn",
            AppLanguage.Norwegian => "het heter kalt var navn",
            AppLanguage.English => "called named were are names",
            _ => string.Empty,
        }));
    }

    /// <summary>The words that join the names of a list ("Pip, Pop <b>and</b> Pim").</summary>
    public static HashSet<string> Conjunctions(string? language)
    {
        return ConjunctionSets.GetOrAdd(Which(language), l => Set(l switch
        {
            AppLanguage.French => "et ou",
            AppLanguage.Spanish => "y e o u",
            AppLanguage.Portuguese => "e ou",
            AppLanguage.Dutch => "en of",
            AppLanguage.German => "und oder",
            AppLanguage.Italian => "e ed o oppure",
            AppLanguage.Polish => "i oraz a lub albo",
            AppLanguage.Ukrainian => "і й та або чи",
            AppLanguage.Korean => "그리고 와 과 이와 이랑 랑 또는 하고",
            AppLanguage.Romanian => "și iar sau ori",
            AppLanguage.Turkish => "ve veya ile ya",
            AppLanguage.Hindi => "और या व तथा",
            AppLanguage.Danish => "og eller",
            AppLanguage.Swedish => "och eller",
            AppLanguage.Norwegian => "og eller",
            AppLanguage.English => "and or",
            _ => string.Empty,
        }));
    }

    /// <summary>The words that put an animal word somewhere else ("Mia and Leo were <b>near</b> cats"), so a "were ..." gap that holds one is not a group introduction.</summary>
    public static HashSet<string> Prepositions(string? language)
    {
        return PrepositionSets.GetOrAdd(Which(language), l => Set(l switch
        {
            AppLanguage.French => "près avec sans de du des dans sur sous chez par pour contre",
            AppLanguage.Spanish => "cerca con sin de del en sobre bajo por para contra",
            AppLanguage.Portuguese => "perto com sem de do da em sobre sob por para contra",
            AppLanguage.Dutch => "bij met zonder van in op onder door voor tegen naast",
            AppLanguage.German => "bei mit ohne von in auf unter durch für gegen neben nahe",
            AppLanguage.Italian => "vicino con senza di del della in su sotto per contro accanto",
            AppLanguage.Polish => "obok blisko z ze bez od w we na pod nad przez dla przeciw koło przy",
            AppLanguage.Ukrainian => "біля з із зі без в у на під над для проти поруч",
            AppLanguage.Korean => "옆에 곁에 함께 없이 위에 아래 앞에 뒤에",
            AppLanguage.Romanian => "lângă aproape cu fără de din în pe sub la pentru contra spre",
            AppLanguage.Turkish => "yanında yakınında ile için gibi karşı üstünde altında içinde",
            AppLanguage.Hindi => "पास साथ बिना में पर से को नीचे सामने ऊपर पीछे",
            AppLanguage.Danish => "ved med uden af i på under af for mod nær",
            AppLanguage.Swedish => "vid med utan av i på under av för mot nära",
            AppLanguage.Norwegian => "ved med uten av i på under for mot nær",
            AppLanguage.English => "near by with without of from in on at under for against beside behind",
            _ => string.Empty,
        }));
    }

    private static HashSet<string> Set(string words)
    {
        return new HashSet<string>(RomanianWords.WithCedilla(words.Split(' ', StringSplitOptions.RemoveEmptyEntries)), StringComparer.OrdinalIgnoreCase);
    }
}
