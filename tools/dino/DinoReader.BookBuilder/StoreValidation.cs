using System.Text.Json;
using DinoReader.Core;
using Sirous.Reading.Domain.Reading;

namespace DinoReader.BookBuilder;

/// <summary>
/// Slice 239: what <c>build --live</c> (the <c>publish-store</c> job, which runs no test suite) checks about each store book before anything is built or uploaded: a unique id, the required
/// <c>book.json</c> fields, a page count a store book may have, one picture per page, a complete <c>titles.json</c> and a cast whose named characters each have their own voice. Any problem fails the build.
/// </summary>
internal static class StoreValidation
{
    /// <summary>Slice 558: how far a book's checks go. Each stage includes the one before: <see cref="Text"/> needs only the words, <see cref="Pictures"/> adds the pictures, <see cref="Audio"/> adds the audio packs.</summary>
    internal enum Stage
    {
        Text,
        Pictures,
        Audio,
    }

    /// <summary>The stage named by a <c>--stage</c> value (<c>text</c>, <c>pictures</c>, <c>audio</c>); null when it is none of them.</summary>
    internal static Stage? ParseStage(string? name) =>
        Enum.TryParse(name, ignoreCase: true, out Stage stage) && Enum.IsDefined(stage) && !int.TryParse(name, out _) ? stage : null;

    private const int MinPages = 8;
    private const int MaxPagesUnderFive = 18; // the user's limit for a store book (2026-10-26, X Marks the Treasure!)
    private const int MaxPagesFromFive = 26; // books whose minimum age is 5 or more may be longer (owner, 2026-12-17)
    private const int OlderBookMinAge = 5;
    private const int MaxAge = 18;

    /// <summary>The most pages a store book may have: 26 when its minimum age is 5 or more, else 18.</summary>
    internal static int MaxPagesFor(int ageMin) => ageMin >= OlderBookMinAge ? MaxPagesFromFive : MaxPagesUnderFive;

    /// <summary>Every problem of the given store books (and of any id shared with another book); empty when all are fine.</summary>
    public static IReadOnlyList<string> Problems(IEnumerable<BookFolder> storeBooks)
    {
        var problems = new List<string>();
        problems.AddRange(BookCommands.IdProblems());
        foreach (BookFolder book in storeBooks)
        {
            problems.AddRange(BookProblems(book));
        }

        return problems;
    }

    /// <summary>The problems of each store book that has any, by stem (an id shared with another book counts against each store book that has it); a valid book is absent.
    /// Text only unless <paramref name="includeAudio"/>: the audio check needs the Git LFS manifests pulled, which the unit-test checkout does not have.</summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<string>> ProblemsByBook(IEnumerable<BookFolder> storeBooks, bool includeAudio = false)
    {
        Dictionary<string, string> shared = Books.All.GroupBy(b => b.Info.Id).Where(g => g.Count() > 1).ToDictionary(g => g.Key, g => string.Join(", ", g.Select(b => b.Stem)));
        var result = new Dictionary<string, IReadOnlyList<string>>();
        foreach (BookFolder book in storeBooks)
        {
            List<string> problems = StageProblems(book, includeAudio ? Stage.Audio : Stage.Pictures, includeHighRes: includeAudio).ToList();
            if (shared.TryGetValue(book.Info.Id, out string? stems))
            {
                problems.Add($"the books {stems} share the id {book.Info.Id}");
            }

            if (problems.Count > 0)
            {
                result[book.Stem] = problems;
            }
        }

        return result;
    }

    /// <summary>
    /// Slice 277: the audio gaps of a store book (<see cref="AudioAlignment.ProblemsOf"/>: a pack in every offered language, a clip for every sentence). Only <c>build --live</c> asks, not <see cref="BookProblems"/>:
    /// the unit tests run on a checkout whose manifests are Git LFS pointers. A book with a gap is skipped like any invalid book, so it is not built or uploaded and the other books still go.
    /// </summary>
    internal static IReadOnlyList<string> AudioProblems(BookFolder book)
    {
        try
        {
            return AudioAlignment.ProblemsOf(book);
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            return [$"{book.Stem}: the audio check itself failed ({e.GetType().Name}: {e.Message})"];
        }
    }

    /// <summary>Slice 558: the problems of one book up to <paramref name="stage"/>, from the one list of checks that <c>build --live</c> also runs. <see cref="Stage.Text"/> is the text checks alone; <see cref="Stage.Pictures"/>
    /// adds one picture per page and (unless <paramref name="includeHighRes"/> is false, as in the unit tests whose checkout holds Git LFS pointers) the high-res gate; <see cref="Stage.Audio"/> adds the audio alignment.</summary>
    internal static IReadOnlyList<string> StageProblems(BookFolder book, Stage stage, bool includeHighRes = true)
    {
        List<string> problems = TextProblems(book).ToList();
        if (stage >= Stage.Pictures)
        {
            problems.AddRange(PictureCountProblems(book));
            problems.AddRange(InsidePictures.Problems(book)); // Slice 648 A3
            problems.AddRange(BuildProbeProblems(book));
            if (includeHighRes)
            {
                problems.AddRange(HighResProblems(book));
            }
        }

        if (stage >= Stage.Audio)
        {
            problems.AddRange(AudioProblems(book));
        }

        return problems;
    }

    private static IEnumerable<string> HighResProblems(BookFolder book)
    {
        if (HighResPack.UnpulledProblem(book) is { } unpulled)
        {
            yield return unpulled; // Slice 375 B: a book whose high-res set was not pulled is skipped and named, never published standard only
        }

        foreach (string problem in HighResPack.GateProblems(book))
        {
            yield return problem; // Slice 375 B (review #3): a wrong-aspect or non-JPEG high-res picture skips that book, named, instead of shipping cropped
        }
    }

    /// <summary>Every problem the text alone shows, plus one picture per page (what the unit tests and <c>check</c> hold every book to).</summary>
    public static IReadOnlyList<string> BookProblems(BookFolder book) => StageProblems(book, Stage.Pictures, includeHighRes: false);

    /// <summary>Slice 558: the checks that need only the text: fields, titles, <c>story.md</c>, the book builds, the page count, every character in the cast, no shared or default voice.</summary>
    internal static IReadOnlyList<string> TextProblems(BookFolder book)
    {
        var problems = new List<string>();
        problems.AddRange(FieldProblems(book));
        bool store = book.Info.Kind == BookKind.Store;
        if (store && BookCommands.TitlesProblem(book.Stem, book.Titles) is { } titles)
        {
            problems.Add(titles); // a starter's titles are in ShippedTitles, not titles.json
        }

        if (book.Text is null)
        {
            problems.Add($"{book.Stem} has no {BookFolder.StoryFile}");
            return problems;
        }

        try
        {
            Story story = TextStory(book);
            if (store)
            {
                problems.AddRange(StoryProblems(book, story)); // the page range and cast rules are store-only
            }
        }
        catch (Exception e) when (e is InvalidOperationException or JsonException or IOException)
        {
            problems.Add($"{book.Stem} does not build: {e.Message}");
        }

        return problems;
    }

    private static IEnumerable<string> FieldProblems(BookFolder book)
    {
        if (!StoryIds.IsValid(book.Info.Id))
        {
            yield return $"{book.Stem} has an invalid id {book.Info.Id}";
        }

        if (string.IsNullOrWhiteSpace(book.Info.Credits) || string.IsNullOrWhiteSpace(book.Info.Author) || string.IsNullOrWhiteSpace(book.Info.Title))
        {
            yield return $"{book.Stem}/book.json needs a title, an author and a credit line";
        }

        if (book.Info.AgeMin < 0 || book.Info.AgeMax < book.Info.AgeMin || book.Info.AgeMax > MaxAge)
        {
            yield return $"{book.Stem}/book.json has an invalid age range {book.Info.AgeMin}-{book.Info.AgeMax}";
        }

        foreach (string problem in ListingProblems(book))
        {
            yield return problem; // Slice 648 A1: a starter is listed in the store too, so it needs a blurb and themes like a store book
        }
    }

    /// <summary>Slice 648 A1: every blurb the Worker's sanitiser (<c>parseBlurbs</c> in worker/stories.ts) would drop: a bad language key, a blank text, a text over the cap, or a language past the cap of <see cref="StoreCatalog.MaxTitleLanguages"/>.</summary>
    private static IEnumerable<string> BlurbProblems(BookFolder book)
    {
        int kept = 0;
        foreach ((string language, string text) in book.Info.Blurbs ?? [])
        {
            string trimmed = (text ?? string.Empty).Trim();
            string? problem = BlurbProblem(book.Stem, language, trimmed);
            if (problem is not null)
            {
                yield return problem;
            }
            else if (trimmed.Length > 0 && ++kept ==StoreCatalog.MaxTitleLanguages + 1)
            {
                yield return $"{book.Stem}/book.json blurbs.{language} is language number {kept}; the store keeps at most {StoreCatalog.MaxTitleLanguages} languages and drops the rest";
            }
        }
    }

    private static string? BlurbProblem(string stem, string language, string trimmed)
    {
        if (!StoreCatalog.IsWorkerLanguageCode(language))
        {
            return $"{stem}/book.json blurbs has the language key '{language}'; the store drops it (use a code such as en or pt-br: two or three letters, then an optional region)";
        }

        if (trimmed.Length == 0)
        {
            return language.Trim().ToLowerInvariant() == StoreBuilder.StoreLanguage ? null : $"{stem}/book.json blurbs.{language} is blank; the store drops it (write the blurb or remove the key)";
        }

        return trimmed.Length > StoreCatalog.MaxBlurbLength ? $"{stem}/book.json blurbs.{language} is {trimmed.Length} characters; the store keeps at most {StoreCatalog.MaxBlurbLength}" : null;
    }

    /// <summary>Slice 648 A1: a store book needs an English blurb (one sentence, any other language optional) and one or two known themes.</summary>
    internal static IReadOnlyList<string> ListingProblems(BookFolder book)
    {
        var problems = new List<string>();
        if (!(book.Info.Blurbs ?? []).Any(pair => pair.Key.Trim().ToLowerInvariant() == StoreBuilder.StoreLanguage && !string.IsNullOrWhiteSpace(pair.Value)))
        {
            problems.Add($"{book.Stem}/book.json needs an English blurb (blurbs.en)");
        }

        problems.AddRange(BlurbProblems(book));

        string[] themes = book.Info.Themes ?? [];
        if (themes.Length == 0)
        {
            problems.Add($"{book.Stem}/book.json needs one or two themes ({KnownThemes})");
        }
        else if (themes.Length > StoreThemes.MaxPerBook)
        {
            problems.Add($"{book.Stem}/book.json has {themes.Length} themes; a store book has at most {StoreThemes.MaxPerBook}");
        }

        if (themes.Select(StoreThemes.TryParse).OfType<StoreTheme>().GroupBy(t => t).Any(g => g.Count() > 1))
        {
            problems.Add($"{book.Stem}/book.json lists the same theme twice");
        }

        problems.AddRange(themes.Where(t => StoreThemes.TryParse(t) is null).Select(t => $"{book.Stem}/book.json has an unknown theme '{t}' (use {KnownThemes})"));
        return problems;
    }

    private static string KnownThemes => string.Join(", ", Enum.GetValues<StoreTheme>().Select(StoreThemes.WireId));

    // The story from the words alone: the text stage must not depend on pictures (a book not drawn yet has none, a half-drawn one has too few).
    private static Story TextStory(BookFolder book) =>
        StarterBuilder.Build(book.Info.Id, book.Info.Title, book.Text!, book.Info.Colour);

    private static IEnumerable<string> StoryProblems(BookFolder book, Story story)
    {
        int maxPages = MaxPagesFor(book.Info.AgeMin);
        if (story.Pages.Count < MinPages || story.Pages.Count > maxPages)
        {
            yield return $"{book.Stem} has {story.Pages.Count} pages; a store book has {MinPages} to {maxPages}";
        }

        foreach (string problem in CastProblems(book, story))
        {
            yield return problem;
        }
    }

    private static IEnumerable<string> CastProblems(BookFolder book, Story story)
    {
        IReadOnlyList<string> found = story.Cast.Select(c => c.Name).ToList();
        foreach (string expected in (book.Info.Characters ?? []).Where(c => !found.Contains(c)))
        {
            yield return $"{book.Stem}: no character {expected}; found {string.Join(", ", found)}";
        }
    }

    // The real store build (translations, speak files, titles merge, pictures) as build --live runs it; from the pictures stage on, so the text stage stays independent of pictures.
    internal static IReadOnlyList<string> BuildProbeProblems(BookFolder book, Func<StoreStorySpec, Story>? build = null)
    {
        if (book.Info.Kind != BookKind.Store || book.Text is null)
        {
            return []; // TextProblems already says the story is missing
        }

        try
        {
            (build ?? StoreBuilder.Build)(book.ToSpec());
            return [];
        }
        catch (Exception e) when (e is InvalidOperationException or JsonException or IOException)
        {
            return [$"{book.Stem} does not build: {e.Message}"];
        }
    }

    private static IEnumerable<string> PictureCountProblems(BookFolder book)
    {
        if (book.Text is null)
        {
            yield break; // TextProblems already says the story is missing
        }

        Story story;
        try
        {
            story = TextStory(book);
        }
        catch (Exception e) when (e is InvalidOperationException or JsonException or IOException)
        {
            yield break; // TextProblems already says the book does not build
        }

        int pictures = StarterBuilder.PictureFilesIn(book.PicturesPath).Count;
        if (pictures != story.Pages.Count)
        {
            yield return $"{book.Stem} has {story.Pages.Count} pages but {pictures} pictures";
        }
    }
}
