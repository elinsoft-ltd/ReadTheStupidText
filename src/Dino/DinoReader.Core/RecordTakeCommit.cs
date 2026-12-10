namespace DinoReader.Core;

/// <summary>What <see cref="RecordTakeCommit.CommitAsync"/> stored: the story as saved, the files the take replaced (deleted by <see cref="RecordTakeCommit.DeleteReplacedAsync"/>), whether it was the first recording of those sentences, and the new clip's file name.</summary>
public sealed record TakeCommitted(Story Story, IReadOnlyList<string> ReplacedFiles, bool First, bool ReplacesBeyond, string FileName);

/// <summary>
/// Slice 557 (moved out of the Record page so a test runs the real steps): the one place a take becomes a clip, the removal of a clip, and the best-effort delete of replaced files. The page keeps the wait overlay,
/// the alerts, the log lines and the usage count.
/// </summary>
public static class RecordTakeCommit
{
    /// <summary>
    /// The take goes into a file with a fresh name (nothing is overwritten), <paramref name="afterPlaced"/> runs (the onboarding owns the try from this moment, before the story names the clip, so a kill in between still finds the
    /// file), the story is saved once with the new clip added and the replaced clips off (<see cref="PartTakeCommit"/>). The replaced files are not deleted here: the caller deletes them after this returns.
    /// If the save fails the new file goes and the old clips and files are untouched.
    /// </summary>
    public static async Task<TakeCommitted> CommitAsync(IStoryLibrary library, string storyId, Story shown, StoryClipKey key, SentenceCover? cover, string takePath, TimeSpan length, Func<string, Task>? afterPlaced = null)
    {
        string fileName = StoryRecordings.NewFileName(key);
        await library.StoreRecordingFileAsync(storyId, fileName, path =>
        {
            File.Copy(takePath, path, overwrite: true); // a copy: the take stays where it is until the story has saved
            return Task.CompletedTask;
        });
        if (afterPlaced is not null)
        {
            await afterPlaced(fileName);
        }

        var recording = new PageRecording(key.Language, StoryRecordings.WholeSeconds(length), fileName, cover);
        PartTakeSaved saved = await PartTakeCommit.SaveAsync(library, storyId, shown, key, recording, cover);
        return new TakeCommitted(saved.Story, saved.ReplacedFiles, saved.First, saved.ReplacesBeyond, fileName);
    }

    /// <summary>Best effort: the story already names the new clip, so a replaced file that cannot be deleted is only disk space, never a failed recording. <paramref name="onFailure"/> gets its name and the error.</summary>
    public static async Task DeleteReplacedAsync(IStoryLibrary library, string storyId, IReadOnlyList<string> fileNames, Action<string, Exception>? onFailure = null)
    {
        foreach (string name in fileNames)
        {
            try
            {
                await library.DeleteFileAsync(storyId, name);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // no-fallback: the recording is saved; a replaced file left on disk is only disk space, except an orphan that a later read can adopt again once the new take is removed, so the caller logs its name
                onFailure?.Invoke(name, ex);
            }
        }
    }

    /// <summary>Saves the story without the clip <paramref name="key"/> (on top of the latest stored story) and returns it; the clip's file is deleted by the caller afterwards. A failed save throws and changes nothing.</summary>
    public static async Task<Story> RemoveClipAsync(IStoryLibrary library, Story shown, StoryClipKey key)
    {
        Story latest = await library.GetAsync(shown.Id) ?? shown;
        Story without = StoryRecordings.WithoutClip(latest, key);
        await library.UpdateAsync(without);
        return without;
    }
}
