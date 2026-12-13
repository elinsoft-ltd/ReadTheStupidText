namespace DinoReader.Core.Playlists;

/// <summary>What the background music does when the read's state changes (Slice 598 items 7 and 9).</summary>
public enum MusicStep
{
    None,
    Resume,
    Start,
    Pause,
    Fade,
}

/// <summary>What the read is doing, as far as the music cares. Loading and a spoken line between two books are <see cref="Other"/>.</summary>
public enum MusicReadPhase
{
    Other,
    Playing,
    Paused,
    IdleAfterLastBook,
}

public static class PlaylistMusicRules
{
    /// <summary>
    /// A book opened from the shelf never plays music (decision 7: the old on/off value is ignored). In a playlist, Playing starts the music once (when the playlist has it on) or resumes it, Paused pauses it,
    /// the end of the last book starts the fade, and any other state (the gap between two books) changes nothing, so the music runs straight through a book change.
    /// </summary>
    public static MusicStep StepFor(bool inPlaylist, bool playlistMusicOn, bool musicActive, MusicReadPhase phase)
    {
        if (!inPlaylist)
        {
            return MusicStep.None;
        }

        return phase switch
        {
            MusicReadPhase.Playing when musicActive => MusicStep.Resume,
            MusicReadPhase.Playing when playlistMusicOn => MusicStep.Start,
            MusicReadPhase.Paused => MusicStep.Pause,
            MusicReadPhase.IdleAfterLastBook => MusicStep.Fade,
            _ => MusicStep.None,
        };
    }
}
