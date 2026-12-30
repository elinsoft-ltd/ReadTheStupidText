namespace DinoReader.Tests;

/// <summary>
/// Slice 769 B1: on Android MAUI writes nothing when <c>ExcludedWithChildren</c> goes back to false, so a view hidden that way stays out of TalkBack. A view that comes back goes through <c>CoveredView.SetHidden</c>;
/// only PagePictureSwap, which removes its view, sets the property itself.
/// </summary>
public class CoveredViewGuardTests
{
    private static readonly string[] Allowed = ["CoveredView.cs", "PagePictureSwap.cs"];

    [Fact]
    public void OnlyTheHelperAndTheRemovedPageSetExcludedWithChildren()
    {
        var dino = Path.Combine(RepoRoot(), "src", "Dino");
        var others = Directory.EnumerateFiles(dino, "*.cs", SearchOption.AllDirectories)
            .Where(file => !Path.GetRelativePath(dino, file).Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"))
            .Where(file => !Allowed.Contains(Path.GetFileName(file)))
            .Where(file => File.ReadAllText(file).Contains("SetExcludedWithChildren(", StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ToList();

        Assert.Empty(others);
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
