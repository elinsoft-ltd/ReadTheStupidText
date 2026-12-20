using System.Text.RegularExpressions;

namespace DinoReader.Tests;

/// <summary>
/// Slice 601: <c>DeferredRemeasure</c> only works when the view feeds it. A source guard (the view is a MAUI type this test project does not build): MeasureOverride tells it the width measured, OnHandlerChanged resets it
/// (a reused cell starts clean), and ArrangeOverride never invalidates the measure itself, only from the posted callback.
/// </summary>
public sealed class AspectRatioViewSourceGuardTests
{
    private static string Source() => File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "AspectRatioView.cs"));

    [Fact]
    public void MeasureOverrideReportsTheMeasuredWidth() => Assert.Contains("remeasure.Measured(", BodyOf(Source(), "MeasureOverride"));

    [Fact]
    public void MeasureOverrideCapsTheWidthAtTheMaximum() => Assert.Contains("MaximumWidthRequest", BodyOf(Source(), "MeasureOverride"));

    [Fact]
    public void OnHandlerChangedResetsTheGate() => Assert.Contains("remeasure.Reset(", BodyOf(Source(), "OnHandlerChanged"));

    [Fact]
    public void ArrangeOverrideNeverInvalidatesInsideTheArrange()
    {
        string body = BodyOf(Source(), "ArrangeOverride");

        Assert.DoesNotContain("InvalidateMeasure(", body);
        Assert.Contains("remeasure.ShouldPost(", body);
    }

    [Fact]
    public void TheOnlyInvalidationInThePostedCallbackIsInsideADispatch()
    {
        string post = BodyOf(Source(), "PostRemeasure");

        Assert.Contains("Dispatcher", post);
        Assert.Contains("InvalidateMeasure(", post);
    }

    // The text of the method named <name>: from its signature line to the matching closing brace. Empty when there is none, so a missing method fails the Contains.
    private static string BodyOf(string source, string name)
    {
        Match start = Regex.Match(source, @"\b" + name + @"\s*\(");
        if (!start.Success)
        {
            return string.Empty;
        }

        int open = source.IndexOf('{', start.Index);
        int depth = 0;
        for (int i = open; i < source.Length; i++)
        {
            depth += source[i] == '{' ? 1 : source[i] == '}' ? -1 : 0;
            if (depth == 0)
            {
                return source[start.Index..(i + 1)];
            }
        }

        return string.Empty;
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
