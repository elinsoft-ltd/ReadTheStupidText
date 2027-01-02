namespace DinoReader.Core;

/// <summary>
/// The font size of a one-line label whose words are wider than its column (Slice 704e E4, Slice 750 T2): a label that fits keeps its full size, a wider one shrinks in proportion, and none shrinks below
/// <see cref="FloorShare"/> of the full size (a long word in a narrow column, such as Turkish or German on a 320 dp phone at a large font scale, would otherwise get unreadably small); below that the label's own tail truncation applies.
/// Pure, so the shrink is unit-tested; the app measures the label and applies the result.
/// </summary>
public static class LabelFit
{
    /// <summary>The smallest share of the full size a label shrinks to.</summary>
    public const double FloorShare = 0.75;

    /// <summary>The room kept free in the column: glyph widths do not scale exactly with the size.</summary>
    public const double DefaultSpare = 1;

    /// <summary>
    /// Slice 821: the column width a wrapping label needs. Its one-line width split over <paramref name="lines"/> lines, but never less than its longest word (a word does not split), the word's share taken by its letters.
    /// </summary>
    public static double RailNeed(double natural, string? text, int lines)
    {
        if (!(natural > 0) || string.IsNullOrWhiteSpace(text) || lines < 1)
        {
            return natural;
        }

        int longest = text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Max(w => w.Length);
        return Math.Max(natural / lines, natural * longest / text.Length);
    }

    /// <summary>Slice 821 F1: the smallest share of the full size a side-menu word shrinks to when it would otherwise break in the middle of the word (a whole small word beats a broken one).</summary>
    public const double WordFloorShare = 0.5;

    /// <summary>
    /// Slice 821 F1: the size of a wrapping side-menu label whose one-line width is <paramref name="natural"/> and whose longest word is <paramref name="wordWidth"/> wide, both at <paramref name="full"/> size, in a column
    /// <paramref name="room"/> wide. First the usual fit (<see cref="SizeFor"/>, down to <see cref="FloorShare"/>); when the longest word is still wider than the room at that size, it shrinks on, down to
    /// <see cref="WordFloorShare"/>, so the word stays whole. The full size when nothing was measured yet.
    /// </summary>
    public static double RailSize(double full, double natural, double wordWidth, int lines, double room, double spare = DefaultSpare)
    {
        if (!(full > 0) || !(natural > 0) || !(room > 0) || lines < 1)
        {
            return full;
        }

        double size = SizeFor(full, Math.Max(natural / lines, wordWidth), room, spare);
        double wordNow = wordWidth * size / full;
        if (!(wordNow > room - spare))
        {
            return size;
        }

        double whole = Math.Floor(size * Math.Max(0, room - spare) / wordNow * 10) / 10;
        return Math.Max(whole, Math.Floor(full * WordFloorShare * 10) / 10);
    }

    /// <summary>Slice 821 F1: whether the key hint ("Ctrl+1") is drawn beside a side-menu word: only when the longest word, at the smallest usual size, still fits in the room that is left with the hint (the hint's tooltip names the key otherwise).</summary>
    public static bool RailShowsHint(double full, double wordWidth, double roomWithHint, double spare = DefaultSpare) =>
        !(wordWidth > 0) || !(roomWithHint > 0) || wordWidth * FloorShare <= roomWithHint - spare;

    /// <summary>
    /// The size for a label whose text is <paramref name="natural"/> wide at <paramref name="full"/> size in a column <paramref name="room"/> wide. The full size when the text fits, when nothing was measured yet
    /// (natural or room not above 0) or when it is not a size; else the proportional size, rounded down to 0.1, and never below <see cref="FloorShare"/> of the full size.
    /// </summary>
    public static double SizeFor(double full, double natural, double room, double spare = DefaultSpare)
    {
        if (!(full > 0) || !(natural > 0) || !(room > 0) || natural <= room)
        {
            return full;
        }

        double proportional = Math.Floor(full * Math.Max(0, room - spare) / natural * 10) / 10;
        return Math.Max(proportional, Math.Floor(full * FloorShare * 10) / 10);
    }
}
