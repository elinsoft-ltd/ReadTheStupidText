using System.Text.RegularExpressions;
using DinoReader.Core;
using Sirous.Reading.Application.Reading;

namespace DinoReader.Tests;

// Slice 717 B1-B3: the listing's per-language maps count only languages this app knows, and take up to 50.
public class StoreCatalogLanguageLimitTests
{
    private const string Id = "0123456789abcdef0123456789abcdef";

    private static string Pack(string language) =>
        "\"" + language + "\":{\"version\":2,\"bytes\":10,\"url\":\"/api/stories/x/audio/" + language + "?v=2\"" + CurrentReader.Fields + "}";

    private static string Listing(IEnumerable<string> languages) =>
        "{\"stories\":[{\"id\":\"" + Id + "\",\"title\":\"Bear\",\"language\":\"en\",\"schemaVersion\":1,\"version\":1,\"downloadUrl\":\"/d\",\"audio\":{" + string.Join(",", languages.Select(Pack)) + "}}]}";

    private static IEnumerable<string> Unknown(int count) => Enumerable.Range(0, count).Select(i => $"x{(char)('a' + i / 26)}{(char)('a' + i % 26)}");

    [Fact]
    public void Forty_five_languages_most_of_them_unknown_still_give_the_chinese_pack()
    {
        string[] known = ["ar", "da", "de", "en", "es", "fa", "fi", "fr", "hi", "it", "ja", "ko", "nb", "nl", "pl", "pt", "ro", "ru", "sv", "tr", "uk"];
        string json = Listing([.. known, .. Unknown(24), "zh"]);

        StoreItem item = Assert.Single(StoreCatalog.Parse(json, out int skipped, out int cut));

        Assert.NotNull(item.AudioIn("zh"));
        Assert.Equal(known.Length + 1, item.Audio!.Count);
        Assert.Equal(0, skipped);
        Assert.Equal(0, cut);
    }

    [Fact]
    public void Fifty_entries_are_read_in_full_when_every_known_language_fits()
    {
        List<string> known = Enum.GetValues<AppLanguage>().Select(AppLanguages.Code).ToList();
        string json = Listing([.. Unknown(StoreCatalog.MaxAudioLanguages - known.Count), .. known]);

        StoreItem item = Assert.Single(StoreCatalog.Parse(json));

        Assert.Equal(Enum.GetValues<AppLanguage>().Length, item.Audio!.Count);
    }

    // Slice 750 T1: the cut branches (StoreCatalog.AudioOf and TextMapOf) test the number of KEPT languages, and a kept language is filed under its canonical code, so at most AppLanguage's count can be kept. With a limit of 50 and 22 languages
    // a cut is not reachable by any input; these tests pin that, so a change that lowers a limit below the language count shows here (and in The_limits_are_fifty) before it silently drops a pack.
    private static IEnumerable<string> Regional(int count) => Enumerable.Range(0, count).Select(i => $"en-x{i:00}");

    [Fact]
    public void Regional_spellings_of_one_language_are_one_pack_and_cut_nothing()
    {
        StoreItem item = Assert.Single(StoreCatalog.Parse(Listing(Regional(StoreCatalog.MaxAudioLanguages + 3)), out int skipped, out int cut));

        Assert.Equal(0, cut);
        Assert.Equal(0, skipped);
        Assert.Single(item.Audio!);
    }

    [Fact]
    public void Regional_spellings_of_one_title_language_cut_nothing()
    {
        string titles = string.Join(",", Regional(StoreCatalog.MaxTitleLanguages + 2).Select(code => "\"" + code + "\":\"Bear\""));
        string json = "{\"stories\":[{\"id\":\"" + Id + "\",\"title\":\"Bear\",\"language\":\"en\",\"schemaVersion\":1,\"version\":1,\"downloadUrl\":\"/d\",\"titles\":{" + titles + "}}]}";

        Assert.Single(StoreCatalog.Parse(json, out _, out int cut));

        Assert.Equal(0, cut);
    }

    [Fact]
    public void The_limits_hold_every_app_language_so_a_cut_cannot_happen_for_a_known_language()
    {
        int languages = Enum.GetValues<AppLanguage>().Length;

        Assert.True(StoreCatalog.MaxAudioLanguages >= languages);
        Assert.True(StoreCatalog.MaxTitleLanguages >= languages);
    }

    [Fact]
    public void The_limits_are_fifty()
    {
        Assert.Equal(50, StoreCatalog.MaxTitleLanguages);
        Assert.Equal(50, StoreCatalog.MaxAudioLanguages);
    }

    [Fact]
    public void Every_limit_in_the_app_and_the_worker_holds_every_app_language()
    {
        int languages = Enum.GetValues<AppLanguage>().Length;
        Assert.True(StoreCatalog.MaxTitleLanguages >= languages);
        Assert.True(StoreCatalog.MaxAudioLanguages >= languages);

        string source = File.ReadAllText(Path.Combine(RepoRoot(), "worker", "stories.ts"));
        MatchCollection limits = Regex.Matches(source, @"^(?:export )?const (MAX_\w*LANGUAGES\w*) = (\d+)", RegexOptions.Multiline);
        Assert.NotEmpty(limits);
        foreach (Match limit in limits)
        {
            Assert.True(int.Parse(limit.Groups[2].Value) >= languages, $"{limit.Groups[1].Value} is {limit.Groups[2].Value}, but the app has {languages} languages");
        }
    }

    // Slice 717 B4: a phone whose saved listing had no zh pack and whose next live listing has one fetches it with no help (the rules the launch and the book opening use).
    [Fact]
    public void A_pack_the_old_listing_did_not_name_is_expected_missing_and_due_once_the_new_listing_names_it()
    {
        StoreItem before = Assert.Single(StoreCatalog.Parse(Listing(["fa"])));
        StoreItem after = Assert.Single(StoreCatalog.Parse(Listing(["fa", "zh"])));

        Assert.Equal(PackExpectationKind.NotExpected, PackExpectation.For(before, true, true, "zh", "en", "en"));
        Assert.Equal(PackExpectationKind.Expected, PackExpectation.For(after, true, true, "zh", "en", "en"));
        Assert.True(ShelfPackMissing.IsMissing(null, after.AudioIn("zh")!.Version));
        Assert.True(PackRepairDue.IsDue(null, DateTimeOffset.UtcNow, after.AudioIn("zh")!.Version));
    }

    private static string RepoRoot()
    {
        string? dir = AppContext.BaseDirectory;
        while (dir is not null && !File.Exists(Path.Combine(dir, "worker", "stories.ts")))
        {
            dir = Path.GetDirectoryName(dir);
        }

        return dir ?? throw new InvalidOperationException("worker/stories.ts not found above the test folder");
    }
}
