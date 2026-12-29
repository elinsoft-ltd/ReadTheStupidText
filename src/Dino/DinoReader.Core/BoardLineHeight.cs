namespace DinoReader.Core;

/// <summary>
/// Turns a design board's line height (lines that far apart in font sizes) into MAUI's <c>Label.LineHeight</c>. Android and iOS multiply the font's own line height, which is well over one font size (Slice 648 F3:
/// Andika drew a board's 1.4 about double as wide); Windows multiplies the font size, so there the board's number is the right one.
/// </summary>
public static class BoardLineHeight
{
    // Each bundled reading font's own line height in font sizes (its hhea ascender less descender over its units per em); the tests read them from the font files.
    public const double AndikaOwn = 3300.0 / 2048;
    public const double VazirmatnOwn = 3200.0 / 2048;
    public const double NotoSansKoreanOwn = 1448.0 / 1000;
    public const double NotoSansDevanagariOwn = 1304.0 / 1000;

    /// <summary>The <c>LineHeight</c> that draws lines <paramref name="boardLineHeight"/> font sizes apart in a font whose own line is <paramref name="fontOwn"/> font sizes.</summary>
    public static double Multiplier(double boardLineHeight, double fontOwn, bool multipliesFontSize) => multipliesFontSize ? boardLineHeight : boardLineHeight / fontOwn;
}
