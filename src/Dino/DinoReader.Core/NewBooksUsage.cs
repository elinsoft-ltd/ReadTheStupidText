namespace DinoReader.Core;

/// <summary>
/// Slice 712: the decisions behind the two new-books counts, with no MAUI types. The app passes the real count as an <see cref="Action"/>; the tests pass a list. A failed count never stops the pop-up or the tap.
/// </summary>
public static class NewBooksShownCount
{
    /// <summary>
    /// Opens the pop-up when <paramref name="canShow"/>; after a successful <paramref name="push"/> it runs <paramref name="onShown"/> (the saved time) and then counts once with <paramref name="total"/> books and the way in.
    /// A skipped pop-up or a failed push counts nothing (a failed push goes to <paramref name="onPushFailed"/>). Returns true when the pop-up is on screen.
    /// </summary>
    public static async Task<bool> ShowAsync(bool canShow, Func<Task> push, Action onShown, Action<Exception> onPushFailed, Action<string, int> count, string from, int total)
    {
        if (!canShow)
        {
            return false;
        }

        try
        {
            await push();
        }
        catch (Exception ex)
        {
            // no-fallback: the pop-up never appeared, so nothing counts as shown; the caller undoes its own state (Slice 712)
            onPushFailed(ex);
            return false;
        }

        // the pop-up is on screen from here: a failing onShown (the saved time) must not skip the count nor run the push-failed path
        TryCount(onShown);
        TryCount(() => count(from, total));
        return true;
    }

    private static void TryCount(Action count)
    {
        try
        {
            count();
        }
        catch (Exception)
        {
            // no-fallback: a failed usage count must never stop the pop-up that is already on screen (Slice 712)
        }
    }
}

/// <summary>Slice 712: one count per notification tap that carries a release time, when it is received; a tap that started the app waits until the counter is attached. Never per try to show the pop-up.</summary>
public sealed class NewBooksTapCount
{
    private readonly object _gate = new();
    private Action? _count;
    private int _uncounted;

    /// <summary>A tap from the platform: a message with no release time is not a new-books tap and counts nothing.</summary>
    public bool TryReceive(Func<string, string?> read, out DateTimeOffset since)
    {
        if (!NewBooksPushRules.TryReadSince(read, out since))
        {
            return false;
        }

        Receive();
        return true;
    }

    /// <summary>One tap received.</summary>
    public void Receive()
    {
        lock (_gate)
        {
            _uncounted++;
        }

        Flush();
    }

    /// <summary>The app's counter exists: taps that came before it are counted now, once each.</summary>
    public void Attach(Action count)
    {
        lock (_gate)
        {
            _count = count;
        }

        Flush();
    }

    private void Flush()
    {
        Action? count;
        int taps;
        lock (_gate)
        {
            count = _count;
            taps = count is null ? 0 : _uncounted;
            _uncounted -= taps;
        }

        for (int i = 0; i < taps; i++)
        {
            try
            {
                count!();
            }
            catch (Exception)
            {
                // no-fallback: a failed usage count must never stop the tap from showing its pop-up (Slice 712)
            }
        }
    }
}
