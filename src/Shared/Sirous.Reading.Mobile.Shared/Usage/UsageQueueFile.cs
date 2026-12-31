using System.Diagnostics;

namespace Sirous.Reading.Mobile.Shared.Usage;

/// <summary>Slice 788: where the counts not sent yet are kept, as one text. Every call happens under the queue's lock.</summary>
public interface IUsageQueueStore
{
    /// <summary>The stored queue, or null when there is none; throws when it is there but could not be read.</summary>
    string? Read();

    /// <summary>Replaces the stored queue; throws when it could not be saved.</summary>
    void Write(string json);

    /// <summary>Forgets the stored queue; throws when it could not.</summary>
    void Remove();

    /// <summary>True when a failed save after a count, a send or a clear is not a failed edit: the rows in memory are right and are saved again later (the Windows file). False, the preference's rule: the edit fails.</summary>
    bool KeepsUnsaved => false;
}

/// <summary>
/// Slice 788: the queue in a file of its own, for Windows, where one preference value holds at most 8 KB, 4,096 characters (about 11 counts), and a longer queue could not be saved.
/// Pure (a path, and the old preference value passed in), so it is tested without MAUI. A write goes to a temporary file that is then moved over the real one, so a kill never leaves half a queue.
/// A file that exists always wins over the old value, an empty one too: that is why <see cref="Remove"/> empties the file instead of deleting it. So counts from the installed version are sent once, and never come back.
/// </summary>
/// <param name="path">The queue's file.</param>
/// <param name="readOld">Reads the value an earlier version kept in the preferences, null when there is none.</param>
/// <param name="dropOld">Deletes that value.</param>
/// <param name="pause">Waits this many milliseconds before the move is tried again; a test passes its own.</param>
public sealed class UsageQueueFile(string path, Func<string?> readOld, Action dropOld, Action<int>? pause = null) : IUsageQueueStore
{
    private const string TempSuffix = ".tmp";

    // Another program (antivirus, backup) can hold the file for a moment. A save may run on the UI thread, so all pauses together stay well under 50 ms.
    private static readonly int[] MovePausesMs = [10, 10];

    private readonly Action<int> _pause = pause ?? Thread.Sleep;
    private bool _oldDropped;

    public bool KeepsUnsaved => true;

    // A file that cannot be opened throws: it is not an empty queue, so nothing may be written over it. Damaged content is the parser's to judge.
    public string? Read() => File.Exists(path) ? File.ReadAllText(path) : readOld();

    public void Write(string json)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temp = path + TempSuffix;
        File.WriteAllText(temp, json);
        MoveOver(temp);
        DropOld();
    }

    public void Remove() => Write(string.Empty);

    private void MoveOver(string temp)
    {
        foreach (int pauseMs in MovePausesMs)
        {
            try
            {
                File.Move(temp, path, overwrite: true);
                return;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // no-fallback: usage code never reports on itself; the move is tried again after a short pause
                Debug.WriteLine($"Usage queue file held, trying the move again: {ex.Message}");
                _pause(pauseMs);
            }
        }

        File.Move(temp, path, overwrite: true);
    }

    // The queue is already safe in the file, so a failure here must not look like a failed save; the next save tries again.
    private void DropOld()
    {
        if (_oldDropped)
        {
            return;
        }

        try
        {
            dropOld();
            _oldDropped = true;
        }
        catch (Exception ex)
        {
            // no-fallback: usage code never reports on itself; the file wins over the old value, which the next save tries to delete again
            Debug.WriteLine($"Old usage queue value not deleted: {ex.Message}");
        }
    }
}
