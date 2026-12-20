namespace DinoReader.Core;

/// <summary>Romanian (Slice 664): „…” and « » quotes, dash dialogue, el/ea. Past-tense speech verbs ("spuse", "a spus") do not show the speaker's gender.</summary>
internal static class RomanianRules
{
    public static LanguageRules Create() => new(
        StraightQuote: '"',
        CurlyOpenQuote: '„',
        CurlyCloseQuote: '”',
        SpeechVerbs: RuleSets.Set("spuse, spune, zise, zice, întrebă, răspunse, răspunde, strigă, șopti, șoptește, exclamă, adăugă, murmură, replică, "
            + "explică, oftă, râse, râde, declară, anunță, propuse, gândi, chemă, țipă, cântă, porunci, protestă, continuă, mormăi, mârâi, "
            + "bâigui, observă, insistă, urlă, rugă, scânci, behăi, mugi, lătră, ciripi, chițăi, răcni, "
            + "spus, zis, întrebat, răspuns, strigat, șoptit, exclamat, adăugat"),
        AdverbSuffix: "",
        MaleTitles: RuleSets.Set("domnul, domn, nenea, unchiul, unchi, bunicul, bunic, moș, moșul, tata, tati, tatăl, frate, fratele, rege, regele, "
            + "prinț, prințul, împărat, împăratul, căpitan, căpitanul"),
        FemaleTitles: RuleSets.Set("doamna, doamnă, domnișoara, tanti, mătușa, bunica, bunică, baba, mama, mami, sora, soră, regina, regină, "
            + "prințesa, prințesă, împărăteasa"),
        TitleAbbreviations: RuleSets.Set("dl, dna, dra, dr, prof, sf"),
        MaleNames: RuleSets.Set("andrei, ion, ionel, gigel, mihai, alexandru, alex, george, gheorghe, nicolae, nicu, vasile, ștefan, radu, matei, "
            + "luca, david, gabriel, florin, costin, costel, petre, petru, petrică, ionuț, cristian, cristi, daniel, adrian, marius, victor, "
            + "tudor, vlad, pavel, ilie, grigore, traian, dorel, mircea, iacob, făt-frumos, pinocchio"),
        FemaleNames: RuleSets.Set("maria, ana, ioana, elena, andreea, alexandra, gabriela, mihaela, cristina, raluca, daniela, irina, simona, "
            + "ileana, sofia, daria, antonia, bianca, carmen, corina, diana, delia, roxana, ramona, monica, oana, adriana, anca, sanda, "
            + "veronica, florentina, lenuța, măriuca, ilinca, anisia, cenușăreasa"),
        MaleSubjectPronouns: RuleSets.Set("el"),
        FemaleSubjectPronouns: RuleSets.Set("ea"),
        MalePronouns: RuleSets.Set("el, lui, său"),
        FemalePronouns: RuleSets.Set("ea, ei"),
        NonNameWords: RuleSets.Set("și, iar, dar, însă, sau, ori, deci, atunci, apoi, deodată, când, cum, după, înainte, până, în, sfârșit, "
            + "repede, da, nu, o, oh, ah, vai, bine, eu, tu, el, ea, noi, voi, ei, ele, care, ce, cine, unde, de, ce, care, acest, această, "
            + "acesta, aceasta, acel, acea, acela, aceea, aici, acolo, la, cu, pe, din, pentru, prin, peste, sub, fără, spre, meu, mea, mei, "
            + "tău, ta, său, sa, nostru, noastră, vostru, lor, lui, tot, toți, toate, fiecare, salut, bună, ziua, mulțumesc, rog, dacă, că, "
            + "să, mai, deja, doar, iată, poate, oare, odată, a, al, ai, ale, un, o, niște, mereu, niciodată, nimeni, cineva, acum, curând, "
            + "mic, mică, mare"),
        IndefinitePronouns: RuleSets.Set("toți, toate, tot, fiecare, nimeni, cineva, nimic, amândoi, amândouă, ei, ele, noi, niciunul"),
        SentenceTerminators: ".!?…",
        DialogueGapChars: RuleSets.GapChars,
        ExtraOpenQuotes: "«“",
        ExtraCloseQuotes: "»",
        DialogueDashes: "—―–",
        FemaleNameEndings: RuleSets.List("a"),
        Flavours: FlavourWords.Romanian);
}
