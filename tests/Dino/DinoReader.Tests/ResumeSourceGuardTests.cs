using DinoReader.BookBuilder;

namespace DinoReader.Tests;

/// <summary>Slice 739b review 1 and 2: source guards for the app-project edits that no unit test can run.</summary>
public sealed class ResumeSourceGuardTests
{
    [Fact]
    public void The_network_wait_shows_no_store_state_and_the_app_sweeps_the_book_folder_at_start()
    {
        string app = Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App");
        string client = File.ReadAllText(Path.Combine(app, "StoreClient.cs"));
        string resumeCall = client[client.IndexOf("private static Task FetchResumableAsync", StringComparison.Ordinal)..];
        resumeCall = resumeCall[..resumeCall.IndexOf("private static HttpRequestMessage DecoratedRequest", StringComparison.Ordinal)];

        Assert.DoesNotContain("waitingForStore", resumeCall);
        Assert.DoesNotContain("Waiting", resumeCall);
        Assert.Contains("SweepDownloadParts", File.ReadAllText(Path.Combine(app, "App.xaml.cs")));
    }
}
