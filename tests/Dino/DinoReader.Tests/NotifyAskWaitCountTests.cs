namespace DinoReader.Tests;

/// <summary>
/// Slice 709: a Yes on the notification ask page waits only for the phone's own permission pop-up, so the page has no wait overlay and no counted wait; the answer is counted once, as <c>notify_ask</c> (Slice 692).
/// The page is MAUI code no test can load, so the source is read.
/// </summary>
public class NotifyAskWaitCountTests
{
    [Fact]
    public void The_ask_page_has_no_wait_overlay()
    {
        string page = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "OnboardingNotifyPage.cs"));

        Assert.DoesNotContain("WaitController", page);
        Assert.DoesNotContain("WaitOverlay", page);
        Assert.DoesNotContain("ActivityIndicator", page);
    }

    [Fact]
    public void The_waiting_text_is_gone_in_every_language()
    {
        string strings = Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Resources", "Strings", "Features");
        string[] files = Directory.GetFiles(strings, "NewBooksPush*.resx");

        Assert.NotEmpty(files);
        Assert.DoesNotContain(files, file => File.ReadAllText(file).Contains("NewBooksPush_Waiting", StringComparison.Ordinal));
    }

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
