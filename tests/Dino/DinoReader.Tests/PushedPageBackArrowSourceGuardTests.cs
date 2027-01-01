using System.Text.RegularExpressions;

namespace DinoReader.Tests;

/// <summary>
/// Slice 480 item 2f: on Windows MAUI draws its own small back arrow at the window's top-left corner over a page pushed on the navigation stack, even when the page hides the navigation bar.
/// Every pushed page has the app's own back button, so each one turns MAUI's off, on Windows only: on iOS a hidden back button likely stops the iOS 26 swipe back from the middle of the screen.
/// A source guard: the pages are MAUI types this test project does not build.
/// </summary>
public sealed class PushedPageBackArrowSourceGuardTests
{
    [Theory]
    [InlineData("ReadingPage.xaml")]
    [InlineData("SonosLinkPage.xaml")]
    public void APushedXamlPageTurnsTheMauiBackArrowOffOnWindowsOnly(string file) => Assert.Contains("NavigationPage.HasBackButton=\"{OnPlatform True, WinUI=False}\"", Source(file));

    [Theory]
    [InlineData("RecordPage.cs")]
    [InlineData("RecordIntroPage.cs")]
    public void APushedCodePageTurnsTheMauiBackArrowOffOnWindowsOnly(string file)
    {
        string source = Source(file);

        Assert.Single(Regex.Matches(source, @"SetHasBackButton\("));
        Assert.Matches(@"(?m)^[ \t]*#if WINDOWS\r?\n[ \t]*NavigationPage\.SetHasBackButton\(this, false\);[^\n]*\n[ \t]*#endif", source);
    }

    // A new push site means a page this guard does not know: check that its page turns the arrow off, add it above, then raise the number.
    [Fact]
    public void ThePushSitesAreTheFiveKnownOnes() // Slice 805: the shelf no longer pushes a preview (Slice 775 C2 had a sixth site); a preview from the book page pushes a ReadingPage, which turns the arrow off in its XAML (the first case above)
    {
        int pushes = Directory.EnumerateFiles(AppFolder(), "*.cs", SearchOption.AllDirectories)
            .Where(path => !Path.GetRelativePath(AppFolder(), path).Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"))
            .Sum(path => Regex.Count(File.ReadAllText(path), @"\.PushAsync\("));

        Assert.Equal(5, pushes);
    }

    private static string Source(string file) => File.ReadAllText(Path.Combine(AppFolder(), file));

    private static string AppFolder() => Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App");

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
