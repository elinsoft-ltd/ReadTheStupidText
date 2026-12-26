namespace DinoReader.Core;

/// <summary>
/// Slice 596: how far a book is, as the shelf shows it: whole steps of 5% (47% shows 45%), 0 and 100 exact, and the clock wedge that lights a dark cover clockwise from 12 o'clock. The clock never mirrors.
/// </summary>
public static class CoverProgress
{
    public const int Step = 5;
    public const int Full = 100;

    // The last step before a book is ready: every byte is here but the book is still being put on the shelf, and a cover is only all bright when the book opens.
    private const int LastBeforeReady = Full - Step;

    // A fraction like 0.35 is stored a hair under its value; without this it would show the step below.
    private const double Hair = 1e-9;

    /// <summary>The percent shown for a 0..1 fraction: floored to <see cref="Step"/>.</summary>
    public static int Percent(double fraction) => (int)Math.Floor((Math.Clamp(fraction, 0, 1) * Full / Step) + Hair) * Step;

    /// <summary>The percent of a book that is not on the shelf yet: as <see cref="Percent"/>, and never 100.</summary>
    public static int Arriving(double fraction) => Math.Min(LastBeforeReady, Percent(fraction));

    /// <summary>
    /// The part of a <paramref name="width"/> by <paramref name="height"/> cover that is still dark at <paramref name="percent"/>: a polygon from the middle, out along the hand of the clock, over the corners not reached yet, back to 12 o'clock.
    /// Empty when nothing is dark.
    /// </summary>
    public static IReadOnlyList<(double X, double Y)> DarkPart(int percent, double width, double height)
    {
        if (percent >= Full || width <= 0 || height <= 0)
        {
            return [];
        }

        if (percent <= 0)
        {
            return [(0, 0), (width, 0), (width, height), (0, height)];
        }

        double angle = 2 * Math.PI * percent / Full;
        List<(double X, double Y)> points = [(width / 2, height / 2), EdgeAt(angle, width, height)];
        points.AddRange(CornersClockwise(width, height).Where(corner => corner.Angle > angle).Select(corner => (corner.X, corner.Y)));
        points.Add((width / 2, 0));
        return points;
    }

    // Where the hand at `angle` (clockwise from 12) meets the edge of the cover.
    private static (double X, double Y) EdgeAt(double angle, double width, double height)
    {
        double dx = Math.Sin(angle);
        double dy = -Math.Cos(angle);
        double toSide = Math.Abs(dx) < Hair ? double.MaxValue : width / 2 / Math.Abs(dx);
        double toTop = Math.Abs(dy) < Hair ? double.MaxValue : height / 2 / Math.Abs(dy);
        double length = Math.Min(toSide, toTop);
        return ((width / 2) + (dx * length), (height / 2) + (dy * length));
    }

    private static IEnumerable<(double X, double Y, double Angle)> CornersClockwise(double width, double height)
    {
        double first = Math.Atan2(width, height); // the top right corner, as the hand's angle
        yield return (width, 0, first);
        yield return (width, height, Math.PI - first);
        yield return (0, height, Math.PI + first);
        yield return (0, 0, (2 * Math.PI) - first);
    }
}
