namespace DinoReader.Core.Playlists;

/// <summary>
/// Slice 598 items 9 and 19: the pure numbers the playlist's music and length line need. After the last book the music fades out over <see cref="FadeSeconds"/> (decision 17);
/// the length line rounds the sum to whole minutes ("about 30 min", "about 1 h 05 min").
/// </summary>
public static class PlaylistMusicFade
{
    public const double FadeSeconds = 60;

    /// <summary>The share of the loudness left <paramref name="elapsedSeconds"/> after the fade began: 1 at 0, a straight line down to 0 at <see cref="FadeSeconds"/>, 0 after.</summary>
    public static double Gain(double elapsedSeconds) => elapsedSeconds <= 0 ? 1 : elapsedSeconds >= FadeSeconds ? 0 : 1 - (elapsedSeconds / FadeSeconds);

    public static bool IsDone(double elapsedSeconds) => elapsedSeconds >= FadeSeconds;

    /// <summary>The whole minutes of a length, rounded to the nearest, at least 1 for any length over 0.</summary>
    public static int Minutes(double seconds) => seconds <= 0 ? 0 : Math.Max(1, (int)Math.Round(seconds / 60.0, MidpointRounding.AwayFromZero));

    /// <summary>The hours and the minutes left of a length ("1 h 05 min" is 1 and 5).</summary>
    public static (int Hours, int Minutes) HoursAndMinutes(double seconds)
    {
        int total = Minutes(seconds);
        return (total / 60, total % 60);
    }
}
