namespace DinoReader.Core;

/// <summary>Polish (Slice 664): „…” and « » quotes, dash dialogue, on/ona, and past-tense verbs that show the speaker's gender.</summary>
internal static class PolishRules
{
    private static readonly HashSet<string> MaleVerbs = RuleSets.Set("powiedział, zapytał, spytał, odpowiedział, odparł, krzyknął, zawołał, "
        + "szepnął, wyszeptał, dodał, pomyślał, zauważył, westchnął, zaśmiał, roześmiał, wykrzyknął, mruknął, burknął, zawył, zapiszczał, "
        + "zaproponował, wyjaśnił, oznajmił, zażądał, kontynuował, błagał, sprzeciwił, wtrącił, jęknął, zapłakał, zaśpiewał, rzekł, "
        + "mówił, pytał, wołał, krzyczał, szeptał, odpowiadał, śmiał");

    private static readonly HashSet<string> FemaleVerbs = RuleSets.Set("powiedziała, zapytała, spytała, odpowiedziała, odparła, krzyknęła, zawołała, "
        + "szepnęła, wyszeptała, dodała, pomyślała, zauważyła, westchnęła, zaśmiała, roześmiała, wykrzyknęła, mruknęła, burknęła, zawyła, zapiszczała, "
        + "zaproponowała, wyjaśniła, oznajmiła, zażądała, kontynuowała, błagała, sprzeciwiła, wtrąciła, jęknęła, zapłakała, zaśpiewała, rzekła, "
        + "mówiła, pytała, wołała, krzyczała, szeptała, odpowiadała, śmiała");

    private static readonly HashSet<string> OtherVerbs = RuleSets.Set("powiedzieli, powiedziały, zapytali, zapytały, odpowiedzieli, odpowiedziały, "
        + "zawołali, zawołały, krzyknęli, krzyknęły, mówi, mówią, pyta, pytają, odpowiada, odpowiadają, woła, wołają, szepcze, dodaje");

    public static LanguageRules Create() => new(
        StraightQuote: '"',
        CurlyOpenQuote: '„',
        CurlyCloseQuote: '”',
        SpeechVerbs: RuleSets.Union(RuleSets.Union(MaleVerbs, FemaleVerbs), OtherVerbs),
        AdverbSuffix: "o",
        MaleTitles: RuleSets.Set("pan, wuj, wujek, dziadek, dziadziuś, tata, tato, ojciec, brat, król, książę, car, rycerz, kapitan"),
        FemaleTitles: RuleSets.Set("pani, panna, ciocia, ciotka, babcia, babunia, mama, mamo, matka, siostra, królowa, księżniczka, caryca"),
        TitleAbbreviations: RuleSets.Set("p, dr, prof, św"),
        MaleNames: RuleSets.Set("piotr, jan, janek, jaś, kuba, jakub, adam, tomek, tomasz, marek, paweł, michał, marcin, krzysztof, andrzej, "
            + "stanisław, stasiu, józef, józek, antoni, franek, franciszek, wojtek, wojciech, szymon, filip, mateusz, maciej, bartek, łukasz, "
            + "kacper, igor, kamil, olek, aleksander, borys, leon, hubert, staś, bolek, lolek, jacek, zbyszek, rafał, dawid, oskar, maks, "
            + "kopciuszek, pinokio, jasiu, krzyś"),
        FemaleNames: RuleSets.Set("anna, ania, maria, marysia, kasia, katarzyna, małgorzata, małgosia, agnieszka, ewa, zofia, zosia, julia, "
            + "magda, magdalena, joanna, asia, aleksandra, ola, natalia, hania, hanna, basia, barbara, monika, alicja, wiktoria, lena, maja, "
            + "gosia, jadwiga, irena, krystyna, danuta, halina, helena, elżbieta, ela, weronika, kinga, zuzia, zuzanna, lila, ada, emilia, "
            + "kopciuszek, calineczka, królewna"),
        MaleSubjectPronouns: RuleSets.Set("on"),
        FemaleSubjectPronouns: RuleSets.Set("ona"),
        MalePronouns: RuleSets.Set("on, jego, mu, go"),
        FemalePronouns: RuleSets.Set("ona, jej, ją"),
        NonNameWords: RuleSets.Set("i, a, ale, lub, albo, oraz, więc, wtedy, potem, nagle, kiedyś, gdy, kiedy, jak, po, przed, aż, "
            + "wreszcie, szybko, tak, nie, o, oj, ach, och, ja, ty, on, ona, ono, my, wy, oni, one, to, ten, ta, te, tamten, "
            + "tam, tu, tutaj, co, gdzie, dlaczego, czemu, kto, jaki, który, w, we, na, z, ze, u, do, od, dla, przy, bez, "
            + "nad, pod, za, przez, mój, moja, moje, twój, twoja, twoje, nasz, wasz, jego, jej, ich, wszyscy, wszystko, każdy, "
            + "cześć, dzień, dobry, dziękuję, proszę, jeśli, jeżeli, żeby, też, także, jeszcze, już, tylko, dobrze, oto, może, czy, "
            + "pewnego, razu, dawno, pewien, pewna, zawsze, nigdy, nikt, ktoś, teraz, wkrótce, ciągle, mały, mała, duży, duża"),
        IndefinitePronouns: RuleSets.Set("wszyscy, wszystko, wszystkie, nikt, ktoś, nic, obaj, obie, oni, one, my, każdy, każda, nikogo"),
        SentenceTerminators: ".!?…",
        DialogueGapChars: RuleSets.GapChars,
        ExtraOpenQuotes: "«“",
        ExtraCloseQuotes: "»",
        DialogueDashes: "—―–",
        MaleVerbs: MaleVerbs,
        FemaleVerbs: FemaleVerbs,
        FemaleNameEndings: RuleSets.List("a"),
        Flavours: FlavourWords.Polish);
}
