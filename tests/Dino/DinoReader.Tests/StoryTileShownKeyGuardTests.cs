using System.Text.RegularExpressions;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>
/// Slice 601: the shelf replaces a tile only when its key changed, and the key is <c>StoryTile.ShownKey</c> plus the story's hash. A source guard (StoryTile is a MAUI type this project does not build):
/// every public property of the tile must be named in ShownKey, so a new shown value cannot be left out of the key. And the key map never throws on a repeated book id.
/// </summary>
public sealed class StoryTileShownKeyGuardTests
{
    // Covered by the story's own hash (Story) or by the key itself (ShownKey).
    private static readonly string[] Exempt = ["Story", "ShownKey"];

    private static string Source(string file) => File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", file));

    [Fact]
    public void Every_public_property_of_the_tile_is_in_the_shown_key()
    {
        string source = Source("StoryTile.cs");
        string tile = source[source.IndexOf("public sealed record StoryTile", StringComparison.Ordinal)..source.IndexOf("public static StoryTile From(", StringComparison.Ordinal)];
        string key = source[source.IndexOf("public string ShownKey", StringComparison.Ordinal)..source.IndexOf("public static StoryTile From(", StringComparison.Ordinal)];

        List<string> names = [.. Regex.Matches(tile, @"public\s+(?!static\b)[\w<>?]+\s+(\w+)\s*(?:=>|\{)").Select(m => m.Groups[1].Value).Except(Exempt)];

        Assert.NotEmpty(names);
        Assert.Empty(names.Where(name => !Regex.IsMatch(key, @"\b" + name + @"\b")));
    }

    [Fact]
    public void The_key_names_the_grown_up_mode_the_record_parameter_hides()
    {
        string source = Source("StoryTile.cs");

        Assert.Contains("Mode.IsGrownUp", source[source.IndexOf("public string ShownKey", StringComparison.Ordinal)..]);
    }

    [Fact]
    public void The_sync_builds_its_keys_without_ToDictionary_and_through_the_shown_key()
    {
        string sync = Source("ShelfTileSync.cs");

        Assert.DoesNotContain("ToDictionary(", sync);
        Assert.Contains("ShelfTileKeys.ById(", sync);
        Assert.Contains("tile.ShownKey", sync);
    }

    [Fact]
    public void A_repeated_book_id_keeps_the_last_key_and_does_not_throw()
    {
        Dictionary<string, string> keys = ShelfTileKeys.ById([("a", "1"), ("b", "2"), ("a", "3")]);

        Assert.Equal(2, keys.Count);
        Assert.Equal("3", keys["a"]);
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
