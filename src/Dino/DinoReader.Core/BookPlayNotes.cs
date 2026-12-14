using System.Diagnostics;
using System.Globalization;

namespace DinoReader.Core;

/// <summary>
/// The phone's own small note per store book (Slice 643, Decision 2), so the three one-time play counts are each sent without any id: the first finish of a book (once ever),
/// the first start after that finish (once ever), and a start when none was counted for that book in the last <see cref="MonthDays"/> days. A grown-up's own book (a null id) gets no note.
/// The note is read and written through the app's local settings store, so it survives a restart, and never leaves the phone.
/// While <c>canCount</c> is false (no remote config held yet, so a count would be dropped) nothing is noted, and a failing store counts nothing.
/// </summary>
public sealed class BookPlayNotes(Func<string, string?> read, Action<string, string> write, Func<bool> canCount)
{
    private const string FirstFinishKey = "dino.playnote.finished.";
    private const string ReplayKey = "dino.playnote.replayed.";
    private const string MonthKey = "dino.playnote.month.";
    private const string DayFormat = "yyyy-MM-dd";
    private const int MonthDays = 30;

    /// <summary>The counts (<see cref="UsageEventName"/> values) to send for a start of the book <paramref name="shelfId"/> on <paramref name="today"/>; each one returned is noted as sent.</summary>
    public IReadOnlyList<string> Start(string? shelfId, DateOnly today)
    {
        List<string> counts = [];
        try
        {
            if (shelfId is null || !canCount())
            {
                return counts;
            }

            if (read(FirstFinishKey + shelfId) is not null && read(ReplayKey + shelfId) is null)
            {
                write(ReplayKey + shelfId, Day(today));
                counts.Add(UsageEventName.BookReplayed);
            }

            if (MonthlyStartDue(shelfId, today))
            {
                write(MonthKey + shelfId, Day(today));
                counts.Add(UsageEventName.BookStartedMonth);
            }
        }
        catch (Exception ex)
        {
            // no-fallback: counting is best effort and must never stop a read from starting; what was already noted is still returned
            Debug.WriteLine($"Dino Reader could not keep a play note: {ex.Message}");
        }

        return counts;
    }

    /// <summary>The count to send for a finish of the book <paramref name="shelfId"/> on <paramref name="today"/> (the first one only, noted as sent), or null.</summary>
    public string? Finish(string? shelfId, DateOnly today)
    {
        try
        {
            if (shelfId is null || !canCount() || read(FirstFinishKey + shelfId) is not null)
            {
                return null;
            }

            write(FirstFinishKey + shelfId, Day(today));
            return UsageEventName.BookFirstFinish;
        }
        catch (Exception ex)
        {
            // no-fallback: counting is best effort and must never change what the app does
            Debug.WriteLine($"Dino Reader could not keep a finish note: {ex.Message}");
            return null;
        }
    }

    // A note dated after today (the clock was once set ahead) is due again, or the count would stop until the real date caught up.
    private bool MonthlyStartDue(string shelfId, DateOnly today) =>
        !DateOnly.TryParseExact(read(MonthKey + shelfId), DayFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly last)
        || today < last
        || today.DayNumber - last.DayNumber >= MonthDays;

    private static string Day(DateOnly day) => day.ToString(DayFormat, CultureInfo.InvariantCulture);
}
