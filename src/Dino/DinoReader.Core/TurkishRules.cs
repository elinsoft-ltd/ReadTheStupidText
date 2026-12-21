using System.Globalization;

namespace DinoReader.Core;

/// <summary>
/// Turkish (Slice 664): “…” and « » quotes, dash dialogue and verb-final speech tags ("dedi Pip", "diye sordu Pip"). Turkish has no
/// gendered pronoun ("o" is he, she and it) or gendered verb, so gender comes from titles and names only. A word that starts with
/// i or ı is also listed with its Turkish capital (İ, I): sets compare without a culture, which never matches "İyi" to "iyi".
/// </summary>
internal static class TurkishRules
{
    private static readonly TextInfo Casing = CultureInfo.GetCultureInfo("tr-TR").TextInfo;

    private const string Verbs = "dedi, der, diyor, dediler, sordu, sorar, cevapladı, yanıtladı, bağırdı, bağırdılar, fısıldadı, haykırdı, "
        + "mırıldandı, seslendi, ekledi, düşündü, söyledi, güldü, ağladı, inledi, homurdandı, kükredi, ciyakladı, uyardı, önerdi, açıkladı";

    public static LanguageRules Create() => new(
        StraightQuote: '"',
        CurlyOpenQuote: '“',
        CurlyCloseQuote: '”',
        SpeechVerbs: WithDiye(Words(Verbs)),
        AdverbSuffix: "",
        MaleTitles: Words(MaleTitleList),
        FemaleTitles: Words(FemaleTitleList),
        TitleAbbreviations: Words("dr, prof"),
        MaleNames: Words("ali, ahmet, mehmet, mustafa, can, cem, emre, murat, hasan, hüseyin, ibrahim, ilker, ismail, yusuf, ömer, osman, "
            + "eren, kerem, mert, burak, arda, kaan, efe, yiğit, onur, tolga, umut, keloğlan, fred, pinokyo"),
        FemaleNames: Words("ayşe, fatma, zeynep, elif, emine, hatice, merve, selin, defne, ela, ece, nil, melis, buse, asya, ada, irem, ipek, "
            + "ilayda, ırmak, gül, lale, seda, sude, nehir, mina, külkedisi"),
        MaleSubjectPronouns: Words(""),
        FemaleSubjectPronouns: Words(""),
        MalePronouns: Words(""),
        FemalePronouns: Words(""),
        NonNameWords: Words("ve, ile, ama, fakat, ancak, sonra, önce, bir, bu, şu, o, onlar, ben, sen, biz, siz, evet, hayır, ah, of, oh, ay, "
            + "hey, haydi, hadi, neden, niçin, nasıl, nerede, kim, ne, hangi, burada, orada, şurada, şimdi, yarın, dün, bugün, ertesi, "
            + "derken, birden, birdenbire, ansızın, sonunda, nihayet, her, hiç, çok, daha, en, de, da, ki, eğer, çünkü, lütfen, "
            + "teşekkürler, merhaba, günaydın, peki, tamam, işte, artık, yine, hemen, yavaşça, küçük, büyük, yaşlı, benim, senin, onun, "
            + "bizim, iyi, güzel, yaşasın, vay, aman, eyvah, belki, ya, yoksa, bile, için, gibi, kadar, diye, içeri, dışarı, zaten, "
            + "herkes, hepsi, kimse, biri, ikisi, böylece, oysa, öyle, böyle, pekala, günlerden, zamanlar"),
        IndefinitePronouns: Words("herkes, hepsi, kimse, biri, birisi, ikisi, hiçbiri, hiçbir, onlar, biz, bazıları"),
        SentenceTerminators: ".!?…",
        DialogueGapChars: RuleSets.GapChars,
        ExtraOpenQuotes: "«„",
        ExtraCloseQuotes: "»“",
        DialogueDashes: "—―–",
        Flavours: FlavourWords.Turkish,
        NameLead: "(?:diye[ \t]+)?",
        // "dedi Pip'e" is said TO Pip: a name after the verb with an apostrophe suffix is not the speaker. The lookahead reads the
        // whole capitalised run, so a shorter backtracked name ("Küçük" of "Küçük Pip'e") does not pass either.
        VerbNameGuard: ListenerGuard());

    private const string MaleTitleList = "bay, bey, amca, dayı, dede, baba, kral, prens, ağabey, abi, efendi, sultan, usta, kaptan, babacık, dedecik";
    private const string FemaleTitleList = "bayan, hanım, teyze, hala, nine, anne, kraliçe, prenses, abla, yenge, anneanne, babaanne, nineciğim, anneciğim";

    // The listener: a name with an apostrophe dative ("Pip'e"), or a name phrase whose title takes the dative ("Ali amcaya",
    // "Ayşe teyzeye": title + a or e, with y between two vowels). The title may already sit inside the matched name.
    private static string ListenerGuard()
    {
        string titles = string.Join('|', (MaleTitleList + "," + FemaleTitleList).Split(',').Select(t => t.Trim()));
        return @"(?!\p{L}*(?:[ \t]+\p{Lu}\p{L}*)*['’]\p{L}"
            + $@"|(?i:[ \t]+(?:{titles})y?[ae](?!\p{{L}})|(?<=\b(?:{titles}))y?[ae](?!\p{{L}})))";
    }

    /// <summary>A case-insensitive set that also holds the Turkish capital of every word starting with i or ı.</summary>
    internal static HashSet<string> Words(string commaSeparated)
    {
        HashSet<string> words = RuleSets.Set(commaSeparated);
        words.UnionWith(words.Where(w => w[0] is 'i' or 'ı').Select(w => Casing.ToUpper(w[0]) + w[1..]).ToList());
        return words;
    }

    // "diye" joins the line to its verb ("Kim o?" diye sordu Pip), so each verb also counts with it in front.
    private static HashSet<string> WithDiye(HashSet<string> verbs) =>
        RuleSets.Union(verbs, Words(string.Join(',', verbs.Select(v => "diye " + v))));
}
