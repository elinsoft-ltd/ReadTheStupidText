using Sirous.Reading.Application.Usage;

namespace DinoReader.Core;

/// <summary>Why a spoken piece found no clip in an installed pack (Slice 273): the pack's entry for its position is missing or its hash is not the text's (the pack and the text are out of line), or the entry is right but its file is not on disk.</summary>
public enum ClipMiss
{
    None,
    TextMismatch,
    FileMissing,

    /// <summary>Slice 351: the pack has no entry at all for the piece's position (an untranslated or new line); counted with <see cref="TextMismatch"/> for the read's voice detail.</summary>
    NoClip,
}

/// <summary>
/// The pieces of one read that found no clip, by why (Slice 273). Misses are kept per piece, so looking the same piece up again (a piece is looked up more than once while a read is voiced)
/// counts it once.
/// </summary>
public sealed class ClipMisses
{
    private readonly HashSet<int> _textMismatch = [];
    private readonly HashSet<int> _fileMissing = [];
    private readonly HashSet<int> _noClip = [];
    private readonly SortedDictionary<int, ClipMiss> _positions = [];

    /// <summary>Pieces whose clip did not fit the text, with the ones that had no entry at all (<see cref="NoClip"/>).</summary>
    public int TextMismatch => _textMismatch.Count;

    /// <summary>Slice 351: the pieces among <see cref="TextMismatch"/> whose position the pack has no entry for.</summary>
    public int NoClip => _noClip.Count;

    public int FileMissing => _fileMissing.Count;

    /// <summary>
    /// Slice 572: <paramref name="position"/> is the piece's place in the pack (the manifest's index; negative when the read found no place for it). The first miss of a position stands, so looking the same piece up again
    /// never changes what <see cref="Where"/> says.
    /// </summary>
    public void Note(int piece, ClipMiss miss, int position)
    {
        Note(piece, miss);
        if (miss is not ClipMiss.None && position >= 0)
        {
            lock (_positions)
            {
                _positions.TryAdd(position, miss);
            }
        }
    }

    /// <summary>
    /// Slice 572: which pack positions missed and how, for the rolling log line (positions only, never the text; the analytics row carries only the lowest one for its reason, see <see cref="FirstPositionFor"/>): <c>text_mismatch 3,7; no_clip 9; file_missing 2</c>, each list sorted and cut to
    /// <see cref="MaxPositionsShown"/> with a trailing <c>+n</c>; empty when no position was noted.
    /// </summary>
    public string Where()
    {
        var groups = new List<string>();
        foreach ((ClipMiss miss, string name) in new[] { (ClipMiss.TextMismatch, "text_mismatch"), (ClipMiss.NoClip, "no_clip"), (ClipMiss.FileMissing, "file_missing") })
        {
            List<int> positions = PositionsSnapshot().Where(p => p.Value == miss).Select(p => p.Key).ToList();
            if (positions.Count > 0)
            {
                string more = positions.Count > MaxPositionsShown ? $"+{positions.Count - MaxPositionsShown}" : string.Empty;
                groups.Add($"{name} {string.Join(',', positions.Take(MaxPositionsShown))}{more}");
            }
        }

        return string.Join("; ", groups);
    }

    /// <summary>
    /// Slice 572: the lowest pack position that missed for the fallback <paramref name="reason"/> (a <see cref="FallbackReason"/> value), for the analytics fallback row (a number only, never the text): <c>text_mismatch</c> takes a hash miss or a no-entry piece,
    /// <c>no_clip</c> a no-entry piece, <c>file_missing</c> and <c>clip_missing</c> (a partial read's missing files) a missing file; null for any other reason or when no position was noted.
    /// </summary>
    public int? FirstPositionFor(string reason)
    {
        Func<ClipMiss, bool>? wanted = reason switch
        {
            FallbackReason.TextMismatch => miss => miss is ClipMiss.TextMismatch or ClipMiss.NoClip, // a no-entry piece counts as a mismatch in the read's reason
            FallbackReason.NoClip => miss => miss == ClipMiss.NoClip,
            FallbackReason.FileMissing or FallbackReason.ClipMissing => miss => miss == ClipMiss.FileMissing, // a partial read's clip_missing is its missing files
            _ => null,
        };
        return wanted is null ? null : PositionsSnapshot().Where(p => wanted(p.Value)).Select(p => (int?)p.Key).FirstOrDefault();
    }

    /// <summary>A copy of the noted positions taken under the lock <see cref="Note(int, ClipMiss, int)"/> writes under, so a read on another thread never enumerates the dictionary while it changes.</summary>
    private KeyValuePair<int, ClipMiss>[] PositionsSnapshot()
    {
        lock (_positions)
        {
            return _positions.ToArray();
        }
    }

    /// <summary>How many positions of one kind <see cref="Where"/> lists before it counts the rest.</summary>
    public const int MaxPositionsShown = 8;

    public void Note(int piece, ClipMiss miss)
    {
        if (miss is ClipMiss.TextMismatch or ClipMiss.NoClip)
        {
            _textMismatch.Add(piece);
            if (miss == ClipMiss.NoClip)
            {
                _noClip.Add(piece);
            }
        }
        else if (miss == ClipMiss.FileMissing)
        {
            _fileMissing.Add(piece);
        }
    }

    /// <summary>The reason a read with no clip at all gives: a hash that misses means the pack is out of line with the text, else the files are missing.</summary>
    public DeviceVoiceReason Reason => TextMismatch > 0 ? DeviceVoiceReason.TextMismatch : DeviceVoiceReason.ClipMissing;

    /// <summary>
    /// The fallback reason a piece shown for a beat reports (Slice 313, split by cause in Slice 351). With no pack opened (<paramref name="misses"/> null) the read's own reason decides: <c>no_pack</c>,
    /// <c>newer_app</c> or <c>delisted</c> (Slice 801), <c>pack_failed</c> or <c>text_mismatch</c>. With a pack opened: <c>text_mismatch</c> when a hash missed, <c>no_clip</c> when every miss was a position the pack has no entry for,
    /// <c>file_missing</c> when an entry's file is not on disk, else <c>clip_missing</c> (nothing was looked up).
    /// </summary>
    public static string SilentPieceReason(DeviceVoiceReason readReason, ClipMisses? misses)
    {
        return ShelfPieceReason(readReason, misses);
    }

    /// <summary>
    /// Like <see cref="SilentPieceReason"/>, for a book of a known kind: an own book (<paramref name="shelfBook"/> false) never has a pack, so a silent piece of it is the expected state and
    /// reports nothing (null), where a shelf book's silent piece names its cause.
    /// </summary>
    public static string? SilentPieceReasonFor(bool shelfBook, DeviceVoiceReason readReason, ClipMisses? misses)
    {
        return shelfBook ? ShelfPieceReason(readReason, misses) : null;
    }

    /// <summary>Slice 351 (review): the fallback reason a whole read reports for a book of a known kind: an own book never has a pack, so none is reported (null), whatever the read's cause.</summary>
    public static string? ReadReasonFor(bool shelfBook, string? reason)
    {
        return shelfBook ? reason : null;
    }

    private static string ShelfPieceReason(DeviceVoiceReason readReason, ClipMisses? misses)
    {
        if (misses is null)
        {
            return readReason switch
            {
                DeviceVoiceReason.NoPack => FallbackReason.NoPack,
                DeviceVoiceReason.PackFailed => FallbackReason.PackFailed,
                DeviceVoiceReason.TextMismatch => FallbackReason.TextMismatch,
                DeviceVoiceReason.NewerApp => FallbackReason.NewerApp,
                DeviceVoiceReason.Delisted => FallbackReason.Delisted,
                _ => FallbackReason.ClipMissing,
            };
        }

        if (misses.TextMismatch > 0)
        {
            return misses.NoClip == misses.TextMismatch ? FallbackReason.NoClip : FallbackReason.TextMismatch;
        }

        return misses.FileMissing > 0 ? FallbackReason.FileMissing : FallbackReason.ClipMissing;
    }
}
