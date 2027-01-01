using System.Text.RegularExpressions;

namespace DinoReader.Core;

/// <summary>
/// The pure parts of a picture + text book (Slice 98, Decision 102): pictures in natural file-name order (<c>1, 2, 10</c>)
/// and the page layout. A page without a picture is not an error: it reads as text. A picture + text page is a
/// <see cref="StoryPage"/> with an <see cref="StoryPage.ImageFile"/> and <see cref="StoryPage.Text"/> but no <see cref="StoryPage.Lines"/>.
/// </summary>
public static partial class PictureTextBook
{
    private const double LineEpsilon = 0.01;
    private const double CutTolerance = 1; // dp

    /// <summary>The most of the visible picture the text panel may cover with the phone upright (Slice 122), its bottom margin included (the drop shadow is not counted).</summary>
    public const double PanelHeightShare = 0.30;

    /// <summary>How many whole lines fit in a card of <paramref name="viewportHeight"/> with <paramref name="verticalPadding"/> of space above the first one.</summary>
    public static int VisibleLines(double viewportHeight, double lineHeight, double verticalPadding)
    {
        if (lineHeight <= 0)
        {
            return 0;
        }

        return (int)Math.Floor((viewportHeight - verticalPadding) / lineHeight + LineEpsilon);
    }

    /// <summary>How many whole lines of the measured text fit a viewport of <paramref name="viewportHeight"/> with <paramref name="verticalPadding"/> above the first, whichever line is first (the tallest run of lines
    /// counts, so every window fits); at least one.</summary>
    public static int FitLines(TextLines lines, double viewportHeight, double verticalPadding)
    {
        int fit = 1;
        while (fit < lines.Count && verticalPadding + lines.TallestRun(fit + 1) <= viewportHeight + LineEpsilon)
        {
            fit++;
        }

        return fit;
    }

    /// <summary>The frame a picture of <paramref name="pictureAspect"/> (width over height) is drawn in so it covers an area of <paramref name="areaWidth"/> x <paramref name="areaHeight"/> and is cropped from
    /// the bottom (Slice 174, mock Batch 37): the books' art keeps its lower part free for words, so the top always stays. Centred sideways, flush with the top. An unknown shape fills the area as it is.</summary>
    public static (double X, double Y, double Width, double Height) CoverFromTop(double areaWidth, double areaHeight, double pictureAspect)
    {
        if (areaWidth <= 0 || areaHeight <= 0 || pictureAspect <= 0)
        {
            return (0, 0, Math.Max(0, areaWidth), Math.Max(0, areaHeight));
        }

        bool widthBound = areaWidth / areaHeight >= pictureAspect;
        double width = widthBound ? areaWidth : areaHeight * pictureAspect;
        double height = widthBound ? areaWidth / pictureAspect : areaHeight;
        return ((areaWidth - width) / 2, 0, width, height);
    }

    /// <summary>The upright card's height for <paramref name="wholeLines"/> lines (Slice 174), used by a page with no picture (Slice 189): <paramref name="verticalPadding"/> above the first line plus that many real lines (the tallest run when the lines are measured, else
    /// <paramref name="estimatedPitch"/> each); a page of fewer lines is as tall as its text.</summary>
    public static double CardHeightFor(int wholeLines, TextLines? lines, double estimatedPitch, double verticalPadding)
    {
        if (lines is { Count: > 0 })
        {
            return verticalPadding + lines.TallestRun(Math.Min(wholeLines, lines.Count));
        }

        return verticalPadding + wholeLines * estimatedPitch;
    }

    /// <summary>The upright card's height (Slice 189, mock Batch 37 frame 91): never more than <see cref="PanelHeightShare"/> of <paramref name="pictureHeight"/> with the <paramref name="bottomInset"/> under the card counted, and a whole
    /// number of lines of it: <paramref name="verticalPadding"/> above the first line plus the lines that fit (the tallest run when the lines are measured, else <paramref name="estimatedPitch"/> each), at least one. A page whose text is
    /// shorter than that is as tall as its text.</summary>
    public static double UprightCardHeight(double pictureHeight, double bottomInset, TextLines? lines, double estimatedPitch, double verticalPadding)
    {
        double cap = Math.Max(0, PanelHeightShare * pictureHeight - bottomInset);
        return WholeLinesHeight(cap, lines, estimatedPitch, verticalPadding); // the one rule, shared with the sideways and stacked cards (Slice 750 E1)
    }

    /// <summary>The height of the scrolling area of a card that takes <paramref name="availableHeight"/> of the page and is not capped by the picture (the sideways and stacked cards, Slice 740): <paramref name="verticalPadding"/> above the
    /// first line plus the whole lines that fit (the tallest run when the lines are measured, else <paramref name="estimatedPitch"/> each), at least one. A text shorter than that is as tall as its lines.</summary>
    public static double WholeLinesHeight(double availableHeight, TextLines? lines, double estimatedPitch, double verticalPadding)
    {
        if (lines is { Count: > 0 })
        {
            return verticalPadding + lines.TallestRun(FitLines(lines, availableHeight, verticalPadding));
        }

        return verticalPadding + Math.Max(1, VisibleLines(availableHeight, estimatedPitch, verticalPadding)) * estimatedPitch;
    }

    /// <summary>The space the scroll counts above the first line when the card's padding is the label's margin inside the scroll (the upright card, Slice 750 E1): the padding's top. Every offset, the fit and the cut test count it.</summary>
    public static double ScrollPadWhenOnLabel(double paddingTop) => paddingTop;

    /// <summary>The fade over the upright card's top edge (Slice 750 E1): solid over the whole <paramref name="paddingTop"/>, where the end of the line above lies when the card rests on a line, then clear over
    /// <paramref name="softEnd"/> more. <c>SolidShare</c> is the part of <c>Height</c> that is solid.</summary>
    public static (double Height, float SolidShare) TopFadeShape(double paddingTop, double softEnd) => (paddingTop + softEnd, (float)(paddingTop / (paddingTop + softEnd)));

    /// <summary>The height of the scrolling area of a card whose padding stays on the Border around it (the sideways and stacked cards, Slice 750 E1): the padding is taken off <paramref name="cardHeight"/> first and the scroll
    /// counts none above its first line (<c>_scrollPad</c> is 0), so the Border's padding shows on all four sides and a whole number of lines fills what is left.</summary>
    public static double WholeLinesHeightInPaddedCard(double cardHeight, double verticalPadding, TextLines? lines, double estimatedPitch) =>
        WholeLinesHeight(cardHeight - verticalPadding, lines, estimatedPitch, 0);

    /// <summary>Slice 802: whether a card's view is laid out at its height cap, so what it shows now is what the reader sees: its height is the smaller of <paramref name="cap"/> and its <paramref name="content"/>, within
    /// <see cref="CapToleranceDp"/>. Anything else is a height layout has not applied yet (over a lowered cap, or under a raised one). A view with no cap (infinity) is always at it.</summary>
    public static bool CardIsAtItsCap(double height, double cap, double content) =>
        double.IsPositiveInfinity(cap) || Math.Abs(height - Math.Min(cap, content)) <= CapToleranceDp;

    private const double CapToleranceDp = 1;

    /// <summary>The first line the card shows so that the sentence starting on <paramref name="startLine"/> is in view (Slice 171): that line at the top, but never so far down that the card is left
    /// part empty at the end of the text. A sentence longer than the card keeps its start in view.</summary>
    public static int TopLineFor(int startLine, int totalLines, int visibleLines)
    {
        int lastTop = Math.Max(0, totalLines - Math.Max(1, visibleLines));
        return Math.Clamp(startLine, 0, lastTop);
    }

    /// <summary>Where the scroll should go (dp from the top of the text) to show the sentence that begins at <paramref name="startOffset"/> of the text: the Y of its first line, which puts that line
    /// <paramref name="verticalPadding"/> below the top of the viewport (the label's own margin), so the line above is out of view apart from its trailing space. The first word counts, not leading blanks.</summary>
    public static double ScrollTargetFor(TextLines lines, string text, int startOffset, double viewportHeight, double verticalPadding)
    {
        if (lines.Count == 0)
        {
            return 0;
        }

        int startLine = lines.LineOf(FirstInk(text, startOffset));
        int visible = FitLines(lines, viewportHeight, verticalPadding);
        double target = RestingTop(lines, TopLineFor(startLine, lines.Count, visible));
        if (!CutsLetters(lines, VisibleBottom(target, viewportHeight, verticalPadding)))
        {
            return target;
        }

        // One taller line makes the window at this line shorter than the card (Slice 750 E2): take the nearest top of a line whose window cuts no letters and still shows the whole first line of the sentence.
        double lastOffset = lines.Bottom(lines.Count - 1) - viewportHeight + verticalPadding;
        double? safe = RestingOffsets(lines, viewportHeight, verticalPadding, lastOffset, topsOnly: true)
            .Where(offset => !CutsLetters(lines, VisibleBottom(offset, viewportHeight, verticalPadding))
                && RestingTop(lines, startLine) >= offset && lines.Bottom(startLine) <= VisibleBottom(offset, viewportHeight, verticalPadding))
            .Cast<double?>()
            .MinBy(offset => Math.Abs(offset!.Value - target));
        return safe ?? target;
    }

    /// <summary>Where a card rests with <paramref name="line"/> first (Slice 750 E1): its top rounded up to a whole dp, so the card never starts a hair above it (a 1 dp sliver of the line above shows when the screen rounds down). Only the blank above the letters is given up.</summary>
    public static double RestingTop(TextLines lines, int line) => Math.Ceiling(lines.Top(line) - LineEpsilon);

    // Every top a card may rest on (the top of a real line), then the places that put a line's bottom on the card's bottom edge: the fallback when no top is free of a cut. Each clamped to 0..lastOffset.
    private static IEnumerable<double> RestingOffsets(TextLines lines, double viewportHeight, double verticalPadding, double lastOffset, bool? topsOnly = null)
    {
        double last = Math.Max(0, lastOffset);
        IEnumerable<double> tops = Enumerable.Range(0, lines.Count).Select(line => Math.Clamp(RestingTop(lines, line), 0, last));
        IEnumerable<double> bottoms = Enumerable.Range(0, lines.Count).Select(line => Math.Clamp(lines.Bottom(line) - viewportHeight + verticalPadding, 0, last));
        return (topsOnly switch { true => tops, false => bottoms, null => tops.Concat(bottoms) }).Append(last);
    }

    /// <summary>The bottom edge of what the card shows, in dp from the top of the text (Slice 706): the viewport's bottom less <paramref name="verticalPadding"/>, the label's margin above the text.</summary>
    public static double VisibleBottom(double scrollY, double viewportHeight, double verticalPadding) => scrollY + viewportHeight - verticalPadding;

    /// <summary>The line the card's bottom <paramref name="edge"/> (<see cref="VisibleBottom"/>) runs through (Slice 706), or null when it falls between lines or past the text. An edge within
    /// <see cref="CutTolerance"/> of a line's top or bottom is not a cut: it hides no part of a letter.</summary>
    public static int? CutLine(TextLines lines, double edge)
    {
        for (int line = 0; line < lines.Count; line++)
        {
            if (lines.Top(line) + CutTolerance < edge && edge < lines.Bottom(line) - CutTolerance)
            {
                return line;
            }
        }

        return null;
    }

    /// <summary>How far (dp) an edge may reach into a line before it runs through its letters (Slice 706): less shows only the blank above them. The one threshold, for the settle and for the Debug log's verdict.</summary>
    public const double BlankAboveLetters = 3;

    /// <summary>Whether the card's bottom <paramref name="edge"/> runs through the letters of a line, not only the blank above them.</summary>
    public static bool CutsLetters(TextLines lines, double edge) => CutLine(lines, edge) is { } line && edge - lines.Top(line) > BlankAboveLetters;

    /// <summary>Where a card left at <paramref name="scrollY"/> by hand settles (Slice 706): where it is when its bottom edge cuts no letters or it is at the start or the end of the text, else the nearest offset
    /// (0 to <paramref name="lastOffset"/>) whose bottom edge falls between two lines.</summary>
    public static double SettleTarget(TextLines lines, double scrollY, double viewportHeight, double verticalPadding, double lastOffset)
    {
        double last = Math.Max(0, lastOffset);
        double from = Math.Clamp(scrollY, 0, last);
        bool atAnEnd = from < CutTolerance || last - from < CutTolerance;
        if (atAnEnd || !Cuts(from))
        {
            return from;
        }

        // A top of a real line first (Slice 750 E1: nothing of the line above shows); a place that only puts a line's bottom on the edge when no top is free of a cut (lines of very different heights).
        double? nearest = RestingOffsets(lines, viewportHeight, verticalPadding, last, topsOnly: true)
            .Where(offset => !Cuts(offset))
            .Cast<double?>()
            .MinBy(offset => Math.Abs(offset!.Value - from))
            ?? RestingOffsets(lines, viewportHeight, verticalPadding, last, topsOnly: false)
                .Where(offset => !Cuts(offset))
                .Cast<double?>()
                .MinBy(offset => Math.Abs(offset!.Value - from));
        return nearest ?? from;

        bool Cuts(double offset) => CutsLetters(lines, VisibleBottom(offset, viewportHeight, verticalPadding));
    }

    /// <summary>The offset of the first character at or after <paramref name="from"/> that is not white space (a sentence that starts with a space or a line break begins at its first word).</summary>
    public static int FirstInk(string text, int from)
    {
        int at = Math.Clamp(from, 0, text.Length);
        while (at < text.Length && char.IsWhiteSpace(text[at]))
        {
            at++;
        }

        return at < text.Length ? at : Math.Clamp(from, 0, Math.Max(0, text.Length - 1));
    }

    [GeneratedRegex(@"\d+")]
    private static partial Regex DigitRun();

    /// <summary>The paths sorted by file name with digit runs compared as numbers (<c>2.jpg</c> before <c>10.jpg</c>),
    /// ignoring case; the sort is stable.</summary>
    public static IReadOnlyList<string> SortNaturally(IEnumerable<string> paths) =>
        paths.OrderBy(p => Path.GetFileName(p), NaturalComparer.Instance).ToList();

    /// <summary>Whether the story page is a picture + text page (a picture and its own text, no recognised lines).</summary>
    public static bool IsPictureText(StoryPage page) =>
        page.ImageFile is not null && !string.IsNullOrWhiteSpace(page.Text) && page.Lines is not { Count: > 0 };

    /// <summary>Whether the pages are drawn side by side: at least one is a picture + text page. A book that mixes pages stays in
    /// this layout (a picture-only page shows its picture, a text-only page its text); a book whose pictures all carry line boxes
    /// or all lack text keeps the scanned-page layout.</summary>
    public static bool IsPictureTextBook(IReadOnlyList<StoryPage> pages) => pages.Any(IsPictureText);

    private sealed class NaturalComparer : IComparer<string?>
    {
        public static readonly NaturalComparer Instance = new();

        public int Compare(string? x, string? y)
        {
            string left = x ?? string.Empty;
            string right = y ?? string.Empty;
            int at = 0;
            int other = 0;
            while (at < left.Length && other < right.Length)
            {
                int result = CompareNext(left, ref at, right, ref other);
                if (result != 0)
                {
                    return result;
                }
            }

            return (left.Length - at).CompareTo(right.Length - other);
        }

        private static int CompareNext(string left, ref int at, string right, ref int other)
        {
            if (char.IsDigit(left[at]) && char.IsDigit(right[other]))
            {
                return CompareNumbers(left, ref at, right, ref other);
            }

            int result = char.ToUpperInvariant(left[at]).CompareTo(char.ToUpperInvariant(right[other]));
            at++;
            other++;
            return result;
        }

        private static int CompareNumbers(string left, ref int at, string right, ref int other)
        {
            string a = DigitRun().Match(left, at).Value.TrimStart('0');
            string b = DigitRun().Match(right, other).Value.TrimStart('0');
            at += DigitRun().Match(left, at).Length;
            other += DigitRun().Match(right, other).Length;
            int byLength = a.Length.CompareTo(b.Length);
            return byLength != 0 ? byLength : string.CompareOrdinal(a, b);
        }
    }
}

/// <summary>What a caption card left mid-line by hand does next (<see cref="CaptionSettle.Next"/>).</summary>
public enum SettleStep
{
    /// <summary>No hand moved the card since it last came to rest.</summary>
    None,

    /// <summary>A finger is on the card, or it still moves: ask again a moment later.</summary>
    Wait,

    /// <summary>Scroll to the target now, then ask again.</summary>
    Move,

    /// <summary>The card is at rest where it should be.</summary>
    Rest,

    /// <summary>The scroll never moved the card: left where it is.</summary>
    GaveUp,
}

/// <summary>
/// When a caption card dragged or flung by hand may settle on whole lines (Slice 706), apart from any view so it can be tested: only with the finger up and the card still for <see cref="QuietMs"/>.
/// The settling scroll is the app's own; a touch during it makes the movement the hand's again, and the card settles once more after that.
/// </summary>
public sealed class CaptionSettle
{
    /// <summary>How long the card must be still before it settles (a fling's last steps come further apart).</summary>
    public const long QuietMs = 150;

    private const double Reached = 1; // dp
    private const int MostTries = 3;

    private long _movedAt;
    private int _tries;

    /// <summary>A hand moved the card and it has not come to rest yet.</summary>
    public bool Pending { get; private set; }

    /// <summary>The settling scroll is running.</summary>
    public bool Moving { get; private set; }

    /// <summary>The card moved. True when the movement is the settling scroll's own, so it is not the hand's; <paramref name="byHand"/> is what the view makes of any other movement.</summary>
    public bool Scrolled(long now, bool touched, bool byHand)
    {
        _movedAt = now;
        _tries = 0;
        if (Moving && !touched)
        {
            return true;
        }

        Moving = false;
        Pending |= touched || byHand;
        return false;
    }

    /// <summary>The story scrolls the card itself: nothing is left to settle.</summary>
    public void Cancel()
    {
        Pending = false;
        Moving = false;
        _tries = 0;
    }

    /// <summary>The next step for a card at <paramref name="scrollY"/> whose settled position is <paramref name="target"/>.</summary>
    public SettleStep Next(long now, bool touched, double scrollY, double target)
    {
        if (!Pending)
        {
            return SettleStep.None;
        }

        if (touched || now - _movedAt < QuietMs)
        {
            Moving &= !touched;
            return SettleStep.Wait;
        }

        bool there = Math.Abs(target - scrollY) < Reached;
        if (there || _tries == MostTries)
        {
            Cancel();
            return there ? SettleStep.Rest : SettleStep.GaveUp;
        }

        _tries++;
        _movedAt = now;
        Moving = true;
        return SettleStep.Move;
    }
}

/// <summary>Where the fingers now on the screen went down (Slice 706), by pointer id, so only a finger that is still down can hold the caption card.</summary>
public sealed class FingersOnScreen
{
    private readonly Dictionary<int, (float X, float Y)> _down = [];

    public bool Any => _down.Count > 0;

    public void Down(int id, float x, float y) => _down[id] = (x, y);

    public void Lift(int id) => _down.Remove(id);

    public void Clear() => _down.Clear();

    /// <summary>A finger that is still down went down inside this box.</summary>
    public bool AnyIn(float left, float top, float width, float height) =>
        _down.Values.Any(at => at.X >= left && at.X < left + width && at.Y >= top && at.Y < top + height);
}
