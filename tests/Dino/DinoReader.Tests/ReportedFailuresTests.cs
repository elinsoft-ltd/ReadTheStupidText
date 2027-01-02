using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 838 part E: a staged update that keeps failing is counted <c>failed</c> once per staged book and version.</summary>
public class ReportedFailuresTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("reported-failures");

    public void Dispose() => _folder.Delete(true);

    private string Package(string name = "v3.dino") => Path.Combine(_folder.FullName, name);

    [Fact]
    public void The_first_failure_is_reported_and_every_later_one_is_not()
    {
        Assert.True(ReportedFailures.ClaimFirst(Package()));
        Assert.False(ReportedFailures.ClaimFirst(Package()));
        Assert.False(ReportedFailures.ClaimFirst(Package())); // also after a new app start: the marker is a file
    }

    [Fact]
    public void Another_version_counts_on_its_own()
    {
        Assert.True(ReportedFailures.ClaimFirst(Package("v3.dino")));
        Assert.True(ReportedFailures.ClaimFirst(Package("v4.dino")));
    }

    [Fact]
    public void Deleting_the_marker_lets_a_fresh_download_count_again()
    {
        ReportedFailures.ClaimFirst(Package());
        ReportedFailures.Delete(Package());
        Assert.True(ReportedFailures.ClaimFirst(Package()));
        ReportedFailures.Delete(Package("v9.dino")); // none there: no error
    }

    [Fact]
    public void A_marker_that_cannot_be_written_reports_as_before()
    {
        string missingFolder = Path.Combine(_folder.FullName, "no-such-folder", "v3.dino");
        Assert.True(ReportedFailures.ClaimFirst(missingFolder));
        Assert.True(ReportedFailures.ClaimFirst(missingFolder));
    }
}
