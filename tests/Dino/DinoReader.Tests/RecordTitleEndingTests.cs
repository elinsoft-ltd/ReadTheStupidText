using DinoReader.BookBuilder;
using DinoReader.Core;
using Sirous.Reading.Application.Reading;

namespace DinoReader.Tests;

/// <summary>Slice 486: the family records the book's name and its ending line as two steps around the book, and a read says each in the family's voice, else the narrator's, else not at all.</summary>
public sealed class RecordTitleEndingTests : IDisposable
{
    private const string Title = "The Three Little Pigs";
    private static readonly StoryClipKey TitleKey = StoryClipKey.OfLine(SpokenLine.Title, "en");
    private static readonly StoryClipKey EndingKey = StoryClipKey.OfLine(SpokenLine.Ending, "en");

    private readonly string _root = Path.Combine(Path.GetTempPath(), "dino-lines-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private FileStoryLibrary Library(string name) => new(Path.Combine(_root, name));

    private static Story Make(string title = Title) => new(
        StoryIds.New(), title, "en", new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero),
        [new StoryPage("Once there were pigs."), new StoryPage("They built a house.")],
        [], CoverStyle.Colour, 0, "supertonic:M1", SourceId: StoryIds.New());

    private static Story WithBothLines(Story story) => StoryRecordings.WithClip(
        StoryRecordings.WithClip(story, TitleKey, new PageRecording("en", 2)), EndingKey, new PageRecording("en", 3));

    private static IReadOnlyList<RecordPiece> Pages() =>
        [new(StoryClipKey.OfPage(0, "en"), RecordSplit.Storyteller, "Once there were pigs."), new(StoryClipKey.OfPage(1, "en"), RecordSplit.Storyteller, "They built a house.")];

    private static VoicedSegment Narrator(SpokenLine line) => SpokenTitleAndEnding.SegmentOf(line, "text", $"/pack/{line}.m4a")!.Value;

    private static SpokenTitleAndEnding.FamilyClip Family(StoryClipKey key) => new(key, "/story/family.m4a");

    // ---- which clip a read plays ----

    [Theory]
    [InlineData(SpokenLine.Title, SpokenLine.Title)]
    [InlineData(SpokenLine.Ending, SpokenLine.Ending)]
    [InlineData(SpokenLine.NowStory, SpokenLine.Title)] // the family's book name also opens a later book of a playlist
    public void The_familys_clip_plays_when_there_is_one_and_keeps_the_narrators_behind_it(SpokenLine line, SpokenLine said)
    {
        VoicedSegment narrator = Narrator(line);

        VoicedSegment chosen = SpokenTitleAndEnding.Choose(line, Family(StoryClipKey.OfLine(said, "en")), narrator)!.Value;

        Assert.Equal("/story/family.m4a", PremadeClipMarker.PathOf(chosen));
        SpokenTitleAndEnding.LineTag tag = SpokenTitleAndEnding.TagOf(chosen)!;
        Assert.Equal(said, tag.Line);
        Assert.Equal(StoryClipKey.OfLine(said, "en"), tag.Family);
        Assert.Equal(narrator, tag.Narrator);
        Assert.True(SpokenTitleAndEnding.IsSpokenLine(chosen));
    }

    [Fact]
    public void Without_a_family_clip_the_narrators_plays_and_with_neither_the_line_is_left_out()
    {
        VoicedSegment narrator = Narrator(SpokenLine.Title);

        Assert.Equal(narrator, SpokenTitleAndEnding.Choose(SpokenLine.Title, null, narrator));
        Assert.Null(SpokenTitleAndEnding.TagOf(narrator)!.Family);
        Assert.Null(SpokenTitleAndEnding.Choose(SpokenLine.Title, null, null));
        Assert.Null(SpokenTitleAndEnding.Choose(SpokenLine.Ending, null, null));
    }

    [Fact]
    public void A_family_clip_plays_in_a_book_with_no_narrator_clip()
    {
        VoicedSegment ending = SpokenTitleAndEnding.Choose(SpokenLine.Ending, Family(EndingKey), null)!.Value;

        Assert.Null(SpokenTitleAndEnding.TagOf(ending)!.Narrator);
        IReadOnlyList<VoicedSegment> read = SpokenTitleAndEnding.Surround([new VoicedSegment("page", "voice", 0, 0, 10, null)], fromFirstPage: false, title: null, ending: ending);
        Assert.Equal(["page", string.Empty], read.Select(s => s.Text));
        Assert.True(read[^1].SourceStart > 10); // after every page, so a recorded page's cut drops it as it drops the narrator's
    }

    [Fact]
    public void The_familys_clip_is_offered_only_in_its_language_and_with_read_with_my_voice_on()
    {
        Story story = WithBothLines(Make()) with { UseRecordings = true };

        Assert.Equal(TitleKey, StoryRecordings.PlayingLine(story, SpokenLine.Title, "en"));
        Assert.Equal(EndingKey, StoryRecordings.PlayingLine(story, SpokenLine.Ending, "en"));
        Assert.Null(StoryRecordings.PlayingLine(story, SpokenLine.Title, "fa"));
        Assert.Null(StoryRecordings.PlayingLine(story with { UseRecordings = false }, SpokenLine.Title, "en"));
        Assert.Null(StoryRecordings.PlayingLine(Make() with { UseRecordings = true }, SpokenLine.Ending, "en"));
    }

    [Fact]
    public void A_recorded_line_is_no_clip_of_a_page()
    {
        Story story = WithBothLines(Make()) with { UseRecordings = true };

        Assert.Empty(StoryRecordings.PlayingClips(story, "en"));
        Assert.Null(StoryRecordings.ClipCovering(story, 0, 0, "en"));
        Assert.Empty(StoryRecordings.Overlapping(story, StoryClipKey.OfPage(0, "en")).Where(k => k.Line is not null));
        Assert.Equal(0, StoryRecordings.CountOfPages(story, "en"));
        Assert.Equal(0, StoryRecordings.PagesRecorded(story, "en"));

        Story withPage = StoryRecordings.WithClip(story, StoryClipKey.OfPage(0, "en"), new PageRecording("en", 9));
        Assert.NotNull(StoryRecordings.ClipOf(withPage, TitleKey)); // recording page 1 keeps the title
        Assert.NotNull(StoryRecordings.ClipOf(withPage, EndingKey));
        Assert.Equal(1, StoryRecordings.CountOfPages(withPage, "en"));
    }

    // ---- the steps ----

    [Fact]
    public void The_title_is_the_first_step_and_the_ending_the_last()
    {
        IReadOnlyList<RecordPiece> steps = RecordLines.Around(Pages(), Title, "en");

        Assert.Equal([TitleKey, StoryClipKey.OfPage(0, "en"), StoryClipKey.OfPage(1, "en"), EndingKey], steps.Select(p => p.Key));
        Assert.Equal(Title, steps[0].Text);
        Assert.Equal(StoryEndingLine.Ending("en", Title), steps[^1].Text);
        Assert.Equal(Pages(), RecordLines.OwnOf(steps)); // what "Line n of m" counts
        Assert.Empty(RecordLines.Around([], Title, "en"));
    }

    [Theory]
    [InlineData(0, 0)] // "Start recording" and "Record again from the start" begin with the title
    [InlineData(1, 2)] // "Record the rest" begins at the same piece of the book as before
    [InlineData(5, 6)]
    [InlineData(-1, 0)]
    public void The_walk_begins_at_the_title_or_at_the_books_own_piece(int own, int step) => Assert.Equal(step, RecordLines.StartIndex(own));

    [Fact]
    public void Listen_and_change_has_only_the_lines_the_family_recorded()
    {
        Story titled = StoryRecordings.WithClip(Make(), TitleKey, new PageRecording("en", 2));

        Assert.Equal([TitleKey, StoryClipKey.OfPage(0, "en"), StoryClipKey.OfPage(1, "en")], RecordLines.AroundRecorded(titled, Pages(), Title, "en").Select(p => p.Key));
        Assert.Equal(Pages(), RecordLines.AroundRecorded(Make(), Pages(), Title, "en")); // a book recorded before this slice lists what it listed
        Assert.True(RecordLines.AnyRecorded(titled, "en"));
        Assert.False(RecordLines.AnyRecorded(titled, "fa"));
        Assert.False(RecordLines.AnyRecorded(Make(), "en"));
    }

    [Theory]
    [InlineData(RecordRowState.NotRecorded, true)]
    [InlineData(RecordRowState.Recorded, true)]
    [InlineData(RecordRowState.Recording, false)]
    public void The_ending_step_has_the_title_steps_buttons_without_Done(RecordRowState state, bool doneOnTitle)
    {
        RecordRowShown title = RecordStepRules.ShownFor(state, onboarding: false, listening: false, SpokenLine.Title);
        RecordRowShown ending = RecordStepRules.ShownFor(state, onboarding: false, listening: false, SpokenLine.Ending);

        Assert.Equal(doneOnTitle, title.Done);
        Assert.False(ending.Done);
        Assert.Equal(title with { Done = false }, ending);
    }

    // ---- the clips as files ----

    [Fact]
    public void The_two_clips_have_file_names_of_their_own()
    {
        Assert.Equal("rec-en-title.m4a", StoryRecordings.DefaultFileNameOf(TitleKey));
        Assert.Equal("rec-en-ending.m4a", StoryRecordings.DefaultFileNameOf(EndingKey));
        foreach (StoryClipKey key in new[] { TitleKey, EndingKey })
        {
            string fresh = StoryRecordings.NewFileName(key);
            Assert.True(StoryRecordings.IsRecordingFileName(fresh));
            Assert.True(StoryRecordings.IsFreshFileNameOf(fresh, key));
            Assert.False(StoryRecordings.IsFreshFileNameOf(fresh, StoryClipKey.OfPage(0, "en")));
        }
    }

    [Fact]
    public void The_story_file_keeps_them_in_a_list_an_older_app_does_not_read_as_page_clips()
    {
        Story story = StoryRecordings.WithClip(WithBothLines(Make()), StoryClipKey.OfLine(SpokenLine.Title, "fa"), new PageRecording("fa", 4));

        string json = StoryJson.Serialize(story);
        Story read = StoryJson.Deserialize(json);

        Assert.Equal(StoryRecordings.Clips(story).Select(c => (c.Key, c.Value.Seconds)), StoryRecordings.Clips(read).Select(c => (c.Key, c.Value.Seconds)));
        using System.Text.Json.JsonDocument file = System.Text.Json.JsonDocument.Parse(json);
        System.Text.Json.JsonProperty[] lists = file.RootElement.EnumerateObject().Where(p => p.Name.EndsWith("Recordings", StringComparison.OrdinalIgnoreCase) && p.Value.ValueKind == System.Text.Json.JsonValueKind.Array).ToArray();
        System.Text.Json.JsonProperty only = Assert.Single(lists, p => p.Value.GetArrayLength() > 0);
        Assert.Equal("LineRecordings", only.Name, ignoreCase: true);
        Assert.DoesNotContain("LineRecordings", StoryJson.Serialize(Make()), StringComparison.OrdinalIgnoreCase); // a book without them is written as before
    }

    [Fact]
    public async Task A_backup_carries_them_and_a_restore_brings_them_back_with_their_audio()
    {
        FileStoryLibrary source = Library("source");
        Story story = Make();
        await source.AddAsync(story);
        await SaveTakeAsync(source, story, TitleKey, "title-audio");
        await SaveTakeAsync(source, (await source.ListAsync()).Single(), EndingKey, "ending-audio");
        FileStoryLibrary phone = Library("phone");
        await phone.AddAsync(Make() with { SourceId = story.SourceId });

        using var backup = new MemoryStream();
        await StoryBackupWriter.WriteAsync(await source.ListAsync(), source, backup, BackupFormat.StateOnly, null);
        await StoryBackupReader.RestoreAsync(new MemoryStream(backup.ToArray()), phone);

        Story restored = (await phone.ListAsync()).Single();
        Assert.Equal([TitleKey, EndingKey], StoryRecordings.Clips(restored).Select(c => c.Key));
        Assert.Equal("title-audio", File.ReadAllText(phone.TryResolveFile(restored.Id, StoryRecordings.FileOf(restored, TitleKey))!));
        Assert.Equal("ending-audio", File.ReadAllText(phone.TryResolveFile(restored.Id, StoryRecordings.FileOf(restored, EndingKey))!));
    }

    [Fact]
    public void A_backup_of_a_renamed_book_does_not_bring_the_old_name_back()
    {
        Story backed = WithBothLines(Make("The Three Pigs"));

        Assert.Empty(StoryRecordings.MergeableClips(Make(), backed, _ => true)); // the clips say another title
        Assert.Equal([TitleKey, EndingKey], StoryRecordings.MergeableClips(Make(), WithBothLines(Make()), _ => true));
    }

    [Fact]
    public void A_new_version_of_a_book_keeps_them()
    {
        Story stored = WithBothLines(Make());
        Story bundled = Make() with { Pages = [new StoryPage("A new first page."), new StoryPage("They built a house.")] };

        IReadOnlyList<StarterUpdate.ClipMove> moves = StarterUpdate.PieceMoves(stored, bundled);
        Story updated = StarterUpdate.WithMovedClips(bundled, stored, moves);

        Assert.Equal([TitleKey, EndingKey], StoryRecordings.Clips(updated).Select(c => c.Key));
    }

    private static async Task SaveTakeAsync(FileStoryLibrary library, Story story, StoryClipKey key, string audio)
    {
        await library.StoreClipAsync(story.Id, key, path => File.WriteAllTextAsync(path, audio));
        await library.UpdateAsync(StoryRecordings.WithClip(story, key, new PageRecording("en", 2)));
    }

    // ---- the counts ----

    [Fact]
    public void The_counts_name_the_line_and_what_happened_and_the_Worker_takes_exactly_those()
    {
        Assert.Equal("title:skip", UsageDetail.RecordLine(SpokenLine.Title, UsageDetail.LineSkip));
        Assert.Equal("ending:recorded", UsageDetail.RecordLine(SpokenLine.Ending, UsageDetail.LineRecorded));
        Assert.Equal("title:family", UsageDetail.SpokenLine(SpokenLine.Title, family: true));
        Assert.Equal("now_story:narrator", UsageDetail.SpokenLine(SpokenLine.NowStory, family: false));

        string source = WorkerEventsSource.Read(StarterBuilder.RepoRoot());
        string[] actions =
        [
            UsageDetail.LineShown, UsageDetail.LineRecord, UsageDetail.LineStop, UsageDetail.LineRecordAgain, UsageDetail.LinePlay, UsageDetail.LinePlayOld, UsageDetail.LineKeepOld, UsageDetail.LineNext, UsageDetail.LineSkip,
            UsageDetail.LineDone, UsageDetail.LineBack, UsageDetail.LineUseDino, UsageDetail.LineUndo, UsageDetail.LineRecorded,
        ];
        Assert.Contains($"RECORD_LINES = {Listed(UsageDetail.LineTitle, UsageDetail.LineEnding)}", source);
        Assert.Contains($"RECORD_LINE_ACTIONS = {Listed(actions)}", source);
        Assert.Contains($"SPOKEN_LINES = {Listed(UsageDetail.LineTitle, UsageDetail.LineEnding, UsageDetail.LineNowStory)}", source);
        Assert.Contains($"SPOKEN_LINE_VOICES = {Listed(UsageDetail.VoiceFamily, UsageDetail.VoiceNarrator)}", source);
        Assert.Contains($"  {UsageEventName.RecordLine}: {{", source);
        Assert.Contains($"  {UsageEventName.SpokenLine}: {{", source);
    }

    private static string Listed(params string[] values) => $"[{string.Join(", ", values.Select(v => $"\"{v}\""))}]";

    // Each count sits at its moment in the page and the reader (the pages need a phone, so the source is read as elsewhere in this suite).
    [Theory]
    [InlineData("LineShown", "private void CountLineShown()")]
    [InlineData("LineStop", "private Task StopByButtonAsync()")]
    [InlineData("LineDone", "private Task LeaveByButtonAsync(bool toCaller)")]
    [InlineData("LineBack", "private Task LeaveByButtonAsync(bool toCaller)", 3)] // the header's Back, the swipe back of "Listen and change", and the edge swipe out of the page (OnDisappearing)
    [InlineData("LinePlayOld", "private Task PlayOldTakeAsync()")]
    [InlineData("LineKeepOld", "private Task KeepOldAsync()")]
    [InlineData("LineRecord", "private async Task StartRecordingAsync()")]
    [InlineData("LineRecordAgain", "private async Task StartRecordingAsync()")]
    [InlineData("LineSkip", "SkipAsync()")]
    [InlineData("LineNext", "NextAsync()")]
    [InlineData("LinePlay", "TogglePlaybackAsync()")]
    [InlineData("LineUseDino", "private async Task GiveBackToDinoAsync()")]
    [InlineData("LineUndo", "private async Task RestoreClipAsync()")]
    [InlineData("LineRecorded", null)]
    public void The_Record_screen_counts_each_button_of_a_line_once_in_its_own_handler(string action, string? handler, int places = 1)
    {
        string page = AppSource("RecordPage.cs");
        string count = $"UsageDetail.{action}";
        int at = page.IndexOf(count + ")", StringComparison.Ordinal) is var direct and >= 0 ? direct : page.IndexOf(count + " ", StringComparison.Ordinal);

        Assert.True(at >= 0, count);
        Assert.Equal(places, System.Text.RegularExpressions.Regex.Count(page, $@"UsageDetail\.{action}\b"));
        if (handler is not null)
        {
            int start = page.LastIndexOf(handler, at, StringComparison.Ordinal);
            Assert.True(start >= 0, handler);
            Assert.DoesNotContain("\n\t}", page[start..at]); // still inside that method
        }
    }

    [Fact]
    public void The_swipe_back_of_Listen_and_change_is_counted_as_back()
    {
        string page = AppSource("RecordPage.cs");
        int start = page.IndexOf("private Task SwipeBackAsync()", StringComparison.Ordinal);
        string swipe = page[start..page.IndexOf("\n\t}", start, StringComparison.Ordinal)];

        Assert.Contains("CountLine(UsageDetail.LineBack)", swipe);
    }

    [Fact]
    public void The_Record_screen_tells_the_button_rule_about_a_take_not_saved_yet()
    {
        string shown = AppSource("RecordPage.cs").Split('\n').Single(line => line.Contains("RecordStepRules.ShownFor(")); // Slice 701: the answer is changed for setup before it is returned

        Assert.Contains("newTake: _take is not null", shown);
    }

    [Fact]
    public void Listen_and_change_opens_for_a_book_with_only_a_recorded_title_or_ending()
    {
        string canListen = AppSource("RecordIntroPage.cs").Split('\n').Single(line => line.Contains("bool canListen ="));

        Assert.Contains("RecordLines.AnyRecorded(story, _language)", canListen); // the walk of the book's own pieces leaves the two lines out
    }

    [Fact]
    public void The_reader_counts_whose_voice_said_a_line_once_it_plays()
    {
        string session = ReadingSources.Session();

        Assert.Contains("LineSpoken?.Invoke(story, tag.Line, tag.Family is not null, language)", session);
        Assert.Contains("UsageDetail.SpokenLine(line, family)", AppSource("Reading/ReadingCounts.cs"));
        Assert.Contains("_session.LineSpoken -= _lineSpokenHandler", AppSource("Reading/ReadingCounts.cs"));
        Assert.True(DemoReadCounting.Counts(UsageEventName.SpokenLine, demoRead: false));
        Assert.False(DemoReadCounting.Counts(UsageEventName.SpokenLine, demoRead: true)); // the first run's sample read is no family reading
    }

    private static string AppSource(string file) =>
        File.ReadAllText(Path.Combine([StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", .. file.Split('/')])).ReplaceLineEndings("\n");
}
