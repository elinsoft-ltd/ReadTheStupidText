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

    /// <summary>The decision for one side-menu row (Slice 821 batch 3b): whether the inputs were known, whether the key hint is drawn, and the label's font size.</summary>
    public readonly record struct RailFitResult(bool Known, bool ShowHint, double FontSize);

    /// <summary>
    /// Slice 821 batch 3b: the whole fit of one side-menu row from measurements of views that are attached and visible. <paramref name="natural"/> is the attached label's one-line width at <paramref name="full"/> size;
    /// <paramref name="labelRoom"/> its current column width, measured while the hint was (<paramref name="hintShown"/>) or was not drawn; <paramref name="hintWidth"/> the hint's own width, remembered from when it was visible
    /// (0 = never measured). A measurement of 0 means "not known yet", never "fits": the result is then not <see cref="RailFitResult.Known"/> and the caller keeps what it has and fits again when the views get their sizes.
    /// The longest word's width is the label's natural width times its share of the letters (exact for a one-word name). The hint is drawn only when that word, at the smallest usual size, fits beside it.
    /// </summary>
    public static RailFitResult RailFit(double full, double natural, string? text, int lines, double labelRoom, bool hasHint, bool hintShown, double hintWidth, double hintGap, double spare = DefaultSpare)
    {
        if (!(full > 0) || !(natural > 0) || !(labelRoom > 0) || string.IsNullOrWhiteSpace(text) || (hasHint && !(hintWidth > 0)))
        {
            return new RailFitResult(false, hintShown, full);
        }

        double word = RailNeed(natural, text, int.MaxValue); // lines huge: only the longest word's share is left
        double hintSpace = hasHint ? hintWidth + hintGap : 0;
        double withHint = hintShown ? labelRoom : labelRoom - hintSpace;
        double withoutHint = hintShown ? labelRoom + hintSpace : labelRoom;
        bool show = hasHint && word * FloorShare <= withHint - spare;
        return new RailFitResult(true, show, RailSize(full, natural, word, lines, show ? withHint : withoutHint, spare));
    }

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
