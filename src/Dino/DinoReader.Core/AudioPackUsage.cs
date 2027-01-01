using Sirous.Reading.Application.Usage;

namespace DinoReader.Core;

/// <summary>Why a read used the device voice instead of the pre-made audio (Slice 267). The closed list the Worker accepts after <c>device:</c>.</summary>
public enum DeviceVoiceReason
{
    /// <summary>No pack is installed for the book in that language (an own book, or the pack was never fetched).</summary>
    NoPack,

    /// <summary>A pack download for the book and language failed in this launch.</summary>
    PackFailed,

    /// <summary>The pack is installed, but the plain and spoken pieces do not line up, so none of its clips fit.</summary>
    TextMismatch,

    /// <summary>The pack is installed and lines up, but no piece had a clip.</summary>
    ClipMissing,

    /// <summary>Slice 801: no pack is installed, and the store's pack in that language needs a newer app.</summary>
    NewerApp,

    /// <summary>Slice 801: no pack is installed, and the known store list no longer holds the book, so none can come.</summary>
    Delisted,
}

/// <summary>Why one pack download failed (Slice 267): the closed list the Worker accepts after <c>failed:</c>.</summary>
public enum PackFailureKind
{
    Network,
    Size,
    Unzip,
    Clip,

    /// <summary>The store has no such pack version (a 404).</summary>
    Missing,

    /// <summary>The phone could not write the pack: disk full or no access.</summary>
    Storage,
}

/// <summary>
/// The detail values of the two audio counts (Slice 267): <c>read_voice</c> says which voice a read used (<c>premade</c>, or <c>device:&lt;reason&gt;</c>) and <c>audio_pack_download</c> says how a pack
/// download went (<c>started</c>, <c>done</c>, or <c>failed:&lt;kind&gt;</c>). Closed lists only: no book text, title or file name can be carried. The Worker checks the same lists.
/// </summary>
public static class AudioPackUsage
{
    public const string Premade = "premade";
    public const string PartialDetail = "partial";
    public const string DevicePrefix = "device:";
    /// <summary>The download was asked for while another one ran, and waits for it (Slice 720 C2): a session shows the app did ask, even when the reader leaves before <see cref="PackStarted"/>.</summary>
    public const string PackQueued = "queued";

    public const string PackStarted = "started";
    public const string PackDone = "done";
    public const string PackFailedPrefix = "failed:";

    /// <summary>The reader ended the download (Slice 275): not a failure, so it adds no retry count and no pack_failed fallback.</summary>
    public const string PackCancelled = "cancelled";

    /// <summary>The pack came down whole but was made for another text than the phone's, so it was thrown away (Slice 720 D3): not a failure.</summary>
    public const string PackNotFitting = "not_fitting";

    // Slice 720 C1: how a read's wait for its sound pack ended, the detail of `pack_wait` (whose count is the whole seconds waited). The Worker checks the same list.
    public const string WaitInstalled = "installed";
    public const string WaitCancelled = "cancelled";
    public const string WaitLeft = "left";
    public const string WaitGaveUp = "gave_up";

    /// <summary>The detail of <c>pack_wait</c>. <paramref name="overtaken"/>: another read took over, so the waiting one was left; no network and a download that is not coming are both "gave_up".</summary>
    public static string WaitEnd(PackWaitEnd end, bool overtaken) => overtaken ? WaitLeft : end switch
    {
        PackWaitEnd.Installed => WaitInstalled,
        PackWaitEnd.Cancelled => WaitCancelled,
        PackWaitEnd.Left => WaitLeft,
        _ => WaitGaveUp,
    };

    /// <summary>
    /// What a read used (Slice 273): <c>premade</c> when every spoken piece had a clip, <c>partial</c> when some had one and the others fell back to the device voice (Slice 272: a read that
    /// falls back from page 5 on is not a premade read), else <c>device:&lt;reason&gt;</c>. Carries the number of pieces read by clips and by the device voice.
    /// The fallback reason of a partial read is <c>clip_missing</c> when more of its misses were missing files than hash mismatches, else <c>text_mismatch</c> (a tie, or no miss counted, says text_mismatch).
    /// A read with no spoken piece at all is not a fallback, and neither is a read whose book has no pack to use (<c>no_pack</c>: an own book, or a book with no pack published in that language).
    /// </summary>
    public static ReadVoiceUse ReadVoice(int clipPieces, int devicePieces, DeviceVoiceReason whyNone, int textMismatches = 0, int filesMissing = 0) => (clipPieces, devicePieces) switch
    {
        (> 0, 0) => new ReadVoiceUse(Premade, clipPieces, devicePieces, null),
        (> 0, _) => new ReadVoiceUse(PartialDetail, clipPieces, devicePieces, filesMissing > textMismatches ? FallbackReason.ClipMissing : FallbackReason.TextMismatch),
        (0, 0) => new ReadVoiceUse(DevicePrefix + ReasonName(whyNone), clipPieces, devicePieces, null),
        _ => new ReadVoiceUse(DevicePrefix + ReasonName(whyNone), clipPieces, devicePieces, HasNoPackToUse(whyNone) ? null : ReasonName(whyNone)),
    };

    // Slice 801: the two reasons split off from no_pack are no fallback of a whole read either: there was no pack this app could have used.
    private static bool HasNoPackToUse(DeviceVoiceReason reason) => reason is DeviceVoiceReason.NoPack or DeviceVoiceReason.NewerApp or DeviceVoiceReason.Delisted;

    /// <summary>
    /// Slice 801: why a store book has no pack on the phone, when no download of it failed: the store holds the sound for a newer app only, the known list no longer holds the book, or neither is known (<c>no_pack</c>).
    /// </summary>
    public static DeviceVoiceReason WhyNoPack(StoreItem? listed, bool listKnown, string language)
    {
        if (listed is null)
        {
            return listKnown ? DeviceVoiceReason.Delisted : DeviceVoiceReason.NoPack;
        }

        return listed.ListedAudioIn(language) is not null && listed.AudioIn(language) is null ? DeviceVoiceReason.NewerApp : DeviceVoiceReason.NoPack;
    }

    /// <summary>The detail of a failed <c>audio_pack_download</c> count.</summary>
    public static string PackFailed(PackFailureKind kind) => PackFailedPrefix + KindName(kind);

    /// <summary>The reason after <c>device:</c>.</summary>
    public static string ReasonName(DeviceVoiceReason reason) => reason switch
    {
        DeviceVoiceReason.NoPack => "no_pack",
        DeviceVoiceReason.PackFailed => "pack_failed",
        DeviceVoiceReason.TextMismatch => "text_mismatch",
        DeviceVoiceReason.NewerApp => FallbackReason.NewerApp,
        DeviceVoiceReason.Delisted => FallbackReason.Delisted,
        _ => "clip_missing",
    };

    /// <summary>The kind after <c>failed:</c>.</summary>
    public static string KindName(PackFailureKind kind) => kind switch
    {
        PackFailureKind.Network => "network",
        PackFailureKind.Size => "size",
        PackFailureKind.Unzip => "unzip",
        PackFailureKind.Missing => "missing",
        PackFailureKind.Storage => "storage",
        _ => "clip",
    };
}

/// <summary>
/// The voice a read used (Slice 273): the <c>read_voice</c> detail, how many pieces were read by pre-made clips and by the device voice, and the <c>fallback</c> reason (a
/// <see cref="FallbackReason"/> value) when some or all pieces fell back, else null.
/// </summary>
public sealed record ReadVoiceUse(string Detail, int ClipPieces, int DevicePieces, string? FallbackReason, int? MissedPosition = null); // Slice 572: MissedPosition is the lowest pack position that missed for FallbackReason, when known
