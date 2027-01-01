using System.Diagnostics;

namespace DinoReader.Core;

/// <summary>What a read that is about to start does about its sound pack (Slice 720 C1).</summary>
public enum PackWaitDecision
{
    /// <summary>The pack is in, or none is coming: read now, as always.</summary>
    Read,

    /// <summary>The pack is on its way: the read waits for it.</summary>
    Wait,

    /// <summary>A pack should come but there is no network: read now without it and count the missing sound.</summary>
    ReadWithoutPack,

    /// <summary>Slice 801: the book is closed (no sound on the phone, none on its way): nothing is read, the book stays as it was.</summary>
    Stay,
}

/// <summary>How a wait for a sound pack ended.</summary>
public enum PackWaitEnd
{
    /// <summary>Nothing to wait for: the read started at once.</summary>
    NotNeeded,

    /// <summary>The pack is in.</summary>
    Installed,

    /// <summary>The reader pressed Cancel: a closed book stays closed, an open one is read without its pack.</summary>
    Cancelled,

    /// <summary>There is no network.</summary>
    Offline,

    /// <summary>The download failed, was stopped, or the reader changed to a language with nothing on its way.</summary>
    NotComing,

    /// <summary>The page was left or something else took the read over: nothing is read.</summary>
    Left,
}

/// <summary>
/// What is known about one book's pack in the language it is about to be read in. Ask <paramref name="OnItsWay"/> before <paramref name="Installed"/>: a download that ends between the two is then seen as
/// installed, never as "nothing is coming".
/// </summary>
/// <param name="Subject">The book and language asked about; a change during a wait means the wait is about another pack.</param>
/// <param name="OnItsWay">A download of the pack is queued or running.</param>
/// <param name="Installed">Any version of the pack is on the phone (an older one reads fine while its update downloads).</param>
/// <param name="Expected">The one expectation rule says the store has a pack for it.</param>
/// <param name="Online">The phone has a network.</param>
/// <param name="Percent">How much of the pack has arrived, 0 while it is queued.</param>
/// <param name="Closed">Slice 801: why the book is closed in this language (<see cref="BookDoor"/>), or null when its door is open or the look is not about a store book.</param>
public readonly record struct PackWaitLook(string Subject, bool OnItsWay, bool Installed, bool Expected, bool Online, int Percent, BookDoorReason? Closed = null)
{
    public PackWaitDecision Decision => this switch
    {
        { Installed: true } => PackWaitDecision.Read,
        { OnItsWay: true, Online: true } => PackWaitDecision.Wait,
        { Closed: not null } => PackWaitDecision.Stay,
        { Online: false } => OnItsWay || Expected ? PackWaitDecision.ReadWithoutPack : PackWaitDecision.Read,
        _ => PackWaitDecision.Read,
    };

    /// <summary>How long a sound that was just asked for counts as on its way before its download has to be seen.</summary>
    public static readonly TimeSpan AskedGrace = TimeSpan.FromSeconds(3);

    /// <summary>
    /// Slice 801: this look for a wait that asked for the sound <paramref name="since"/> ago. The ask starts its download in the background, so for <see cref="AskedGrace"/> a sound that can still come counts as on its way, also one
    /// whose last try failed; with no network, or a sound only a newer app can take, nothing is waited for.
    /// </summary>
    public PackWaitLook AskedSince(TimeSpan since) =>
        since < AskedGrace && Online && Closed is BookDoorReason.Coming or BookDoorReason.Failed ? this with { OnItsWay = true } : this;
}

/// <summary>How a wait ended, and whether the read now goes on without sound it should have had (the caller reports that as a fallback). <paramref name="Waited"/> is false when there was nothing to wait for.</summary>
/// <param name="WaitedFor">How long the wait lasted until the pack was settled (in, failed, not coming, a Cancel or a leave), not counting the time the read was held after that because it might not start yet (a locked screen, an open language list); zero when nothing was waited for.</param>
/// <param name="Closed">Slice 801: the book stays closed and nothing is read (Cancel, no network, a failed download, a sound only a newer app can take); null when the read goes on.</param>
public readonly record struct PackWaitResult(PackWaitEnd End, bool MissesPack, bool Waited = false, TimeSpan WaitedFor = default, BookDoorReason? Closed = null)
{
    /// <summary>Slice 801: the book was closed when the wait began, so the wait ending with the sound in means a closed book arrived. Not part of equality: a fact about the start, not the outcome.</summary>
    public bool BeganClosed { get; init; }

    /// <summary>Slice 801: a language change that waited for this may now happen: the sound is in, or the book's door opened meanwhile. Cancel, a closed book or a left page keeps the language the book had.</summary>
    public bool LetsLanguageChange => Closed is null && End is not (PackWaitEnd.Cancelled or PackWaitEnd.Left);

    /// <summary>Two results are the same outcome whatever the time they took: <see cref="WaitedFor"/> is a measurement, not part of how the wait ended.</summary>
    public bool Equals(PackWaitResult other) => End == other.End && MissesPack == other.MissesPack && Waited == other.Waited && Closed == other.Closed;

    public override int GetHashCode() => HashCode.Combine(End, MissesPack, Waited, Closed);
}

/// <summary>
/// One page's wait for a sound pack (Slice 720 C1). It looks again every <paramref name="pause"/>, so a pack that comes in, fails, loses its network or is no longer the one wanted always ends it.
/// One wait at a time: a second start joins it (<see cref="TryJoin"/>), so there is only ever one read. While <paramref name="mayStart"/> says no (the language list is open, the page is covered or the
/// window stopped) the read stays pending, whatever the pack does; Cancel and <see cref="Leave"/> still end it. Used on one thread (the page's).
/// </summary>
public sealed class PackWaiter(Func<PackWaitLook> look, Func<CancellationToken, Task> pause, Action<PackWaitLook> waiting, Func<bool> mayStart, Func<long>? timestamp = null)
{
    private readonly Func<long> _now = timestamp ?? Stopwatch.GetTimestamp; // Stopwatch ticks (WaitedFor is read with Stopwatch.GetElapsedTime): a test clock counts in them too
    private long? _settledAt; // when a look first said the wait was over, before the read was let start
    private CancellationTokenSource? _stop;
    private PackWaitEnd _stoppedAs;

    public bool IsWaiting => _stop is not null;

    /// <summary>The sentence the read starts at once the wait is over: the last one asked for.</summary>
    public int Sentence { get; private set; }

    /// <summary>A start while a wait runs only moves where the waiting read begins. False when nothing waits.</summary>
    public bool TryJoin(int sentence)
    {
        if (IsWaiting)
        {
            Sentence = sentence;
        }

        return IsWaiting;
    }

    /// <summary>Where a skip moves from: the waiting read's sentence while there is one, else <paramref name="current"/>.</summary>
    public int MarkFrom(int current) => IsWaiting ? Sentence : current;

    /// <summary>The reader's Cancel: a closed book stays closed, an open one is read without its pack.</summary>
    public void Cancel() => Stop(PackWaitEnd.Cancelled);

    /// <summary>The page is left, or another read took over: the waiting read is dropped.</summary>
    public void Leave() => Stop(PackWaitEnd.Left);

    /// <summary>Waits while the pack is on its way and says how that ended. Returns at once when there is nothing to wait for.</summary>
    public async Task<PackWaitResult> RunAsync(int sentence)
    {
        Sentence = sentence;
        PackWaitLook now = look();
        if (now.Decision != PackWaitDecision.Wait)
        {
            bool misses = now.Decision == PackWaitDecision.ReadWithoutPack;
            if (now.Decision == PackWaitDecision.Stay)
            {
                return StayResult(now);
            }

            return new PackWaitResult(misses ? PackWaitEnd.Offline : PackWaitEnd.NotNeeded, misses);
        }

        using var stop = new CancellationTokenSource();
        _stop = stop;
        try
        {
            long started = _now();
            _settledAt = null;
            PackWaitResult result = await WaitAsync(now, stop.Token);
            return result with { Waited = true, WaitedFor = Stopwatch.GetElapsedTime(started, _settledAt ?? _now()), BeganClosed = now.Closed is not null };
        }
        finally
        {
            _stop = null;
        }
    }

    private async Task<PackWaitResult> WaitAsync(PackWaitLook now, CancellationToken stopped)
    {
        PackWaitLook waitedFor = now;
        while (true)
        {
            if (now.Decision == PackWaitDecision.Wait)
            {
                waitedFor = now;
                _settledAt = null; // a pack that is on its way again is not settled
                waiting(now);
            }

            await PauseAsync(stopped);
            if (stopped.IsCancellationRequested)
            {
                _settledAt ??= _now();
                bool cancelled = _stoppedAs == PackWaitEnd.Cancelled && now.Decision != PackWaitDecision.Read;
                return new PackWaitResult(_stoppedAs, cancelled, Closed: cancelled ? now.Closed : null); // Slice 801: a Cancel leaves a closed book closed; an open one is read
            }

            now = look();
            if (now.Decision != PackWaitDecision.Wait)
            {
                _settledAt ??= _now(); // the pack is settled here; the time the read is then held back is not the download's
            }

            if (now.Decision != PackWaitDecision.Wait && mayStart())
            {
                return EndOf(now, waitedFor.Subject);
            }
        }
    }

    // A pack that was on its way and is not in now was missed; a language chosen meanwhile that never had one coming was not.
    private static PackWaitResult EndOf(PackWaitLook last, string waitedFor) => last switch
    {
        { Installed: true } => new PackWaitResult(PackWaitEnd.Installed, false),
        { Decision: PackWaitDecision.Stay } => StayResult(last),
        { Decision: PackWaitDecision.ReadWithoutPack } => new PackWaitResult(PackWaitEnd.Offline, true),
        _ => new PackWaitResult(PackWaitEnd.NotComing, last.Subject == waitedFor),
    };

    // Slice 801: the book stays closed; the end says whether the network or the sound itself is the reason.
    private static PackWaitResult StayResult(PackWaitLook look) =>
        new(look.Closed == BookDoorReason.Offline ? PackWaitEnd.Offline : PackWaitEnd.NotComing, true, Closed: look.Closed);

    private async Task PauseAsync(CancellationToken stopped)
    {
        try
        {
            await pause(stopped);
        }
        catch (OperationCanceledException)
        {
            // no-fallback: Cancel or leaving the page ended the pause early; the loop reads which it was
        }
    }

    private void Stop(PackWaitEnd end)
    {
        if (_stop is { IsCancellationRequested: false } stop)
        {
            _stoppedAs = end; // before the cancel: the waiting loop may go on inside it
            stop.Cancel();
        }
    }
}

/// <summary>
/// The pack downloads that are asked for and not over yet, running or queued behind another (Slice 720 C1), whoever asked: the shelf's run, a book's own download, a retry. Thread-safe.
/// </summary>
public sealed class PacksOnTheirWay
{
    private readonly object _gate = new();
    private readonly List<Trip> _trips = [];

    /// <summary>Registers one download until it is disposed. The same pack may be asked for twice; it stays on its way until the last one is over.</summary>
    public Trip Begin(string pack)
    {
        lock (_gate)
        {
            var trip = new Trip(this, pack, behindAnother: _trips.Count > 0);
            _trips.Add(trip);
            return trip;
        }
    }

    /// <summary>How much of <paramref name="pack"/> has arrived (0 while it is queued), or null when nobody is fetching it.</summary>
    public int? PercentOf(string pack)
    {
        lock (_gate)
        {
            return _trips.Where(trip => trip.Pack == pack).Max(trip => (int?)trip.Percent);
        }
    }

    private void End(Trip trip)
    {
        lock (_gate)
        {
            _trips.Remove(trip);
        }
    }

    /// <summary>One registered download.</summary>
    public sealed class Trip : IDisposable
    {
        private readonly PacksOnTheirWay _owner;
        private volatile int _percent;

        internal Trip(PacksOnTheirWay owner, string pack, bool behindAnother)
        {
            _owner = owner;
            Pack = pack;
            BehindAnother = behindAnother;
        }

        public string Pack { get; }

        /// <summary>Another download was already asked for when this one was.</summary>
        public bool BehindAnother { get; }

        public int Percent
        {
            get => _percent;
            set => _percent = value;
        }

        public void Dispose() => _owner.End(this);
    }
}
