using System.Text.Json;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 362 and Slice 701: the one bundled page the listen and voice steps use, its read, the try's cleanup (Slice 362, Decision 1) and the path of the steps.</summary>
public class OnboardingDemoTests
{
    [Fact]
    public void The_steps_use_one_page_the_straw_house_of_the_three_little_pigs()
    {
        Assert.Equal(new OnboardingDemoPage(OnboardingDemo.ThreeLittlePigsId, 5, "Pip"), OnboardingDemo.Page);
        Assert.Equal(4, OnboardingDemo.Page.PageIndex);
    }

    [Fact]
    public void The_sample_gives_the_lines_of_a_language_and_the_english_ones_for_a_language_it_does_not_hold()
    {
        OnboardingSample sample = Sample();

        Assert.Equal(["en", "fr"], sample.Languages.Order());
        Assert.Equal("Toc !", sample.LinesOf("fr")[0].Text);
        Assert.Equal("fr", sample.Held("fr"));
        Assert.Equal(sample.LinesOf("en"), sample.LinesOf("xx"));
        Assert.Equal("en", sample.Held("xx"));
    }

    [Fact]
    public void The_character_is_the_last_speaker_of_the_page_and_its_line_is_the_one_in_the_asked_language()
    {
        OnboardingSample sample = Sample();

        Assert.Equal("Pip", sample.Character);
        Assert.Equal("Non, a dit Pip.", sample.CharacterLine("fr"));
        Assert.Equal("No, said Pip.", sample.CharacterLine("xx"));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"languages\":{\"fr\":[]}}")]
    [InlineData("not json")]
    public void A_file_that_is_not_a_sample_is_refused(string json) => Assert.ThrowsAny<JsonException>(() => OnboardingSample.Parse(json));

    [Fact]
    public void The_read_goes_clip_by_clip_and_names_the_line_of_each_until_the_page_ends()
    {
        OnboardingReadAlong read = new();
        Assert.Null(read.Current);
        read.Start(Sample().ClipsOf("en"));

        List<(string File, int? Line)> heard = [(read.Current!.File, read.Line)];
        while (read.Next())
        {
            heard.Add((read.Current!.File, read.Line));
        }

        Assert.Equal([("en-1.m4a", 0), ("en-2.m4a", 1), ("en-3.m4a", 1), ("en-4.m4a", 2)], heard);
        Assert.Null(read.Current);
        Assert.Null(read.Line);
        Assert.False(read.Next()); // an end that comes twice stays the end
    }

    [Fact]
    public void A_stop_ends_the_read_and_changes_its_run_number()
    {
        OnboardingReadAlong read = new();
        int run = read.Start(Sample().ClipsOf("en"));

        read.Stop();

        Assert.Null(read.Current);
        Assert.NotEqual(run, read.Run);
    }

    [Theory]
    [InlineData(375, 480)]
    [InlineData(600, 640)]
    [InlineData(600, 200)]
    [InlineData(100, 900)]
    public void The_picture_covers_its_frame_and_keeps_its_shape(double width, double height)
    {
        (double x, double y, double w, double h) = OnboardingDemo.Cover(width, height);

        Assert.True(x <= 0.001 && y <= 0.001 && x + w >= width - 0.001 && y + h >= height - 0.001, $"{x},{y},{w},{h}");
        Assert.Equal(OnboardingDemo.PictureWidth / OnboardingDemo.PictureHeight, w / h, 6);
    }

    [Theory]
    [InlineData(401, 581)]
    [InlineData(380, 581)]
    [InlineData(340, 581)]
    [InlineData(300, 600)]
    public void Pip_stands_whole_inside_a_narrow_frame(double width, double height)
    {
        (double x, double _, double w, double _) = OnboardingDemo.Cover(width, height);
        double scale = w / OnboardingDemo.PictureWidth;
        (double left, double right) = OnboardingDemo.PipColumns;

        Assert.True(x + (left * scale) >= 0 && x + (right * scale) <= width, $"{x},{w}");
    }

    [Theory]
    [InlineData(867, 613)]
    [InlineData(1200, 800)]
    public void A_wide_frame_keeps_the_centred_picture(double width, double height)
    {
        (double x, double _, double w, double _) = OnboardingDemo.Cover(width, height);

        Assert.Equal((width - w) * 0.5, x, 6);
    }

    [Fact]
    public void Only_the_clips_the_try_recorded_are_listed_for_deletion()
    {
        Story book = new(StoryIds.New(), "Pigs", "en", DateTimeOffset.UnixEpoch, Enumerable.Range(0, 14).Select(i => new StoryPage($"Page {i}.")).ToList(), [], CoverStyle.Colour, 0, string.Empty);
        StoryClipKey before = StoryClipKey.OfPage(2, "en");
        StoryClipKey tried = StoryClipKey.OfPage(12, "en");
        Story story = StoryRecordings.WithClip(StoryRecordings.WithClip(book, before, new PageRecording("en", 3, "rec-3-aa.m4a")), tried, new PageRecording("en", 4, "rec-13-bb.m4a"));
        OnboardingTryRecord record = new(book.Id, [new TryClip(tried, "rec-13-bb.m4a")]);

        Assert.Equal([tried], record.ClipsToDelete(story));
    }

    [Fact]
    public void A_clip_replaced_since_or_already_gone_is_not_listed()
    {
        Story book = new(StoryIds.New(), "Pigs", "en", DateTimeOffset.UnixEpoch, Enumerable.Range(0, 14).Select(i => new StoryPage($"Page {i}.")).ToList(), [], CoverStyle.Colour, 0, string.Empty);
        StoryClipKey key = StoryClipKey.OfPage(12, "en");
        OnboardingTryRecord record = new(book.Id, [new TryClip(key, "rec-13-bb.m4a")]);
        Story replaced = StoryRecordings.WithClip(book, key, new PageRecording("en", 4, "rec-13-cc.m4a"));

        Assert.Empty(record.ClipsToDelete(replaced));
        Assert.Empty(record.ClipsToDelete(book));
    }

    [Fact]
    public void A_clip_of_another_book_joins_the_record_and_keeps_the_earlier_ones_listed()
    {
        StoryClipKey key = StoryClipKey.OfPage(12, "en");
        OnboardingTryRecord record = new OnboardingTryRecord("book-a", []).With(key, "a.m4a", "book-a").With(key, "b.m4a", "book-b");

        OnboardingTryRecord? back = OnboardingTryRecord.FromJson(record.ToJson());

        Assert.NotNull(back);
        Assert.Equal(2, back.Clips.Count);
        Assert.Equal(["book-a", "book-b"], back.PerBook().Select(r => r.BookId).Order().ToList());
        Assert.Contains(new TryClip(key, "a.m4a"), back.Clips);
        Assert.Contains(new TryClip(key, "b.m4a", "book-b"), back.Clips);
    }

    [Fact]
    public void The_record_survives_a_round_trip_and_a_re_recorded_key_replaces_its_clip()
    {
        StoryClipKey key = new(12, 0, 1, "en");
        OnboardingTryRecord record = new OnboardingTryRecord("book", []).With(key, "a.m4a").With(new StoryClipKey(12, 2, 3, "en"), "b.m4a").With(key, "c.m4a");

        OnboardingTryRecord? back = OnboardingTryRecord.FromJson(record.ToJson());

        Assert.NotNull(back);
        Assert.Equal("book", back.BookId);
        Assert.Equal(record.Clips, back.Clips);
        Assert.Equal(2, back.Clips.Count);
        Assert.Contains(new TryClip(key, "c.m4a"), back.Clips);
        Assert.Null(OnboardingTryRecord.FromJson("not json"));
        Assert.Null(OnboardingTryRecord.FromJson(null));
    }

    [Theory]
    [InlineData(false, null, false)]
    [InlineData(true, OnboardingStep.Voice, false)]
    [InlineData(true, OnboardingStep.Listen, true)]
    [InlineData(true, null, true)]
    public void An_abandoned_try_is_deleted_at_start_unless_onboarding_is_on_the_voice_step(bool recordExists, OnboardingStep? step, bool expected) =>
        Assert.Equal(expected, OnboardingTryRules.DeleteAtStart(recordExists, step));

    [Fact]
    public void The_bar_has_one_segment_per_real_step_and_each_step_fills_up_to_itself()
    {
        Assert.Equal(6, OnboardingFlow.Count(withNotifications: true));
        Assert.Equal(5, OnboardingFlow.Count(withNotifications: false)); // Slice 629: no push (Windows), the step is left out and not counted; Slice 826: the lock step is the fifth
        Assert.Equal([1, 2, 3, 4, 5, 6], OnboardingFlow.InOrder.Select(OnboardingFlow.FilledAt));
        Assert.Equal(1, OnboardingFlow.NumberOf(OnboardingStep.Language));
        Assert.Equal(5, OnboardingFlow.NumberOf(OnboardingStep.Lock));
        Assert.Equal(6, OnboardingFlow.NumberOf(OnboardingStep.Notifications));
    }

    [Fact]
    public void Each_step_counts_under_its_own_closed_name_and_the_path_runs_in_order()
    {
        Assert.Equal(IntroSteps.Onboarding.Take(OnboardingFlow.Count(withNotifications: true)), OnboardingFlow.InOrder.Select(OnboardingFlow.NameOf));
        Assert.Equal(OnboardingStep.StoryLanguages, OnboardingFlow.After(OnboardingStep.Language, withNotifications: true));
        Assert.Equal(OnboardingStep.Listen, OnboardingFlow.After(OnboardingStep.StoryLanguages, withNotifications: true)); // Slice 701: no books step between them
        Assert.Equal(OnboardingStep.Lock, OnboardingFlow.After(OnboardingStep.Voice, withNotifications: true)); // Slice 826: the lock step sits between voice and notifications
        Assert.Equal(OnboardingStep.Lock, OnboardingFlow.After(OnboardingStep.Voice, withNotifications: false));
        Assert.Equal(OnboardingStep.Notifications, OnboardingFlow.After(OnboardingStep.Lock, withNotifications: true));
        Assert.Null(OnboardingFlow.After(OnboardingStep.Lock, withNotifications: false)); // Slice 418: setup ends after the last step, on the locked shelf; Windows has no push, so the lock step is the last
        Assert.Null(OnboardingFlow.After(OnboardingStep.Notifications, withNotifications: true));
    }

    [Theory]
    [InlineData(OnboardingStep.Notifications, false, true)]
    [InlineData(OnboardingStep.Notifications, true, true)]
    [InlineData(OnboardingStep.Listen, false, false)]
    [InlineData(OnboardingStep.Listen, true, true)]
    public void The_count_never_says_which_way_the_notification_question_was_answered(OnboardingStep step, bool tried, bool counted) =>
        Assert.Equal(counted, OnboardingFlow.CountedAsTried(step, tried));

    [Theory]
    [InlineData(-1, null)]
    [InlineData(0, null)]
    [InlineData(1, null)] // the story languages step is held by its own gate, never by this value
    [InlineData(2, OnboardingStep.Listen)] // the removed books step (Slice 701): on to the step that followed it
    [InlineData(3, OnboardingStep.Listen)]
    [InlineData(4, OnboardingStep.Voice)]
    [InlineData(5, null)] // the removed corner tour step: an install saved on it has nothing left to resume
    [InlineData(6, OnboardingStep.Notifications)]
    [InlineData(7, OnboardingStep.Lock)] // Slice 826: killed on the lock step (or after the voice step ended): setup resumes there
    [InlineData(8, null)]
    public void Only_the_listen_voice_lock_and_notifications_steps_are_resumed_after_a_restart(int stored, OnboardingStep? expected)
    {
        Assert.Equal(expected, OnboardingFlow.Saved(stored));
    }

    [Fact]
    public void The_old_corner_step_value_is_the_one_after_the_last_step()
    {
        Assert.Equal(OnboardingFlow.OldCornerStep, (int)OnboardingStep.Voice + 1);
        Assert.Null(OnboardingFlow.Saved(OnboardingFlow.OldCornerStep));
    }

    [Theory]
    [InlineData(5, true)] // killed on the removed corner tour: the next start finishes onboarding (intro_ended)
    [InlineData(4, false)] // the voice step resumes
    [InlineData(3, false)]
    [InlineData(-1, false)] // not running
    [InlineData(6, false)]
    public void Only_the_old_corner_step_is_finished_at_the_next_start(int stored, bool expected)
    {
        Assert.Equal(expected, OnboardingFlow.IsOldCornerStep(stored));
    }

    [Fact]
    public void The_same_read_can_start_again_in_another_language_and_old_work_sees_that_it_is_over()
    {
        OnboardingReadAlong read = new();
        int first = read.Start([new(0, "en-1.m4a"), new(1, "en-2.m4a")]);
        Assert.True(read.Next());
        Assert.Equal(1, read.Line);

        int second = read.Start([new(0, "fa-1.m4a")]);

        Assert.NotEqual(first, second);
        Assert.Equal(second, read.Run);
        Assert.Equal(new OnboardingSampleClip(0, "fa-1.m4a"), read.Current);
    }

    private static OnboardingSample Sample() => OnboardingSample.Parse(SampleJson);

    private const string SampleJson = """
        {"story":"three-little-pigs","version":36,"page":5,"languages":{
          "en":[{"text":"Knock!","speaker":null,"clips":["en-1.m4a"]},{"text":"Let me in, said Wolf.","speaker":"Wolf","clips":["en-2.m4a","en-3.m4a"]},{"text":"No, said Pip.","speaker":"Pip","clips":["en-4.m4a"]}],
          "fr":[{"text":"Toc !","speaker":null,"clips":["fr-1.m4a"]},{"text":"Non, a dit Pip.","speaker":"Pip","clips":["fr-2.m4a"]}]}}
        """;
}

/// <summary>Slice 362, Decision 1: when onboarding ends the try's clips and their files are gone from the book's folder.</summary>
public sealed class OnboardingTryTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "dino-onb-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public async Task Deleting_the_try_leaves_no_clip_and_no_recording_file_on_the_book()
    {
        FileStoryLibrary library = new(_root);
        Story book = new(StoryIds.New(), "Pigs", "en", DateTimeOffset.UnixEpoch, Enumerable.Range(0, 14).Select(i => new StoryPage($"Page {i}.")).ToList(), [], CoverStyle.Colour, 0, string.Empty);
        await library.AddAsync(book);
        StoryClipKey key = StoryClipKey.OfPage(12, "en");
        string file = await library.StoreRecordingFileAsync(book.Id, "rec-13-ab12cd34.m4a", path => File.WriteAllTextAsync(path, "audio", TestContext.Current.CancellationToken));
        Story tried = StoryRecordings.WithClip(book, key, new PageRecording("en", 4, file));
        await library.UpdateAsync(tried);
        Assert.True(File.Exists(Path.Combine(library.FolderOf(book.Id), file)));

        await OnboardingTry.DeleteAsync(library, new OnboardingTryRecord(book.Id, [new TryClip(key, file)]));

        Story saved = (await library.GetAsync(book.Id))!;
        Assert.Equal(0, StoryRecordings.Count(saved));
        Assert.False(File.Exists(Path.Combine(library.FolderOf(book.Id), file)));
        Assert.Empty(Directory.EnumerateFiles(library.FolderOf(book.Id), "rec-*"));
    }

    [Fact]
    public async Task A_clip_the_book_held_before_the_try_stays()
    {
        FileStoryLibrary library = new(_root);
        Story book = new(StoryIds.New(), "Pigs", "en", DateTimeOffset.UnixEpoch, Enumerable.Range(0, 14).Select(i => new StoryPage($"Page {i}.")).ToList(), [], CoverStyle.Colour, 0, string.Empty);
        await library.AddAsync(book);
        StoryClipKey old = StoryClipKey.OfPage(2, "en");
        StoryClipKey tryKey = StoryClipKey.OfPage(12, "en");
        string oldFile = await library.StoreRecordingFileAsync(book.Id, "rec-3-aa11bb22.m4a", path => File.WriteAllTextAsync(path, "old", TestContext.Current.CancellationToken));
        string tryFile = await library.StoreRecordingFileAsync(book.Id, "rec-13-ab12cd34.m4a", path => File.WriteAllTextAsync(path, "try", TestContext.Current.CancellationToken));
        await library.UpdateAsync(StoryRecordings.WithClip(StoryRecordings.WithClip(book, old, new PageRecording("en", 3, oldFile)), tryKey, new PageRecording("en", 4, tryFile)));

        await OnboardingTry.DeleteAsync(library, new OnboardingTryRecord(book.Id, [new TryClip(tryKey, tryFile)]));

        Story saved = (await library.GetAsync(book.Id))!;
        Assert.Equal(1, StoryRecordings.Count(saved));
        Assert.NotNull(StoryRecordings.ClipOf(saved, old));
        Assert.True(File.Exists(Path.Combine(library.FolderOf(book.Id), oldFile)));
        Assert.False(File.Exists(Path.Combine(library.FolderOf(book.Id), tryFile)));
    }

    [Fact]
    public async Task A_book_that_is_gone_is_nothing_to_delete()
    {
        FileStoryLibrary library = new(_root);

        await OnboardingTry.DeleteAsync(library, new OnboardingTryRecord("missing-book", [new TryClip(StoryClipKey.OfPage(0, "en"), "rec-1-aa.m4a")]));
    }
}
