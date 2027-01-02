namespace DinoReader.Core;

/// <summary>
/// Slice 789 C1: a list item of today's <c>/api/stories</c> as the rows of the book database, and back. Every <see cref="StoreItem"/> field has its own column or row; nothing is kept as a text blob.
/// An absent map or list and an empty one read back the same (the item treats both as none). Pure.
/// </summary>
public static class BookItemMap
{
    private const char Comma = ',';

    /// <summary>The rows of <paramref name="item"/>, which stands at <paramref name="position"/> in the list (the list's own order, tagged books first, is kept by it).</summary>
    public static BookRow ToRow(StoreItem item, int position) => new(
        item.Id, item.Language, item.AddedAt ?? BookRow.NoAddedAt, (int)item.Sale, item.ProductId, item.PriceGroup, item.PriceProductId, item.AgeMin, item.AgeMax, item.PageCount, item.Minutes,
        TextsOf(item), LinksOf(item), FilesOf(item),
        position, item.Title, item.Credits, item.Author, item.SchemaVersion, item.Version, item.ListedBytes, AuthorNamesOf(item));

    /// <summary>The list item the rows describe.</summary>
    public static StoreItem ToItem(BookRow row)
    {
        BookFileRow? cover = FileOf(row, BookFileKind.Cover);
        BookFileRow? book = FileOf(row, BookFileKind.Book);
        BookFileRow? hd = FileOf(row, BookFileKind.BookHd);
        BookFileRow? quick = FileOf(row, BookFileKind.BookQuick);
        return new StoreItem(
            row.Id, row.Title ?? string.Empty, row.OriginalLanguage, row.PackageSchema, row.Version, row.Pages, row.Minutes, cover?.Url, book?.Url ?? string.Empty, row.Credits,
            row.AgeMin, row.AgeMax, row.Author, TextMap(row, t => t.Title), TextMap(row, t => t.Credits), Packs(row, BookFileKind.Sound),
            LinkList(row, BookLinkKind.Tag, name => Enum.TryParse(name, out StoreTag tag) ? tag : (StoreTag?)null), book?.Bytes,
            (BookSale)row.Sale, row.ProductId, Strings(row, BookLinkKind.UnlockedBy),
            hd?.Url, hd?.Bytes, quick?.Url, quick?.Bytes,
            row.ListedBytes, row.AddedAt == BookRow.NoAddedAt ? null : row.AddedAt,
            row.PriceGroup, row.PriceProductId,
            TextMap(row, t => t.Blurb), LinkList(row, BookLinkKind.Theme, name => Enum.TryParse(name, out StoreTheme theme) ? theme : (StoreTheme?)null),
            FileOf(row, BookFileKind.Preview)?.Url, Packs(row, BookFileKind.PreviewSound),
            Strings(row, BookLinkKind.Author), TextMap(row, t => t.Paperback), AuthorTranslationsOf(row));
    }

    private static List<BookTextRow> TextsOf(StoreItem item)
    {
        IEnumerable<string> languages = Keys(item.Titles).Concat(Keys(item.Blurbs)).Concat(Keys(item.CreditsByLanguage)).Concat(Keys(item.Paperbacks)).Distinct(StringComparer.Ordinal);
        return [.. languages.Select(language => new BookTextRow(language, Get(item.Titles, language), Get(item.Blurbs, language), Get(item.CreditsByLanguage, language), Get(item.Paperbacks, language)))];
    }

    private static IEnumerable<string> Keys(IReadOnlyDictionary<string, string>? map) => map?.Keys ?? Enumerable.Empty<string>();

    private static string? Get(IReadOnlyDictionary<string, string>? map, string key) => map is not null && map.TryGetValue(key, out string? value) ? value : null;

    private static List<BookLinkRow> LinksOf(StoreItem item) =>
    [
        .. (item.Authors ?? []).Select(name => new BookLinkRow(BookLinkKind.Author, name)),
        .. (item.Themes ?? []).Select(theme => new BookLinkRow(BookLinkKind.Theme, theme.ToString())),
        .. (item.Tags ?? []).Select(tag => new BookLinkRow(BookLinkKind.Tag, tag.ToString())),
        .. (item.UnlockedBy ?? []).Select(product => new BookLinkRow(BookLinkKind.UnlockedBy, product)),
    ];

    private static List<BookFileRow> FilesOf(StoreItem item)
    {
        List<BookFileRow> files = [];
        Add(files, BookFileKind.Cover, item.CoverUrl, null);
        Add(files, BookFileKind.Book, item.DownloadUrl, item.Bytes);
        Add(files, BookFileKind.BookHd, item.HdDownloadUrl, item.HdBytes);
        Add(files, BookFileKind.BookQuick, item.QuickDownloadUrl, item.QuickBytes);
        Add(files, BookFileKind.Preview, item.PreviewUrl, null);
        files.AddRange((item.Audio ?? new Dictionary<string, AudioPackInfo>()).Select(pack => PackFile(BookFileKind.Sound, pack.Key, pack.Value)));
        files.AddRange((item.PreviewAudio ?? new Dictionary<string, AudioPackInfo>()).Select(pack => PackFile(BookFileKind.PreviewSound, pack.Key, pack.Value)));
        return files;
    }

    private static void Add(List<BookFileRow> files, BookFileKind kind, string? url, long? bytes)
    {
        if (!string.IsNullOrWhiteSpace(url))
        {
            files.Add(new BookFileRow(kind, string.Empty, BookFileRow.NoDate, bytes, null, Url: url));
        }
    }

    private static BookFileRow PackFile(BookFileKind kind, string language, AudioPackInfo pack) =>
        new(kind, language, BookFileRow.NoDate, pack.Bytes, pack.Schema.SchemaVersion, Version: pack.Version, Url: pack.Url, ReaderCompatible: pack.Schema.CompatibleVersions);

    private static List<BookAuthorNameRow> AuthorNamesOf(StoreItem item) =>
        [.. (item.AuthorTranslations ?? new Dictionary<string, IReadOnlyDictionary<string, string>>()).SelectMany(writer => writer.Value.Select(name => new BookAuthorNameRow(writer.Key, name.Key, name.Value)))];

    private static BookFileRow? FileOf(BookRow row, BookFileKind kind) => row.Files.FirstOrDefault(f => f.Kind == kind && f.Language.Length == 0);

    private static IReadOnlyDictionary<string, string>? TextMap(BookRow row, Func<BookTextRow, string?> pick)
    {
        Dictionary<string, string> map = row.Texts.Where(t => pick(t) is not null).ToDictionary(t => t.Language, t => pick(t)!, StringComparer.Ordinal);
        return map.Count == 0 ? null : map;
    }

    private static IReadOnlyDictionary<string, AudioPackInfo>? Packs(BookRow row, BookFileKind kind)
    {
        Dictionary<string, AudioPackInfo> packs = row.Files.Where(f => f.Kind == kind && f.Url is not null && f.Version is not null).ToDictionary(
            f => f.Language,
            f => new AudioPackInfo(f.Version!.Value, f.Bytes, f.Url!) { Schema = new BookSchema(f.ReaderFormat ?? 1, f.ReaderCompatible ?? []) },
            StringComparer.Ordinal);
        return packs.Count == 0 ? null : packs;
    }

    private static IReadOnlyList<string>? Strings(BookRow row, BookLinkKind kind)
    {
        List<string> values = [.. row.Links.Where(l => l.Kind == kind).Select(l => l.Value)];
        return values.Count == 0 ? null : values;
    }

    private static IReadOnlyList<T>? LinkList<T>(BookRow row, BookLinkKind kind, Func<string, T?> parse)
        where T : struct
    {
        List<T> values = [.. row.Links.Where(l => l.Kind == kind).Select(l => parse(l.Value)).OfType<T>()];
        return values.Count == 0 ? null : values;
    }

    private static IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>? AuthorTranslationsOf(BookRow row)
    {
        if (row.AuthorNames is not { Count: > 0 } names)
        {
            return null;
        }

        return names.GroupBy(n => n.Writer, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => (IReadOnlyDictionary<string, string>)g.ToDictionary(n => n.Language, n => n.Name, StringComparer.Ordinal), StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>A text that says what the row holds, apart from its place in the list and the copies the phone holds: two rows with the same signature are the same book for every screen.</summary>
    public static string Signature(BookRow row)
    {
        BookRow plain = row with
        {
            Position = 0,
            Texts = [.. row.Texts.OrderBy(t => t.Language, StringComparer.Ordinal)],
            Files = [.. row.Files.Select(f => f with { PhoneModified = null, ReaderCompatible = f.ReaderCompatible is { Count: > 0 } ? f.ReaderCompatible : null }).OrderBy(f => f.Kind).ThenBy(f => f.Language, StringComparer.Ordinal)],
            AuthorNames = [.. (row.AuthorNames ?? []).OrderBy(n => n.Writer, StringComparer.Ordinal).ThenBy(n => n.Language, StringComparer.Ordinal)],
        };
        return System.Text.Json.JsonSerializer.Serialize(plain);
    }

    /// <summary>Which books of <paramref name="incoming"/> differ from <paramref name="held"/> (new ones included), which held ones are gone, and whether the order of the rest moved.</summary>
    public static ListChange Diff(IReadOnlyList<BookRow> held, IReadOnlyList<BookRow> incoming)
    {
        Dictionary<string, string> before = held.ToDictionary(r => r.Id, Signature, StringComparer.Ordinal);
        List<string> changed = [.. incoming.Where(r => !before.TryGetValue(r.Id, out string? old) || old != Signature(r)).Select(r => r.Id)];
        HashSet<string> now = [.. incoming.Select(r => r.Id)];
        List<string> removed = [.. held.Where(r => !now.Contains(r.Id)).Select(r => r.Id)];
        bool orderMoved = !held.Where(r => now.Contains(r.Id)).Select(r => r.Id).SequenceEqual(incoming.Where(r => before.ContainsKey(r.Id)).Select(r => r.Id));
        return new ListChange(changed, removed, orderMoved, incoming.Count);
    }

    /// <summary>Slice 789 C2: the same for list items as two reads of one query gave them (a screen's rows now and then).</summary>
    public static ListChange DiffItems(IReadOnlyList<StoreItem> shown, IReadOnlyList<StoreItem> now) => Diff([.. shown.Select(ToRow)], [.. now.Select(ToRow)]);

    /// <summary>Slice 789 C2: the write that turns <paramref name="held"/> into <paramref name="incoming"/>: the changed books whole, the gone ones by id, and the place of a book that only moved.</summary>
    public static BookListWrite ChangesOnly(IReadOnlyList<BookRow> held, IReadOnlyList<BookRow> incoming, ListChange change)
    {
        HashSet<string> written = [.. change.ChangedIds];
        Dictionary<string, int> places = held.ToDictionary(r => r.Id, r => r.Position, StringComparer.Ordinal);
        return new BookListWrite(
            [.. incoming.Where(r => written.Contains(r.Id))], change.RemovedIds, null, ReplaceAll: false,
            [.. incoming.Where(r => !written.Contains(r.Id) && places[r.Id] != r.Position).Select(r => new BookPlace(r.Id, r.Position))]);
    }

    /// <summary>
    /// Slice 789 C2: the shop's row of a book with what its page shows beyond the card (<paramref name="details"/>, read when the page opens): the pages, the descriptions and the languages of its sound.
    /// Everything else stays the row's own.
    /// </summary>
    public static StoreItem WithDetails(StoreItem row, StoreItem details) => row with
    {
        PageCount = details.PageCount,
        Blurbs = details.Blurbs,
        Audio = details.Audio,
        PreviewAudio = details.PreviewAudio,
    };

    /// <summary>Slice 789 C2: whether two entries say the same, whatever maps and lists they were read into.</summary>
    public static bool Same(StoreItem one, StoreItem other) => Signature(ToRow(one, 0)) == Signature(ToRow(other, 0));
}

/// <summary>Slice 789 C1: what one read of the list changed: the books whose rows differ (new ones included), the books that left, whether the others moved, and how many books the read held.</summary>
public sealed record ListChange(IReadOnlyList<string> ChangedIds, IReadOnlyList<string> RemovedIds, bool OrderMoved, int BooksRead)
{
    /// <summary>No read happened (the answer was refused, so the old list stays).</summary>
    public static ListChange None { get; } = new([], [], false, 0);

    /// <summary>Nothing a screen shows is different.</summary>
    public bool IsEmpty => ChangedIds.Count == 0 && RemovedIds.Count == 0 && !OrderMoved;
}
