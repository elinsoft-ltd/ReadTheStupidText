using System.Diagnostics;

namespace DinoReader.Core;

/// <summary>
/// Slice 797: the shelf's list of installed audio in a file of its own, for Windows, where one preference value holds at most 8 KB (4,096 characters) and the list grows with books times languages.
/// Pure (a path, and the old preference value passed in), so it is tested without MAUI; the pattern is <c>UsageQueueFile</c>. A write goes to a temporary file that is then moved over the real one,
/// so a kill never leaves half a list. A file that exists always wins over the old value, an empty list too, so the old value is taken over once and never comes back.
/// </summary>
/// <param name="path">The list's file.</param>
/// <param name="readOld">Reads the value an earlier version kept in the preferences, null when there is none.</param>
/// <param name="dropOld">Deletes that value.</param>
/// <param name="pause">Waits this many milliseconds before the move is tried again; a test passes its own.</param>
public sealed class InstalledShelfAudioFile(string path, Func<string?> readOld, Action dropOld, Action<int>? pause = null)
{
    private const string TempSuffix = ".tmp";

    // Another program (antivirus, backup) can hold the file for a moment. A save may run on the UI thread, so all pauses together stay well under 50 ms.
    private static readonly int[] MovePausesMs = [10, 10];

    private readonly Action<int> _pause = pause ?? Thread.Sleep;
    private bool _oldDropped;

    /// <summary>The saved list; the old preference value when there is no file yet. Throws when the file is there but could not be read: that is not an empty list.</summary>
    public InstalledShelfAudio Read() => InstalledShelfAudio.Parse(File.Exists(path) ? File.ReadAllText(path) : readOld());

    /// <summary>Replaces the saved list; throws when it could not be saved.</summary>
    public void Write(InstalledShelfAudio list)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temp = path + TempSuffix;
        File.WriteAllText(temp, list.Serialize());
        MoveOver(temp);
        DropOld();
    }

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
                // no-fallback: the move is tried again after a short pause, and a last failure throws to the caller, which reports it
                Debug.WriteLine($"Installed audio file held, trying the move again: {ex.Message}");
                _pause(pauseMs);
            }
        }

        File.Move(temp, path, overwrite: true);
    }

    // The list is already safe in the file, so a failure here must not look like a failed save; the next save tries again.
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
            // no-fallback: the file wins over the old value, which the next save tries to delete again
            Debug.WriteLine($"Old installed audio value not deleted: {ex.Message}");
        }
    }
}

/// <summary>
/// Slice 797: the one holder of the shelf's installed-audio snapshot and the order of steps when a scan finds a list: take it, save it, tell the pages. A save that throws still tells the pages
/// and is then rethrown, so the caller reports it once; the list stays unsaved and the next scan saves it again, even when it finds the same packs. A list that could not be read at start is unknown,
/// not empty: nothing is written over it, and the first scan saves what it finds and tells the pages even when that equals what is in memory. Pure.
/// </summary>
public sealed class InstalledShelfAudioKeeper
{
    private readonly object _gate;
    private readonly Action<InstalledShelfAudio> _save;
    private readonly Action _raise;
    private InstalledShelfAudio _current;
    private bool _unsaved; // under _gate: the list in memory is not what the storage holds (unknown at start, or the last save failed)

    /// <param name="loaded">The list read at start, null when it could not be read.</param>
    /// <param name="save">Saves a list; called under <paramref name="gate"/>, as the preference was.</param>
    /// <param name="raise">Tells the pages the list changed; called outside the gate.</param>
    /// <param name="gate">The owner's lock, so reads of <see cref="Current"/> and the owner's other state share it.</param>
    public InstalledShelfAudioKeeper(InstalledShelfAudio? loaded, Action<InstalledShelfAudio> save, Action raise, object gate)
    {
        _current = loaded ?? InstalledShelfAudio.Empty;
        _unsaved = loaded is null;
        _save = save;
        _raise = raise;
        _gate = gate;
    }

    /// <summary>The snapshot the pages read.</summary>
    public InstalledShelfAudio Current
    {
        get
        {
            lock (_gate)
            {
                return _current;
            }
        }
    }

    /// <summary>Reads the list at start; a list that cannot be read is reported to <paramref name="unreadable"/> and is null (unknown), never empty.</summary>
    public static InstalledShelfAudio? TryRead(Func<InstalledShelfAudio> read, Action<Exception> unreadable)
    {
        try
        {
            return read();
        }
        catch (Exception ex)
        {
            // no-fallback: reported through unreadable, which the owner sends to the pack fallback
            unreadable(ex);
            return null;
        }
    }

    /// <summary>A scan found <paramref name="found"/>: keep it, save it, tell the pages when it changed (or was not saved). Throws the save's failure after the pages were told.</summary>
    public void Apply(InstalledShelfAudio found)
    {
        bool changed;
        Exception? saveFailure = null;
        lock (_gate)
        {
            changed = _unsaved || !_current.SameAs(found);
            _current = found;
            saveFailure = TrySave(found);
            _unsaved = saveFailure is not null;
        }

        if (changed)
        {
            _raise();
        }

        if (saveFailure is not null)
        {
            throw saveFailure;
        }
    }

    private Exception? TrySave(InstalledShelfAudio found)
    {
        try
        {
            _save(found);
            return null;
        }
        catch (Exception ex)
        {
            // no-fallback: handed back to Apply, which tells the pages and rethrows it for the caller to report
            return ex;
        }
    }
}
