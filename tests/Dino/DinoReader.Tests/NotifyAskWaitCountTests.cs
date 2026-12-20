namespace DinoReader.Tests;

/// <summary>
/// Slice 629: only a Yes on the notification ask page waits, so a counted wait there would be a second count for the same answer, on top of <c>notify_ask</c> (Slice 692), and would tell a Yes from "Not now" a second way.
/// The wait controller is MAUI code no test can load, so the sources are read.
/// </summary>
public class NotifyAskWaitCountTests
{
    [Fact]
    public void The_ask_page_waits_without_being_counted()
    {
        string page = Source("Dino", "DinoReader.App", "OnboardingNotifyPage.cs");

        Assert.Contains("new WaitController(_waitOverlay, counted: false)", page);
    }

    [Fact]
    public void An_uncounted_wait_raises_no_Finished()
    {
        string controller = Source("Shared", "Sirous.Reading.Mobile.Shared", "Waiting", "WaitController.cs");

        Assert.Contains("if (_counted && shown is { } duration)", controller);
    }

    private static string Source(params string[] parts) => File.ReadAllText(Path.Combine([RepoRoot(), "src", .. parts]));

    private static string RepoRoot()
    {
        string? dir = AppContext.BaseDirectory;
        while (dir is not null && !Directory.Exists(Path.Combine(dir, "src", "Dino", "DinoReader.App")))
        {
            dir = Path.GetDirectoryName(dir);
        }

        return dir ?? throw new DirectoryNotFoundException("Repo root not found.");
    }
}
