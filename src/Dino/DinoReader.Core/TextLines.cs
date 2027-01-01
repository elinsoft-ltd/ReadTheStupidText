namespace DinoReader.Core;

/// <summary>
/// The lines of a block of wrapped text as the platform laid it out (Slice 171): each line's top and bottom (dp, from the top of the text) and the offset of its first character.
/// Read from the real label, so wrapping, mixed scripts and fallback fonts are the screen's own.
/// </summary>
public sealed class TextLines
{
    private readonly double[] _tops;
    private readonly double[] _bottoms;
    private readonly int[] _starts;

    public TextLines(IReadOnlyList<double> tops, IReadOnlyList<double> bottoms, IReadOnlyList<int> starts)
    {
        if (tops.Count != bottoms.Count || tops.Count != starts.Count)
        {
            throw new ArgumentException("Every line needs a top, a bottom and a start.");
        }

        _tops = [.. tops];
        _bottoms = [.. bottoms];
        _starts = [.. starts];
    }

    public int Count => _tops.Length;

    public double Top(int line) => _tops[Math.Clamp(line, 0, Count - 1)];

    public double Bottom(int line) => _bottoms[Math.Clamp(line, 0, Count - 1)];

    /// <summary>The height of the whole text.</summary>
    public double Height => Count == 0 ? 0 : _bottoms[^1] - _tops[0];

    /// <summary>The average line height.</summary>
    public double Pitch => Count == 0 ? 0 : Height / Count;

    /// <summary>The line holding the character at <paramref name="offset"/> (the last line for an offset past the end).</summary>
    public int LineOf(int offset)
    {
        int found = Array.BinarySearch(_starts, offset);
        int line = found >= 0 ? found : ~found - 1;
        return Math.Clamp(line, 0, Math.Max(0, Count - 1));
    }

    /// <summary>Slice 802: the lines corrected to the height the label really draws (<paramref name="drawnHeight"/>, without its insets). A copy of the layout (iOS TextKit) can come out uneven and shorter than the label for
    /// Japanese and Chinese, so a card sized from it cuts the last line. The label draws every line equally tall, so the lines are given unchanged only when every line's bottom is within <see cref="AgreeWithin"/> of
    /// <c>first top + (line + 1) * drawnHeight / Count</c> (an equal total is not enough: uneven lines' errors can cancel). Otherwise they have the same starts and the same first top with every line
    /// <c>drawnHeight / Count</c> tall. A not positive height gives the lines unchanged.</summary>
    public TextLines WithDrawnHeight(double drawnHeight)
    {
        if (Count == 0 || drawnHeight <= 0 || BottomsAgree(drawnHeight / Count))
        {
            return this;
        }

        double pitch = drawnHeight / Count;
        double first = _tops[0];
        var tops = new double[Count];
        var bottoms = new double[Count];
        for (int line = 0; line < Count; line++)
        {
            tops[line] = first + line * pitch;
            bottoms[line] = first + (line + 1) * pitch;
        }

        return new TextLines(tops, bottoms, _starts);
    }

    /// <summary>How far (dp) a line's bottom in the copy may be from the drawn one before <see cref="WithDrawnHeight"/> corrects the lines.</summary>
    public const double AgreeWithin = 1;

    private bool BottomsAgree(double pitch) =>
        _bottoms.Select((bottom, line) => Math.Abs(bottom - (_tops[0] + (line + 1) * pitch))).All(gap => gap <= AgreeWithin);

    /// <summary>Slice 802 (the Android tablet): every boundary between two lines moves up by <paramref name="room"/>, into the blank the line spacing leaves under the line before, so the upper marks of a Hindi line that reach above
    /// its own top are not cut off by a card that ends on the boundary. The bottom of each line but the last and the top of the line after it move; the first top, the last bottom, the starts and so the total height stay.
    /// The blank is read from the lines themselves (the spacing leaves it under every line but the last): the height of the line before less the height of the last line. The boundary moves by at most half of it,
    /// so no letter of that line is hidden; a line no taller than the last one has no blank and its boundary stays.</summary>
    public TextLines WithRoomAbove(double room)
    {
        if (Count < 2 || room <= 0)
        {
            return this;
        }

        double lastHeight = _bottoms[^1] - _tops[^1];
        double[] tops = [.. _tops];
        double[] bottoms = [.. _bottoms];
        for (int line = 0; line < Count - 1; line++)
        {
            double blank = _bottoms[line] - _tops[line] - lastHeight;
            double moved = Math.Clamp(blank / 2, 0, room);
            bottoms[line] -= moved;
            tops[line + 1] -= moved;
        }

        return new TextLines(tops, bottoms, _starts);
    }

    /// <summary>The height of the tallest run of <paramref name="count"/> neighbouring lines.</summary>
    public double TallestRun(int count)
    {
        int run = Math.Clamp(count, 1, Math.Max(1, Count));
        double tallest = 0;
        for (int first = 0; first + run <= Count; first++)
        {
            tallest = Math.Max(tallest, _bottoms[first + run - 1] - _tops[first]);
        }

        return tallest;
    }
}
