using DinoReader.BookBuilder;
using DinoReader.Core;
using Sirous.Reading.Application.Reading;

namespace DinoReader.Tests;

// Slice 485: the spoken title and ending as pieces of a read, and the manifest section that holds their clips.
public class TitleEndingPiecesTests
{
    private const string TitleText = "Tiny Dino";
    private const string EndingText = "The end of Tiny Dino.";
    private const string NowStoryText = "Now: Tiny Dino.";

    private static VoicedSegment Page(int start, int end) => new("page " + start, "voice", start, start, end, null);

    private static IReadOnlyList<VoicedSegment> Pages() => [Page(0, 10), Page(10, 20)];

    private static string SpokenManifest(int version = 3)
    {
        string spoken = $$"""
            ,"spoken":{
              "title":{"hash":"{{PremadeAudio.HashOf(TitleText)}}","voice":"Hali","direction":"","variant":"v","clip":"title.m4a","text":"{{TitleText}}"},
              "ending":{"hash":"{{PremadeAudio.HashOf(EndingText)}}","voice":"Hali","direction":"","variant":"v","clip":"ending.m4a","text":"{{EndingText}}"},
              "nowStory":{"hash":"{{PremadeAudio.HashOf(NowStoryText)}}","voice":"Hali","direction":"","variant":"v","clip":"now.m4a","text":"{{NowStoryText}}"}
            }
            """;
        return $$"""{"version":{{version}},"book":"b","language":"en","entries":[]{{spoken}}}""";
    }

    private static VoicedSegment TitleSegment() => SpokenTitleAndEnding.SegmentOf(SpokenLine.Title, TitleText, "/p/title.m4a")!.Value;

    private static VoicedSegment EndingSegment() => SpokenTitleAndEnding.SegmentOf(SpokenLine.Ending, EndingText, "/p/ending.m4a")!.Value;

    [Fact]
    public void Surround_FromPageOne_PutsTheTitleFirstAndTheEndingLast()
    {
        IReadOnlyList<VoicedSegment> read = SpokenTitleAndEnding.Surround(Pages(), true, TitleSegment(), EndingSegment());

        Assert.Equal(4, read.Count);
        Assert.Equal(TitleText, read[0].Text);
        Assert.Equal("page 0", read[1].Text);
        Assert.Equal("page 10", read[2].Text);
        Assert.Equal(EndingText, read[3].Text);
    }

    [Fact]
    public void Surround_FromAMiddlePage_PlaysNoTitleButKeepsTheEnding()
    {
        IReadOnlyList<VoicedSegment> read = SpokenTitleAndEnding.Surround([Page(10, 20)], false, TitleSegment(), EndingSegment());

        Assert.Equal(2, read.Count);
        Assert.Equal("page 10", read[0].Text);
        Assert.Equal(EndingText, read[1].Text);
    }

    [Fact]
    public void Surround_WithMissingClips_ReadsTheBookAsToday()
    {
        IReadOnlyList<VoicedSegment> read = SpokenTitleAndEnding.Surround(Pages(), true, null, null);

        Assert.Equal(2, read.Count);
        Assert.Equal("page 0", read[0].Text);
    }

    [Fact]
    public void SegmentOf_WithNoClipPath_IsNull_AndTheNowStoryLineOpensALaterPlaylistBook()
    {
        Assert.Null(SpokenTitleAndEnding.SegmentOf(SpokenLine.Title, TitleText, null));
        var now = SpokenTitleAndEnding.SegmentOf(SpokenLine.NowStory, NowStoryText, "/p/now.m4a");
        Assert.NotNull(now);
        Assert.Equal(NowStoryText, now!.Value.Text);
    }

    [Fact]
    public void IsSpokenLine_IsTrueOnlyForTheTitleAndEnding()
    {
        Assert.True(SpokenTitleAndEnding.IsSpokenLine(TitleSegment()));
        Assert.True(SpokenTitleAndEnding.IsSpokenLine(EndingSegment()));
        Assert.False(SpokenTitleAndEnding.IsSpokenLine(Page(0, 10)));
        Assert.False(SpokenTitleAndEnding.IsSpokenLine(new VoicedSegment("clip", "", 0, 0, 5, new PremadeClipMarker(null, "/p/a.m4a"))));
    }

    [Fact]
    public void TheTitleSitsBeforeEveryCharacter_AndTheEndingAfterEveryCharacter()
    {
        Assert.True(TitleSegment().SourceStart < 0);
        Assert.Equal(int.MaxValue, EndingSegment().SourceStart);
    }

    [Fact]
    public void Manifest_HoldsThreeClipsInItsSpokenSection()
    {
        PremadeAudio audio = PremadeAudio.Parse(SpokenManifest());

        Assert.Equal("title.m4a", audio.SpokenClipAt(SpokenLine.Title, TitleText));
        Assert.Equal("ending.m4a", audio.SpokenClipAt(SpokenLine.Ending, EndingText));
        Assert.Equal("now.m4a", audio.SpokenClipAt(SpokenLine.NowStory, NowStoryText));
        Assert.Contains("title.m4a", audio.ClipNames);
        Assert.Contains("ending.m4a", audio.ClipNames);
        Assert.Contains("now.m4a", audio.ClipNames);
    }

    [Fact]
    public void Manifest_ClipForOtherText_IsNotFound()
    {
        PremadeAudio audio = PremadeAudio.Parse(SpokenManifest());

        Assert.Null(audio.SpokenClipAt(SpokenLine.Title, "Another title"));
    }

    [Fact]
    public void ManifestWithoutASpokenSection_StillLoads_WithNoSpokenClips()
    {
        PremadeAudio audio = PremadeAudio.Parse("""{"version":3,"book":"b","language":"en","entries":[]}""");

        Assert.False(audio.HasSpoken(SpokenLine.Title));
        Assert.Null(audio.SpokenClipAt(SpokenLine.Ending, EndingText));
    }

    [Fact]
    public void TheSpokenSectionRidesInAVersionThreeManifest_SoShippedAppsKeepReadingRerenderedPacks_AndVersionFourIsStillRefused()
    {
        Assert.True(PremadeAudio.Parse(SpokenManifest(version: 3)).HasSpoken(SpokenLine.Title));
        Assert.Throws<PremadeAudioException>(() => PremadeAudio.Parse(SpokenManifest(version: 4)));
    }

    [Fact]
    public void TheEnding_HasNoSourceEndInsideTheBook_SoARecordedPageCutDropsIt()
    {
        // StopBeforeRecordedPage keeps `SourceEnd <= boundary`: the ending line lies after every character, so it never survives a cut.
        const int boundary = 5;
        IReadOnlyList<VoicedSegment> read = SpokenTitleAndEnding.Surround(Pages(), true, TitleSegment(), EndingSegment());

        List<VoicedSegment> cut = read.Where(s => s.SourceEnd <= boundary).ToList();

        Assert.DoesNotContain(cut, s => s.Text == EndingText);
        Assert.Equal([TitleText, "page 0"], cut.Select(s => s.Text));
        Assert.Contains("SourceEnd <= boundary", File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "Reading", "ReadingSession.Recordings.cs")));
    }

    [Fact]
    public void TheVoicing_AddsTheTitleOnlyFromPositionZero_AndTheTitleAndEndingAreNotCountedAsStoryPieces()
    {
        string voicing = File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "StoryVoicing.cs"));

        Assert.Contains("bool opens = fromPosition == 0 && !why.OpeningSaid;", voicing); // Slice 486: nor when the title was already said on its own before a recorded page 1
        Assert.Contains("opens ? SpokenTitleAndEnding.Choose(why.OpeningLine, why.FamilyTitle, premade?.SpokenSegment(why.OpeningLine)) : null", voicing);
        Assert.Contains("SpokenTitleAndEnding.Surround(voiced, opens, title, SpokenTitleAndEnding.Choose(SpokenLine.Ending, why.FamilyEnding, premade?.SpokenSegment(SpokenLine.Ending)))", voicing);
        Assert.Equal(2, voicing.Split("&& !SpokenTitleAndEnding.IsSpokenLine(s)").Length - 1); // SpeaksAnyPiece and ReportVoiceUsed
    }

    [Fact]
    public void TheSession_SkipsAFailedTitleOrEnding_WithoutAFallbackReportAMarkOrABeat()
    {
        string session = ReadingSources.Session();

        Assert.Contains("SkipSpokenLine(read);", session);
        Assert.Contains("sourceStart < 0 || sourceStart > _sentences[^1].End", session);
        Assert.True(session.IndexOf("SkipSpokenLine(read);", StringComparison.Ordinal) < session.IndexOf("ReportPieceFallback(read, index, Sirous.Reading.Application.Usage.FallbackReason.ClipUnplayable)", StringComparison.Ordinal));
    }

    [Fact]
    public void Manifest_WithAClipNameOutsideThePack_Throws()
    {
        string bad = SpokenManifest().Replace("title.m4a", "../title.m4a");

        Assert.Throws<PremadeAudioException>(() => PremadeAudio.Parse(bad));
    }
}
