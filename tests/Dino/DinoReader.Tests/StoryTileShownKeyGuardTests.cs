using System.Text.RegularExpressions;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>
/// Slice 601: the shelf replaces a tile only when its key changed, and the key is <c>StoryTile.ShownKey</c> plus the story's hash. A source guard (StoryTile is a MAUI type this project does not build):
/// every public property of the tile must be named in ShownKey, so a new shown value cannot be left out of the key. And the key map never throws on a repeated book id.
/// </summary>
public sealed class StoryTileShownKeyGuardTests
{
    // Covered by the story's own hash (Story), by the key itself (ShownKey), or by the corner key the shelf compares apart (CornerKey, and ShowMore which only it reads; Slice 606).
    private static readonly string[] Exempt = ["Story", "ShownKey", "CornerKey", "ShowMore"];

    private static string Expression(string source, string start) => source[source.IndexOf(start, StringComparison.Ordinal)..][..(source[source.IndexOf(start, StringComparison.Ordinal)..].IndexOf(");", StringComparison.Ordinal) + 2)];

    private static string Source(string file) => File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", file));

    [Fact]
    public void Every_public_property_of_the_tile_is_in_the_shown_key()
    {
        string source = Source("StoryTile.cs");
        string tile = source[source.IndexOf("public sealed record StoryTile", StringComparison.Ordinal)..source.IndexOf("public static StoryTile From(", StringComparison.Ordinal)];
        string key = Expression(source, "public string ShownKey");

        List<string> names = [.. Regex.Matches(tile, @"public\s+(?!static\b)[\w<>?]+\s+(\w+)\s*(?:=>|\{)").Select(m => m.Groups[1].Value).Except(Exempt)];

        Assert.NotEmpty(names);
        Assert.Empty(names.Where(name => !Regex.IsMatch(key, @"\b" + name + @"\b")));
    }

    [Fact]
    public void The_corner_key_names_the_grown_up_mode_the_record_parameter_hides()
    {
        string corner = Expression(Source("StoryTile.cs"), "public string CornerKey");

        Assert.Contains("Mode.IsGrownUp", corner);
        Assert.Contains("ShowMore", corner);
    }

    [Fact]
    public void The_shown_key_is_the_expression_only_not_its_doc_text()
    {
        string key = Expression(Source("StoryTile.cs"), "public string ShownKey");

        Assert.DoesNotContain("CornerKey", key);
        Assert.DoesNotContain("Mode.IsGrownUp", key);
    }

    [Fact]
    public void The_tile_declares_its_own_equality_so_the_event_subscribers_stay_out_of_it()
    {
        string source = Source("StoryTile.cs");

        Assert.Contains("public bool Equals(StoryTile? other)", source);
        Assert.Contains("public override int GetHashCode()", source);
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
