using DinoReader.BookBuilder;
using Xunit;

namespace DinoReader.Tests;

/// <summary>Slice 769 A4: a missing <c>content/dino</c> skips a test that needs it, never in a job that is expected to have fetched it.</summary>
public class ContentSkipTests
{
    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("0", true)]
    [InlineData("1", false)]
    public void ASkipIsAllowedUnlessTheRunSaysItFetchedTheContent(string? expected, bool maySkip)
    {
        Assert.Equal(maySkip, ContentSkip.MaySkip(expected));
    }

    [Fact]
    public void DiscoveryTimeTestData_IsOneSkippedRowWhenTheContentIsMissing_NeverAnException()
    {
        // The theory's data is built at discovery, where a skip thrown by the hook would be a discovery failure (review of Slice 769 A4).
        string? reason = ContentSkip.MissingReason();

        var rows = PremadeAudioTests.CjkBooks().ToList();

        if (reason is not null)
        {
            Assert.Equal(reason, Assert.Single(rows).Skip);
        }
        else
        {
            Assert.DoesNotContain(rows, row => row.Skip is not null);
        }
    }

    [Fact]
    public void TheHookIsInstalledForTheTestRun()
    {
        Assert.NotNull(Books.MissingContentHook);
    }

    [Fact]
    public void AMissingFolderStillThrowsTheOneLineForAFolderGivenByPath()
    {
        string empty = Path.Combine(Path.GetTempPath(), "dino-no-content-" + Guid.NewGuid().ToString("N"));

        var thrown = Assert.Throws<DirectoryNotFoundException>(() => Books.RequireContentRoot(empty));

        Assert.Contains("content/dino is missing", thrown.Message);
    }
}
