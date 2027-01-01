using DinoReader.Core;
using Sirous.Reading.Domain.Reading;

namespace DinoReader.Tests;

public class GateChallengeTests
{
    [Fact]
    public void Operands_StayWithinBounds_AndTheirLastDigitsCarry()
    {
        var rng = new Random(1);
        for (int i = 0; i < 500; i++)
        {
            var gate = new GateChallenge(rng);
            AssertCarrySum(gate);
            gate.Submit(-1);
            AssertCarrySum(gate);
        }
    }

    // Slice 807: every pair of 9 to 41 with a carry, a larger number of at least 12 and an answer of at most 50, in both orders, and nothing else.
    [Fact]
    public void EveryQuestion_ComesUp_AndItsSumIsTheAnswer()
    {
        HashSet<(int Left, int Right)> seen = EveryQuestion();

        IEnumerable<int> numbers = Enumerable.Range(9, 33);
        var expected = numbers.SelectMany(left => numbers
            .Where(right => left % 10 + right % 10 >= 10 && Math.Max(left, right) >= 12 && left + right <= 50)
            .Select(right => (left, right)));
        Assert.Equal(expected.Order(), seen.Order());
        Assert.Equal(111, seen.Count(q => q.Left <= q.Right));
        Assert.Equal((21, 50), (seen.Min(q => q.Left + q.Right), seen.Max(q => q.Left + q.Right)));
    }

    [Theory]
    [InlineData(17, 26, true)]
    [InlineData(29, 18, true)]
    [InlineData(36, 9, true)]
    [InlineData(15, 27, true)]
    [InlineData(87, 88, false)]
    [InlineData(27, 48, false)]
    public void TheCanvasSums_AreAsked_AndTheHarderOnesAreNot(int left, int right, bool asked)
    {
        HashSet<(int Left, int Right)> seen = EveryQuestion();

        Assert.Equal(asked, seen.Contains((left, right)));
        Assert.Equal(asked, seen.Contains((right, left)));
    }

    // 60000 questions over 222 (111 pairs in both orders): every one comes up.
    private static HashSet<(int Left, int Right)> EveryQuestion()
    {
        var gate = new GateChallenge(new Random(5));
        var seen = new HashSet<(int Left, int Right)>();
        for (int i = 0; i < 60000; i++)
        {
            Assert.Equal(gate.Left + gate.Right, gate.Answer);
            seen.Add((gate.Left, gate.Right));
            gate.Submit(-1);
        }

        return seen;
    }

    private static void AssertCarrySum(GateChallenge gate)
    {
        Assert.InRange(gate.Left, 9, 41);
        Assert.InRange(gate.Right, 9, 41);
        Assert.InRange(gate.Answer, 21, 50);
        Assert.InRange(gate.Left % 10 + gate.Right % 10, 10, 18);
    }

    [Fact]
    public void SameSeed_GivesTheSameQuestion()
    {
        var a = new GateChallenge(new Random(7));
        var b = new GateChallenge(new Random(7));
        Assert.Equal((a.Left, a.Right), (b.Left, b.Right));
    }

    [Fact]
    public void CorrectAnswer_Passes_AndKeepsTheQuestion()
    {
        var gate = new GateChallenge(new Random(3));
        (int left, int right) = (gate.Left, gate.Right);
        Assert.Equal(GateOutcome.Passed, gate.Submit(left + right));
        Assert.Equal((left, right), (gate.Left, gate.Right));
    }

    // 60000 wrong answers over 111 pairs: a plain re-roll would repeat about 540 times. 26 + 17 is the same pair as 17 + 26.
    [Fact]
    public void WrongAnswer_NeverAsksTheSamePairAgain()
    {
        var gate = new GateChallenge(new Random(3));
        for (int i = 0; i < 60000; i++)
        {
            (int left, int right) = (gate.Left, gate.Right);
            Assert.Equal(GateOutcome.WrongRerolled, gate.Submit(gate.Answer + 1));
            Assert.NotEqual((left, right), (gate.Left, gate.Right));
            Assert.NotEqual((right, left), (gate.Left, gate.Right));
        }
    }
}

public class HoldTrackerTests
{
    private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);

    [Fact]
    public void NotHolding_HasNoProgress()
    {
        var hold = new HoldTracker(HoldTracker.GateHold);
        Assert.Equal(0, hold.Progress(Second));
        Assert.False(hold.IsComplete(Second * 10));
    }

    [Fact]
    public void Holding_ProgressRisesAndCompletesAtOneSecond()
    {
        var hold = new HoldTracker(HoldTracker.GateHold);
        hold.Start(Second);
        Assert.Equal(0.5, hold.Progress(Second + TimeSpan.FromSeconds(0.5)), 3);
        Assert.False(hold.IsComplete(Second + TimeSpan.FromSeconds(0.9)));
        Assert.True(hold.IsComplete(Second + TimeSpan.FromSeconds(1)));
    }

    [Fact]
    public void Releasing_ResetsTheHold()
    {
        var hold = new HoldTracker(HoldTracker.GateHold);
        hold.Start(TimeSpan.Zero);
        hold.Cancel();
        Assert.False(hold.IsComplete(Second * 5));
        Assert.Equal(0, hold.Progress(Second * 5));
    }
}

public class StoryJsonTests
{
    internal static Story Sample() => new(
        StoryIds.New(), "The Little Lighthouse", "en", new DateTimeOffset(2026, 10, 21, 9, 0, 0, TimeSpan.Zero),
        [new StoryPage("Once upon a time."), new StoryPage("The end.", "page-02.jpg")],
        [new CastMember("peter", "Peter", Gender.Male, "M1"), new CastMember("mum", "Mum", Gender.Female, "F2")],
        CoverStyle.Colour, 2, "F1");

    [Fact]
    public void RoundTrip_KeepsEverything()
    {
        Story story = Sample();
        Story back = StoryJson.Deserialize(StoryJson.Serialize(story));
        Assert.Equal(story.Id, back.Id);
        Assert.Equal(story.Title, back.Title);
        Assert.Equal(story.Created, back.Created);
        Assert.Equal(story.CoverStyle, back.CoverStyle);
        Assert.Equal(story.CoverColourIndex, back.CoverColourIndex);
        Assert.Equal(story.Pages, back.Pages);
        Assert.Equal(story.Cast, back.Cast);
    }

    [Fact]
    public void Serialized_CarriesTheSchemaVersion()
    {
        Assert.Contains($"\"Version\": {StoryJson.CurrentVersion}", StoryJson.Serialize(Sample()));
    }

    [Fact]
    public void UnknownFields_AreIgnored()
    {
        string json = StoryJson.Serialize(Sample()).Replace("\"Title\"", "\"FutureField\": {\"a\": [1, 2]}, \"Title\"");
        Assert.Equal("The Little Lighthouse", StoryJson.Deserialize(json).Title);
    }

    [Fact]
    public void MissingOptionalFields_GetDefaults()
    {
        Story story = StoryJson.Deserialize($"{{\"Version\":1,\"Id\":\"{StoryIds.New()}\",\"Title\":\"T\"}}");
        Assert.Empty(story.Pages);
        Assert.Empty(story.Cast);
        Assert.Equal("en", story.Language);
    }

    [Fact]
    public void NewerVersion_IsRefused()
    {
        Assert.Throws<StoryFormatException>(() =>
            StoryJson.Deserialize($"{{\"Version\":99,\"Id\":\"{StoryIds.New()}\",\"Title\":\"T\"}}"));
    }

    [Fact]
    public void Garbage_IsRefused()
    {
        Assert.Throws<StoryFormatException>(() => StoryJson.Deserialize("{not json"));
    }

    [Theory]
    [InlineData("\"Pages\":null")]
    [InlineData("\"Cast\":null")]
    [InlineData("\"Title\":null")]
    [InlineData("\"Pages\":[null]")]
    [InlineData("\"Pages\":[{\"Text\":null}]")]
    [InlineData("\"Cast\":[null]")]
    public void NullFields_AreAFormatErrorNotACrash(string field)
    {
        string json = $"{{\"Version\":1,\"Id\":\"{StoryIds.New()}\",{field}}}";

        Assert.Throws<StoryFormatException>(() => StoryJson.Deserialize(json));
    }
}

public sealed class FileStoryLibraryTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "dino-stories-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private static Story Make(string title, int day) => new(
        StoryIds.New(), title, "en", new DateTimeOffset(2026, 10, day, 0, 0, 0, TimeSpan.Zero),
        [new StoryPage("Text.")], [], CoverStyle.Colour, 0, "F1", SourceId: StoryIds.New()); // a store book: the library never lists an own one (Slice 278 A3)

    [Fact]
    public async Task Added_SurvivesANewLibraryInstance()
    {
        Story story = Make("Moon Soup", 1);
        await new FileStoryLibrary(_root).AddAsync(story);

        Story? back = await new FileStoryLibrary(_root).GetAsync(story.Id);

        Assert.Equal("Moon Soup", back?.Title);
    }

    [Fact]
    public async Task List_IsNewestFirst_AndSkipsUnreadableFolders()
    {
        var library = new FileStoryLibrary(_root);
        await library.AddAsync(Make("Old", 1));
        await library.AddAsync(Make("New", 2));
        string broken = library.FolderOf(StoryIds.New());
        Directory.CreateDirectory(broken);
        await File.WriteAllTextAsync(Path.Combine(broken, "story.json"), "{nope", TestContext.Current.CancellationToken);
        Directory.CreateDirectory(Path.Combine(_root, "not-an-id"));

        IReadOnlyList<Story> stories = await library.ListAsync();

        Assert.Equal(["New", "Old"], stories.Select(s => s.Title));
    }

    [Fact]
    public async Task Update_ReplacesTheStory_AndLeavesNoTempFile()
    {
        var library = new FileStoryLibrary(_root);
        Story story = Make("Before", 1);
        await library.AddAsync(story);

        await library.UpdateAsync(story with { Title = "After" });

        Assert.Equal("After", (await library.GetAsync(story.Id))!.Title);
        Assert.Empty(Directory.GetFiles(library.FolderOf(story.Id), "*.tmp"));
    }

    [Fact]
    public async Task Add_RejectsADuplicate_AndUpdateRejectsAnUnknownStory()
    {
        var library = new FileStoryLibrary(_root);
        Story story = Make("Once", 1);
        await library.AddAsync(story);

        await Assert.ThrowsAsync<ShelfRaceException>(() => library.AddAsync(story));
        await Assert.ThrowsAsync<ShelfRaceException>(() => library.UpdateAsync(Make("Never saved", 2)));
    }

    [Fact]
    public async Task Delete_RemovesTheWholeStoryFolder()
    {
        var library = new FileStoryLibrary(_root);
        Story story = Make("Gone", 1);
        await library.AddAsync(story);
        await File.WriteAllTextAsync(Path.Combine(library.FolderOf(story.Id), "page-01.jpg"), "x", TestContext.Current.CancellationToken);

        await library.DeleteAsync(story.Id);

        Assert.False(Directory.Exists(library.FolderOf(story.Id)));
        Assert.Null(await library.GetAsync(story.Id));
    }

    [Fact]
    public async Task NonIdPaths_AreNeverTouched()
    {
        var library = new FileStoryLibrary(_root);
        Directory.CreateDirectory(_root);

        await library.DeleteAsync("..");

        Assert.True(Directory.Exists(_root));
        Assert.Null(await library.GetAsync("../x"));
    }
}

public class StoryCastTests
{
    private static readonly Character Peter = new("peter", "Peter", Gender.Male, 10);
    private static readonly Character Mum = new("mum", "Mum", Gender.Female, 5);

    [Fact]
    public void ToMembers_CopiesNameAndGender_WithNoEngineVoice()
    {
        IReadOnlyList<CastMember> members = StoryCast.ToMembers([Peter, Mum]);

        Assert.Equal(
            [
                new CastMember("peter", "Peter", Gender.Male, string.Empty),
                new CastMember("mum", "Mum", Gender.Female, string.Empty),
            ],
            members);
    }

}

public class StoryHelpersTests
{
    [Fact]
    public void Palette_WrapsAndHandlesNegativeIndexes()
    {
        Assert.Equal(CoverPalette.Colours[0], CoverPalette.ColourAt(4));
        Assert.Equal(CoverPalette.Colours[3], CoverPalette.ColourAt(-1));
    }

    [Fact]
    public void TitleFromText_UsesTheFirstLine_CutAtAWord()
    {
        Assert.Equal("Moon Soup", StoryTitles.FromText("\n  Moon Soup \nOnce there was"));
        string cut = StoryTitles.FromText("A very long first line that keeps going on and on and on forever");
        Assert.True(cut.Length <= 40);
        Assert.StartsWith("A very long first line", cut);
        Assert.Equal(string.Empty, StoryTitles.FromText("  \n "));
    }

    [Fact]
    public void CoverImageFile_ResolvesPicturePageAndPhoto_AndIgnoresABadIndex()
    {
        var story = new Story(StoryIds.New(), "T", "en", DateTimeOffset.UnixEpoch,
            [new StoryPage("One.", "p1.jpg"), new StoryPage("Two.", "p2.jpg")], [], CoverStyle.Picture, 0, "F1");

        Assert.Equal("p2.jpg", (story with { CoverPageIndex = 1 }).CoverImageFile);
        Assert.Equal("cover.jpg", (story with { CoverFile = "cover.jpg" }).CoverImageFile);
        Assert.Null((story with { CoverPageIndex = 5 }).CoverImageFile);
        Assert.Null((story with { CoverStyle = CoverStyle.Colour, CoverFile = "cover.jpg" }).CoverImageFile);
    }

    [Theory]
    [InlineData(CoverStyle.FirstPage, null, null)]
    [InlineData(CoverStyle.Colour, null, null)]
    [InlineData(CoverStyle.Picture, "cover.jpg", null)]
    [InlineData(CoverStyle.Picture, null, 1)]
    public void Json_RoundTripsEachCoverStyle(CoverStyle style, string? file, int? pageIndex)
    {
        Story story = StoryJsonTests.Sample() with { CoverStyle = style, CoverFile = file, CoverPageIndex = pageIndex };
        Story back = StoryJson.Deserialize(StoryJson.Serialize(story));
        Assert.Equal(style, back.CoverStyle);
        Assert.Equal(file, back.CoverFile);
        Assert.Equal(pageIndex, back.CoverPageIndex);
    }

    [Fact]
    public void Text_JoinsPagesWithABlankLine_AndCoverImageNeedsAFirstPageImage()
    {
        var story = new Story(StoryIds.New(), "T", "en", DateTimeOffset.UnixEpoch,
            [new StoryPage("One.", "p1.jpg"), new StoryPage("Two.")], [], CoverStyle.FirstPage, 0, "F1");

        Assert.Equal("One.\n\nTwo.", story.Text);
        Assert.Equal("p1.jpg", story.CoverImageFile);
        Assert.Null((story with { CoverStyle = CoverStyle.Colour }).CoverImageFile);
        Assert.Null((story with { Pages = [new StoryPage("x")] }).CoverImageFile);
    }

    [Fact]
    public void StoryIds_AcceptOnlyGuids()
    {
        Assert.True(StoryIds.IsValid(StoryIds.New()));
        Assert.False(StoryIds.IsValid(".."));
        Assert.False(StoryIds.IsValid(null));
    }
}

public class GalleryLayoutTests
{
    private static Story Make(string title) => new(StoryIds.New(), title, "en", DateTimeOffset.UnixEpoch, [new StoryPage("x")], [],
        CoverStyle.Colour, 0, "F1");

    private static string[] Titles(IReadOnlyList<GalleryEntry> entries) =>
        entries.Select(e => e.Story.Title).ToArray();

    [Fact]
    public void TheGrid_HasOnlyStories_InTheGivenOrder()
    {
        var entries = GalleryLayout.Build([Make("A"), Make("B"), Make("C")]);

        Assert.Equal(3, entries.Count);
        Assert.Equal(["A", "B", "C"], Titles(entries));
    }

    [Fact]
    public void EmptyLibrary_IsAnEmptyGrid_InEveryMode() =>
        Assert.Empty(GalleryLayout.Build([]));
}
