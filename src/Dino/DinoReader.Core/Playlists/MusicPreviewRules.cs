namespace DinoReader.Core.Playlists;

/// <summary>
/// Slice 598 item 8: the pure rules of the music page's preview player (decisions 24-31). Previous and next skip unticked tracks and wrap around;
/// back and ahead 10 s and the progress bar work on any track and stay inside it; the "N of M" line counts the track's place in the list as shown.
/// </summary>
public enum LoudnessWord
{
    Quiet,
    Medium,
    Loud,
}

public static class MusicPreviewRules
{
    public const double JumpSeconds = 10;

    /// <summary>The next (step +1) or previous (step -1) ticked track after <paramref name="current"/> in <paramref name="order"/>, wrapping round; null when no track is ticked. A current track that is not in the list starts from the first (or last).</summary>
    public static string? Step(IReadOnlyList<string> order, Func<string, bool> isOn, string? current, int step)
    {
        if (order.Count == 0 || step == 0)
        {
            return null;
        }

        int at = current is null ? -1 : IndexOf(order, current);
        int direction = Math.Sign(step);
        int start = at >= 0 ? at : direction > 0 ? -1 : order.Count;
        for (int i = 1; i <= order.Count; i++)
        {
            string candidate = order[(((start + (direction * i)) % order.Count) + order.Count) % order.Count];
            if (isOn(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>The 1-based place of <paramref name="track"/> in the list as shown; 0 when it is not in it.</summary>
    public static int Place(IReadOnlyList<string> order, string? track) => track is null ? 0 : IndexOf(order, track) + 1;

    /// <summary>The position after a jump of <paramref name="deltaSeconds"/>, kept inside 0 and the track's length.</summary>
    public static double Jump(double positionSeconds, double deltaSeconds, double lengthSeconds) => Clamp(positionSeconds + deltaSeconds, lengthSeconds);

    /// <summary>The position a drag to <paramref name="fraction"/> (0 to 1) of the bar means.</summary>
    public static double AtFraction(double fraction, double lengthSeconds) => Clamp(Math.Clamp(fraction, 0, 1) * lengthSeconds, lengthSeconds);

    /// <summary>The share of the bar that is filled; 0 for a track with no length.</summary>
    public static double Fraction(double positionSeconds, double lengthSeconds) => lengthSeconds <= 0 ? 0 : Math.Clamp(positionSeconds / lengthSeconds, 0, 1);

    /// <summary>A length as m:ss ("4:05"); minutes are not wrapped into hours.</summary>
    public static string Clock(double seconds)
    {
        int whole = (int)Math.Max(0, Math.Round(seconds, MidpointRounding.AwayFromZero));
        return $"{whole / 60}:{whole % 60:00}";
    }

    /// <summary>The word beside the loudness slider (mock: "Medium" at the owner's 0.45): quiet below 0.3, loud above 0.6.</summary>
    public static LoudnessWord WordFor(double position) => position < QuietBelow ? LoudnessWord.Quiet : position > LoudAbove ? LoudnessWord.Loud : LoudnessWord.Medium;

    private const double QuietBelow = 0.3;
    private const double LoudAbove = 0.6;

    private static double Clamp(double seconds, double lengthSeconds) => Math.Clamp(seconds, 0, Math.Max(0, lengthSeconds));

    private static int IndexOf(IReadOnlyList<string> order, string id)
    {
        for (int i = 0; i < order.Count; i++)
        {
            if (order[i] == id)
            {
                return i;
            }
        }

        return -1;
    }
}
