using System.Text.RegularExpressions;

namespace DinoReader.Tests;

// Slice 648 E6: the free preview never reaches the shelf. The preview's code is in the MAUI app, which these tests do not load, so the rules are read from its sources (the way the other source guards of this project do):
// its own library and pack store, no catalogue mark, no usage counter, no shelf service; the reading screen is the demo read's route; every place the Dino Plus page opens from names one of the Worker's words.
public class PreviewShelfGuardTests
{
    private static string App(params string[] parts) => File.ReadAllText(Path.Combine([RepoRoot(), "src", "Dino", "DinoReader.App", .. parts]));

    [Fact]
    public void ThePreviewStore_HasItsOwnLibraryAndPackStore_AndTouchesNothingOfTheShelf()
    {
        string source = App("Store", "PreviewStore.cs");

        Assert.Contains("new FileStoryLibrary(Path.Combine(_root, StoriesFolder))", source);
        Assert.Contains("new AudioPackStore(Path.Combine(_root, PacksFolder), Path.Combine(_root, PartsFolder)", source);
        foreach (string shelf in new[] { "RecordStoreInstallAsync", "StarterStories", "UsageCounter", "AppDataDirectory", "ShelfAudioPacks", "StoreClient.Packs", "IStoryLibrary>", "GetRequiredService", ".Outcome +=" })
        {
            Assert.DoesNotContain(shelf, source);
        }
    }

    [Fact]
    public void ThePreviewStore_LivesInTheCacheFolder_AndIsRegisteredOnItsOwn()
    {
        string registration = App("Registration", "PreviewRegistration.cs");

        Assert.Contains("new PreviewStore(FileSystem.CacheDirectory", registration);
        Assert.DoesNotContain("AppDataDirectory", registration);
        Assert.Contains(".AddPreview()", App("MauiProgram.cs"));
    }

    [Fact]
    public void TheReadingScreenOfAPreview_IsTheDemoReadsRoute_WithItsOwnLibraryAndVoices()
    {
        string reading = App("Reading", "ReadingPage.Preview.cs");
        string store = App("Store", "StorePage.Preview.cs");

        Assert.Contains("MarkDemoRead();", reading); // no book opened, finished or left, no listening, no missing-sound repair
        Assert.Contains("new ReadingSession(_previewStore.Voicing, _services.GetRequiredService<IRecordingPlayer>(), _previewStore.Library)", store); // no usage counter and no fallback sink: a read of it counts nothing
        Assert.Contains("new ReadingPage(session, _previewStore.Library, new PreviewServices(_services, _previewStore.Voicing), _usage)", store);
        Assert.DoesNotContain("_client.Packs", store);
        Assert.DoesNotContain("RecordStoreInstallAsync", store);
    }

    [Fact]
    public void TheReadingCounts_AndTheShelfPartsOfTheScreen_AreSkippedForAPreview()
    {
        Assert.Contains("_preview is not null", App("Reading", "ReadingCounts.cs")); // no read, voice or listening-time count
        Assert.Contains("_preview is null", App("Reading", "ReadAloudService.cs")); // no lock-screen card
        Assert.Contains("_preview is not null", App("Reading", "SoundPackStatus.cs")); // no shelf pack status or repair
        Assert.Contains("_preview is { } preview", App("Reading", "StoryLanguageChoice.cs")); // no story-language switch
    }

    [Fact]
    public void EveryPlaceTheDinoPlusPageOpensFrom_NamesOneOfTheWorkersWords()
    {
        string all = string.Join('\n', Directory.GetFiles(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App"), "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText));
        MatchCollection calls = Regex.Matches(all, @"\bOpenPlusPage\((?<arg>[^)]*)\)");

        Assert.NotEmpty(calls);
        foreach (Match call in calls.Where(c => c.Groups["arg"].Value.Length > 0 && !c.Groups["arg"].Value.StartsWith("string ", StringComparison.Ordinal)))
        {
            Assert.Matches(@"StoreUsage\.From(BookPage|PreviewEnd|MemberBadge|StoreHome|PlansLink)$", call.Groups["arg"].Value);
        }
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ReadTheStupidText.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new DirectoryNotFoundException("Repo root (ReadTheStupidText.slnx) not found.");
    }
}
