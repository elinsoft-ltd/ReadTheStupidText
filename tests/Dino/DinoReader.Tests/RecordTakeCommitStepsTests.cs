using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 557: the take commit, the clip removal and the replaced-file delete that moved out of the Record page, run against a real <see cref="FileStoryLibrary"/>.</summary>
[Collection(PartTakesCollection.Name)]
public sealed class RecordTakeCommitStepsTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dino-recordsteps-" + Guid.NewGuid().ToString("N"));

    public RecordTakeCommitStepsTests() => PartTakes.Enabled = true;

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private async Task<(FileStoryLibrary Library, Story Story)> BookAsync()
    {
        var library = new FileStoryLibrary(Path.Combine(_folder, "lib"));
        var story = new Story(StoryIds.New(), "Pigs", "en", DateTimeOffset.UnixEpoch, [new StoryPage("One."), new StoryPage("Two.")], [], CoverStyle.Colour, 0, string.Empty);
        await library.AddAsync(story);
        return (library, (await library.GetAsync(story.Id))!);
    }

    private string TakeFile()
    {
        Directory.CreateDirectory(_folder);
        string path = Path.Combine(_folder, Guid.NewGuid().ToString("N") + ".m4a");
        File.WriteAllBytes(path, [1, 2, 3, 4]);
        return path;
    }

    [Fact]
    public async Task A_first_take_is_copied_in_saved_on_the_story_and_the_temp_file_stays()
    {
        (FileStoryLibrary library, Story story) = await BookAsync();
        StoryClipKey key = StoryClipKey.OfPage(0, "en");
        string temp = TakeFile();

        TakeCommitted committed = await RecordTakeCommit.CommitAsync(library, story.Id, story, key, null, temp, TimeSpan.FromSeconds(3));

        Assert.True(committed.First);
        Assert.Empty(committed.ReplacedFiles);
        Assert.Equal(1, StoryRecordings.Count(committed.Story));
        Assert.True(File.Exists(temp)); // a copy: the caller removes the temp file once the story has saved
        Assert.True(File.Exists(library.TryResolveFile(story.Id, committed.FileName)!));
    }

    [Fact]
    public async Task A_retake_replaces_the_old_clip_and_names_its_file_for_deleting()
    {
        (FileStoryLibrary library, Story story) = await BookAsync();
        StoryClipKey key = StoryClipKey.OfPage(0, "en");
        TakeCommitted first = await RecordTakeCommit.CommitAsync(library, story.Id, story, key, null, TakeFile(), TimeSpan.FromSeconds(2));

        TakeCommitted second = await RecordTakeCommit.CommitAsync(library, story.Id, first.Story, key, null, TakeFile(), TimeSpan.FromSeconds(4));

        Assert.False(second.First);
        Assert.Equal([first.FileName], second.ReplacedFiles);
        Assert.NotEqual(first.FileName, second.FileName); // a fresh name each commit: nothing is overwritten
        Assert.Equal(1, StoryRecordings.Count(second.Story));
    }

    [Fact]
    public async Task The_after_placed_hook_runs_with_the_new_file_name_before_the_story_names_it()
    {
        (FileStoryLibrary library, Story story) = await BookAsync();
        string? seen = null;
        bool storyKnewIt = true;

        TakeCommitted committed = await RecordTakeCommit.CommitAsync(library, story.Id, story, StoryClipKey.OfPage(1, "en"), null, TakeFile(), TimeSpan.FromSeconds(1), async file =>
        {
            seen = file;
            storyKnewIt = StoryRecordings.Count((await library.GetAsync(story.Id))!) > 0;
        });

        Assert.Equal(committed.FileName, seen);
        Assert.False(storyKnewIt);
    }

    [Fact]
    public async Task A_missing_temp_file_throws_and_leaves_the_story_unchanged()
    {
        (FileStoryLibrary library, Story story) = await BookAsync();

        await Assert.ThrowsAnyAsync<IOException>(() => RecordTakeCommit.CommitAsync(library, story.Id, story, StoryClipKey.OfPage(0, "en"), null, Path.Combine(_folder, "nope.m4a"), TimeSpan.FromSeconds(1)));

        Assert.Equal(0, StoryRecordings.Count((await library.GetAsync(story.Id))!));
    }

    [Fact]
    public async Task Removing_a_clip_saves_the_story_without_it_on_top_of_the_latest_stored_one()
    {
        (FileStoryLibrary library, Story story) = await BookAsync();
        StoryClipKey one = StoryClipKey.OfPage(0, "en");
        StoryClipKey two = StoryClipKey.OfPage(1, "en");
        TakeCommitted a = await RecordTakeCommit.CommitAsync(library, story.Id, story, one, null, TakeFile(), TimeSpan.FromSeconds(1));
        await RecordTakeCommit.CommitAsync(library, story.Id, a.Story, two, null, TakeFile(), TimeSpan.FromSeconds(1));

        Story without = await RecordTakeCommit.RemoveClipAsync(library, a.Story, one); // the page's story is older than the stored one: the second clip must survive

        Assert.Equal(1, StoryRecordings.Count(without));
        Assert.Equal(1, StoryRecordings.Count((await library.GetAsync(story.Id))!));
    }

    [Fact]
    public async Task Deleting_replaced_files_reports_a_failure_by_name_and_carries_on()
    {
        (FileStoryLibrary library, Story story) = await BookAsync();
        var reported = new List<string>();

        await RecordTakeCommit.DeleteReplacedAsync(library, story.Id, ["rec-0-aaaaaaaa.m4a"], (name, _) => reported.Add(name));

        Assert.Empty(reported); // deleting a file that is not there is no failure; the call never throws
    }
}
