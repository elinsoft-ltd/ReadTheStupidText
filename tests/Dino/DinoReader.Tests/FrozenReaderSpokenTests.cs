using System.Text.Json;
using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 782: the compatibility probe counts the title, ending and now-story lines too. The "older reader" is this build loaded again from its own folder, asked for the older words.</summary>
public sealed class FrozenReaderSpokenTests : IDisposable
{
    private const string OldEnding = "Das war die Geschichte von Der Nordwind.";
    private const string NewEnding = "Das war die Geschichte: Der Nordwind.";

    private readonly string _clips = Directory.CreateTempSubdirectory("dino-frozen-spoken-test-").FullName;

    public void Dispose() => Directory.Delete(_clips, recursive: true);

    [Fact]
    public void ARecordedLineTheOlderReaderAsksInOtherWords_IsMissing_AndTheVersionIsNotListed()
    {
        ProbeResult found = Probe(Listing(OldEnding), recordedEnding: NewEnding);

        Assert.Equal((2, 1), (found.Total, found.Found));
        Assert.Equal([-1], found.Missing);
        Assert.Equal(new BookSchema(3, []), ReaderCompatibility.SchemaFor([new ReaderBuild(2, "abc")], _ => found, current: 3));
    }

    [Theory]
    [InlineData(NewEnding, NewEnding, 2)] // the same words in both readers
    [InlineData(OldEnding, OldEnding, 2)] // a pack from before the change: only the older reader finds the line
    [InlineData(OldEnding, null, 1)] // a pack that never had the line: silent in both readers
    public void ALineTheOlderReaderFinds_OrNoReaderHas_KeepsTheVersion(string asked, string? recorded, int total)
    {
        ProbeResult found = Probe(Listing(asked), recorded);

        Assert.Equal(total, found.Total);
        Assert.Empty(found.Missing);
    }

    [Fact]
    public void AReaderThatDoesNotListOrLookUpTheLines_MissesNothing()
    {
        ProbeResult found = Probe(Listing(ending: null), recordedEnding: NewEnding);

        Assert.Equal(1, found.Total);
        Assert.Empty(found.Missing);
        Assert.Null(FrozenReader.SpokenLookup(typeof(object), new object()));
    }

    private ProbeResult Probe(string listing, string? recordedEnding) =>
        FrozenReader.Match(AppContext.BaseDirectory, listing, Manifest(recordedEnding), _clips, [new SpokenBookLine("ending", NewEnding)]);

    private static string Listing(string? ending)
    {
        object[] sentences = [new { index = 0, text = "Hallo." }];
        return ending is null ? JsonSerializer.Serialize(new { sentences }) : JsonSerializer.Serialize(new { sentences, spoken = new[] { new { kind = "ending", text = ending } } });
    }

    private string Manifest(string? ending)
    {
        object[] entries = [new { index = 0, hash = PremadeAudio.HashOf("Hallo."), clip = "0.m4a" }];
        File.WriteAllText(Path.Combine(_clips, "0.m4a"), "clip");
        File.WriteAllText(Path.Combine(_clips, "ending.m4a"), "clip");
        object spoken = ending is null ? new { } : new { ending = new { hash = PremadeAudio.HashOf(ending), clip = "ending.m4a" } };
        return JsonSerializer.Serialize(new { version = 3, book = "tiny", language = "de", entries, spoken });
    }
}
