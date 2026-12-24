namespace DinoReader.Core;

/// <summary>
/// Slice 485: the two sentences the narrator says around a book, written for each of Dino's languages: the ending line ("And that was the story of {title}.") and the
/// lead-in of the next book in a playlist ("Now, the story of {title}."). The title is the book's name in that language (<c>StoryTranslator.ShelfTitle</c>). The
/// premade-audio pipeline renders these as the ending and now-story clips; a language with no entry reads in English.
/// </summary>
public static class StoryEndingLine
{
    private const string FallbackLanguage = "en";
    private const string TitlePlaceholder = "{0}";
    private const char Danda = '।';

    private static readonly Dictionary<string, string> Endings = new(StringComparer.Ordinal)
    {
        ["en"] = "And that was the story of {0}.",
        ["fa"] = "و این بود داستان {0}.",
        ["fr"] = "Et voilà l'histoire de {0}.",
        ["es"] = "Y esa fue la historia de {0}.",
        ["pt"] = "E essa foi a história de {0}.",
        ["zh"] = "这就是{0}的故事。",
        ["ar"] = "وكانت تلك قصة {0}.",
        ["ru"] = "Вот и вся история про {0}.",
        ["ja"] = "これで、{0}のおはなしはおしまい。",
        ["da"] = "Og det var historien om {0}.",
        ["fi"] = "Ja tämä oli tarina: {0}.",
        ["sv"] = "Och det var berättelsen om {0}.",
        ["nb"] = "Og det var historien om {0}.",
        ["nl"] = "En dat was het verhaal van {0}.",
        ["de"] = "Und das war die Geschichte von {0}.",
        ["it"] = "E questa era la storia di {0}.",
        ["pl"] = "I to była historia o {0}.",
        ["uk"] = "І це була історія про {0}.",
        ["ko"] = "이것이 {0} 이야기였어요.",
        ["ro"] = "Și aceasta a fost povestea {0}.",
        ["tr"] = "Bu, {0} adlı masaldı.",
        ["hi"] = "और यह थी कहानी: {0}।",
    };

    private static readonly Dictionary<string, string> NowStories = new(StringComparer.Ordinal)
    {
        ["en"] = "Now, the story of {0}.",
        ["fa"] = "و اکنون، داستان {0}.",
        ["fr"] = "Maintenant, l'histoire de {0}.",
        ["es"] = "Ahora, la historia de {0}.",
        ["pt"] = "Agora, a história de {0}.",
        ["zh"] = "现在，{0}的故事。",
        ["ar"] = "والآن، قصة {0}.",
        ["ru"] = "А теперь — история про {0}.",
        ["ja"] = "それでは、{0}のおはなし。",
        ["da"] = "Nu: historien om {0}.",
        ["fi"] = "Nyt: tarina {0}.",
        ["sv"] = "Nu: berättelsen om {0}.",
        ["nb"] = "Nå: historien om {0}.",
        ["nl"] = "Nu, het verhaal van {0}.",
        ["de"] = "Jetzt die Geschichte von {0}.",
        ["it"] = "Ora, la storia di {0}.",
        ["pl"] = "Teraz: historia o {0}.",
        ["uk"] = "Тепер історія про {0}.",
        ["ko"] = "이번에는 {0} 이야기예요.",
        ["ro"] = "Acum, povestea {0}.",
        ["tr"] = "Şimdi sırada {0} masalı.",
        ["hi"] = "अब सुनिए कहानी: {0}।",
    };

    /// <summary>The ending sentence for <paramref name="title"/> in <paramref name="language"/> (a code in <see cref="UiLanguage.Supported"/>).</summary>
    public static string Ending(string language, string title) => Compose(Endings, language, title);

    /// <summary>The "Now, the story of …" sentence for <paramref name="title"/> in <paramref name="language"/>.</summary>
    public static string NowStory(string language, string title) => Compose(NowStories, language, title);

    /// <summary>True when both sentences are written for the language (the coverage test walks <see cref="UiLanguage.Supported"/>).</summary>
    public static bool Has(string language) => Endings.ContainsKey(language) && NowStories.ContainsKey(language);

    private static string Compose(Dictionary<string, string> table, string language, string title)
    {
        string pattern = table.TryGetValue(language, out string? found) ? found : table[FallbackLanguage];
        // A Hindi title that ends its own sentence ("…!") takes no danda after it.
        if (pattern.EndsWith(Danda) && EndsSentence(title)) pattern = pattern[..^1];
        return pattern.Replace(TitlePlaceholder, title, StringComparison.Ordinal);
    }

    private static bool EndsSentence(string title) => title.Length > 0 && title[^1] is '!' or '?' or Danda;
}
