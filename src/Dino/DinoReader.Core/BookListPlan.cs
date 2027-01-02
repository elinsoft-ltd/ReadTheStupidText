using System.Globalization;
using System.Text.Json;

namespace DinoReader.Core;

/// <summary>Slice 789 part D: which read of the list this is. The first (or a whole) read asks for every book; a changes read asks only for what changed since the saved <c>asOf</c>.</summary>
public sealed record ListAsk(bool First, DateTimeOffset? After);

/// <summary>One entry of an answer of <c>GET /api/books</c>: a book, or the id of a removed one.</summary>
public sealed record BookEntry(BookRow? Book, string? RemovedId);

/// <summary>One page of an answer: the server's time when the read began, the number the server counted for this read, and the entries.</summary>
public sealed record BooksPage(DateTimeOffset AsOf, int Total, IReadOnlyList<BookEntry> Entries);

/// <summary>What the phone holds of one book from before the books API (part D4): the recorded version of the book and the installed version of each sound language.</summary>
public sealed record LegacyHeld(string BookId, int? BookVersion, IReadOnlyDictionary<string, int> SoundVersions);

/// <summary>A file of the books API the phone already holds the copy of, found by the one-time comparison with <c>/api/stories</c> (part D4), and the version it keeps.</summary>
public sealed record LegacyMark(string BookId, BookFileKind Kind, string Language, int Version);

/// <summary>The one decision of what a copy that was fetched once should do when its file changed while a download was paused.</summary>
public enum ResumeChoice
{
    /// <summary>The same file: carry on from the bytes on disk.</summary>
    Resume,

    /// <summary>Another file, or none known: start again from byte 0 and delete the old part.</summary>
    Restart,
}

/// <summary>
/// Slice 789 part D: every rule of reading the book list from the books API, pure so Linux tests it. The phone never uses its own clock for a read: the time asked for is the server's own <c>asOf</c>
/// of the first page of the last read minus a grace of five minutes (decisions 9, 12, 13).
/// </summary>
public static class BookListPlan
{
    /// <summary>Decision 7: the grace taken off the saved <c>asOf</c>, for clock differences and for a book a running update saves late.</summary>
    public static readonly TimeSpan Grace = TimeSpan.FromMinutes(5);

    /// <summary>The most books one page gives (the server's own maximum).</summary>
    public const int PageSize = 100;

    /// <summary>The books API's address.</summary>
    public const string ListPath = "/api/books";

    private const string SchemaMarker = "#schema=";
    private const string UtcFormat = "yyyy-MM-dd'T'HH:mm:ss'Z'";
    private static readonly DateTimeOffset VersionEpoch = new(2020, 1, 1, 0, 0, 0, TimeSpan.Zero);

    // ---- the ask ----

    /// <summary>
    /// The first, whole read: no state, a state with no server time (the list was moved from an older file), another reader schema than the one last read (an app update), or a language the last read did
    /// not ask for (decision 19). Otherwise the changes since the saved <c>asOf</c> minus the grace.
    /// </summary>
    public static ListAsk AskFor(BookListState? state, IReadOnlyList<string> languages, int schema)
    {
        if (state is null || state.AsOf == DateTimeOffset.UnixEpoch || SchemaOf(state) != schema || languages.Any(l => !LanguagesOf(state).Contains(l, StringComparer.Ordinal)))
        {
            return new ListAsk(true, null);
        }

        return new ListAsk(false, state.AsOf - Grace);
    }

    /// <summary>The address of one page of a read.</summary>
    public static string PageAddress(ListAsk ask, IReadOnlyList<string> languages, int schema, int skip)
    {
        string text = $"{ListPath}?schema={schema.ToString(CultureInfo.InvariantCulture)}&language={string.Join(',', languages)}&limit={PageSize}&skip={skip.ToString(CultureInfo.InvariantCulture)}";
        return ask.After is { } after ? $"{text}&modified-after={after.UtcDateTime.ToString(UtcFormat, CultureInfo.InvariantCulture)}" : text;
    }

    /// <summary>The <c>skip</c> of every page after the first, for a first page that said <paramref name="total"/> books.</summary>
    public static IReadOnlyList<int> LaterSkips(int total) => [.. Enumerable.Range(1, Math.Max(0, (total - 1) / PageSize)).Select(page => page * PageSize)];

    /// <summary>The number the first page gave is the number of entries all the pages held; both are counted in the same terms (a changes answer counts its changed and its removed books).</summary>
    public static bool CountMatches(int total, int received) => total == received;

    // ---- the state ----

    /// <summary>The state to save after a read: the first page's <c>asOf</c>, and the languages read (every earlier one kept) with the reader schema.</summary>
    public static BookListState StateOf(DateTimeOffset asOf, IReadOnlyList<string> languages, int schema) =>
        new(asOf, [.. languages.Where(l => !l.StartsWith(SchemaMarker, StringComparison.Ordinal)).Distinct(StringComparer.Ordinal).OrderBy(l => l, StringComparer.Ordinal), SchemaMarker + schema.ToString(CultureInfo.InvariantCulture)]);

    /// <summary>The languages a state says were read.</summary>
    public static IReadOnlyList<string> LanguagesOf(BookListState state) => [.. state.Languages.Where(l => !l.StartsWith(SchemaMarker, StringComparison.Ordinal))];

    /// <summary>The reader schema a state says was read, or 0 when it says none.</summary>
    public static int SchemaOf(BookListState state) =>
        state.Languages.FirstOrDefault(l => l.StartsWith(SchemaMarker, StringComparison.Ordinal)) is { } marker && int.TryParse(marker[SchemaMarker.Length..], NumberStyles.None, CultureInfo.InvariantCulture, out int schema) ? schema : 0;

    /// <summary>
    /// Slice 806 D1: the saved list was read by an app with another reader (an update since, or a list moved from an older app's file), so it is read again before anything is downloaded from it. No list saved at all is
    /// not one: what is in view then came from this app's own read.
    /// </summary>
    public static bool IsOfAnotherReader(BookListState? state, int schema) => state is not null && SchemaOf(state) != schema;

    /// <summary>
    /// The languages a read keeps in the state: the ones asked for now, whole or changes. A changes read answers the sound of the asked languages only, so a changed book loses the sound rows of a language
    /// not asked; the state must say so, or a language the family adds back would be taken for one already read and its rows never come back (review s789d #3).
    /// </summary>
    public static IReadOnlyList<string> LanguagesAfter(BookListState? state, IReadOnlyList<string> asked, bool first) => asked;

    // ---- composing the write ----

    /// <summary>
    /// The write of a read: a first read replaces the whole list; a changes read puts the changed books in, drops the removed ones and gives every book its place by the list's own order
    /// (date added, then id). A file whose date the row already holds keeps the version it had; a file whose date differs gets a higher one (see <c>BridgeVersions</c>).
    /// </summary>
    public static BookListWrite Compose(ListAsk ask, IReadOnlyList<BooksPage> pages, IReadOnlyList<BookRow> held, BookListState? state, IReadOnlyList<string> languages, int schema, IReadOnlyList<LegacyHeld>? copies = null)
    {
        DateTimeOffset asOf = pages[0].AsOf;
        IEnumerable<BookEntry> entries = pages.SelectMany(p => p.Entries);
        List<BookRow> books = [.. entries.Where(e => e.Book is not null).Select(e => BridgeVersions(e.Book!, held, copies ?? []))];
        BookListState next = StateOf(asOf, LanguagesAfter(state, languages, ask.First), schema);
        if (ask.First)
        {
            return new BookListWrite(Placed(books), [], next, ReplaceAll: true);
        }

        HashSet<string> removed = [.. entries.Where(e => e.RemovedId is not null).Select(e => e.RemovedId!)];
        HashSet<string> changedIds = [.. books.Select(b => b.Id)];
        List<BookRow> kept = [.. held.Where(h => !removed.Contains(h.Id) && !changedIds.Contains(h.Id))];
        List<BookRow> all = Placed([.. kept, .. books]);
        Dictionary<string, int> before = held.ToDictionary(h => h.Id, h => h.Position, StringComparer.Ordinal);
        return new BookListWrite(
            [.. all.Where(r => changedIds.Contains(r.Id))], [.. removed.Where(id => before.ContainsKey(id))], next, ReplaceAll: false,
            [.. all.Where(r => !changedIds.Contains(r.Id) && before.TryGetValue(r.Id, out int old) && old != r.Position).Select(r => new BookPlace(r.Id, r.Position))]);
    }

    /// <summary>The books in the list's own order (date added, then id) with their places.</summary>
    public static List<BookRow> Placed(IEnumerable<BookRow> books) =>
        [.. books.OrderBy(b => b.AddedAt).ThenBy(b => b.Id, StringComparer.Ordinal).Select((b, place) => b with { Position = place })];

    /// <summary>
    /// The version bridge. The rest of the app decides "behind" with whole numbers (a copy is fetched when its recorded number is LOWER than the list's); the books API has dates, and a file is to be fetched when
    /// its date DIFFERS from the one of the phone's copy, an earlier date too. So a file whose date is the one the phone's row holds keeps the row's number, and a file whose date differs gets a number higher than
    /// both the row's number and the number the phone recorded for its copy (<paramref name="copies"/>): "behind" then always means "different". A copy is recorded with the number the list gave before its download
    /// began, so a file that changes during a download has a higher number next time and is fetched again.
    /// </summary>
    private static BookRow BridgeVersions(BookRow incoming, IReadOnlyList<BookRow> held, IReadOnlyList<LegacyHeld> copies)
    {
        BookRow? old = held.FirstOrDefault(h => string.Equals(h.Id, incoming.Id, StringComparison.Ordinal));
        LegacyHeld? copy = copies.FirstOrDefault(c => string.Equals(c.BookId, incoming.Id, StringComparison.OrdinalIgnoreCase));
        BookFileRow? oldBook = old?.Files.FirstOrDefault(f => f.Kind == BookFileKind.Book && f.Language.Length == 0);
        BookFileRow? newBook = incoming.Files.FirstOrDefault(f => f.Kind == BookFileKind.Book && f.Language.Length == 0);
        Bridge book = Bridged(incoming.Version, newBook?.ServerModified, oldBook, old?.Version, copy?.BookVersion);
        return incoming with { Version = book.Version, Files = [.. incoming.Files.Select(f => FileBridged(f, old, copy, book))] };
    }

    private static BookFileRow FileBridged(BookFileRow incoming, BookRow? old, LegacyHeld? copy, Bridge book)
    {
        if (incoming.Kind == BookFileKind.Book && incoming.Language.Length == 0)
        {
            return incoming with { PhoneModified = book.Copy ?? incoming.PhoneModified };
        }

        if (incoming.Version is not { } natural)
        {
            return incoming;
        }

        BookFileRow? same = old?.Files.FirstOrDefault(f => f.Kind == incoming.Kind && f.Language == incoming.Language);
        int? installed = copy is not null && copy.SoundVersions.TryGetValue(incoming.Language, out int v) ? v : null;
        Bridge sound = Bridged(natural, incoming.ServerModified, same, same?.Version, installed);
        return incoming with { Version = sound.Version, PhoneModified = sound.Copy ?? incoming.PhoneModified };
    }

    /// <summary>The number a file gets and the date of the phone's copy of it (null: none known).</summary>
    private sealed record Bridge(int Version, DateTimeOffset? Copy);

    // natural: the number of the incoming date. date: the incoming date. oldFile / oldNumber: the row the phone holds now. copyNumber: what the phone recorded for its copy.
    // The copy's date is the row's date when the copy's number is the row's number (the copy was made from that row), else the date saved with the row the last time.
    private static Bridge Bridged(int natural, DateTimeOffset? date, BookFileRow? oldFile, int? oldNumber, int? copyNumber)
    {
        DateTimeOffset? copyDate = oldFile is null ? null : copyNumber is not null && copyNumber == oldNumber ? oldFile.ServerModified : oldFile.PhoneModified;
        if (date is null)
        {
            return new Bridge(natural, copyDate); // a book with no file (it needs a newer app) has no date to compare: its number stays the one the list gave, so it is never behind
        }

        if (oldFile is not null && oldNumber is { } kept && oldFile.ServerModified == date)
        {
            return new Bridge(kept, copyDate); // the row holds this very date
        }

        if (copyNumber is { } made && date is not null && (copyDate == date || (oldFile is null && made == natural)))
        {
            return new Bridge(made, date); // the phone's copy is of this very date (an earlier one the server went back to, or a row that was lost): nothing to fetch
        }

        int highest = Math.Max(oldNumber ?? 0, copyNumber ?? 0);
        return new Bridge(highest >= natural ? highest + 1 : natural, copyDate);
    }

    /// <summary>The version a file gets from its date: whole seconds since 2020, so a later date is a higher number and the number of a file with a date is never low enough to be taken for an old version.</summary>
    public static int VersionOf(DateTimeOffset date) => (int)Math.Clamp((date - VersionEpoch).TotalSeconds, 1, int.MaxValue);

    // ---- "New" and the fetches ----

    private const int NewestCount = 3;
    private const int NewForDays = 30;

    /// <summary>
    /// The items with the marks of part D4 on them, for a list that is held in memory because the database could not be written: a book the phone holds at the old list's version keeps that version, and so does
    /// each of its sounds, so the updaters do not take it for behind (review s789d-medium #1).
    /// </summary>
    public static IReadOnlyList<StoreItem> WithMarks(IReadOnlyList<StoreItem> items, IReadOnlyList<LegacyMark> marks) =>
        [.. items.Select(item => MarkedItem(item, marks.Where(m => string.Equals(m.BookId, item.Id, StringComparison.OrdinalIgnoreCase)).ToList()))];

    private static StoreItem MarkedItem(StoreItem item, List<LegacyMark> own)
    {
        if (own.Count == 0)
        {
            return item;
        }

        LegacyMark? book = own.FirstOrDefault(m => m.Kind == BookFileKind.Book);
        Dictionary<string, AudioPackInfo>? audio = item.Audio?.ToDictionary(p => p.Key, p => own.FirstOrDefault(m => m.Kind == BookFileKind.Sound && m.Language == p.Key) is { } mark ? p.Value with { Version = mark.Version } : p.Value, StringComparer.Ordinal);
        return item with { Version = book?.Version ?? item.Version, Audio = audio ?? item.Audio };
    }

    /// <summary>The ids that are New by the server's rule (<c>worker/store-tags.ts</c>): among the three most recently added, or added within 30 days. A book with no date is never New. <paramref name="now"/> is only the phone's clock for this rule, never for a read.</summary>
    public static ISet<string> NewIds(IEnumerable<StoreItem> items, DateTimeOffset now)
    {
        List<StoreItem> dated = [.. items.Where(i => i.AddedAt is not null).OrderByDescending(i => i.AddedAt!.Value).ThenBy(i => i.Id, StringComparer.Ordinal)];
        return dated.Where((item, rank) => rank < NewestCount || now - item.AddedAt!.Value <= TimeSpan.FromDays(NewForDays)).Select(i => i.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>The items with "New" worked out (a book that is New has that tag and no other, as the server gives at most one tag, New first); books that are not New keep their other tags.</summary>
    public static IReadOnlyList<StoreItem> WithNew(IReadOnlyList<StoreItem> items, DateTimeOffset now)
    {
        List<StoreItem> plain = [.. items.Select(i => i with { Tags = Without(i.Tags) })];
        ISet<string> fresh = NewIds(plain, now);
        return [.. plain.Select(i => fresh.Contains(i.Id) ? i with { Tags = [StoreTag.New] } : i)];
    }

    private static IReadOnlyList<StoreTag>? Without(IReadOnlyList<StoreTag>? tags) => tags is null ? null : tags.Where(t => t != StoreTag.New).ToList() is { Count: > 0 } kept ? kept : null;

    /// <summary>A resumed download never joins the halves of two files: it carries on only when the address it resolved to now is the one its first bytes came from.</summary>
    public static ResumeChoice ResumeOf(string? addressOfPart, string addressNow, bool partExists) =>
        partExists && addressOfPart is not null && string.Equals(addressOfPart, addressNow, StringComparison.Ordinal) ? ResumeChoice.Resume : ResumeChoice.Restart;

    /// <summary>The key a cover is kept under: its date, so a cover whose date differs is fetched again and one that does not is never fetched twice.</summary>
    public static string CoverKey(string? coverUrl, int fallbackVersion)
    {
        const string marker = "d=";
        int at = coverUrl?.IndexOf("&" + marker, StringComparison.Ordinal) ?? -1;
        if (coverUrl is null || at < 0)
        {
            return "v" + fallbackVersion.ToString(CultureInfo.InvariantCulture);
        }

        string tail = coverUrl[(at + 1 + marker.Length)..];
        int end = tail.IndexOf('&', StringComparison.Ordinal);
        return "d" + (end < 0 ? tail : tail[..end]);
    }

    // ---- part D4: no download again after the app update ----

    /// <summary>
    /// The one-time comparison: for each book of the old list (<c>/api/stories</c>) whose version equals the version the phone holds, the book file is the phone's copy (it keeps that version, so it is
    /// not behind); for each sound language the same. Any other file is left to the ordinary update. A book or sound the phone holds no record of is never marked (it downloads as any missing file).
    /// </summary>
    public static IReadOnlyList<LegacyMark> LegacyMarks(IReadOnlyList<StoreItem> oldList, IReadOnlyList<LegacyHeld> held)
    {
        Dictionary<string, LegacyHeld> byId = held.ToDictionary(h => h.BookId, StringComparer.OrdinalIgnoreCase);
        List<LegacyMark> marks = [];
        foreach (StoreItem item in oldList.Where(i => byId.ContainsKey(i.Id)))
        {
            LegacyHeld have = byId[item.Id];
            if (have.BookVersion == item.Version)
            {
                marks.Add(new LegacyMark(item.Id, BookFileKind.Book, string.Empty, item.Version));
            }

            foreach ((string language, AudioPackInfo pack) in item.Audio ?? new Dictionary<string, AudioPackInfo>())
            {
                if (have.SoundVersions.TryGetValue(language, out int installed) && installed == pack.Version)
                {
                    marks.Add(new LegacyMark(item.Id, BookFileKind.Sound, language, pack.Version));
                }
            }
        }

        return marks;
    }
}

/// <summary>Slice 789 part D: reads an answer of the books API into the rows of the book database. Pure: the reader schema of the app comes in, so the format of each file is judged against it.</summary>
public static class BooksApiReader
{
    private const string Books = "/api/books/";

    /// <summary>The page an answer holds. A body that is not the list's shape throws <see cref="FormatException"/>.</summary>
    public static BooksPage ParsePage(string json, int schema)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;
            DateTimeOffset asOf = DateTimeOffset.Parse(root.GetProperty("asOf").GetString()!, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
            int total = root.GetProperty("total").GetInt32();
            List<BookEntry> entries = [.. root.GetProperty("books").EnumerateArray().Select(e => EntryOf(e, schema))];
            return new BooksPage(asOf, total, entries);
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException or ArgumentException)
        {
            throw new FormatException("The books answer is not a list of books.", ex);
        }
    }

    private static BookEntry EntryOf(JsonElement book, int schema) =>
        book.TryGetProperty("removed", out JsonElement removed) && removed.ValueKind == JsonValueKind.True
            ? new BookEntry(null, book.GetProperty("id").GetString()!)
            : new BookEntry(RowOf(book, schema), null);

    private static BookRow RowOf(JsonElement b, int schema)
    {
        string id = b.GetProperty("id").GetString()!;
        string original = b.GetProperty("originalLanguage").GetString()!;
        Dictionary<string, string> titles = Map(b, "titles");
        Dictionary<string, string> credits = Map(b, "credits");
        IReadOnlyList<BookFileRow> files = FilesOf(b, id, schema);
        DateTimeOffset bookDate = files.FirstOrDefault(f => f.Kind == BookFileKind.Book)?.ServerModified ?? BookFileRow.NoDate;
        return new BookRow(
            id, original, AddedOf(b), b.TryGetProperty("access", out JsonElement access) && access.GetString() == "paid" ? (int)BookSale.Paid : (int)BookSale.Free,
            Text(b, "productId"), Text(b, "priceGroup"), Text(b, "priceProductId"), Number(b, "ageMin"), Number(b, "ageMax"), Number(b, "pages"), Number(b, "minutes"),
            TextsOf(b, titles, credits), LinksOf(b), files, 0, titles.GetValueOrDefault(original), credits.GetValueOrDefault(original), Text(b, "authorLine"),
            Number(b, "format") ?? 1, BookListPlan.VersionOf(bookDate), null, AuthorNamesOf(b));
    }

    private static DateTimeOffset AddedOf(JsonElement b) =>
        DateOf(Text(b, "addedAt")) ?? DateOf(Text(b, "addedOn")) ?? BookRow.NoAddedAt;

    private static DateTimeOffset? DateOf(string? text) =>
        text is not null && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTimeOffset date) ? date : null;

    private static string? Text(JsonElement b, string name) =>
        b.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static int? Number(JsonElement b, string name) =>
        b.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int number) ? number : null;

    private static Dictionary<string, string> Map(JsonElement b, string name)
    {
        Dictionary<string, string> map = new(StringComparer.Ordinal);
        if (b.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.Object)
        {
            foreach (JsonProperty entry in value.EnumerateObject().Where(e => e.Value.ValueKind == JsonValueKind.String))
            {
                map[entry.Name] = entry.Value.GetString()!;
            }
        }

        return map;
    }

    private static List<BookTextRow> TextsOf(JsonElement b, Dictionary<string, string> titles, Dictionary<string, string> credits)
    {
        Dictionary<string, string> blurbs = Map(b, "descriptions");
        Dictionary<string, string> paperbacks = Map(b, "paperbacks");
        IEnumerable<string> languages = titles.Keys.Concat(blurbs.Keys).Concat(credits.Keys).Concat(paperbacks.Keys).Distinct(StringComparer.Ordinal);
        return [.. languages.Select(l => new BookTextRow(l, titles.GetValueOrDefault(l), blurbs.GetValueOrDefault(l), credits.GetValueOrDefault(l), paperbacks.GetValueOrDefault(l)))];
    }

    private static List<BookLinkRow> LinksOf(JsonElement b) =>
    [
        .. Names(b, "authors").Select(name => new BookLinkRow(BookLinkKind.Author, name)),
        .. Strings(b, "themes").Select(v => new BookLinkRow(BookLinkKind.Theme, v)),
        .. Strings(b, "tags").Select(v => new BookLinkRow(BookLinkKind.Tag, v)),
        .. Strings(b, "unlockedBy").Select(v => new BookLinkRow(BookLinkKind.UnlockedBy, v)),
    ];

    private static IEnumerable<string> Strings(JsonElement b, string name) =>
        b.TryGetProperty(name, out JsonElement list) && list.ValueKind == JsonValueKind.Array ? list.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString()!) : [];

    private static IEnumerable<string> Names(JsonElement b, string name) =>
        b.TryGetProperty(name, out JsonElement list) && list.ValueKind == JsonValueKind.Array ? list.EnumerateArray().Select(a => Text(a, "name")).OfType<string>() : [];

    private static List<BookAuthorNameRow> AuthorNamesOf(JsonElement b)
    {
        List<BookAuthorNameRow> rows = [];
        if (b.TryGetProperty("authors", out JsonElement list) && list.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement author in list.EnumerateArray().Where(a => Text(a, "name") is not null))
            {
                rows.AddRange(Map(author, "names").Select(n => new BookAuthorNameRow(Text(author, "name")!, n.Key, n.Value)));
            }
        }

        return rows;
    }

    // A book that needs a newer app has no `files` at all: no row, so nothing is ever fetched for it.
    private static List<BookFileRow> FilesOf(JsonElement b, string id, int schema)
    {
        List<BookFileRow> rows = [];
        if (!b.TryGetProperty("files", out JsonElement files) || files.ValueKind != JsonValueKind.Object)
        {
            return rows;
        }

        string tail = $"schema={schema.ToString(CultureInfo.InvariantCulture)}";
        One(rows, files, "cover", BookFileKind.Cover, string.Empty, id, schema, (date) => $"{Books}{id}/cover?{tail}&d={BookListPlan.VersionOf(date)}");
        One(rows, files, "book", BookFileKind.Book, string.Empty, id, schema, _ => $"{Books}{id}/file?{tail}");
        One(rows, files, "bookHd", BookFileKind.BookHd, string.Empty, id, schema, _ => $"{Books}{id}/file?{tail}&size=hd");
        One(rows, files, "bookQuick", BookFileKind.BookQuick, string.Empty, id, schema, _ => $"{Books}{id}/file?{tail}&size=quick");
        One(rows, files, "preview", BookFileKind.Preview, string.Empty, id, schema, _ => $"{Books}{id}/preview?{tail}");
        PerLanguage(rows, files, "sound", BookFileKind.Sound, id, schema, language => $"{Books}{id}/sound?language={language}&{tail}");
        PerLanguage(rows, files, "previewSound", BookFileKind.PreviewSound, id, schema, language => $"{Books}{id}/preview-sound?language={language}&{tail}");
        return rows;
    }

    private static void One(List<BookFileRow> rows, JsonElement files, string name, BookFileKind kind, string language, string id, int schema, Func<DateTimeOffset, string> address)
    {
        if (files.TryGetProperty(name, out JsonElement file) && file.ValueKind == JsonValueKind.Object && FileOf(file, kind, language, schema, address) is { } row)
        {
            rows.Add(row);
        }
    }

    private static void PerLanguage(List<BookFileRow> rows, JsonElement files, string name, BookFileKind kind, string id, int schema, Func<string, string> address)
    {
        if (files.TryGetProperty(name, out JsonElement map) && map.ValueKind == JsonValueKind.Object)
        {
            foreach (JsonProperty language in map.EnumerateObject().Where(l => l.Value.ValueKind == JsonValueKind.Object))
            {
                if (FileOf(language.Value, kind, language.Name, schema, _ => address(language.Name)) is { } row)
                {
                    rows.Add(row);
                }
            }
        }
    }

    private static BookFileRow? FileOf(JsonElement file, BookFileKind kind, string language, int schema, Func<DateTimeOffset, string> address)
    {
        if (DateOf(Text(file, "date")) is not { } date)
        {
            return null;
        }

        int? format = Number(file, "format");
        long? size = file.TryGetProperty("size", out JsonElement s) && s.ValueKind == JsonValueKind.Number && s.TryGetInt64(out long bytes) ? bytes : null;
        bool sound = kind is BookFileKind.Sound or BookFileKind.PreviewSound;
        if (sound && file.TryGetProperty("needsNewerApp", out JsonElement mark) && mark.ValueKind == JsonValueKind.True)
        {
            // Slice 806 D2: the server says this reader cannot read the sound of this language: it is listed for a later reader and is never fetched (StoreItem.AudioIn). With no mark (an older server, or a list saved before it) it is readable, as before.
            return new BookFileRow(kind, language, date, size, Math.Max(format ?? 0, schema + 1), null, BookListPlan.VersionOf(date), address(date), null);
        }

        return new BookFileRow(kind, language, date, size, format, null, sound ? BookListPlan.VersionOf(date) : null, address(date), format is { } f && f != schema ? [schema] : null);
    }
}
