using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 360, "Expectation rule after review": which listing is the known one, and reading the saved copy back.
public sealed class KnownListingTests
{
    private static StoreItem Item(string id) => new(id, "T", "en", 1, 1, 5, 3, null, "https://x/" + id);

    [Fact]
    public void When_this_launch_read_a_live_listing_that_leaves_the_book_out_the_saved_entry_is_not_used()
    {
        Assert.Null(KnownListing.Pick(liveListingRead: true, live: null, saved: Item("pigs")));
    }

    [Fact]
    public void When_no_live_listing_was_read_the_saved_entry_is_used()
    {
        StoreItem saved = Item("pigs");
        Assert.Same(saved, KnownListing.Pick(liveListingRead: false, live: null, saved: saved));
    }

    [Fact]
    public void A_live_entry_always_wins()
    {
        StoreItem live = Item("pigs");
        Assert.Same(live, KnownListing.Pick(true, live, Item("pigs")));
        Assert.Same(live, KnownListing.Pick(false, live, Item("pigs")));
    }

    [Fact]
    public void A_saved_listing_that_parses_gives_its_readable_entries_by_id()
    {
        string json = """{"stories":[{"id":"0123456789abcdef0123456789abcdef","title":"Pigs","language":"en","schemaVersion":1,"version":1,"downloadUrl":"https://x/pigs"}]}""";
        IReadOnlyDictionary<string, StoreItem>? saved = KnownListing.ParseSaved(json);
        Assert.NotNull(saved);
        Assert.True(saved!.ContainsKey("0123456789ABCDEF0123456789ABCDEF"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{\"stories\":[{\"id\":\"pi")]
    [InlineData("[1,2,3]")]
    [InlineData("not json")]
    public void A_saved_file_that_does_not_parse_is_no_saved_listing(string? json)
    {
        Assert.Null(KnownListing.ParseSaved(json));
    }

    [Theory]
    [InlineData("""{"stories":[]}""", false)]
    [InlineData("""{"stories":[{"id":"bad"}]}""", false)]
    [InlineData("not json", false)]
    [InlineData("""{"stories":[{"id":"0123456789abcdef0123456789abcdef","title":"Pigs","language":"en","schemaVersion":1,"version":1,"downloadUrl":"https://x/pigs"}]}""", true)]
    public void Only_a_listing_with_at_least_one_readable_book_may_replace_the_saved_one(string json, bool savable)
    {
        Assert.Equal(savable, KnownListing.IsSavable(json));
    }

    [Fact]
    public void A_saved_file_over_the_size_cap_is_no_saved_listing()
    {
        string huge = "{\"stories\":[]," + new string(' ', (int)KnownListing.MaxListBytes) + "}";
        Assert.Null(KnownListing.ParseSaved(huge));
    }

    // Slice 775 C1a: made-up titles and texts, with non-Latin text, at about the real weight of a store entry (14,100 bytes a book).
    private static string ListingOf(int books)
    {
        string padding = string.Concat(Enumerable.Repeat("Tiny tale \u0645\u0627\u0645\u0627\u0646 \u65e5\u672c\u8a9e \u0e44\u0e17\u0e22 ", 600));
        var entries = new List<string>();
        for (int i = 0; i < books; i++)
        {
            entries.Add($$"""{"id":"{{i:x32}}","title":"Made-up book {{i}} \u0633\u0644\u0627\u0645","language":"en","schemaVersion":1,"version":1,"pageCount":10,"minutes":5,"downloadUrl":"https://x/{{i}}","notes":"{{padding}}"}""");
        }

        return "{\"stories\":[" + string.Join(",", entries) + "]}";
    }

    [Fact]
    public void A_listing_of_200_books_at_the_real_size_reads_back_whole_and_is_savable()
    {
        string json = ListingOf(200);
        Assert.True(json.Length > 2_800_000);
        Assert.True(json.Length < KnownListing.MaxListBytes);
        Assert.Equal(200, KnownListing.ParseSaved(json)!.Count);
        Assert.True(KnownListing.IsSavable(json));
    }

    [Theory]
    [InlineData(1, 1000, true)]
    [InlineData(200, 8 * 1024 * 1024, true)]
    [InlineData(0, 1000, false)]
    [InlineData(1, 8 * 1024 * 1024 + 1, false)]
    public void A_list_already_parsed_is_savable_with_one_readable_book_and_a_text_within_the_cap(int books, int length, bool savable)
    {
        Assert.Equal(savable, KnownListing.IsSavable(books, length));
    }

    [Fact]
    public void A_listing_over_the_one_cap_is_still_no_saved_listing_and_not_savable()
    {
        string json = ListingOf(1) + new string(' ', (int)KnownListing.MaxListBytes);
        Assert.Null(KnownListing.ParseSaved(json));
        Assert.False(KnownListing.IsSavable(json));
    }
}
