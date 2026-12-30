using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 553: the store listing contract. The fixtures in <c>tests/contracts/store</c> are read by the Worker test (<c>worker/stories-contract.test.mjs</c>), by the builder test and by the app test below.</summary>
public sealed class StoreContractTests
{
    private const string FreeId = "7d0e5a4e000040008000000000000a01";
    private const string PaidId = "7d0e5a4e000040008000000000000a02";

    // meta.json keys the publish script (.github/scripts/publish-store-books.mjs, applyAccessToBuiltMetas) adds after the builder wrote the file.
    private static readonly string[] AddedByPublishScript = ["access", "productId", "addedAt"];

    // Listing keys the app does not read on purpose; a new Worker field is a decision: read it in StoreCatalog or add it here.
    private static readonly string[] ListingKeysNotRead = ["added", "printProductId"];

    // Audio pack keys the app reads (StoreCatalog.PackOf) and the ones it leaves to the listening page.
    private static readonly string[] PackKeysRead = ["version", "bytes", "url", ReaderSchema.VersionField, ReaderSchema.CompatibilityField];
    private static readonly string[] PackKeysNotRead = ["listenUrl", "listenSeconds"];

    private static JsonDocument Fixture(string name) =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "contracts", "store", name)));

    private static StoreItem Item(string id)
    {
        using JsonDocument listing = Fixture("listing.json");
        IReadOnlyList<StoreItem> items = StoreCatalog.Parse(listing.RootElement.GetRawText(), out int skipped);
        Assert.Equal(0, skipped);
        return items.Single(i => i.Id == id);
    }

    [Fact]
    public void TheAppReadsEveryFieldOfTheFixtureListing_OrNamesItNotReadOnPurpose()
    {
        Type dto = typeof(StoreCatalog).GetNestedType("ItemDto", BindingFlags.NonPublic)!;
        string[] read = [.. dto.GetProperties().Select(p => p.Name)];
        using JsonDocument listing = Fixture("listing.json");
        foreach (JsonElement story in listing.RootElement.GetProperty("stories").EnumerateArray())
        {
            foreach (string key in story.EnumerateObject().Select(p => p.Name))
            {
                Assert.True(read.Contains(key, StringComparer.OrdinalIgnoreCase) || ListingKeysNotRead.Contains(key), $"listing key '{key}' is neither read by StoreCatalog nor on the not-read list");
            }
        }

        Assert.All(ListingKeysNotRead, key => Assert.DoesNotContain(read, name => name.Equals(key, StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public void TheAppReadsEveryAudioPackKeyOfTheFixtureListing_OrNamesItNotReadOnPurpose()
    {
        using JsonDocument listing = Fixture("listing.json");
        foreach (JsonElement story in listing.RootElement.GetProperty("stories").EnumerateArray().Where(s => s.GetProperty("audio").ValueKind == JsonValueKind.Object))
        {
            foreach (JsonProperty pack in story.GetProperty("audio").EnumerateObject())
            {
                Assert.All(pack.Value.EnumerateObject().Select(p => p.Name), key => Assert.True(PackKeysRead.Contains(key) || PackKeysNotRead.Contains(key), $"audio key '{key}' is neither read nor on the not-read list"));
            }
        }
    }

    [Fact]
    public void ThePaidBook_GivesEveryFieldItsFixtureValue()
    {
        StoreItem item = Item(PaidId);

        Assert.Equal("Goldilocks", item.Title);
        Assert.Equal(DateTimeOffset.Parse("2026-11-20T09:15:00Z"), item.AddedAt);
        Assert.Null(Item("7d0e5a4e000040008000000000000a01").AddedAt);
        Assert.Equal("en", item.Language);
        Assert.Equal(1, item.SchemaVersion);
        Assert.Equal(3, item.Version);
        Assert.Equal(14, item.PageCount);
        Assert.Equal(5, item.Minutes);
        Assert.Equal("Retold for Dino Reader.", item.Credits);
        Assert.Equal((1, 8), (item.AgeMin, item.AgeMax));
        Assert.Equal(("standard", "uk.sirous.dinoreader.book.goldilocks"), (item.PriceGroup, item.PriceProductId));
        Assert.Equal("Traditional and Ashkan Sirous", item.Author);
        Assert.Equal(["Traditional", "Ashkan Sirous"], item.AuthorNames); // owner 2026-12-26: two authors listed one by one
        Assert.Equal("Goldlöckchen", item.Titles!["de"]);
        Assert.Equal("Neu erzählt für Dino.", item.CreditsByLanguage!["de"]);
        Assert.Equal([StoreTag.New], item.TagList);
        Assert.Equal(4_000_000, item.Bytes);
        Assert.Equal(BookSale.Paid, item.Sale);
        Assert.Equal("uk.sirous.dinoreader.book.goldilocks", item.ProductId);
        Assert.Equal(["uk.sirous.dinoreader.book.goldilocks", "uk.sirous.dinoreader.sub", "uk.sirous.dinoreader.sub.monthly", "uk.sirous.dinoreader.sub.yearly"], item.Products);
        Assert.Equal($"/api/stories/{PaidId}/cover?v=3", item.CoverUrl);
        Assert.Equal($"/api/stories/{PaidId}/download?v=3", item.DownloadUrl);
        Assert.Equal($"/api/stories/{PaidId}/download?v=3&size=hd", item.HdDownloadUrl);
        Assert.Equal(12_000_000, item.HdBytes);
        Assert.Equal($"/api/stories/{PaidId}/download?v=3&size=quick", item.QuickDownloadUrl);
        Assert.Equal(1_500_000, item.QuickBytes);
        Assert.Equal(new AudioPackInfo(2, 2_500_000, $"/api/stories/{PaidId}/audio/fa?v=2"), item.ListedAudioIn("fa")); // the fixture's packs say no reader (version 1), so AudioIn offers them to a version 1 app only
        Assert.Equal(new AudioPackInfo(1, 2_100_000, $"/api/stories/{PaidId}/audio/de?v=1"), item.ListedAudioIn("de"));
    }

    [Fact]
    public void TheFreeBook_GivesEveryFieldItsFixtureValue_AndNoOptionalPack()
    {
        StoreItem item = Item(FreeId);

        Assert.Equal("The Lion and the Mouse", item.Title);
        Assert.Equal(2, item.Version);
        Assert.Equal(12, item.PageCount);
        Assert.Equal(4, item.Minutes);
        Assert.Equal((2, 6), (item.AgeMin, item.AgeMax));
        Assert.Equal("Aesop", item.Author);
        Assert.Equal(["Aesop"], item.AuthorNames); // no `authors` in the listing: the one author text
        Assert.Equal("شیر و موش", item.TitleIn("fa"));
        Assert.Equal([StoreTag.New], item.TagList); // Slice 643: one of the newest books in the fixture
        Assert.Equal(3_000_000, item.Bytes);
        Assert.Equal(BookSale.Free, item.Sale);
        Assert.Equal("uk.sirous.dinoreader.book.lion-and-mouse", item.ProductId);
        Assert.Empty(item.Products);
        Assert.Null(item.Audio);
        Assert.False(item.HasHighRes);
        Assert.False(item.HasQuick);
    }

    // Slice 643: the wire name of Kids' favourite is written once, as KIDS_FAVOURITE in worker/store-tags.ts (the Worker's contract test imports it); the app reads it as its own enum name.
    [Fact]
    public void TheAppReadsTheWorkersKidsFavouriteName()
    {
        string source = File.ReadAllText(Path.Combine(Books.RepoRoot(), "worker", "store-tags.ts"));
        Match name = Regex.Match(source, "export const KIDS_FAVOURITE = \"([^\"]+)\";");

        Assert.True(name.Success, "worker/store-tags.ts no longer declares KIDS_FAVOURITE");
        Assert.Equal(StoreTag.KidsFavourite, StoreTags.Parse(name.Groups[1].Value));
    }

    [Fact]
    public void TheMetaTheBuilderWrites_HasExactlyTheFixtureKeys_ExceptWhatThePublishScriptAdds()
    {
        // Finding 2: a made-up book, so the test never depends on which real store books exist or have audio (the audio object is checked below from a made-up audio-cast.json).
        var spec = new StoreStorySpec("7d0e5a4e000040008000000000000b01", "Contract Sample", "", "Once upon a time there was a small dino.\n\nThe end.", 0, "Sample", 2, 6, "Sample Author", [], 1, "2026-01-01",
            new Dictionary<string, string> { ["fa"] = "x" }, new Dictionary<string, string> { ["fa"] = "y" }, "0123",
            Blurbs: new Dictionary<string, string> { ["en"] = "A small dino." }, Themes: ["fairy-tales"], Authors: ["Sample Author"]);
        Story story = StarterBuilder.Build(spec.Id, spec.Title, spec.Text, spec.ColourIndex);

        using JsonDocument built = JsonDocument.Parse(StoreBuilder.MetaJson(spec, story, 1000, 2000, 500));
        using JsonDocument fixture = Fixture("meta.json");
        JsonElement fullFixture = fixture.RootElement.GetProperty(PaidId);

        string[] fixtureKeys = [.. fullFixture.EnumerateObject().Select(p => p.Name).Where(k => !AddedByPublishScript.Contains(k) && k != AudioKey).Order(StringComparer.Ordinal)];
        string[] builtKeys = [.. built.RootElement.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal)];
        Assert.Equal(fixtureKeys, builtKeys);
        Assert.Equal(PackKeysOf(fullFixture.GetProperty(AudioKey)), PackKeysOfMadeUpBook());
        Assert.All(fixture.RootElement.EnumerateObject().SelectMany(m => m.Value.EnumerateObject().Select(p => p.Name)), key => Assert.True(fixtureKeys.Contains(key) || AddedByPublishScript.Contains(key) || key == AudioKey, key));
    }

    private const string AudioKey = "audio";

    // Language to its sorted pack keys, as the fixture lists them.
    private static string[] PackKeysOf(JsonElement audio) =>
        [.. audio.EnumerateObject().Select(l => l.Name + ":" + string.Join(',', l.Value.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal))).Order(StringComparer.Ordinal)];

    private static string[] PackKeysOfMadeUpBook()
    {
        string dir = Directory.CreateTempSubdirectory("store-contract").FullName;
        try
        {
            File.WriteAllText(Path.Combine(dir, AudioPacks.CastFile), """{"audioPacks":{"fa":{"version":2,"hash":"h","bytes":2500000,"listenSeconds":240,"listenTake":2},"de":{"version":1,"hash":"h","bytes":2100000}}}""");
            using JsonDocument audio = JsonDocument.Parse(JsonSerializer.Serialize(AudioPacks.MetaOf(new BookFolder("made-up", dir, null!))));
            return PackKeysOf(audio.RootElement);
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }
}
