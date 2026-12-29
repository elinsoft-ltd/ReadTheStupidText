using DinoReader.BookBuilder;
using DinoReader.Core;
using DinoReader.Testing;

namespace DinoReader.Tests;

/// <summary>Slice 723: the made-up sound packs carry the app's own reader, and a flow names "newer" and "current" instead of a number that moves with every raise.</summary>
public sealed class FixturePackSchemaTests
{
    private static string Testing(string file) =>
        File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "Testing", file));

    [Fact]
    public void MadeUpPack_IsSupportedByTheCurrentReader()
    {
        Assert.True(FixturePackSchema.ThisReader.Supports());
        Assert.Equal(ReaderSchema.Version, FixturePackSchema.ThisReader.SchemaVersion);
    }

    // TestStore.cs needs MAUI and cannot be linked, so its source is read: a listing with no Schema is reader 1, which the app refuses once the number is raised.
    [Fact]
    public void FixtureListing_TakesItsSchemaFromFixturePackSchema()
    {
        string listing = Testing("TestStore.cs");
        int start = listing.IndexOf("AudioPackInfo FixtureListing", StringComparison.Ordinal);

        Assert.True(start >= 0);
        Assert.Matches(@"\{ Schema = FixturePackSchema\.ThisReader \}", listing[start..listing.IndexOf(';', start)]);
    }

    [Fact]
    public void HooksHoldNoReaderNumber()
    {
        Assert.DoesNotMatch(@"ThisReader\s*=>\s*new\(\d", Testing("DinoTestCommands.PackNoAsk.cs"));
        Assert.DoesNotMatch(@"Schema\s*=\s*\d", Testing("TestStore.cs"));
    }

    [Theory]
    [InlineData("newer", ReaderSchema.Version + 1)]
    [InlineData("NEWER", ReaderSchema.Version + 1)]
    [InlineData("current", ReaderSchema.Version)]
    [InlineData(" 7 ", 7)]
    [InlineData("1", 1)]
    [InlineData("0", 0)]
    [InlineData("-3", 0)]
    [InlineData("later", 0)]
    [InlineData("", 0)]
    public void Parse_ReadsWordsAndNumbers(string text, int expected) =>
        Assert.Equal(expected, FixturePackSchema.Parse(text));

    [Fact]
    public void NewerWord_IsNotSupportedByTheCurrentReader() =>
        Assert.False(new BookSchema(FixturePackSchema.Parse("newer"), []).Supports());

    [Fact]
    public void ParseList_KeepsTheValidEntries()
    {
        Assert.Equal([1, ReaderSchema.Version], FixturePackSchema.ParseList("1, current,x,0"));
        Assert.Empty(FixturePackSchema.ParseList(""));
    }

    [Fact]
    public void Word_PrintsTheWordsForTheAppsReaderAndTheNext()
    {
        Assert.Equal("newer", FixturePackSchema.Word(ReaderSchema.Version + 1));
        Assert.Equal("current", FixturePackSchema.Word(ReaderSchema.Version));
        Assert.Equal("1", FixturePackSchema.Word(1));
        Assert.Equal("1,current", FixturePackSchema.WordList([1, ReaderSchema.Version]));
        Assert.Equal(string.Empty, FixturePackSchema.WordList([]));
    }
}
