using System.Text.Json;

namespace DinoReader.Core;

/// <summary>One free story the store lists (Slice 92): the list line from <c>GET /api/stories</c>, checked.</summary>
public sealed record StoreItem(
    string Id, string Title, string Language, int SchemaVersion, int Version, int? PageCount, int? Minutes, string? CoverUrl, string DownloadUrl, string? Credits = null,
    int? AgeMin = null, int? AgeMax = null, string? Author = null, IReadOnlyDictionary<string, string>? Titles = null,
    IReadOnlyDictionary<string, string>? CreditsByLanguage = null, IReadOnlyDictionary<string, AudioPackInfo>? Audio = null,
    IReadOnlyList<StoreTag>? Tags = null, long? Bytes = null,
    BookSale Sale = BookSale.Free, string? ProductId = null, IReadOnlyList<string>? UnlockedBy = null,
    string? HdDownloadUrl = null, long? HdBytes = null, string? QuickDownloadUrl = null, long? QuickBytes = null,
    long? ListedBytes = null, DateTimeOffset? AddedAt = null,
    string? PriceGroup = null, string? PriceProductId = null,
    IReadOnlyDictionary<string, string>? Blurbs = null, IReadOnlyList<StoreTheme>? Themes = null,
    string? PreviewUrl = null, IReadOnlyDictionary<string, AudioPackInfo>? PreviewAudio = null,
    IReadOnlyList<string>? Authors = null, IReadOnlyDictionary<string, string>? Paperbacks = null,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>? AuthorTranslations = null)
{
    /// <summary>Owner 2026-12-26: the book's authors one by one (the listing's <c>authors</c>); an older Worker or book lists none, then it is the single <see cref="Author"/> text, so a book with two authors is found under each name, not under one combined text.</summary>
    public IReadOnlyList<string> AuthorNames
    {
        get
        {
            if (Authors is { Count: > 0 })
            {
                return Authors;
            }

            return string.IsNullOrWhiteSpace(Author) ? [] : [Author.Trim()]; // edge spaces never make two spellings of one author different (the old same-author rule)
        }
    }

    /// <summary>Slice 776 A1: the writer's name in <paramref name="language"/> from the listing's <c>authorNames</c> (the writer by the name <see cref="AuthorNames"/> gives, letter case ignored), or null when the listing has none for it (an older Worker, or a writer without names): the caller then uses the one name.</summary>
    public string? AuthorNameIn(string writer, string language) =>
        AuthorTranslations?.FirstOrDefault(entry => string.Equals(entry.Key, writer, StringComparison.OrdinalIgnoreCase)).Value is { } names && names.TryGetValue(UiLanguage.Resolve(language), out string? name) ? name : null;

    /// <summary>Slice 775 E: the paperback link to show for the chosen story language (that language's, else the English one marked "in English"), or null (no row); an older Worker lists none.</summary>
    public PaperbackLink.Choice? PaperbackFor(string language) => PaperbackLink.Choose(Paperbacks, language);

    /// <summary>Slice 648 E3: whether the list offers the free preview package of this book (a paid book whose preview is uploaded at the listed version); an older Worker lists none.</summary>
    public bool HasPreview => !string.IsNullOrWhiteSpace(PreviewUrl);

    /// <summary>
    /// Slice 648 E3: the sound pack of the free preview in <paramref name="language"/> (the book-translation key), or null. It is offered only where the full pack is one this app can read, and it
    /// carries that pack's reader fields (the preview's own entry lists none), so a newer reader's pack is never opened by an older app.
    /// </summary>
    public AudioPackInfo? PreviewAudioIn(string language)
    {
        string key = BundledTranslations.Key(language);
        if (PreviewAudio is null || !PreviewAudio.TryGetValue(key, out AudioPackInfo? preview) || AudioIn(key) is not { } full)
        {
            return null;
        }

        return preview with { Schema = full.Schema };
    }

    /// <summary>Slice 648 A1: the book's themes (one or two), in list order; none from an older Worker.</summary>
    public IReadOnlyList<StoreTheme> ThemeList => Themes ?? [];

    /// <summary>Slice 648 A1: the one-sentence blurb in <paramref name="language"/>, else the English one, else null (an older Worker lists none).</summary>
    public string? BlurbIn(string language) =>
        Blurbs is null ? null
            : Blurbs.TryGetValue(UiLanguage.Resolve(language), out string? blurb) ? blurb
            : Blurbs.TryGetValue(EnglishKey, out string? english) ? english : null;

    private const string EnglishKey = "en";

    /// <summary>Slice 648 A3: the addresses of the book's small first-page pictures, worked out from its id (no catalogue field, Decision 9); a book whose folder lacks them answers 404.</summary>
    public IReadOnlyList<string> InsideUrls => StoreCatalog.InsideUrlsOf(Id);

    /// <summary>Slice 463: whether the store offers this version of the book as the small quick package too (448x600 pictures; the audio is the standard pack); an older Worker lists none.</summary>
    public bool HasQuick => !string.IsNullOrWhiteSpace(QuickDownloadUrl);

    /// <summary>Slice 375: whether the store offers this version of the book as a high-res package too (older Workers and books without print-size pictures: no).</summary>
    public bool HasHighRes => !string.IsNullOrWhiteSpace(HdDownloadUrl);

    /// <summary>The size of the package a download fetches for <paramref name="size"/> (Slice 375): the high-res pack's for High when the listing knows it, else the standard one's (<c>ListedBytes</c>, Slice 474 item 1: the standard size kept when the first-books list rewrote <see cref="Bytes"/> to another package's size line) (also for StandardThenHigh, which fetches standard first).</summary>
    public long? BytesFor(PictureSize size) => size switch
    {
        PictureSize.High when HdBytes is > 0 => HdBytes,
        PictureSize.Quick when QuickBytes is > 0 => QuickBytes,
        _ => ListedBytes ?? Bytes,
    };

    /// <summary>Slice 346: every store product that unlocks this book (its own plus each bundle that lists it); empty for a free book or an older Worker.</summary>
    public IReadOnlyList<string> Products => UnlockedBy ?? [];

    /// <summary>The store tags the listing carries (Slice 260), in list order; none from an older Worker.</summary>
    public IReadOnlyList<StoreTag> TagList => Tags ?? [];

    /// <summary>The badges a card shows: at most two tags, in list order (Slice 260).</summary>
    public IReadOnlyList<StoreTag> Badges => StoreTags.Badges(TagList);

    /// <summary>
    /// The pre-made audio pack the listing offers for <paramref name="language"/> (the book-translation key, e.g. <c>fa</c>) that this app can read, or null (Slice 246 C2).
    /// Slice 641: a pack built for a newer reader is not offered, so it is never downloaded or swapped in on its own.
    /// </summary>
    public AudioPackInfo? AudioIn(string language) =>
        ListedAudioIn(language) is { } pack && pack.Schema.Supports() ? pack : null;

    /// <summary>The pack as the listing has it, whether or not this app can read it (Slice 641: what <see cref="ReaderGate"/> asks).</summary>
    public AudioPackInfo? ListedAudioIn(string language) =>
        Audio is not null && Audio.TryGetValue(BundledTranslations.Key(language), out AudioPackInfo? pack) ? pack : null;

    /// <summary>
    /// Slice 806 D2: the language this book would open in once it is on the phone, as the shelf opens it: the story language picked (<paramref name="pick"/>) when its sound can be had, else the app's story language
    /// (<paramref name="main"/>); the pick also when the book has no sound in the app's language at all.
    /// </summary>
    public string OpeningLanguage(string pick, string main) =>
        AudioIn(pick) is not null || (ListedAudioIn(main) is null && ListedAudioIn(pick) is not null) ? pick : main;

    /// <summary>
    /// Slice 806 D2: whether the sound of this book in the language it would open in can be read only by a newer app (<see cref="StoreSchema.NeedsNewerApp"/>). Then nothing of it is downloaded, bought or previewed.
    /// A book with no sound at all in that language is not meant: it stays as it always was.
    /// </summary>
    public bool SoundNeedsNewerApp(string pick, string main) => ListedAudioIn(OpeningLanguage(pick, main)) is { } pack && StoreSchema.NeedsNewerApp(pack.Schema);

    /// <summary>Slice 806 D2: no listed sound was made for a later reader, so no language needs a newer app.</summary>
    public bool EverySoundReadable => Audio is null || !Audio.Values.Any(pack => StoreSchema.NeedsNewerApp(pack.Schema));

    /// <summary>Slice 806 D2: the same for a book's whole entry in the phone's list: the server lists a book no part of which this app reads with no files, so with no download address either.</summary>
    public bool EntryNeedsNewerApp(string pick, string main) => string.IsNullOrWhiteSpace(DownloadUrl) || SoundNeedsNewerApp(pick, main);

    /// <summary>The title in <paramref name="language"/> from the listing's <c>titles</c> (Slice 159), or null when the listing has none for it.</summary>
    public string? TitleIn(string language) =>
        Titles is not null && Titles.TryGetValue(UiLanguage.Resolve(language), out string? title) ? title : null;

    /// <summary>The credit line in <paramref name="language"/> (Slice 192): the listing's <c>creditsByLanguage</c> entry for it, else the English <c>credits</c>, else null.</summary>
    public string? CreditsIn(string language) =>
        CreditsByLanguage is not null && CreditsByLanguage.TryGetValue(UiLanguage.Resolve(language), out string? credits) ? credits : Credits;

    /// <summary>False for a story packed in a newer format than this app reads: such a story is hidden, not greyed out.</summary>
    public bool IsReadable => SchemaVersion <= StoryPackageManifest.CurrentSchemaVersion;
}

/// <summary>One audio pack the listing offers (Slice 246 B2): its version, the zip's size in bytes when the listing knows it, and the download address.</summary>
public sealed record AudioPackInfo(int Version, long? Bytes, string Url)
{
    /// <summary>Which readers the pack supports (Slice 641); <see cref="BookSchema.Original"/> when the listing says nothing.</summary>
    public BookSchema Schema { get; init; } = BookSchema.Original;
}

/// <summary>Slice 806 D1: the one place that says which reader asks: every address of our store carries <c>schema=&lt;number&gt;</c>, so the server gives each app the newest copy of a book it can read.</summary>
public static class StoreSchema
{
    /// <summary>The query's name, as the server reads it (<c>schemaRequestOf</c> in worker/book-editions.ts).</summary>
    public const string Parameter = "schema";

    /// <summary><paramref name="address"/> with this app's reader schema in its query, in place of any other number an address of an older list still holds.</summary>
    public static Uri On(Uri address, int schema = ReaderSchema.Version)
    {
        IEnumerable<string> others = address.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries).Where(part => !IsSchema(part));
        string own = $"{Parameter}={schema.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
        return new UriBuilder(address) { Query = string.Join('&', others.Append(own)) }.Uri;
    }

    /// <summary>Slice 806 D2: a sound made for a later reader than this app's, with this app's not listed. A sound of an older reader is not: a newer app would not help there.</summary>
    public static bool NeedsNewerApp(BookSchema sound, int app = ReaderSchema.Version) => sound.SchemaVersion > app && !sound.Supports(app);

    private static bool IsSchema(string part) => part.Split('=', 2)[0].Equals(Parameter, StringComparison.Ordinal);
}

/// <summary>Reads the store's list response (Slice 92).</summary>
public static class StoreCatalog
{
    private const string StoriesProperty = "stories";
    private const int MaxCreditsLength = 200;
    private const int MaxAuthorLength = 100;
    private const int MaxAuthors = 4;
    private const int MaxAge = 18;
    private const int MaxTitleLength = 200;
    /// <summary>Slice 648 A1: the longest blurb the Worker keeps (<c>MAX_BLURB_LENGTH</c> in worker/stories.ts); the builder refuses a longer one.</summary>
    public const int MaxBlurbLength = 300;

    /// <summary>Slice 648 A1: how many languages the Worker keeps per text map (<c>MAX_LANGUAGES_PER_MAP</c> in worker/stories.ts); later ones are dropped.</summary>
    public const int MaxTitleLanguages = 50;

    /// <summary>Slice 717 B1: how many audio-pack languages the Worker keeps per book (<c>MAX_LANGUAGES_PER_MAP</c> in worker/stories.ts); counted after the languages this app does not know are dropped.</summary>
    public const int MaxAudioLanguages = 50;

    private static readonly System.Text.RegularExpressions.Regex WorkerLanguageCode = new(@"^[a-z]{2,3}(-[a-z0-9]{2,8})?\z", System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>Slice 648 A1: the Worker's language key rule (<c>LANGUAGE_CODE</c> in worker/stories.ts), applied after it trims and lower-cases the key; a blurb under any other key is dropped there.</summary>
    public static bool IsWorkerLanguageCode(string code) => WorkerLanguageCode.IsMatch(code.Trim().ToLowerInvariant());

    /// <summary>Slice 648 A3: how many first-page pictures a store book publishes beside its cover (the Worker serves <c>inside-1</c> to <c>inside-3</c>).</summary>
    public const int InsidePictureCount = 3;

    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    /// <summary>The Worker paths of a book's small page pictures, <c>/api/stories/&lt;id&gt;/inside-&lt;n&gt;</c> for n in 1..<see cref="InsidePictureCount"/>; empty for an id that is not a package id.</summary>
    public static IReadOnlyList<string> InsideUrlsOf(string id) =>
        StoryIds.IsValid(id) ? [.. Enumerable.Range(1, InsidePictureCount).Select(n => $"/api/stories/{id}/inside-{n}")] : [];

    /// <summary>The well-formed entries of a list response; a malformed entry is skipped, a body that is no list throws <see cref="JsonException"/>.</summary>
    public static IReadOnlyList<StoreItem> Parse(string json) => Parse(json, out _);

    /// <summary>Like <see cref="Parse(string)"/>, and says how many entries of the list were left out as malformed, so the caller can count a listing that lost books.</summary>
    public static IReadOnlyList<StoreItem> Parse(string json, out int skipped) => Parse(json, out skipped, out _);

    /// <summary>Like <see cref="Parse(string, out int)"/>, and says how many per-language entries were cut because a map held more known languages than its limit (Slice 717 B1), so the caller can report it.</summary>
    public static IReadOnlyList<StoreItem> Parse(string json, out int skipped, out int languagesCut)
    {
        skipped = 0;
        languagesCut = 0;
        using JsonDocument document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("The story list is not an object.");
        }

        if (!document.RootElement.TryGetProperty(StoriesProperty, out JsonElement stories) || stories.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var tally = new CutTally();
        List<StoreItem> items = [.. stories.EnumerateArray().Select(element => ItemOf(element, tally)).OfType<StoreItem>()];
        languagesCut = tally.Cut;
        skipped = stories.GetArrayLength() - items.Count;
        return StoreTags.TaggedFirst(items, item => item.TagList);
    }

    /// <summary>The entries this app can read, in list order.</summary>
    public static IReadOnlyList<StoreItem> Readable(IEnumerable<StoreItem> items) => items.Where(i => i.IsReadable).ToList();

    // One entry with a wrong-typed field is skipped; it does not spoil the list.
    private static StoreItem? ItemOf(JsonElement element, CutTally tally)
    {
        try
        {
            ItemDto? dto = element.Deserialize<ItemDto>(Options);
            return dto is null ? null : ItemOf(dto, tally);
        }
        catch (JsonException)
        {
            // no-fallback: a pure parser; the left-out item is counted in Parse's skipped value, which StoreClient.LoadAsync reports (store_failed)
            return null;
        }
    }

    private static StoreItem? ItemOf(ItemDto dto, CutTally tally)
    {
        bool valid = StoryIds.IsValid(dto.Id) && !string.IsNullOrWhiteSpace(dto.Title) && !string.IsNullOrWhiteSpace(dto.Language)
            && !string.IsNullOrWhiteSpace(dto.DownloadUrl) && dto.SchemaVersion >= 1 && dto.Version >= 1;
        (int? ageMin, int? ageMax) = AgeRangeOf(dto);
        return valid
            ? new StoreItem(dto.Id!, dto.Title!, dto.Language!, dto.SchemaVersion, dto.Version, dto.PageCount, dto.Minutes, dto.CoverUrl, dto.DownloadUrl!, CreditsOf(dto.Credits),
                ageMin, ageMax, AuthorOf(dto.Author), TextMapOf(dto.Titles, MaxTitleLength, tally), TextMapOf(dto.CreditsByLanguage, MaxCreditsLength, tally), AudioOf(dto.Audio, tally),
                StoreTags.FromJson(dto.Tags), BytesOf(dto.Bytes), dto.Access == PaidAccess ? BookSale.Paid : BookSale.Free, ProductIdOf(dto.ProductId), ProductIdsOf(dto.UnlockedBy),
                string.IsNullOrWhiteSpace(dto.HdDownloadUrl) ? null : dto.HdDownloadUrl.Trim(), BytesOf(dto.HdBytes),
                string.IsNullOrWhiteSpace(dto.QuickDownloadUrl) ? null : dto.QuickDownloadUrl.Trim(), BytesOf(dto.QuickBytes), AddedAt: AddedAtOf(dto.AddedAt),
                PriceGroup: ProductIdOf(dto.PriceGroup), PriceProductId: ProductIdOf(dto.PriceProductId),
                Blurbs: TextMapOf(dto.Blurbs, MaxBlurbLength, tally), Themes: ThemesOf(dto.Themes),
                PreviewUrl: AddressOf(dto.PreviewUrl), PreviewAudio: AudioOf(dto.PreviewAudio, tally), Authors: AuthorsOf(dto.Authors), Paperbacks: PaperbacksOf(dto.Paperbacks), AuthorTranslations: AuthorTranslationsOf(dto.AuthorNames))
            : null;
    }

    // Slice 776 A1: writer to language to name; a bad name, an unknown language or a wrong-typed field is dropped alone (the book keeps its place, the app then uses the one name).
    private static IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>? AuthorTranslationsOf(JsonElement? names)
    {
        if (names is not { ValueKind: JsonValueKind.Object } writers)
        {
            return null;
        }

        Dictionary<string, IReadOnlyDictionary<string, string>> kept = new(StringComparer.OrdinalIgnoreCase);
        foreach (JsonProperty writer in writers.EnumerateObject().Take(MaxAuthors))
        {
            Dictionary<string, string> inLanguage = writer.Value.ValueKind != JsonValueKind.Object ? [] : writer.Value.EnumerateObject()
                .Where(entry => UiLanguage.IsSupported(entry.Name) && entry.Value.ValueKind == JsonValueKind.String)
                .Select(entry => (Language: entry.Name, Shown: AuthorOf(entry.Value.GetString())))
                .Where(entry => entry.Shown is not null)
                .ToDictionary(entry => entry.Language, entry => entry.Shown!, StringComparer.Ordinal);
            if (inLanguage.Count > 0)
            {
                kept[writer.Name] = inLanguage;
            }
        }

        return kept.Count == 0 ? null : kept;
    }

    // Slice 775 E: language to link; a bad link or unknown language is dropped alone, and a wrong-typed field reads as none (the book keeps its place in the list).
    private static IReadOnlyDictionary<string, string>? PaperbacksOf(JsonElement? links)
    {
        if (links is not { ValueKind: JsonValueKind.Object } map)
        {
            return null;
        }

        var kept = map.EnumerateObject()
            .Where(entry => UiLanguage.IsSupported(entry.Name) && entry.Value.ValueKind == JsonValueKind.String && PaperbackLink.IsAcceptable(entry.Value.GetString()))
            .ToDictionary(entry => entry.Name, entry => entry.Value.GetString()!, StringComparer.Ordinal);
        return kept.Count == 0 ? null : kept;
    }

    // Slice 648 E3: an optional address; a wrong-typed or blank one reads as none and never costs the book its place in the list.
    private static string? AddressOf(JsonElement? value) =>
        value is { ValueKind: JsonValueKind.String } text && !string.IsNullOrWhiteSpace(text.GetString()) ? text.GetString()!.Trim() : null;

    // Slice 648 A1: only known themes, each once, at most two (as the Worker); a wrong-typed field or an older Worker's list reads as none.
    private static IReadOnlyList<StoreTheme>? ThemesOf(JsonElement? themes)
    {
        if (themes is not { ValueKind: JsonValueKind.Array } list)
        {
            return null;
        }

        List<StoreTheme> kept = [.. list.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => StoreThemes.TryParse(e.GetString())).OfType<StoreTheme>().Distinct().Take(StoreThemes.MaxPerBook)];
        return kept.Count > 0 ? kept : null;
    }

    // Slice 470: the exact time the book first went live (ISO 8601, UTC); a missing, wrong-typed or unreadable one is null, and a book with none is never "new".
    private static DateTimeOffset? AddedAtOf(JsonElement? value) =>
        value is { ValueKind: JsonValueKind.String } text
        && text.GetString() is { } raw
        && Iso8601Time.IsMatch(raw)
        && DateTimeOffset.TryParse(raw, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal, out DateTimeOffset time)
            ? time.ToUniversalTime()
            : null;

    // Slice 470 review #6: only ISO 8601 (date, "T", time and a zone), the same pattern as the Worker and the publish script, so the three never disagree on what a time is.
    private static readonly System.Text.RegularExpressions.Regex Iso8601Time = new(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}(:\d{2}(\.\d{1,9})?)?(Z|[+-]\d{2}:\d{2})$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    // Slice 346: the Worker's `access` is "paid" or "free"; a list without the field is an older Worker, where every book is free.
    private const string PaidAccess = "paid";
    private const int MaxProducts = 10;

    private static string? ProductIdOf(string? id) => string.IsNullOrWhiteSpace(id) || id.Trim().Length > MaxProductIdLength ? null : id.Trim();

    private const int MaxProductIdLength = 100;

    private static IReadOnlyList<string>? ProductIdsOf(JsonElement? ids) =>
        ids is { ValueKind: JsonValueKind.Array } list
            ? [.. list.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => ProductIdOf(e.GetString())).OfType<string>().Distinct().Take(MaxProducts)]
            : null;

    // Slice 246 B2/C2: language code to {version, bytes, url}. A wrong-typed pack, a version below 1, an unsupported language or a blank address drops only that pack; bytes that are not a whole
    // positive number are unknown (null), which skips the size check but not the download.
    private static IReadOnlyDictionary<string, AudioPackInfo>? AudioOf(JsonElement? audio, CutTally tally)
    {
        if (audio is not { ValueKind: JsonValueKind.Object } map)
        {
            return null;
        }

        var kept = new Dictionary<string, AudioPackInfo>(StringComparer.Ordinal);
        foreach (JsonProperty property in map.EnumerateObject().Where(entry => UiLanguage.IsSupported(entry.Name))) // Slice 717 B1: only languages this app knows count towards the limit
        {
            if (kept.Count >= MaxAudioLanguages)
            {
                tally.Cut++;
                continue;
            }

            if (PackOf(property.Value) is { } pack)
            {
                kept[BundledTranslations.Key(property.Name)] = pack;
            }
        }

        return kept.Count > 0 ? kept : null;
    }

    private static AudioPackInfo? PackOf(JsonElement pack)
    {
        if (pack.ValueKind != JsonValueKind.Object || !pack.TryGetProperty("url", out JsonElement url) || url.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(url.GetString()))
        {
            return null;
        }

        int? version = IntegerOf(pack.TryGetProperty("version", out JsonElement found) ? found : null);
        long? bytes = pack.TryGetProperty("bytes", out JsonElement size) && size.ValueKind == JsonValueKind.Number && size.TryGetInt64(out long length) && length > 0 ? length : null;
        if (version is not >= 1)
        {
            return null;
        }

        BookSchema schema = BookSchema.Read(pack);
        if (!schema.Supports())
        {
            System.Diagnostics.Debug.WriteLine($"[ReaderSchema] a listed sound pack is for reader {schema.SchemaVersion}, this app is {ReaderSchema.Version}: not offered");
        }

        return new AudioPackInfo(version.Value, bytes, url.GetString()!.Trim()) { Schema = schema };
    }

    // Slice 260: the package size; anything but a whole positive number is unknown (null), as in the Worker.
    private static long? BytesOf(JsonElement? size) =>
        size is { ValueKind: JsonValueKind.Number } number && number.TryGetInt64(out long length) && length > 0 ? length : null;

    // The optional credit line: blank, or longer than the Worker allows, means none.
    private static string? CreditsOf(string? credits) =>
        string.IsNullOrWhiteSpace(credits) || credits.Trim().Length > MaxCreditsLength ? null : credits.Trim();

    // Slice 112: an age range counts only when both ends are 0-18 and min <= max (the Worker's rule); otherwise the story has none.
    // A wrong-typed end (3.5, "x") drops only the range, as the Worker does.
    private static (int? Min, int? Max) AgeRangeOf(ItemDto dto)
    {
        int? min = IntegerOf(dto.AgeMin);
        int? max = IntegerOf(dto.AgeMax);
        bool valid = min is >= 0 and <= MaxAge && max is >= 0 and <= MaxAge && min <= max;
        return valid ? (min, max) : (null, null);
    }

    private static int? IntegerOf(JsonElement? value) =>
        value is { ValueKind: JsonValueKind.Number } number && number.TryGetDouble(out double result) && Math.Floor(result) == result && Math.Abs(result) <= int.MaxValue
            ? (int)result
            : null;

    // A wrong-typed author (7, true) counts as none, as in the Worker.
    private static string? AuthorOf(JsonElement? author) =>
        author is { ValueKind: JsonValueKind.String } text ? AuthorOf(text.GetString()) : null;

    /// <summary>Owner 2026-12-26: the listing's <c>authors</c> list: each name trimmed, blank, over-long and repeated names dropped (letter case ignored), at most <see cref="MaxAuthors"/>; a wrong-typed value or an empty result reads as none.</summary>
    private static IReadOnlyList<string>? AuthorsOf(JsonElement? authors)
    {
        if (authors is not { ValueKind: JsonValueKind.Array } list)
        {
            return null;
        }

        List<string> names = [];
        foreach (JsonElement entry in list.EnumerateArray())
        {
            string? name = entry.ValueKind == JsonValueKind.String ? AuthorOf(entry.GetString()) : null;
            if (name is not null && !names.Contains(name, StringComparer.OrdinalIgnoreCase) && names.Count < MaxAuthors)
            {
                names.Add(name);
            }
        }

        return names.Count == 0 ? null : names;
    }

    private static string? AuthorOf(string? author) =>
        string.IsNullOrWhiteSpace(author) || author.Trim().Length > MaxAuthorLength ? null : author.Trim();

    // Slice 159 (titles) and Slice 192 (credit lines): language code to text, as the Worker passes it through; a wrong-typed field, a blank or over-long text and a code that is no language are dropped.
    private static IReadOnlyDictionary<string, string>? TextMapOf(JsonElement? titles, int maxLength, CutTally tally)
    {
        if (titles is not { ValueKind: JsonValueKind.Object } map)
        {
            return null;
        }

        var kept = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (JsonProperty property in map.EnumerateObject().Where(entry => UiLanguage.IsSupported(entry.Name)))
        {
            if (kept.Count >= MaxTitleLanguages)
            {
                tally.Cut++;
                continue;
            }

            string? title = property.Value.ValueKind == JsonValueKind.String ? property.Value.GetString()?.Trim() : null;
            if (!string.IsNullOrEmpty(title) && title.Length <= maxLength && UiLanguage.IsSupported(property.Name))
            {
                kept[UiLanguage.Resolve(property.Name)] = title;
            }
        }

        return kept.Count > 0 ? kept : null;
    }

    // Slice 717 B1: how many known-language entries a parse cut at a limit (a mutable count the pure parser fills in).
    private sealed class CutTally
    {
        public int Cut { get; set; }
    }

    private sealed class ItemDto
    {
        public JsonElement? AddedAt { get; set; }

        public JsonElement? Titles { get; set; }

        public JsonElement? CreditsByLanguage { get; set; }

        public JsonElement? Blurbs { get; set; }

        public JsonElement? Themes { get; set; }

        public JsonElement? Audio { get; set; }

        public JsonElement? Tags { get; set; }

        public JsonElement? Bytes { get; set; }

        public string? HdDownloadUrl { get; set; }

        public JsonElement? HdBytes { get; set; }

        public string? QuickDownloadUrl { get; set; }

        public JsonElement? QuickBytes { get; set; }

        public JsonElement? PreviewUrl { get; set; }

        public JsonElement? PreviewAudio { get; set; }

        public string? Access { get; set; }

        public string? ProductId { get; set; }

        public JsonElement? UnlockedBy { get; set; }

        public string? PriceGroup { get; set; }

        public string? PriceProductId { get; set; }

        public string? Id { get; set; }

        public string? Title { get; set; }

        public string? Language { get; set; }

        public int SchemaVersion { get; set; }

        public int Version { get; set; }

        public int? PageCount { get; set; }

        public int? Minutes { get; set; }

        public string? CoverUrl { get; set; }

        public string? DownloadUrl { get; set; }

        public string? Credits { get; set; }

        public JsonElement? AgeMin { get; set; }

        public JsonElement? AgeMax { get; set; }

        public JsonElement? Author { get; set; }

        public JsonElement? Authors { get; set; }

        public JsonElement? Paperbacks { get; set; }

        public JsonElement? AuthorNames { get; set; }
    }
}
