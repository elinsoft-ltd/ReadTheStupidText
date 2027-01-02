namespace DinoReader.Core;

/// <summary>Slice 820: the free-preview chip's text is always one line. At full size the chip is as wide as its words; when the room beside the other header buttons is smaller, the text gets smaller until the whole text fits. Pure arithmetic, so Linux tests it.</summary>
public static class PreviewChipFit
{
    /// <summary>The smallest text size the chip shrinks to; below it the words would not read, and the room is too small for any header.</summary>
    public const double MinimumSize = 6;

    // Text width does not grow exactly in step with its size (hinting, rounding), so the fit keeps this much in hand.
    private const double Margin = 0.98;

    /// <summary>The text size for a label whose words measure <paramref name="naturalWidth"/> at <paramref name="fullSize"/>, given <paramref name="room"/> for the words (the chip's own padding already taken off).</summary>
    public static double SizeFor(double fullSize, double naturalWidth, double room)
    {
        if (naturalWidth <= 0 || double.IsNaN(room) || double.IsInfinity(room) || naturalWidth <= room)
        {
            return fullSize;
        }

        if (room <= 0)
        {
            return Math.Min(fullSize, MinimumSize);
        }

        double fitted = Math.Floor(fullSize * room / naturalWidth * Margin * 10) / 10;
        return Math.Clamp(fitted, Math.Min(fullSize, MinimumSize), fullSize);
    }

    /// <summary>The width of the columns <paramref name="first"/> to <paramref name="first"/> + <paramref name="span"/> - 1 of a page <paramref name="total"/> wide; a <c>null</c> entry is a star column that takes what the fixed ones leave. No columns at all: the whole page.</summary>
    public static double ColumnsWidth(double total, IReadOnlyList<double?> fixedWidths, int first, int span)
    {
        if (fixedWidths.Count == 0)
        {
            return total;
        }

        double star = Math.Max(total - fixedWidths.Sum(width => width ?? 0), 0);
        int last = Math.Min(first + Math.Max(span, 1), fixedWidths.Count);
        double under = 0;
        for (int at = Math.Max(first, 0); at < last; at++)
        {
            under += fixedWidths[at] ?? star;
        }

        return under;
    }

    /// <summary>The width the chip's words may take: the page's width less the other header parts and the chip's own padding. It never depends on the chip's present width, so the fit cannot loop.</summary>
    public static double RoomFor(double pageWidth, double otherParts, double chipPadding) => pageWidth - otherParts - chipPadding;
}
