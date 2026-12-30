using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using DinoReader.Core;
using Sirous.Reading.Domain.Reading;

namespace DinoReader.BookBuilder;

/// <summary>Whether a book ships inside the app (and also sits in the store, Decision 128) or only in the store.</summary>
[JsonConverter(typeof(BookKindConverter))]
internal enum BookKind
{
    Starter,
    Store,
}

/// <summary>Writes the kind as <c>starter</c> / <c>store</c>.</summary>
internal sealed class BookKindConverter : JsonStringEnumConverter<BookKind>
{
    public BookKindConverter() : base(JsonNamingPolicy.CamelCase)
    {
    }
}

/// <summary>What a book's author decided for one character's voice (Slice 156, Decision 161): the suggested roster id, and the traits that stay true when the voice changes.</summary>
internal sealed record AuthoredCharacter(string Name, string Voice, Gender Gender, CharacterAge Age, CharacterBeing? Being, VoiceQuality[] Qualities);

/// <summary>
/// <c>content/dino/&lt;stem&gt;/book.json</c> (Slice 157, Decision 162): everything about a book that is not its text and pictures. <see cref="Characters"/> are the names the
/// book's speech tags must give a voice (a check, not shipped); <see cref="Cast"/> are the writer's voice choices (Slice 156), <see cref="Animals"/> the characters whose names do not
/// say their animal (Slice 125), <see cref="NotAnimals"/> the ones that are people although the text suggests an animal. <see cref="ContentHash"/> is the hash of a starter's
/// content at <see cref="Version"/> (<see cref="BookHash"/>); a store book has none (Slice 239: <c>publish-store</c> compares the hash with the live store, and
/// <see cref="Version"/> is only the lowest version a store book may be uploaded as). <see cref="Tags"/> is a hand-set list no one reads (Slice 643: the Worker works the tags out):
/// it is only declared so an old <c>book.json</c> that still has it is not an unknown key.
/// </summary>
internal sealed record BookInfo(
    BookKind Kind, string Id, string Title, int Version, int AgeMin, int AgeMax, string Author, string Credits, int Colour, string Added, int Order,
    string[]? Characters, AuthoredCharacter[]? Cast, Dictionary<string, AnimalKind>? Animals, string[]? NotAnimals, string? ContentHash, bool? TextInPictures = null,
    Dictionary<string, string>? CreditsByLanguage = null, string? StoryBy = null, bool? Retold = null, string? Illustration = null,
    Dictionary<string, Dictionary<string, string>>? NamesByLanguage = null, JsonElement? Tags = null, string? Access = null, string? ProductId = null,
    Dictionary<string, string>? ThanksByLanguage = null, Dictionary<string, BookSchema>? Schema = null,
    string[]? Themes = null, Dictionary<string, string>? Blurbs = null, string[]? Authors = null)
{
    /// <summary>Slice 346: the closed set <c>access</c> may hold. A book with no <c>access</c> is paid; only <c>free</c> is free.</summary>
    public static readonly string[] AccessValues = ["free", "paid"];

    /// <summary>The book's silent back cover (Slice 237) from <c>storyBy</c>, <c>retold</c>, <c>illustration</c> and the month of <see cref="Added"/>; null when it cannot be made (<c>check</c> fails such a book).</summary>
    [JsonIgnore]
    public BackCover? BackCover => DinoReader.Core.BackCover.TryCreate(StoryBy, Retold == true, Illustration, Added, null, NamesByLanguage, ThanksByLanguage);
}

/// <summary>One free story in the Dino store (Slice 102): its fixed package id, the folder name its files are stored under, the
/// credit line, the age range and the author the store card and filters use (Slice 112), the generated cover colour and the characters its speech tags must give a voice.</summary>
internal sealed record StoreStorySpec(string Id, string Title, string Stem, string Text, int ColourIndex, string Credits, int AgeMin, int AgeMax, string Author, IReadOnlyList<string> Characters, int Version, string Added,
    IReadOnlyDictionary<string, string>? CreditsByLanguage = null, IReadOnlyDictionary<string, string>? Titles = null, string? ContentHash = null, long? LiveBytes = null, long? LiveHdBytes = null,
    IReadOnlyDictionary<string, string>? Blurbs = null, IReadOnlyList<string>? Themes = null, IReadOnlyList<string>? Authors = null);

/// <summary>One book's folder under <c>content/dino</c>: its files, its <c>book.json</c> and its text.</summary>
internal sealed class BookFolder(string stem, string path, BookInfo info)
{
    public const string StoryFile = "story.md";
    public const string LinesFile = "lines.json";
    public const string BookFile = "book.json";
    public const string CoverFile = "cover.jpg";
    public const string CoverThumbFile = "cover-thumb.jpg";
    public const string PicturesDirectory = "pictures";
    public const string TranslationsDirectory = "translations";
    public const string PiecesFile = "pieces.json";
    public const string TitlesFile = "titles.json";

    public string Stem { get; } = stem;

    public string Dir { get; } = path;

    public BookInfo Info { get; } = info;

    public string FileName => Stem + ".dino";

    public string PicturesPath => Path.Combine(Dir, PicturesDirectory);

    public string TranslationsPath => Path.Combine(Dir, TranslationsDirectory);

    public string CoverPath => Path.Combine(Dir, CoverFile);

    public string CoverThumbPath => Path.Combine(Dir, CoverThumbFile);

    /// <summary>The app-size back-cover picture (Slice 359); the print-size original sits in <c>high-res/</c> and is never read.</summary>
    public string BackCoverPath => Path.Combine(Dir, DinoReader.Core.BackCover.PictureName);

    /// <summary>The book's back cover with its picture named when the book has one; a book without the file keeps Slice 237's live credits page (only Good Enough may, <c>check</c> says so).</summary>
    public BackCover? BackCover => Info.BackCover is { } cover && File.Exists(BackCoverPath) ? cover with { PictureFile = DinoReader.Core.BackCover.PictureName } : Info.BackCover;

    public string LinesPath => Path.Combine(Dir, LinesFile);

    public string TitlesPath => Path.Combine(Dir, TitlesFile);

    /// <summary>The book's title in every other language (<c>titles.json</c>, Slice 239), or null for a book that has none (the starters use <see cref="ShippedTitles"/>).</summary>
    public IReadOnlyDictionary<string, string>? Titles =>
        File.Exists(TitlesPath) ? JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(TitlesPath)) : null;

    /// <summary>The page text (pages separated by a line holding only "---"), or null for a picture book whose pages come from <c>lines.json</c> (Good Enough).</summary>
    public string? Text => File.Exists(Path.Combine(Dir, StoryFile)) ? File.ReadAllText(Path.Combine(Dir, StoryFile)).ReplaceLineEndings("\n").TrimEnd('\n') : null;

    public StoreStorySpec ToSpec() =>
        new(Info.Id, Info.Title, Stem, Text ?? string.Empty, Info.Colour, Info.Credits, Info.AgeMin, Info.AgeMax, Info.Author, Info.Characters ?? [], Info.Version, Info.Added, Info.CreditsByLanguage, Titles,
            Blurbs: Info.Blurbs, Themes: Info.Themes, Authors: Info.Authors);
}

/// <summary>Every book under <c>content/dino</c> (Slice 157), read once: the shared loader of the builder and of the tests that validate the books.</summary>
internal static class Books
{
    public const string ContentFolder = "content/dino";

    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    private static readonly JsonSerializerOptions ReadOptions = new(JsonOptions) { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };

    private static readonly string[] RequiredKeys = ["kind", "id", "title", "version", "ageMin", "ageMax", "author", "credits", "colour", "added", "order", "storyBy"];

    private const int MaxAge = 18;
    private const int MaxAuthors = 4;
    private const int MaxAuthorLength = 100;
    private const string AddedFormat = "yyyy-MM-dd";

    private static readonly Lazy<IReadOnlyList<BookFolder>> Loaded = new(Load, System.Threading.LazyThreadSafetyMode.PublicationOnly); // Slice 780: PublicationOnly never caches a thrown exception, so a skip thrown for a missing content folder is not remembered as a failure by a later read

    public static string RepoRoot()
    {
        string? dir = AppContext.BaseDirectory;
        while (dir is not null && !File.Exists(Path.Combine(dir, "ReadTheStupidText.slnx")))
        {
            dir = Path.GetDirectoryName(dir);
        }

        return dir ?? throw new InvalidOperationException("Repository root not found.");
    }

    public static string ContentRoot() => Path.Combine(RepoRoot(), "content", "dino");

    /// <summary>
    /// Slice 675 part D: <see cref="ContentRoot"/> when it exists, else one line naming the command that fills it (the folder is a pull of the private content store, not part of a checkout).
    /// A test or tool that needs the books calls this instead of failing with a path error per book.
    /// </summary>
    public static string RequireContentRoot()
    {
        string root = ContentRoot();
        if (!HasBooks(root))
        {
            MissingContentHook?.Invoke(MissingContentMessage);
        }

        return RequireContentRoot(root);
    }

    /// <summary>
    /// Slice 769 A4: called, with the one-line message, just before <see cref="RequireContentRoot()"/> throws for a missing folder. The test project sets it so a test that needs the private books
    /// skips with that reason in a checkout that has no content (unless the run is one that fetched it); the tools leave it unset and get the exception as before.
    /// </summary>
    public static Action<string>? MissingContentHook { get; set; }

    private static string MissingContentMessage => $"content/dino is missing: the book files come from the private content store. Run: {ContentHints.PullCommand}";

    private static bool HasBooks(string root) => Directory.Exists(root) && Directory.GetDirectories(root).Any(d => File.Exists(Path.Combine(d, BookFolder.BookFile)));

    /// <summary>The same check for a given folder: it must exist and hold at least one direct child folder with a book.json (an empty folder is a pull that never ran).</summary>
    internal static string RequireContentRoot(string root) =>
        HasBooks(root) ? root : throw new DirectoryNotFoundException(MissingContentMessage);

    /// <summary>Every book: the starters in shelf order, then the store-only books in store order.</summary>
    public static IReadOnlyList<BookFolder> All => Loaded.Value;

    public static IReadOnlyList<BookFolder> Starters => All.Where(b => b.Info.Kind == BookKind.Starter).ToList();

    public static IReadOnlyList<BookFolder> StoreOnly => All.Where(b => b.Info.Kind == BookKind.Store).ToList();

    /// <summary>The store-only books as the store builder takes them (the starters' store entries are <see cref="StoreBuilder.StarterEntries"/>).</summary>
    public static IReadOnlyList<StoreStorySpec> Store => StoreOnly.Select(b => b.ToSpec()).ToList();

    public static BookFolder Folder(string stem) =>
        All.SingleOrDefault(b => b.Stem == stem) ?? throw new InvalidOperationException($"No book folder content/dino/{stem}.");

    public static string IdOf(string stem) => Folder(stem).Info.Id;

    public static StoreStorySpec SpecOf(string stem) => Folder(stem).ToSpec();

    public static BookInfo? InfoOfId(string storyId) => All.FirstOrDefault(b => b.Info.Id == storyId)?.Info;

    /// <summary>Reads a folder's <c>book.json</c>: an unknown key (a typo), a missing required key or an invalid value fails with a message naming the file and the problem.</summary>
    public static BookInfo ReadInfo(string folder)
    {
        string path = Path.Combine(folder, BookFolder.BookFile);
        string json = File.ReadAllText(path);
        try
        {
            string[] missing = RequiredKeys.Where(k => !HasKey(json, k)).ToArray();
            if (missing.Length > 0)
            {
                throw new InvalidOperationException($"{path} is missing {string.Join(", ", missing)}.");
            }

            BookInfo info = JsonSerializer.Deserialize<BookInfo>(json, ReadOptions) ?? throw new InvalidOperationException($"{path} is empty.");
            string? problem = BookInfoProblem(info, folder);
            return problem is null ? info : throw new InvalidOperationException($"{path}: {problem}.");
        }
        catch (JsonException e)
        {
            throw new InvalidOperationException($"{path} is not valid: {e.Message}", e);
        }
    }

    private static bool HasKey(string json, string key)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return document.RootElement.EnumerateObject().Any(p => string.Equals(p.Name, key, StringComparison.OrdinalIgnoreCase));
    }

    private static string? BookInfoProblem(BookInfo info, string folder)
    {
        return info switch
        {
            _ when !StoryIds.IsValid(info.Id ?? string.Empty) => $"id \"{info.Id}\" is not a valid story id",
            _ when string.IsNullOrWhiteSpace(info.Title) => "title is empty",
            _ when info.Version < 1 => "version must be 1 or more",
            _ when info.AgeMin < 0 || info.AgeMax > MaxAge || info.AgeMin > info.AgeMax => $"ages must satisfy 0 <= ageMin <= ageMax <= {MaxAge}",
            _ when info.Colour < 0 => "colour must be 0 or more",
            _ when info.Author is null || info.Credits is null => "author and credits must be strings",
            _ when AuthorsProblem(info) is { } authors => authors,
            _ when info.Kind == BookKind.Starter && info.ContentHash is null => "a starter needs contentHash (run stamp)",
            _ when CreditsByLanguageProblem(info.CreditsByLanguage) is { } credits => credits,
            _ when info.Access is not null && !BookInfo.AccessValues.Contains(info.Access, StringComparer.Ordinal) => $"access must be one of {string.Join(", ", BookInfo.AccessValues)} (or left out for paid), not \"{info.Access}\"",
            _ when ProductIdProblem(info) is { } product => product,
            _ when !DateOnly.TryParseExact(info.Added, AddedFormat, out _) => $"added must be {AddedFormat}",
            _ when string.IsNullOrWhiteSpace(info.StoryBy) => "storyBy is empty (the back cover needs who wrote the story; \"traditional\" for a tale nobody owns)",
            _ when DinoReader.Core.BackCover.IsTraditional(info.StoryBy) && info.Retold != true => "a traditional tale must be retold: true",
            _ when info.Retold == true && string.Equals(info.StoryBy.Trim(), DinoReader.Core.BackCover.Maker, StringComparison.OrdinalIgnoreCase) => "a retold book must credit the original author in storyBy, not the maker",
            _ when NamesByLanguageProblem(info) is { } names => names,
            _ when ThanksByLanguageProblem(info) is { } thanks => thanks,
            _ when !File.Exists(Path.Combine(folder, BookFolder.StoryFile)) && !File.Exists(Path.Combine(folder, BookFolder.LinesFile)) => "needs story.md or lines.json",
            _ => null,
        };
    }

    /// <summary>
    /// Slice 346 (check8 #1): a free book keeps the id check it always had; only a paid book (the default) needs Google's stricter id format (lowercase, no hyphen), because only a sold book becomes a store product.
    /// </summary>
    private static string? ProductIdProblem(BookInfo info)
    {
        if (info.ProductId is null)
        {
            return null;
        }

        bool paid = !string.Equals(info.Access, "free", StringComparison.Ordinal);
        string pattern = paid ? "^[a-z0-9][a-z0-9._]{2,99}$" : "^[A-Za-z0-9][A-Za-z0-9._-]{2,99}$";
        return System.Text.RegularExpressions.Regex.IsMatch(info.ProductId, pattern) ? null : $"productId \"{info.ProductId}\" is not a store product id";
    }

    /// <summary>Slice 192: <c>creditsByLanguage</c> must hold a non-blank credit line for every shipped non-English language and nothing else.</summary>
    private static string? CreditsByLanguageProblem(Dictionary<string, string>? credits)
    {
        string[] expected = UiLanguage.Supported.Where(code => code != UiLanguage.English).ToArray();
        if (credits is null || credits.Count == 0)
        {
            return "creditsByLanguage is missing";
        }

        string[] absent = expected.Where(code => !credits.TryGetValue(code, out string? text) || string.IsNullOrWhiteSpace(text)).ToArray();
        string[] unknown = credits.Keys.Except(expected, StringComparer.Ordinal).ToArray();
        return absent.Length + unknown.Length == 0 ? null : $"creditsByLanguage needs exactly the {expected.Length} non-English languages (missing: {string.Join(",", absent)}; unknown: {string.Join(",", unknown)})";
    }

    /// <summary>
    /// Slice 405: <c>namesByLanguage</c> must spell every name the back cover shows (<see cref="DinoReader.Core.BackCover.ShownNames"/>) in each of the 14 non-English languages, so no book ships a Latin name in a Farsi or Japanese back cover.
    /// </summary>
    public static string? NamesByLanguageProblem(BookInfo info)
    {
        string[] languages = UiLanguage.Supported.Where(code => code != UiLanguage.English).ToArray();
        string[] unknown = (info.NamesByLanguage?.Keys.AsEnumerable() ?? []).Except(languages, StringComparer.Ordinal).ToArray();
        string[] gaps = languages.SelectMany(code => DinoReader.Core.BackCover.ShownNames(info.StoryBy ?? string.Empty, info.Retold == true, info.Illustration)
            .Where(name => !HasSpelling(info.NamesByLanguage, code, name)).Select(name => $"{code}/{name}")).ToArray();
        string[] latin = LatinSpellings(info);
        return gaps.Length + unknown.Length + latin.Length == 0 ? null
            : gaps.Length + unknown.Length == 0 ? $"namesByLanguage has a name still in Latin letters for a language with its own script (language/name: {string.Join(", ", latin)}); write it in that script"
            : $"namesByLanguage must spell every back-cover name in the {languages.Length} non-English languages (missing: {string.Join(", ", gaps)}; unknown languages: {string.Join(",", unknown)})";
    }

    /// <summary>Slice 494: <c>thanksByLanguage</c> (when present and not empty) may only use the app's language codes, holds no blank sentence, and has an <c>en</c> entry (the fallback and the older app's credits line).</summary>
    /// <summary>Owner 2026-12-26: <c>authors</c> lists a book's authors one by one (the shop finds the book under each name); <c>author</c> stays the one line older apps show, so every listed name must appear in it.</summary>
    public static string? AuthorsProblem(BookInfo info)
    {
        if (info.Authors is not { Length: > 0 } authors)
        {
            return null;
        }

        if (authors.Length > MaxAuthors)
        {
            return $"authors lists {authors.Length} names; the most is {MaxAuthors}";
        }

        for (int i = 0; i < authors.Length; i++)
        {
            string name = authors[i]?.Trim() ?? string.Empty;
            if (name.Length == 0 || name.Length > MaxAuthorLength)
            {
                return $"authors[{i}] must be a name of 1 to {MaxAuthorLength} characters";
            }

            if (authors.Take(i).Any(earlier => string.Equals(earlier.Trim(), name, StringComparison.OrdinalIgnoreCase)))
            {
                return $"authors lists \"{name}\" twice";
            }

            if (!info.Author.Contains(name, StringComparison.OrdinalIgnoreCase))
            {
                return $"author must read as one line holding every name in authors; \"{name}\" is not in \"{info.Author}\"";
            }
        }

        return null;
    }

    public static string? ThanksByLanguageProblem(BookInfo info)
    {
        if (info.ThanksByLanguage is not { Count: > 0 } thanks)
        {
            return null;
        }

        string[] unknown = thanks.Keys.Except(UiLanguage.Supported, StringComparer.Ordinal).ToArray();
        string[] blank = thanks.Where(t => string.IsNullOrWhiteSpace(t.Value)).Select(t => t.Key).ToArray();
        bool noEnglish = !thanks.TryGetValue(DinoReader.Core.BackCover.ThanksFallbackLanguage, out string? english) || string.IsNullOrWhiteSpace(english);
        return unknown.Length + blank.Length == 0 && !noEnglish ? null
            : $"thanksByLanguage needs an \"{DinoReader.Core.BackCover.ThanksFallbackLanguage}\" sentence, only the app's language codes and no blank sentence (unknown languages: {string.Join(",", unknown)}; blank: {string.Join(",", blank)}; en missing or blank: {noEnglish})";
    }

    /// <summary>Slice 405: the languages whose own script is not Latin, with the letters that script uses; a spelling in these must hold at least one of them.</summary>
    private static readonly Dictionary<string, System.Text.RegularExpressions.Regex> ScriptLetters = new()
    {
        ["ar"] = new(@"[؀-ۿݐ-ݿ]"),
        ["fa"] = new(@"[؀-ۿݐ-ݿ]"),
        ["ja"] = new(@"[぀-ヿ一-鿿]"),
        ["zh"] = new(@"[一-鿿]"),
        ["ru"] = new(@"[Ѐ-ӿ]"),
    };

    private static string[] LatinSpellings(BookInfo info) =>
        ScriptLetters.SelectMany(script => DinoReader.Core.BackCover.ShownNames(info.StoryBy ?? string.Empty, info.Retold == true, info.Illustration)
            .Where(name => HasSpelling(info.NamesByLanguage, script.Key, name) && !script.Value.IsMatch(info.NamesByLanguage![script.Key][name]))
            .Select(name => $"{script.Key}/{name}")).ToArray();

    private static bool HasSpelling(Dictionary<string, Dictionary<string, string>>? names, string language, string name) =>
        names is not null && names.TryGetValue(language, out Dictionary<string, string>? forLanguage) && forLanguage.TryGetValue(name, out string? spelling) && !string.IsNullOrWhiteSpace(spelling);

    public static void WriteInfo(string folder, BookInfo info) =>
        File.WriteAllText(Path.Combine(folder, BookFolder.BookFile), JsonSerializer.Serialize(info, JsonOptions).ReplaceLineEndings("\n") + "\n");

    private static IReadOnlyList<BookFolder> Load()
    {
        string[] folders = BookFolders(Directory.GetDirectories(RequireContentRoot()));
        return folders.Select(d => new BookFolder(Path.GetFileName(d), d, ReadInfo(d)))
            .OrderBy(b => b.Info.Kind).ThenBy(b => b.Info.Order).ToList();
    }

    // Slice 538 item 31 (Slice 483: a README in content/dino/music made the builder treat the folder as a book): a folder with no book file under any spelling is not a book and is skipped;
    // a folder that holds a .json file or a file starting with "book." but no exact book.json (Book.json, books.json, book.json.txt) still fails, so a misnamed book is never dropped silently.
    internal static string[] BookFolders(string[] folders)
    {
        string[] books = folders.Where(d => File.Exists(Path.Combine(d, BookFolder.BookFile))).ToArray();
        string[] misnamed = folders.Except(books).Where(LooksLikeMisnamedBook).ToArray();
        if (misnamed.Length > 0)
        {
            throw new InvalidOperationException($"content/dino/{string.Join(", ", misnamed.Select(Path.GetFileName))} has no {BookFolder.BookFile} but holds a .json or book.* file (the name is exact and case-sensitive on Linux).");
        }

        return books;
    }

    private static bool LooksLikeMisnamedBook(string folder) =>
        Directory.EnumerateFiles(folder).Select(f => Path.GetFileName(f)).Any(name =>
            name.EndsWith(".json", StringComparison.OrdinalIgnoreCase) || name.StartsWith("book.", StringComparison.OrdinalIgnoreCase));
}
