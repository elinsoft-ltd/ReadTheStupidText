using System.Reflection;
using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 775 C1e (e): the shelf index. Made-up titles only.
public class ShelfListIndexTests
{
    private static readonly ShelfListStamp Stamp = new(2_800_000, 639_000_000_000_000_000);

    // What the child's shelf reads of an item (ShelfBooks.Build, OpensInFull, BookAccess.IsSold/BoughtProduct, ShippedTitles.ShownInStore, the cover path, CanPreview, StoryTile.Previewing and its ShownKey).
    private static readonly string[] ReadByShelf = [nameof(StoreItem.Id), nameof(StoreItem.Title), nameof(StoreItem.Language), nameof(StoreItem.Version), nameof(StoreItem.CoverUrl), nameof(StoreItem.Titles),
        nameof(StoreItem.Sale), nameof(StoreItem.UnlockedBy), nameof(StoreItem.Products), nameof(StoreItem.AddedAt), nameof(StoreItem.HasPreview)];

    // Everything else of an item. A new property of StoreItem lands in neither list and fails the test below until someone decides which list it belongs to.
    private static readonly string[] NotReadByShelf = [nameof(StoreItem.SchemaVersion), nameof(StoreItem.PageCount), nameof(StoreItem.Minutes), nameof(StoreItem.DownloadUrl), nameof(StoreItem.Credits),
        nameof(StoreItem.AgeMin), nameof(StoreItem.AgeMax), nameof(StoreItem.Author), nameof(StoreItem.CreditsByLanguage), nameof(StoreItem.Audio), nameof(StoreItem.Tags), nameof(StoreItem.Bytes),
        nameof(StoreItem.ProductId), nameof(StoreItem.HdDownloadUrl), nameof(StoreItem.HdBytes), nameof(StoreItem.QuickDownloadUrl), nameof(StoreItem.QuickBytes), nameof(StoreItem.ListedBytes),
        nameof(StoreItem.PriceGroup), nameof(StoreItem.PriceProductId), nameof(StoreItem.Blurbs), nameof(StoreItem.Themes), nameof(StoreItem.PreviewUrl), nameof(StoreItem.PreviewAudio),
        nameof(StoreItem.Authors), nameof(StoreItem.Paperbacks), nameof(StoreItem.AuthorTranslations), nameof(StoreItem.AuthorNames), nameof(StoreItem.TagList), nameof(StoreItem.Badges), nameof(StoreItem.IsReadable),
        nameof(StoreItem.ThemeList), nameof(StoreItem.InsideUrls), nameof(StoreItem.HasQuick), nameof(StoreItem.HasHighRes)];

    private static StoreItem Rich(int number)
    {
        string id = $"made-up-{number:000}";
        var titles = UiLanguage.Supported.ToDictionary(code => code, code => $"Made-up title {number} {code}");
        return new StoreItem(
            id, $"Made-up book {number}", number % 4 == 0 ? "fa" : "en", SchemaVersion: 1, Version: 1 + number % 5, PageCount: 12, Minutes: 4,
            CoverUrl: number % 7 == 0 ? null : $"https://example.test/covers/{id}.jpg", DownloadUrl: $"https://example.test/{id}.dino", Credits: "made-up credits", AgeMin: 1, AgeMax: 5, Author: "Made-up author",
            Titles: number % 9 == 0 ? null : titles, Audio: new Dictionary<string, AudioPackInfo> { ["en"] = new(1, 100, "https://example.test/a.zip") }, Tags: [StoreTag.New], Bytes: 1000,
            Sale: number % 3 == 0 ? BookSale.Paid : BookSale.Free, ProductId: number % 3 == 0 ? $"book.{id}" : null, UnlockedBy: number % 3 == 0 ? [$"book.{id}", "plan.year"] : null,
            HdDownloadUrl: "https://example.test/hd.dino", HdBytes: 5000, AddedAt: number % 11 == 0 ? null : new DateTimeOffset(2026, 1, 1 + number % 5, 10, 0, 0, TimeSpan.Zero).AddMinutes(number % 3),
            Blurbs: new Dictionary<string, string> { ["en"] = new string('x', 400) }, PreviewUrl: number % 2 == 0 ? "https://example.test/preview.dino" : null,
            PreviewAudio: new Dictionary<string, AudioPackInfo> { ["en"] = new(1, 50, "https://example.test/p.zip") });
    }

    private static List<StoreItem> Books(int count) => [.. Enumerable.Range(1, count).Select(Rich)];
    private static IReadOnlyList<StoreItem> RoundTrip(IReadOnlyList<StoreItem> items)
    {
        ShelfIndexRead read = ShelfListIndex.Read(ShelfListIndex.Write(items, Stamp), Stamp);
        Assert.Equal(ShelfIndexOutcome.Used, read.Outcome);
        return read.Items!;
    }

    private static List<ShelfCover> Shelf(IReadOnlyList<StoreItem> listed, bool plan) =>
        [.. ShelfBooks.Build([new ShelfCopy("own-1", "made-up-002", false)], listed, item => ShelfBooks.OpensInFull(true, item, new HashSet<string> { "book.made-up-006" }, plan), new HashSet<string> { "made-up-005" })];

    [Fact]
    public void Every_property_of_an_item_is_decided_one_way_or_the_other()
    {
        string[] all = [.. typeof(StoreItem).GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(property => property.Name)];

        Assert.Empty(all.Except(ReadByShelf).Except(NotReadByShelf));
        Assert.Empty(ReadByShelf.Concat(NotReadByShelf).Except(all));
        Assert.Empty(ReadByShelf.Intersect(NotReadByShelf));
    }

    [Fact]
    public void Every_property_the_shelf_reads_comes_back_from_the_index()
    {
        List<StoreItem> books = Books(200);
        IReadOnlyList<StoreItem> back = RoundTrip(books);

        Assert.Equal(books.Count, back.Count);
        foreach (string name in ReadByShelf)
        {
            PropertyInfo property = typeof(StoreItem).GetProperty(name)!;
            for (int i = 0; i < books.Count; i++)
            {
                Assert.True(SameValue(property.GetValue(books[i]), property.GetValue(back[i])), $"{name} of book {i} differs");
            }
        }
    }

    private static bool SameValue(object? first, object? second) => (first, second) switch
    {
        (null, null) => true,
        (IReadOnlyDictionary<string, string> a, IReadOnlyDictionary<string, string> b) => a.Count == b.Count && a.All(pair => b.TryGetValue(pair.Key, out string? value) && value == pair.Value),
        (IReadOnlyList<string> a, IReadOnlyList<string> b) => a.SequenceEqual(b),
        (null, IReadOnlyList<string> b) => b.Count == 0,
        (IReadOnlyList<string> a, null) => a.Count == 0,
        (DateTimeOffset a, DateTimeOffset b) => a.UtcTicks == b.UtcTicks,
        _ => Equals(first, second),
    };

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_shelf_built_from_the_index_equals_the_one_built_from_the_full_list_for_200_books(bool plan)
    {
        List<StoreItem> books = Books(200);
        IReadOnlyList<StoreItem> back = RoundTrip(books);

        List<ShelfCover> full = Shelf(books, plan);
        List<ShelfCover> fromIndex = Shelf(back, plan);

        Assert.Equal(full.Count, fromIndex.Count);
        for (int i = 0; i < full.Count; i++)
        {
            Assert.Equal(full[i].StoryId, fromIndex[i].StoryId);
            Assert.Equal(full[i].Tap, fromIndex[i].Tap);
            Assert.Equal(full[i].IsNew, fromIndex[i].IsNew);
            Assert.Equal(full[i].ShowsLock, fromIndex[i].ShowsLock);
            Assert.Equal(full[i].TapResult, fromIndex[i].TapResult);
            AssertSameShownBook(full[i].Listed, fromIndex[i].Listed);
        }

        Assert.Contains(full, cover => cover.Tap == ShelfTap.Download);
        if (!plan)
        {
            Assert.Contains(full, cover => cover.Tap == ShelfTap.Preview && cover.CanPreview);
            Assert.Contains(full, cover => cover.TapResult == ShelfTapResult.PreviewUnavailable);
        }
    }

    private static void AssertSameShownBook(StoreItem? full, StoreItem? indexed)
    {
        Assert.Equal(full is null, indexed is null);
        if (full is null)
        {
            return;
        }

        Assert.Equal(full.Id, indexed!.Id);
        Assert.Equal(full.Version, indexed.Version);
        Assert.Equal(full.CoverUrl is null, indexed.CoverUrl is null);
        Assert.Equal(full.CoverUrl, indexed.CoverUrl);
        Assert.Equal(full.Title, indexed.Title);
        Assert.Equal(full.Language, indexed.Language);
        foreach (string language in UiLanguage.Supported)
        {
            Assert.Equal(full.TitleIn(language), indexed.TitleIn(language));
        }

        Assert.Equal(full.HasPreview, indexed.HasPreview);
        Assert.True(ShelfListIndex.IsEntry(indexed));
        Assert.False(ShelfListIndex.IsEntry(full));
    }

    [Fact]
    public void An_index_entry_carries_no_address_to_download_or_preview()
    {
        IReadOnlyList<StoreItem> back = RoundTrip(Books(10));

        Assert.All(back, item =>
        {
            Assert.Equal(string.Empty, item.DownloadUrl);
            Assert.Null(item.HdDownloadUrl);
            Assert.Null(item.QuickDownloadUrl);
            Assert.Null(item.Audio);
            Assert.Null(item.PreviewAudio);
            Assert.Null(item.Blurbs);
            Assert.Null(item.Credits);
        });
        Assert.DoesNotContain("example.test/preview", ShelfListIndex.Write(Books(10), Stamp));
    }

    [Fact]
    public void The_index_for_200_books_is_far_smaller_than_the_list()
    {
        // Measured 2026-12-31 with these 200 made-up books (14 title languages each): 149,247 characters. The real list weighs about 14,100 bytes a book (KnownListing.MaxListBytes), so 200 books are about 2.8 MB.
        int index = ShelfListIndex.Write(Books(200), Stamp).Length;
        const int RealListBytes = 200 * 14_100;

        Assert.True(index * 10 < RealListBytes, $"index of 200 books is {index} chars, the real list about {RealListBytes}");
        Assert.True(index < ShelfListIndex.MaxIndexBytes / 8, $"index of 200 books is {index} chars");
    }

    [Fact]
    public void A_list_file_that_changed_makes_the_index_stale()
    {
        string text = ShelfListIndex.Write(Books(5), Stamp);

        Assert.Equal(ShelfIndexOutcome.Stale, ShelfListIndex.Read(text, Stamp with { Length = Stamp.Length + 1 }).Outcome);
        Assert.Equal(ShelfIndexOutcome.Stale, ShelfListIndex.Read(text, Stamp with { WriteTicks = Stamp.WriteTicks + 1 }).Outcome);
        Assert.Null(ShelfListIndex.Read(text, Stamp with { Length = 0 }).Items);
    }

    [Theory]
    [InlineData(null, ShelfIndexOutcome.Missing)]
    [InlineData("", ShelfIndexOutcome.Missing)]
    [InlineData("   ", ShelfIndexOutcome.Missing)]
    [InlineData("{not json", ShelfIndexOutcome.Damaged)]
    [InlineData("[1,2]", ShelfIndexOutcome.Damaged)]
    [InlineData("{}", ShelfIndexOutcome.Damaged)]
    [InlineData("{\"Format\":0,\"Length\":2800000,\"WriteTicks\":639000000000000000,\"Books\":[]}", ShelfIndexOutcome.OldFormat)]
    [InlineData("{\"Format\":2,\"Length\":2800000,\"WriteTicks\":639000000000000000,\"Books\":[]}", ShelfIndexOutcome.OldFormat)]
    public void A_missing_damaged_or_old_index_is_no_index(string? text, ShelfIndexOutcome expected)
    {
        ShelfIndexRead read = ShelfListIndex.Read(text, Stamp);

        Assert.Null(read.Items);
        Assert.Equal(expected, read.Outcome);
    }

    [Theory]
    [InlineData("{\"Id\":\"\",\"Title\":\"x\",\"Language\":\"en\"}")]
    [InlineData("{\"Id\":\"a\",\"Language\":\"en\"}")]
    [InlineData("null")]
    public void A_half_entry_or_a_null_entry_is_no_index_and_never_throws(string entry)
    {
        string text = $"{{\"Format\":{ShelfListIndex.FormatNumber},\"Reader\":{ShelfListIndex.ReaderSchema},\"Length\":{Stamp.Length},\"WriteTicks\":{Stamp.WriteTicks},\"Books\":[{entry}]}}";

        ShelfIndexRead read = ShelfListIndex.Read(text, Stamp);

        Assert.Null(read.Items);
        Assert.Equal(ShelfIndexOutcome.Damaged, read.Outcome);
    }

    [Fact]
    public void An_index_made_by_an_app_with_another_reader_schema_is_no_index()
    {
        string text = ShelfListIndex.Write(Books(3), Stamp).Replace($"\"Reader\":{ShelfListIndex.ReaderSchema}", $"\"Reader\":{ShelfListIndex.ReaderSchema + 1}", StringComparison.Ordinal);

        Assert.Contains($"\"Reader\":{ShelfListIndex.ReaderSchema + 1}", text);
        Assert.Equal(ShelfIndexOutcome.OldFormat, ShelfListIndex.Read(text, Stamp).Outcome);
        Assert.Equal(ShelfIndexOutcome.Used, ShelfListIndex.Read(ShelfListIndex.Write(Books(3), Stamp), Stamp).Outcome);
    }

    [Fact]
    public void An_index_over_the_size_limit_is_no_index()
    {
        string big = new('x', (int)ShelfListIndex.MaxIndexBytes + 1);

        Assert.Equal(ShelfIndexOutcome.TooBig, ShelfListIndex.Read(big, Stamp).Outcome);
    }

    [Fact]
    public void The_index_keeps_the_lists_order_and_a_book_with_nothing_to_show_but_its_title()
    {
        List<StoreItem> books = Books(30);
        IReadOnlyList<StoreItem> back = RoundTrip(books);

        Assert.Equal(books.Select(book => book.Id), back.Select(book => book.Id));
        StoreItem plain = new("made-up-plain", "Plain", "en", 1, 1, null, null, null, "https://example.test/p.dino");
        StoreItem only = Assert.Single(RoundTrip([plain]));
        Assert.Equal(BookSale.Free, only.Sale);
        Assert.Empty(only.Products);
        Assert.Null(only.AddedAt);
        Assert.False(only.HasPreview);
    }
}
