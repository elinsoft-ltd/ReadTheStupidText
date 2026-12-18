namespace DinoReader.Core;

/// <summary>Italian (Slice 664): « » and “ ” quotes, dash dialogue, lui/lei, and "-o"/"-a" name endings.</summary>
internal static class ItalianRules
{
    public static LanguageRules Create() => new(
        StraightQuote: '"',
        CurlyOpenQuote: '«',
        CurlyCloseQuote: '»',
        SpeechVerbs: RuleSets.Set("disse, dice, rispose, risponde, chiese, chiede, domandò, gridò, grida, sussurrò, sussurra, esclamò, esclama, aggiunse, "
            + "mormorò, replicò, spiegò, sospirò, rise, ridendo, dichiarò, annunciò, suggerì, pensò, chiamò, strillò, cantò, ordinò, protestò, continuò, "
            + "borbottò, ringhiò, balbettò, osservò, commentò, insistette, ribatté, rispondeva, urlò, bisbigliò, esortò, supplicò, piagnucolò, fischiò, "
            + "belò, muggì, abbaiò, cinguettò, squittì, ruggì"),
        AdverbSuffix: "mente",
        MaleTitles: RuleSets.Set("signor, signore, sig, re, principe, zio, nonno, padre, papà, babbo, fratello, papa, nonnino, cavaliere"),
        FemaleTitles: RuleSets.Set("signora, signorina, regina, principessa, zia, nonna, madre, mamma, sorella, mammina, nonnina"),
        TitleAbbreviations: RuleSets.Set("sig, sigra, dr, dott, prof"),
        MaleNames: RuleSets.Set("marco, luca, giovanni, giuseppe, paolo, pietro, pinocchio, mario, luigi, antonio, francesco, andrea, matteo, lorenzo, "
            + "leonardo, alessandro, davide, simone, stefano, giorgio, carlo, franco, enrico, roberto, fabio, gianni, tommaso, riccardo, filippo, "
            + "edoardo, gabriele, emanuele, nicola, giulio, ugo, bruno, tonio, beppe, geppetto, pippo, gino, leo, tino, pino, rocco"),
        FemaleNames: RuleSets.Set("maria, anna, giulia, sofia, francesca, chiara, sara, laura, elena, martina, alice, giorgia, lucia, paola, valentina, "
            + "silvia, elisa, federica, roberta, claudia, cristina, rosa, carla, ilaria, beatrice, aurora, emma, ginevra, camilla, gaia, greta, "
            + "cenerentola, biancaneve, lola, rita, teresa, luna, stella, nina, bianca, fiamma, gemma"),
        MaleSubjectPronouns: RuleSets.Set("lui, egli"),
        FemaleSubjectPronouns: RuleSets.Set("lei, ella"),
        MalePronouns: RuleSets.Set("lui, egli, loro"),
        FemalePronouns: RuleSets.Set("lei, ella"),
        NonNameWords: RuleSets.Set("il, lo, la, i, gli, le, un, uno, una, e, ed, ma, o, oppure, poi, allora, presto, quando, come, dopo, prima, mentre, "
            + "sì, no, oh, bene, io, tu, lui, lei, noi, voi, loro, che, chi, dove, perché, cosa, quale, questo, questa, quello, quella, ecco, qui, lì, "
            + "là, se, ogni, con, in, a, da, di, per, su, tra, fra, mio, mia, miei, tuo, tua, suo, sua, nostro, nostra, tutto, tutti, tutte, ciao, "
            + "buongiorno, buonasera, grazie, prego, al, allo, alla, ai, agli, alle, del, dello, della, dei, degli, delle, nel, nello, nella, sul, "
            + "sulla, senza, fino, ancora, anche, già, sempre, mai, nessuno, qualcuno, ora, adesso, così, finalmente, improvvisamente"),
        IndefinitePronouns: RuleSets.Set("tutti, tutto, ognuno, nessuno, qualcuno, entrambi, noi, loro, ciascuno, tutte"),
        SentenceTerminators: ".!?…",
        DialogueGapChars: RuleSets.GapChars,
        ExtraOpenQuotes: "“",
        ExtraCloseQuotes: "”",
        DialogueDashes: "—―–",
        MaleNameEndings: RuleSets.List("o"),
        FemaleNameEndings: RuleSets.List("a"),
        Flavours: FlavourWords.Italian);
}
