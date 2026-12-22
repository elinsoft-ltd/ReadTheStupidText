namespace DinoReader.Core;

/// <summary>
/// Slice 664 D1: which text is Korean writing, so the app draws it with the bundled Noto Sans KR (Fredoka and Andika have no Hangul).
/// </summary>
public static class Hangul
{
    /// <summary>Whether <paramref name="c"/> is a Hangul syllable or jamo.</summary>
    public static bool IsHangul(char c) => c is >= '가' and <= '힣' or >= 'ᄀ' and <= 'ᇿ' or >= '㄰' and <= '㆏';

    public static bool Contains(string? text) => text is not null && text.Any(IsHangul);
}
