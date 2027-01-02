namespace DinoReader.Core;

/// <summary>
/// The font size of a one-line label whose words are wider than its column (Slice 704e E4, Slice 750 T2): a label that fits keeps its full size, a wider one shrinks in proportion, and none shrinks below
/// <see cref="FloorShare"/> of the full size (a long word in a narrow column, such as Turkish or German on a 320 dp phone at a large font scale, would otherwise get unreadably small); below that the label's own tail truncation applies.
/// The side menu's names have their own rule, <see cref="RailFit"/> (Slice 821). Pure, so the shrink is unit-tested; the app measures the label and applies the result.
/// </summary>
public static class LabelFit
{
    /// <summary>The smallest share of the full size a label shrinks to.</summary>
    public const double FloorShare = 0.75;

    /// <summary>The room kept free in the column: glyph widths do not scale exactly with the size.</summary>
    public const double DefaultSpare = 1;

    /// <summary>The lines a side-menu name may take (Slice 821).</summary>
    public const int RailLines = 2;

    /// <summary>The width <paramref name="line"/> is really drawn with at <paramref name="size"/>, with (<paramref name="followSystem"/>) or without the system's text size on top; 0 = not known yet.</summary>
    public delegate double LineWidth(string line, double size, bool followSystem);

    /// <summary>
    /// The decision for one side-menu row (Slice 821): whether the inputs were known, whether the key hint is drawn, the label's font size, and whether the system's text size applies on top of it. When it does not,
    /// <see cref="FontSize"/> is the size as drawn, so it can be above the full size.
    /// </summary>
    public readonly record struct RailFitResult(bool Known, bool ShowHint, double FontSize, bool FollowSystem);

    /// <summary>
    /// Slice 821: the whole fit of one side-menu row, from widths measured on the attached label AT the size in question, never from a share of another size: Windows, Android and iOS enlarge small text more than large text, so with the
    /// system's text size on top a smaller font hardly narrows a word (Windows at 225%: 16 to 13.7 is 15% smaller, the word only 6% narrower).
    /// A name that fits at <paramref name="full"/> size keeps it and follows the system. One that does not fit is drawn at the largest size at which it fits, chosen without the system's scale, where the width does follow the size: so some size
    /// always fits and no word breaks in the middle. <paramref name="labelRoom"/> is the label's current column width, seen while the hint was (<paramref name="hintShown"/>) or was not drawn; <paramref name="hintWidth"/> the hint's own
    /// width, remembered from when it was visible. A 0 means "not known yet", never "fits": the result is then not <see cref="RailFitResult.Known"/> and the caller fits again when the views get their sizes.
    /// The hint is drawn only when the name fits beside it at <see cref="FloorShare"/> of its drawn size.
    /// </summary>
    public static RailFitResult RailFit(double full, string? text, double labelRoom, bool hasHint, bool hintShown, double hintWidth, double hintGap, LineWidth measure)
    {
        var unknown = new RailFitResult(false, hintShown, full, true);
        if (!(full > 0) || !(labelRoom > DefaultSpare) || string.IsNullOrWhiteSpace(text) || (hasHint && !(hintWidth > 0)))
        {
            return unknown;
        }

        double need = RailNeed(text, line => measure(line, full, true));
        if (!(need > 0))
        {
            return unknown;
        }

        double hintSpace = hasHint ? hintWidth + hintGap : 0;
        double withHint = (hintShown ? labelRoom : labelRoom - hintSpace) - DefaultSpare;
        bool show = hasHint && need * FloorShare <= withHint;
        double room = show ? withHint : withHint + hintSpace;
        return need <= room ? new RailFitResult(true, show, full, true) : new RailFitResult(true, show, WholeWordSize(full, text, room, measure), false);
    }

    /// <summary>The narrowest column <paramref name="text"/> needs so that it wraps to at most <see cref="RailLines"/> lines with every word whole: every place a line can end is tried, each line measured as it is drawn.</summary>
    public static double RailNeed(string text, Func<string, double> width)
    {
        string[] words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        double need = width(text);
        for (int first = 1; first < words.Length; first++)
        {
            need = Math.Min(need, Math.Max(width(string.Join(' ', words[..first])), width(string.Join(' ', words[first..]))));
        }

        return need;
    }

    // The largest size (in tenths) at which the name, drawn without the system's scale, measures no wider than the room. The share is only the first guess; each guess is measured and a too wide one goes at least a tenth down.
    private static double WholeWordSize(double full, string text, double room, LineWidth measure) =>
        SizeForNeed(full, size => RailNeed(text, line => measure(line, size, false)), room);

    /// <summary>
    /// Slice 830 part B batch 4 (H2): the fit of one key word (Delete, OK) that must stay on one line: full size and the system's scale when it measures no wider than <paramref name="room"/>, else the largest size at which it does,
    /// drawn without the system's scale. Measured on the attached key at the size in question, never estimated from letter shares. A width of 0 (not attached yet) is "not known": the result is then not <see cref="RailFitResult.Known"/>.
    /// </summary>
    public static RailFitResult LineFit(double full, string? text, double room, LineWidth measure)
    {
        var unknown = new RailFitResult(false, false, full, true);
        if (!(full > 0) || !(room > 0) || string.IsNullOrWhiteSpace(text))
        {
            return unknown;
        }

        double need = measure(text, full, true);
        if (!(need > 0))
        {
            return unknown;
        }

        return need <= room ? new RailFitResult(true, false, full, true) : new RailFitResult(true, false, SizeForNeed(full, size => measure(text, size, false), room), false);
    }

    private static double SizeForNeed(double full, Func<double, double> needAt, double room)
    {
        double plain = needAt(full);
        double size = plain > 0 ? Tenths(full * room / plain) : full;
        for (double need = needAt(size); need > room && size > SmallestSize; need = needAt(size))
        {
            size = Math.Max(SmallestSize, Math.Min(Tenths(size * room / need), Tenths(size - SizeStep / 2)));
        }

        return Math.Max(size, SmallestSize);
    }

    private const double SizeStep = 0.1;
    private const double SmallestSize = 1; // never met in a real column (the longest name is then about 12 wide); it only ends the search

    private static double Tenths(double size) => Math.Floor(size * 10) / 10;

    /// <summary>
    /// The size for a label whose text is <paramref name="natural"/> wide at <paramref name="full"/> size in a column <paramref name="room"/> wide. The full size when the text fits, when nothing was measured yet
    /// (natural or room not above 0) or when it is not a size; else the proportional size, rounded down to 0.1, and never below <see cref="FloorShare"/> of the full size.
    /// </summary>
    public static double SizeFor(double full, double natural, double room, double spare = DefaultSpare)
    {
        return SizeOne(full, natural, room, spare);
    }

    /// <summary>Slice 830 F4: the clear gap, in dp, between two neighbouring names of the bottom bar.</summary>
    public const double BarGap = 6;

    /// <summary>
    /// Slice 830 F4: the one size every name of the bottom bar is drawn at. Each name must fit its own column with <paramref name="gap"/> left over, so two neighbours never touch; when any name needs
    /// less than the full size, all names take the smallest of those sizes (the same factor), never dots and never a hidden name. Names that all fit keep <paramref name="full"/>.
    /// <paramref name="naturals"/> and <paramref name="rooms"/> pair up by position; a pair with no measure (0 or less) asks for nothing.
    /// </summary>
    public static double BarSize(double full, IReadOnlyList<double> naturals, IReadOnlyList<double> rooms, double gap = BarGap)
    {
        double size = full;
        for (int i = 0; i < Math.Min(naturals.Count, rooms.Count); i++)
        {
            size = Math.Min(size, SizeOne(full, naturals[i], rooms[i] - gap, DefaultSpare));
        }

        return size;
    }

    private static double SizeOne(double full, double natural, double room, double spare)
    {
        if (!(full > 0) || !(natural > 0) || !(room > 0) || natural <= room)
        {
            return full;
        }

        double proportional = Math.Floor(full * Math.Max(0, room - spare) / natural * 10) / 10;
        return Math.Max(proportional, Math.Floor(full * FloorShare * 10) / 10);
    }
}
