using System.Diagnostics;

namespace Sirous.Reading.Mobile.Shared.Usage;

/// <summary>Slice 788: where the counts not sent yet are kept, as one text. Every call happens under the queue's lock.</summary>
public interface IUsageQueueStore
{
    /// <summary>The stored queue, or null when there is none.</summary>
    string? Read();

    /// <summary>Replaces the stored queue; throws when it could not be saved, so the caller rolls its edit back.</summary>
    void Write(string json);

    /// <summary>Forgets the stored queue; throws when it could not.</summary>
    void Remove();
}

/// <summary>
/// Slice 788: the queue in a file of its own, for Windows, where one preference value holds at most 8 KB, 4,096 characters (about 11 counts), and a longer queue could not be saved.
/// Pure (a path, and the old preference value passed in), so it is tested without MAUI. A write goes to a temporary file that is then moved over the real one, so a kill never leaves half a queue.
/// A file that exists always wins over the old value, an empty one too: that is why <see cref="Remove"/> empties the file instead of deleting it. So counts from the installed version are sent once, and never come back.
/// </summary>
/// <param name="path">The queue's file.</param>
/// <param name="readOld">Reads the value an earlier version kept in the preferences, null when there is none.</param>
/// <param name="dropOld">Deletes that value.</param>
public sealed class UsageQueueFile(string path, Func<string?> readOld, Action dropOld) : IUsageQueueStore
{
    private const string TempSuffix = ".tmp";

    private bool _oldDropped;

    public string? Read()
    {
        try
        {
            return File.Exists(path) ? File.ReadAllText(path) : readOld();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // no-fallback: usage code never reports on itself; an unreadable queue counts as empty and the next save replaces it
            Debug.WriteLine($"Usage queue file unreadable, treated as empty: {ex.Message}");
            return null;
        }
    }

    public void Write(string json)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temp = path + TempSuffix;
        File.WriteAllText(temp, json);
        File.Move(temp, path, overwrite: true);
        DropOld();
    }

    public void Remove() => Write(string.Empty);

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
