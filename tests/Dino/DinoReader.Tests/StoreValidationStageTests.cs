using DinoReader.BookBuilder;

namespace DinoReader.Tests;

/// <summary>Slice 558: the store's checks run per stage (<c>check &lt;stem&gt; --stage text|pictures|audio</c>), from the one list <c>build --live</c> also runs.</summary>
public sealed class StoreValidationStageTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "dino-stage-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Theory]
    [InlineData("text", "Text")]
    [InlineData("Pictures", "Pictures")]
    [InlineData("AUDIO", "Audio")]
    public void AStageName_IsParsedIgnoringCase(string name, string expected)
    {
        Assert.Equal(expected, StoreValidation.ParseStage(name)?.ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1")]
    [InlineData("everything")]
    public void ANameThatIsNoStage_IsRefused(string? name)
    {
        Assert.Null(StoreValidation.ParseStage(name));
    }

    [Fact]
    public void EveryStoreBookOfTheRepo_PassesTheTextStage()
    {
        foreach (BookFolder book in Books.StoreOnly)
        {
            Assert.Empty(StoreValidation.StageProblems(book, StoreValidation.Stage.Text));
        }
    }

    [Fact]
    public void ABookWithTooManyPages_FailsTheTextStageWithThePageCountLine()
    {
        BookFolder copy = CopyOfAStoreBook(extraPages: 1);

        Assert.Contains(StoreValidation.TextProblems(copy), p => p.Contains($"pages; a store book has 8 to {StoreValidation.MaxPagesFor(copy.Info.AgeMin)}"));
    }

    [Theory]
    [InlineData(4, 18, false)]
    [InlineData(4, 19, true)]
    [InlineData(5, 19, false)]
    [InlineData(5, 26, false)]
    [InlineData(5, 27, true)]
    public void TheMostPages_Is18UnderAgeFiveAnd26FromAgeFive(int ageMin, int pages, bool tooMany)
    {
        BookFolder copy = CopyOfAStoreBookWith(pages, ageMin);

        Assert.Equal(tooMany, StoreValidation.TextProblems(copy).Any(p => p.Contains("pages; a store book has 8 to")));
    }

    [Fact]
    public void ABookWithoutItsPictures_PassesTheTextStageAndFailsThePicturesStage()
    {
        BookFolder copy = CopyOfAStoreBook(extraPages: 0);

        Assert.Empty(StoreValidation.StageProblems(copy, StoreValidation.Stage.Text));
        Assert.Contains(StoreValidation.StageProblems(copy, StoreValidation.Stage.Pictures, includeHighRes: false), p => p.Contains("pictures"));
    }

    [Fact]
    public void ABookWithoutAStory_FailsTheTextStageAlone()
    {
        BookFolder copy = CopyOfAStoreBook(extraPages: 0);
        File.Delete(Path.Combine(copy.Dir, BookFolder.StoryFile));

        Assert.Contains(StoreValidation.TextProblems(copy), p => p.Contains(BookFolder.StoryFile));
    }

    [Fact]
    public void ABookWithoutCompleteTitles_FailsTheTextStage()
    {
        BookFolder copy = CopyOfAStoreBook(extraPages: 0);
        File.Delete(copy.TitlesPath);

        Assert.NotEmpty(StoreValidation.TextProblems(copy));
    }

    [Fact]
    public void ABookWithABadAgeRange_FailsTheTextStage()
    {
        BookFolder source = CopyOfAStoreBook(extraPages: 0);
        var bad = new BookFolder(source.Stem, source.Dir, source.Info with { AgeMin = 9, AgeMax = 3 });

        Assert.Contains(StoreValidation.TextProblems(bad), p => p.Contains("invalid age range"));
    }

    [Fact]
    public void ABookWithAnInvalidId_FailsTheTextStage()
    {
        BookFolder source = CopyOfAStoreBook(extraPages: 0);
        var bad = new BookFolder(source.Stem, source.Dir, source.Info with { Id = "Not A Valid Id!" });

        Assert.Contains(StoreValidation.TextProblems(bad), p => p.Contains("invalid id"));
    }

    [Fact]
    public void TheBuildProbe_ReportsABookWhoseRealBuildThrows_AndPassesOtherwise()
    {
        BookFolder copy = CopyOfAStoreBook(extraPages: 0);

        Assert.Contains(StoreValidation.BuildProbeProblems(copy, _ => throw new InvalidOperationException("bad translation")), p => p.Contains("does not build: bad translation"));
        Assert.Empty(StoreValidation.TextProblems(copy));
        Assert.Empty(StoreValidation.BuildProbeProblems(copy, spec => StoreBuilder.Build(spec)));
    }

    [Fact]
    public void TheBuildProbe_IsSkippedForAStarter()
    {
        BookFolder starter = Books.Starters.First();

        Assert.Empty(StoreValidation.BuildProbeProblems(starter, _ => throw new InvalidOperationException("never called")));
    }

    [Fact]
    public void AStarter_IsNotHeldToTheStoreOnlyRulesAtTheTextStage()
    {
        foreach (BookFolder starter in Books.Starters)
        {
            IReadOnlyList<string> problems = StoreValidation.TextProblems(starter);

            Assert.DoesNotContain(problems, p => p.Contains("titles") || p.Contains("pages; a store book has") || p.Contains("character") || p.Contains("voice"));
        }
    }

    // A scratchpad copy of one live store book without its pictures or audio, its story given extra pages.
    private BookFolder CopyOfAStoreBook(int extraPages)
    {
        BookFolder source = Books.StoreOnly.First();
        string folder = Path.Combine(_root, source.Stem);
        Directory.CreateDirectory(folder);
        foreach (string file in new[] { BookFolder.BookFile, BookFolder.StoryFile, BookFolder.TitlesFile })
        {
            File.Copy(Path.Combine(source.Dir, file), Path.Combine(folder, file));
        }

        string story = File.ReadAllText(Path.Combine(folder, BookFolder.StoryFile)).ReplaceLineEndings("\n").TrimEnd('\n');
        int pages = story.Split("\n---\n").Length;
        string padded = string.Concat(Enumerable.Range(0, extraPages > 0 ? Math.Max(0, 24 - pages) : 0).Select(i => $"\n---\nAnd then it was page {i}."));
        File.WriteAllText(Path.Combine(folder, BookFolder.StoryFile), story + padded + "\n");
        return new BookFolder(source.Stem, folder, Books.ReadInfo(folder));
    }

    // The same copy with exactly <paramref name="pages"/> pages (a source with more is cut) and the given minimum age.
    private BookFolder CopyOfAStoreBookWith(int pages, int ageMin)
    {
        BookFolder copy = CopyOfAStoreBook(extraPages: 0);
        string path = Path.Combine(copy.Dir, BookFolder.StoryFile);
        string[] parts = File.ReadAllText(path).ReplaceLineEndings("\n").TrimEnd('\n').Split("\n---\n");
        IEnumerable<string> filler = Enumerable.Range(0, Math.Max(0, pages - parts.Length)).Select(i => $"And then it was page {i}.");
        File.WriteAllText(path, string.Join("\n---\n", parts.Take(pages).Concat(filler)) + "\n");
        return new BookFolder(copy.Stem, copy.Dir, copy.Info with { AgeMin = ageMin, AgeMax = Math.Max(ageMin, copy.Info.AgeMax) });
    }
}
