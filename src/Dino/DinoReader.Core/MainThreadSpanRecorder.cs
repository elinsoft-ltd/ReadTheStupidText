using System.Text;

namespace DinoReader.Core;

/// <summary>One named span's total in a window: its own main-thread milliseconds (children not counted) and how often it ran.</summary>
public readonly record struct SpanTotal(string Name, long Milliseconds, int Calls);

/// <summary>
/// Slice 601 (Debug only): the arithmetic of the main-thread span recorder. The main thread calls <see cref="Begin"/> and <see cref="End"/> around a piece of work (the Debug <c>MainThreadSpans.Measure</c> scope does it);
/// the time between them is added, with a call count, to the current window under the span's name. Spans nest: the time of an inner span is taken off the outer one, so each span counts its own time only and the names add up.
/// <see cref="ResetWindow"/> starts a new window and <see cref="TakeWindow"/> hands the window out (largest first) and starts the next one; the stall meter resets when it posts its tick and takes the window when the tick runs,
/// so a stall line says what filled the stall. The clock is the caller's (milliseconds), so this class is plain code. A lock guards the totals because the timer thread resets the window while the main thread records.
/// </summary>
public sealed class MainThreadSpanRecorder
{
    private readonly object _gate = new();
    private readonly Dictionary<string, (long Milliseconds, int Calls)> _window = [];
    private readonly Stack<Frame> _open = new();

    private sealed class Frame(string name, long startMilliseconds)
    {
        public string Name { get; } = name;

        public long StartMilliseconds { get; } = startMilliseconds;

        public long ChildMilliseconds { get; set; }
    }

    /// <summary>A span starts: it is the innermost open one until <see cref="End"/>.</summary>
    public void Begin(string name, long nowMilliseconds)
    {
        lock (_gate)
        {
            _open.Push(new Frame(name, nowMilliseconds));
        }
    }

    /// <summary>The innermost open span ends: its own time (total less its children's) is added to the window, and its total is added to its parent's child time. A call with no open span does nothing.</summary>
    public void End(long nowMilliseconds)
    {
        lock (_gate)
        {
            if (!_open.TryPop(out Frame? frame))
            {
                return;
            }

            long total = Math.Max(0, nowMilliseconds - frame.StartMilliseconds);
            long own = Math.Max(0, total - frame.ChildMilliseconds);
            _window.TryGetValue(frame.Name, out (long Milliseconds, int Calls) so);
            _window[frame.Name] = (so.Milliseconds + own, so.Calls + 1);
            if (_open.TryPeek(out Frame? parent))
            {
                parent.ChildMilliseconds += total;
            }
        }
    }

    /// <summary>Starts a new window, dropping what was recorded (spans still open keep running and land in the new window when they end).</summary>
    public void ResetWindow()
    {
        lock (_gate)
        {
            _window.Clear();
        }
    }

    /// <summary>The window's totals, the most milliseconds first (ties by name), and a new empty window.</summary>
    public IReadOnlyList<SpanTotal> TakeWindow()
    {
        lock (_gate)
        {
            List<SpanTotal> totals = [.. _window.Select(pair => new SpanTotal(pair.Key, pair.Value.Milliseconds, pair.Value.Calls)).OrderByDescending(total => total.Milliseconds).ThenBy(total => total.Name, StringComparer.Ordinal)];
            _window.Clear();
            return totals;
        }
    }

    /// <summary>How many top spans a stall line names.</summary>
    public const int TopCount = 8;

    /// <summary>The <c>spans=&lt;name&gt;:&lt;ms&gt;x&lt;calls&gt;,... other=&lt;ms&gt;</c> text of a stall: the top <see cref="TopCount"/> spans by time, and <c>other</c> = the stall time not inside any span (the rest of the spans, smaller ones included, are inside the stall too, so only the full sum is taken off).</summary>
    public static string Format(long stallMilliseconds, IReadOnlyList<SpanTotal> window)
    {
        var text = new StringBuilder("spans=");
        IEnumerable<SpanTotal> top = window.OrderByDescending(total => total.Milliseconds).ThenBy(total => total.Name, StringComparer.Ordinal).Take(TopCount);
        text.Append(window.Count == 0 ? "-" : string.Join(',', top.Select(total => $"{total.Name}:{total.Milliseconds}x{total.Calls}")));
        text.Append(" other=").Append(Math.Max(0, stallMilliseconds - window.Sum(total => total.Milliseconds)));
        return text.ToString();
    }
}
