using System.Text.RegularExpressions;
using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 267: the closed detail values of the voice-used and pack-download counts.
public sealed class AudioPackUsageTests
{
    [Fact]
    public void A_read_whose_every_spoken_piece_had_a_clip_is_premade_whatever_the_reason()
    {
        ReadVoiceUse use = AudioPackUsage.ReadVoice(clipPieces: 12, devicePieces: 0, DeviceVoiceReason.NoPack);

        Assert.Equal("premade", use.Detail);
        Assert.Equal(12, use.ClipPieces);
        Assert.Null(use.FallbackReason);
    }

    [Fact]
    public void A_read_that_fell_back_part_way_is_partial_with_both_piece_counts_and_a_fallback_reason()
    {
        ReadVoiceUse use = AudioPackUsage.ReadVoice(clipPieces: 4, devicePieces: 8, DeviceVoiceReason.ClipMissing);

        Assert.Equal("partial", use.Detail);
        Assert.Equal((4, 8), (use.ClipPieces, use.DevicePieces));
        Assert.Equal("text_mismatch", use.FallbackReason);
    }

    [Theory]
    [InlineData(3, 1, "text_mismatch")]
    [InlineData(1, 3, "clip_missing")]
    [InlineData(2, 2, "text_mismatch")]
    [InlineData(0, 0, "text_mismatch")]
    public void A_partial_read_names_the_majority_cause_of_its_misses_and_a_tie_says_text_mismatch(int textMismatches, int filesMissing, string expected)
    {
        ReadVoiceUse use = AudioPackUsage.ReadVoice(clipPieces: 4, devicePieces: 4, DeviceVoiceReason.ClipMissing, textMismatches, filesMissing);

        Assert.Equal("partial", use.Detail);
        Assert.Equal(expected, use.FallbackReason);
    }

    [Fact]
    public void A_read_with_no_pack_to_use_is_not_a_fallback()
    {
        ReadVoiceUse use = AudioPackUsage.ReadVoice(clipPieces: 0, devicePieces: 5, DeviceVoiceReason.NoPack);

        Assert.Equal("device:no_pack", use.Detail);
        Assert.Null(use.FallbackReason);
    }

    [Theory]
    [InlineData(DeviceVoiceReason.PackFailed, "pack_failed")]
    [InlineData(DeviceVoiceReason.TextMismatch, "text_mismatch")]
    [InlineData(DeviceVoiceReason.ClipMissing, "clip_missing")]
    public void A_device_read_where_a_pack_was_due_is_a_fallback_with_its_reason(DeviceVoiceReason reason, string expected) =>
        Assert.Equal(expected, AudioPackUsage.ReadVoice(clipPieces: 0, devicePieces: 5, reason).FallbackReason);

    [Theory]
    [InlineData(DeviceVoiceReason.NoPack)]
    [InlineData(DeviceVoiceReason.ClipMissing)]
    public void A_read_with_no_spoken_piece_at_all_is_not_a_fallback(DeviceVoiceReason reason) =>
        Assert.Null(AudioPackUsage.ReadVoice(clipPieces: 0, devicePieces: 0, reason).FallbackReason);

    [Theory]
    [InlineData(DeviceVoiceReason.NoPack, "device:no_pack")]
    [InlineData(DeviceVoiceReason.PackFailed, "device:pack_failed")]
    [InlineData(DeviceVoiceReason.TextMismatch, "device:text_mismatch")]
    [InlineData(DeviceVoiceReason.ClipMissing, "device:clip_missing")]
    [InlineData(DeviceVoiceReason.NewerApp, "device:newer_app")]
    [InlineData(DeviceVoiceReason.Delisted, "device:delisted")]
    public void A_device_voice_read_names_its_reason(DeviceVoiceReason reason, string expected) =>
        Assert.Equal(expected, AudioPackUsage.ReadVoice(clipPieces: 0, devicePieces: 5, reason).Detail);

    // Slice 801: a read that goes on without sound says why the store could not give it one.
    [Fact]
    public void A_read_without_a_pack_names_a_newer_app_or_a_delisted_book_instead_of_no_pack()
    {
        StoreItem newer = Listed(new AudioPackInfo(1, 1000, "https://x/p.zip") { Schema = new BookSchema(ReaderSchema.Version + 1, []) });
        StoreItem usable = Listed(CurrentReader.Pack(1, 1000, "https://x/p.zip"));

        Assert.Equal(DeviceVoiceReason.NewerApp, AudioPackUsage.WhyNoPack(newer, listKnown: true, "de"));
        Assert.Equal(DeviceVoiceReason.Delisted, AudioPackUsage.WhyNoPack(null, listKnown: true, "de"));
        Assert.Equal(DeviceVoiceReason.NoPack, AudioPackUsage.WhyNoPack(null, listKnown: false, "de")); // no list known: nobody can say the store dropped it
        Assert.Equal(DeviceVoiceReason.NoPack, AudioPackUsage.WhyNoPack(usable, listKnown: true, "de"));
        Assert.Equal(DeviceVoiceReason.NoPack, AudioPackUsage.WhyNoPack(newer, listKnown: true, "fr"));
    }

    [Theory]
    [InlineData(DeviceVoiceReason.NewerApp, "newer_app")]
    [InlineData(DeviceVoiceReason.Delisted, "delisted")]
    public void A_silent_piece_of_such_a_read_reports_the_same_word_and_the_whole_read_is_no_fallback(DeviceVoiceReason reason, string expected)
    {
        Assert.Equal(expected, ClipMisses.SilentPieceReasonFor(shelfBook: true, reason, misses: null));
        Assert.Null(AudioPackUsage.ReadVoice(clipPieces: 0, devicePieces: 5, reason).FallbackReason); // as no_pack: there was no pack this app could use
    }

    private static StoreItem Listed(AudioPackInfo german) =>
        new("pigs", "Pigs", "en", 1, 1, 5, 3, null, "https://x/pigs", Audio: new Dictionary<string, AudioPackInfo> { ["de"] = german });

    [Theory]
    [InlineData(PackFailureKind.Network, "failed:network")]
    [InlineData(PackFailureKind.Size, "failed:size")]
    [InlineData(PackFailureKind.Unzip, "failed:unzip")]
    [InlineData(PackFailureKind.Clip, "failed:clip")]
    [InlineData(PackFailureKind.Missing, "failed:missing")]
    [InlineData(PackFailureKind.Storage, "failed:storage")]
    public void A_failed_pack_download_names_its_kind(PackFailureKind kind, string expected) =>
        Assert.Equal(expected, AudioPackUsage.PackFailed(kind));

    [Theory]
    [InlineData(PackWaitEnd.Installed, false, "installed")]
    [InlineData(PackWaitEnd.Cancelled, false, "cancelled")]
    [InlineData(PackWaitEnd.Left, false, "left")]
    [InlineData(PackWaitEnd.Offline, false, "gave_up")]
    [InlineData(PackWaitEnd.NotComing, false, "gave_up")]
    [InlineData(PackWaitEnd.Installed, true, "left")] // another read took the page over: nothing is read after this wait
    public void A_wait_for_a_pack_ends_as_one_of_four(PackWaitEnd end, bool overtaken, string expected) =>
        Assert.Equal(expected, AudioPackUsage.WaitEnd(end, overtaken));

    [Fact]
    public void The_Worker_takes_exactly_how_a_wait_for_a_pack_ends()
    {
        string source = WorkerEventsSource.Read(RepoRoot());
        string[] ends = [AudioPackUsage.WaitInstalled, AudioPackUsage.WaitCancelled, AudioPackUsage.WaitLeft, AudioPackUsage.WaitGaveUp];

        Assert.Equal(ends.Order(), ListIn(source, "PACK_WAIT_ENDS").Order());
        Assert.Contains(UsageEventName.PackWait + ": {", source);
    }

    [Fact]
    public void The_Worker_takes_exactly_the_values_the_app_can_send()
    {
        string source = WorkerEventsSource.Read(RepoRoot());
        string[] voices = [AudioPackUsage.Premade, AudioPackUsage.PartialDetail, .. Enum.GetValues<DeviceVoiceReason>().Select(r => AudioPackUsage.ReadVoice(0, 1, r).Detail)];
        string[] packs = [AudioPackUsage.PackQueued, AudioPackUsage.PackStarted, AudioPackUsage.PackDone, AudioPackUsage.PackCancelled, AudioPackUsage.PackNotFitting, .. Enum.GetValues<PackFailureKind>().Select(AudioPackUsage.PackFailed)];

        Assert.Equal(voices.Order(), ListIn(source, "READ_VOICES").Order());
        Assert.Equal(packs.Order(), ListIn(source, "AUDIO_PACK_OUTCOMES").Order());
    }

    private static string[] ListIn(string source, string name)
    {
        Match list = Regex.Match(source, name + @" = \[(?<names>[^\]]*)\]");
        Assert.True(list.Success, name);
        return Regex.Matches(list.Groups["names"].Value, "\"(?<name>[a-z_:]+)\"").Select(m => m.Groups["name"].Value).ToArray();
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ReadTheStupidText.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new DirectoryNotFoundException("Repo root not found.");
    }

    [Fact]
    public void Every_reason_and_kind_has_its_own_name()
    {
        Assert.Equal(Enum.GetValues<DeviceVoiceReason>().Length, Enum.GetValues<DeviceVoiceReason>().Select(AudioPackUsage.ReasonName).Distinct().Count());
        Assert.Equal(Enum.GetValues<PackFailureKind>().Length, Enum.GetValues<PackFailureKind>().Select(AudioPackUsage.KindName).Distinct().Count());
    }
}
