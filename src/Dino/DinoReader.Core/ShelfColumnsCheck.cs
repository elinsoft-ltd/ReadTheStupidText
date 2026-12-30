using System.Globalization;

namespace DinoReader.Core;

/// <summary>One cover's frame in dp, in the native list's own coordinates (Slice 753).</summary>
public readonly record struct CoverFrame(double Left, double Top, double Width, double Height);

/// <summary>
/// Slice 753: the pure rule of the Debug hook <c>shelf-columns</c>. The hook reads every cover's frame from the native list; this class judges them: two rows or more, one width, one left edge per column
/// (a last row that is not full holds the first columns, in a right-to-left shelf the last ones), one gap between neighbours, all within <see cref="ColumnTolerance"/>.
/// <see cref="Combine"/> joins two reads of one list (the second after a scroll) so a phone that shows fewer than two rows can still be judged.
/// </summary>
public static class ShelfColumnsCheck
{
    /// <summary>How far, in dp, two edges or gaps may differ and still count as one.</summary>
    public const double ColumnTolerance = 1;

    /// <summary>How far, in dp, two reads of one frame may differ and still be the same frames (the list stopped moving).</summary>
    public const double SteadyTolerance = 0.5;

    /// <summary>The fewest rows of covers the rule needs to compare.</summary>
    public const int MinRows = 2;

    /// <summary>Rows top to bottom: a cover starts a new row when its top is more than half a cover below the first top of the row.</summary>
    public static List<List<CoverFrame>> RowsOf(IReadOnlyList<CoverFrame> frames)
    {
        List<List<CoverFrame>> rows = [];
        foreach (CoverFrame frame in frames.OrderBy(f => f.Top).ThenBy(f => f.Left))
        {
            if (rows.Count > 0 && frame.Top - rows[^1][0].Top <= frame.Height / 2)
            {
                rows[^1].Add(frame);
            }
            else
            {
                rows.Add([frame]);
            }
        }

        return rows;
    }

    /// <summary>True when the covers hold fewer rows than the rule needs, so a second read after a scroll is worth taking.</summary>
    public static bool NeedsMoreRows(IReadOnlyList<CoverFrame> frames) => RowsOf(frames).Count < MinRows;

    /// <summary>The verdict: null when the covers are in line, else what is wrong. Every cover has the first cover's width; every cover of a column has the first one's left edge;
    /// every gap between neighbours in a row is <paramref name="gap"/>. All within <see cref="ColumnTolerance"/>.</summary>
    public static string? Judge(IReadOnlyList<CoverFrame> frames, double gap, int span, bool rtl)
    {
        List<List<CoverFrame>> rows = RowsOf(frames);
        if (rows.Count < MinRows)
        {
            return $"fewer than two rows ({rows.Count}, {frames.Count} covers)";
        }

        if (WidthProblem(frames) is { } wide)
        {
            return wide;
        }

        Dictionary<int, List<double>> lefts = [];
        for (int r = 0; r < rows.Count; r++)
        {
            if (RowProblem(rows[r], r + 1, gap, span, rtl, lefts) is { } problem)
            {
                return problem;
            }
        }

        return ColumnProblem(lefts);
    }

    /// <summary>The frames as one log field: <c>left,top,width,height;...</c>, one decimal at most, always with a dot, whatever the phone's language.</summary>
    public static string Describe(IReadOnlyList<CoverFrame> frames) =>
        string.Join(';', frames.Select(f => string.Create(CultureInfo.InvariantCulture, $"{f.Left:0.#},{f.Top:0.#},{f.Width:0.#},{f.Height:0.#}")));

    /// <summary>True when both reads hold the same frames (the same count, every number within <see cref="SteadyTolerance"/>).</summary>
    public static bool SameFrames(IReadOnlyList<CoverFrame> a, IReadOnlyList<CoverFrame> b) =>
        a.Count == b.Count && a.Zip(b).All(pair => Close(pair.First.Left, pair.Second.Left, SteadyTolerance) && Close(pair.First.Top, pair.Second.Top, SteadyTolerance)
            && Close(pair.First.Width, pair.Second.Width, SteadyTolerance) && Close(pair.First.Height, pair.Second.Height, SteadyTolerance));

    /// <summary>
    /// Joins two reads of one list. <paramref name="scrolled"/> is how far, in dp, the list moved down between them (up is negative), so a cover that was at <c>Top</c> in the second read was at <c>Top + scrolled</c>
    /// in the first one's coordinates. A cover in both reads (same left and top within <see cref="ColumnTolerance"/> once corrected) is kept once.
    /// </summary>
    public static IReadOnlyList<CoverFrame> Combine(IReadOnlyList<CoverFrame> first, IReadOnlyList<CoverFrame> second, double scrolled)
    {
        List<CoverFrame> all = [.. first];
        foreach (CoverFrame frame in second)
        {
            CoverFrame moved = frame with { Top = frame.Top + scrolled };
            if (!first.Any(seen => Close(seen.Left, moved.Left, ColumnTolerance) && Close(seen.Top, moved.Top, ColumnTolerance)))
            {
                all.Add(moved);
            }
        }

        return all;
    }

    private static bool Close(double a, double b, double tolerance) => Math.Abs(a - b) <= tolerance;

    private static string? WidthProblem(IReadOnlyList<CoverFrame> frames)
    {
        double width = frames.Where(f => f.Width > 0).Select(f => f.Width).FirstOrDefault(); // a cover not yet drawn (width 0) must not make every later one read as different
        foreach (CoverFrame frame in frames)
        {
            if (frame.Width > 0 && !Close(frame.Width, width, ColumnTolerance))
            {
                return string.Create(CultureInfo.InvariantCulture, $"covers differ in width: {width:0.#} and {frame.Width:0.#}");
            }
        }

        return null;
    }

    // One row: not more covers than columns, one gap between neighbours; its left edges go into the column they belong to (a short row holds the first columns, in right-to-left the last ones).
    private static string? RowProblem(List<CoverFrame> unsorted, int number, double gap, int span, bool rtl, Dictionary<int, List<double>> lefts)
    {
        List<CoverFrame> row = [.. unsorted.OrderBy(f => f.Left)];
        if (row.Count > span)
        {
            return $"row {number} holds {row.Count} covers for {span} columns";
        }

        for (int i = 0; i < row.Count; i++)
        {
            int column = rtl ? span - row.Count + i : i;
            if (!lefts.TryGetValue(column, out List<double>? edges))
            {
                lefts[column] = edges = [];
            }

            edges.Add(row[i].Left);
            double between = i > 0 ? row[i].Left - (row[i - 1].Left + row[i - 1].Width) : gap;
            if (!Close(between, gap, ColumnTolerance))
            {
                return string.Create(CultureInfo.InvariantCulture, $"gap in row {number} is {between:0.#}, wanted {gap:0.#}");
            }
        }

        return null;
    }

    private static string? ColumnProblem(Dictionary<int, List<double>> lefts)
    {
        foreach ((int column, List<double> edges) in lefts.OrderBy(pair => pair.Key))
        {
            if (edges.Max() - edges.Min() > ColumnTolerance)
            {
                return string.Create(CultureInfo.InvariantCulture, $"column {column + 1} left edges differ: {edges.Min():0.#} to {edges.Max():0.#}");
            }
        }

        return null;
    }
}
