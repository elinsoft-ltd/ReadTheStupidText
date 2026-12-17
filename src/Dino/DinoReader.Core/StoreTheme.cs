namespace DinoReader.Core;

/// <summary>Slice 648 A1: the closed set of themes a store book may carry (one or two each); the Worker passes <c>themes</c> through as the wire ids below.</summary>
public enum StoreTheme
{
    Bedtime,
    Animals,
    Funny,
    FairyTales,
}

/// <summary>The wire ids and the tolerant reading of <see cref="StoreTheme"/> (the builder, the Worker and the app all agree on the ids).</summary>
public static class StoreThemes
{
    /// <summary>The most themes one book may carry.</summary>
    public const int MaxPerBook = 2;

    /// <summary>The id <c>meta.json</c> and <c>GET /api/stories</c> carry.</summary>
    public static string WireId(StoreTheme theme) => theme switch
    {
        StoreTheme.Bedtime => "bedtime",
        StoreTheme.Animals => "animals",
        StoreTheme.Funny => "funny",
        StoreTheme.FairyTales => "fairy-tales",
        _ => throw new ArgumentOutOfRangeException(nameof(theme), theme, null),
    };

    /// <summary>Reads a theme from its wire id or a hand-written spelling ("Fairy tales", "FairyTales"): case, spaces, hyphens and underscores are ignored. Null for anything else.</summary>
    public static StoreTheme? TryParse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        string key = new(text.Where(c => !char.IsWhiteSpace(c) && c != '-' && c != '_').Select(char.ToLowerInvariant).ToArray());
        foreach (StoreTheme theme in Enum.GetValues<StoreTheme>())
        {
            if (WireId(theme).Replace("-", string.Empty) == key)
            {
                return theme;
            }
        }

        return null;
    }
}
