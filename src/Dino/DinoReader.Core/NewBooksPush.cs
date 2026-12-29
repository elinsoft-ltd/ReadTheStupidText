using System.Globalization;

namespace DinoReader.Core;

/// <summary>The grown-up's answer to the one-time "tell me about new books" page (Slice 629, Slice 470 part P5). Either answer is final until the Settings switch is used.</summary>
public enum PushChoice
{
    Unasked,
    Yes,
    No,
}

/// <summary>Where the push part keeps its two saved values (Slice 470 P5, P6a). The app uses <c>Preferences</c>; the tests use <see cref="InMemoryNewBooksPushPrefs"/>.</summary>
public interface INewBooksPushPrefs
{
    PushChoice Choice { get; set; }

    /// <summary>The topic this phone may be subscribed to, or null when it is subscribed to none. Cleared only after a leave that worked, replaced only after a join that worked.</summary>
    string? Topic { get; set; }

    /// <summary>True from a "no" after a yes until the topic was left and the token deleted at the push service (Slice 470 review 1 #4). Together with a yes: that clean-up may have run in part, so the topic must really be joined again (Slice 709).</summary>
    bool CleanupPending { get; set; }

    /// <summary>Slice 744: true when no leftover registration of an older version can be on this phone (its "no" registered an iPhone with the push service): the first answer was given by this version, or the leftover was deleted.</summary>
    bool InstallationSettled { get; set; }

    /// <summary>Slice 692: the old play-time pop-up's "asked" mark. Only read by the app; never set in production code (the Debug hook sets and clears it).</summary>
    bool OldPlayAsked { get; set; }
}

/// <summary>The push part's saved values held in memory, for tests.</summary>
public sealed class InMemoryNewBooksPushPrefs : INewBooksPushPrefs
{
    public PushChoice Choice { get; set; }

    public string? Topic { get; set; }

    public bool CleanupPending { get; set; }

    public bool InstallationSettled { get; set; }

    public bool OldPlayAsked { get; set; }
}

/// <summary>What to do with the topic subscription: leave <see cref="Unsubscribe"/> (when set) and join <see cref="Subscribe"/> (when set).</summary>
public sealed record TopicChange(string? Unsubscribe, string? Subscribe)
{
    public bool IsNone => Unsubscribe is null && Subscribe is null;
}

/// <summary>
/// Slice 470 P6a: the topic a phone joins, <c>dino-new-books-&lt;lang&gt;-&lt;offset&gt;</c>, so the server keeps no list of phones and the notification arrives in the app's language at 17:00 local time.
/// The offset is the phone's UTC offset in 15-minute steps: <c>p0100</c> (+01:00), <c>p0530</c>, <c>m0500</c> (-05:00), <c>p0000</c>.
/// </summary>
public static class NewBooksPushRules
{
    public const string TopicPrefix = "dino-new-books";

    /// <summary>The key of the release time in the notification's data (ISO 8601 UTC): tapping it opens the takeover for books since that time.</summary>
    public const string SinceKey = "since";

    private const int StepMinutes = 15;

    /// <summary>How long a received tap keeps the cold-start takeover standing aside (review 2 #4); after that the tap is stale and the takeover runs as usual.</summary>
    public static readonly TimeSpan TapPendingWindow = TimeSpan.FromSeconds(60);

    public static bool TapStillPending(DateTimeOffset receivedAt, DateTimeOffset now) => now - receivedAt < TapPendingWindow;

    /// <summary>Slice 744: Apple's push token goes to Firebase only while the saved answer is yes; handing it over registers the phone with Google, whatever auto-init says.</summary>
    public static bool TakesPushToken(PushChoice choice) => choice == PushChoice.Yes;

    public static string Topic(string language, TimeSpan utcOffset)
    {
        int minutes = (int)Math.Round(utcOffset.TotalMinutes / StepMinutes, MidpointRounding.AwayFromZero) * StepMinutes;
        char sign = minutes < 0 ? 'm' : 'p';
        int abs = Math.Abs(minutes);
        return string.Create(CultureInfo.InvariantCulture, $"{TopicPrefix}-{language.ToLowerInvariant()}-{sign}{abs / 60:00}{abs % 60:00}");
    }

    /// <summary>
    /// The one-time ask page shows only where the push service is available and only to an install that never answered (Slice 629). Slice 692: <paramref name="oldPlayAsked"/> is the old play-time
    /// pop-up's saved "asked" mark; an install that answered that is final and never sees the page.
    /// </summary>
    public static bool OfferDue(bool available, PushChoice choice, bool oldPlayAsked) => available && choice == PushChoice.Unasked && !oldPlayAsked;

    /// <summary>
    /// What a grown-up's first unlock shows, in order (Slice 629, Slice 701 part F): the ask page when it is due, then the five-step tour when it never began on this install (<paramref name="tourNeverStarted"/>:
    /// an install that ran the new setup has a saved step or a done tour, so it gets neither a second question nor a second tour).
    /// </summary>
    public static IReadOnlyList<UnlockStep> UnlockSteps(bool available, PushChoice choice, bool oldPlayAsked, bool tourNeverStarted)
    {
        var steps = new List<UnlockStep>(2);
        if (OfferDue(available, choice, oldPlayAsked))
        {
            steps.Add(UnlockStep.NotifyAsk);
        }

        if (tourNeverStarted)
        {
            steps.Add(UnlockStep.Tour);
        }

        return steps;
    }

    /// <summary>
    /// What a start does: with push on, a topic that is not the wanted one is left and the wanted one joined; with push off, any topic still held is left.
    /// </summary>
    public static TopicChange Plan(string? current, string wanted, bool enabled)
    {
        if (!enabled)
        {
            return new TopicChange(current, null);
        }

        return current == wanted ? new TopicChange(null, null) : new TopicChange(current, wanted);
    }

    /// <summary>The release time a tapped notification carries; false when the key is missing or is not a time.</summary>
    public static bool TryReadSince(Func<string, string?> read, out DateTimeOffset since)
    {
        since = default;
        return read(SinceKey) is { } text && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind | DateTimeStyles.AssumeUniversal, out since);
    }
}

/// <summary>One thing a grown-up's first unlock shows (Slice 629; the menu tip it once ended with is gone, the tour takes its place: Slice 701 part F).</summary>
public enum UnlockStep
{
    NotifyAsk,
    Tour,
}

/// <summary>What the Settings switch shows (Slice 470 P5): on, off, or off with the reason the phone's own setting blocks it.</summary>
public enum PushSwitchState
{
    Off,
    On,
    BlockedByPhone,
}

public static class NewBooksPushSwitch
{
    /// <summary>The switch reads on only with a yes and a phone that allows notifications; a yes the phone blocks reads blocked, so Settings can say why.</summary>
    public static PushSwitchState Read(PushChoice choice, bool phoneAllows)
    {
        if (choice != PushChoice.Yes)
        {
            return PushSwitchState.Off;
        }

        return phoneAllows ? PushSwitchState.On : PushSwitchState.BlockedByPhone;
    }

    /// <summary>Reading the switch as on starts a join when no topic is saved (a yes saved while the phone blocked it) or a clean-up of an older no is still pending (Slice 709).</summary>
    public static bool NeedsJoin(PushSwitchState state, string? savedTopic, bool cleanupPending) =>
        state == PushSwitchState.On && (savedTopic is null || cleanupPending);

    /// <summary>Turning the switch on while the phone denies notifications cannot work: it stays off and says how to allow them.</summary>
    public static PushSwitchState TurnOn(bool phoneAllows) => phoneAllows ? PushSwitchState.On : PushSwitchState.BlockedByPhone;
}

/// <summary>What the phone's push service does, one implementation per platform (Slice 470 P3, P4); the tests use a fake.</summary>
public interface INewBooksPushService
{
    /// <summary>Turns the service on after a yes (Firebase auto-init on) and, on iOS, registers for remote notifications. Safe to call at every start.</summary>
    Task EnableAsync();

    /// <summary>Turns the service's auto-init off, so no token is made until a grown-up says yes again.</summary>
    void Disable();

    Task SubscribeAsync(string topic);

    Task UnsubscribeAsync(string topic);

    /// <summary>Deletes the token and this phone's registration (its Firebase installation) at the service.</summary>
    Task DeleteTokenAsync();

    /// <summary>Slice 744: deletes only a registration an older version left on an iPhone; none there counts as done, and none is ever made. Nothing to do on the other platforms.</summary>
    Task DeleteLeftoverInstallationAsync();
}

/// <summary>
/// Slice 470 review 1 #1, #2, #4: what a start, a yes and a no do to the push service and the two saved values. A saved value changes only after the service call succeeded, so a call that failed
/// (no network, a timeout) is tried again at the next start: a topic never joined stays "not joined", and a no whose cleanup failed stays pending until the topic is left and the token deleted.
/// </summary>
public sealed class NewBooksPushSync(INewBooksPushPrefs prefs, INewBooksPushService service, Action<string>? log = null)
{
    private readonly Action<string> _log = log ?? (_ => { });

    // Review 2 #2: a start-up subscribe, a yes and a no never interleave; each re-reads the saved choice after taking the lock, so a subscribe that stalled cannot re-join after a no.
    private readonly SemaphoreSlim _gate = new(1, 1);

    // Review 4 #1: the last request wins. One generation counter, bumped by every yes and no request before it waits for the gate; the counter and the saved choice change together under _state.
    // Slice 709: a yes is saved here too, like a no, so neither ever waits for a push call that is still running.
    private readonly object _state = new();
    private int _generation;

    private int Request(PushChoice choice)
    {
        lock (_state)
        {
            PushChoice before = prefs.Choice;
            if (choice == PushChoice.No)
            {
                MarkNo(before); // the clean-up mark first: an app killed between the two writes still has the clean-up to do
            }

            prefs.Choice = choice; // final at once: whatever waits behind a stalled call sees it as soon as it gets in

            return ++_generation;
        }
    }

    // Slice 744: only a phone that said yes, or may still hold a topic, has something to clean up. A first answer of no has nothing at the push service, so nothing is called, now or at a later start.
    private void MarkNo(PushChoice before)
    {
        if (before == PushChoice.Yes || prefs.Topic is not null)
        {
            prefs.CleanupPending = true; // a yes does not clear it: only a finished join (ConfirmJoined) or a finished clean-up does
        }
        else if (before == PushChoice.Unasked && !prefs.CleanupPending)
        {
            prefs.InstallationSettled = true;
        }
    }

    private bool NeedsCleanUp => prefs.CleanupPending || prefs.Topic is not null;

    private bool IsLatest(int generation)
    {
        lock (_state)
        {
            return generation == _generation;
        }
    }

    /// <summary>Marks a clean-up as begun, unless a yes was given meanwhile: cleaning up then would tear down the yes's topic.</summary>
    private bool TryBeginCleanUp()
    {
        lock (_state)
        {
            if (prefs.Choice == PushChoice.Yes)
            {
                return false;
            }

            prefs.CleanupPending = true;
            return true;
        }
    }

    // Slice 709: a yes with a clean-up still pending. That clean-up may have deleted the token (the subscription goes with it) while leaving the topic failed, so a saved topic that is the wanted one proves nothing: join it again.
    // It stays saved until a leave worked or another join replaced it: the phone may still hold it, and only the saved value gets it left later.
    private TopicChange PlanJoin(string wanted) =>
        prefs.CleanupPending && prefs.Topic == wanted
            ? new TopicChange(null, wanted)
            : NewBooksPushRules.Plan(prefs.Topic, wanted, enabled: true);

    private void ConfirmJoined()
    {
        lock (_state)
        {
            if (prefs.Choice == PushChoice.Yes) // a no that came during the join keeps its clean-up pending
            {
                prefs.CleanupPending = false;
            }
        }
    }

    /// <summary>Every app start. <paramref name="phoneAllows"/> is the phone's own notification setting.</summary>
    public async Task StartAsync(string wanted, bool phoneAllows)
    {
        await _gate.WaitAsync();
        try
        {
            await StartLockedAsync(wanted, phoneAllows);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task StartLockedAsync(string wanted, bool phoneAllows)
    {
        if (prefs.Choice != PushChoice.Yes)
        {
            if (NeedsCleanUp)
            {
                await CleanUpAsync();
            }
            else if (prefs.Choice == PushChoice.No && !prefs.InstallationSettled)
            {
                await DeleteLeftoverAsync();
            }

            return;
        }

        if (!phoneAllows)
        {
            await ApplyAsync(NewBooksPushRules.Plan(prefs.Topic, wanted, enabled: false), "start");
            return;
        }

        if (await TryAsync(service.EnableAsync, "enable") && prefs.Choice == PushChoice.Yes)
        {
            await JoinAsync(wanted, "start");
        }
    }

    /// <summary>A yes the phone accepted. The choice is saved before the first await, so a caller that does not wait for the task has it saved (Slice 709); then the service is turned on and the wanted topic joined.</summary>
    public async Task TurnOnAsync(string wanted)
    {
        int generation = Request(PushChoice.Yes);
        await _gate.WaitAsync();
        try
        {
            // the semaphore is not first-in-first-out; the last request wins, so a superseded yes subscribes nothing
            if (!IsLatest(generation))
            {
                _log("turn-on skipped, a later request came");
                return;
            }

            if (await TryAsync(service.EnableAsync, "enable") && IsLatest(generation))
            {
                await JoinAsync(wanted, "turn-on");
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>A yes the phone blocks (Slice 629): the choice is saved as asked, at once, and nothing is called; a later start joins the topic once the phone allows notifications.</summary>
    public void SaveBlockedYes() => Request(PushChoice.Yes);

    /// <summary>A no, or the switch off: the choice is saved before the first await and final at once; the topic is left and the token deleted, retried at each start until both worked. A phone that never said yes calls nothing (Slice 744).</summary>
    public async Task TurnOffAsync()
    {
        Request(PushChoice.No);
        await _gate.WaitAsync();
        try
        {
            if (!NeedsCleanUp)
            {
                _log("turn-off, nothing to clean up");
                return;
            }

            await CleanUpAsync();
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task JoinAsync(string wanted, string why)
    {
        if (await ApplyAsync(PlanJoin(wanted), why))
        {
            ConfirmJoined();
        }
    }

    private async Task CleanUpAsync()
    {
        if (!TryBeginCleanUp())
        {
            _log("clean-up skipped, a later yes came");
            return;
        }

        bool left = prefs.Topic is not { } topic || await ApplyAsync(new TopicChange(topic, null), "clean-up");
        service.Disable(); // before the delete: with auto-init on, Firebase asks for a new token as soon as the old one is gone (Slice 744)
        bool deleted = await TryAsync(service.DeleteTokenAsync, "delete-token");
        if (deleted)
        {
            FinishCleanUp(left);
        }
    }

    // The subscriptions go with the token: once the delete worked the saved topic is gone too, even when leaving it failed. A yes that came meanwhile keeps its state, so its join starts from the mark.
    private void FinishCleanUp(bool left)
    {
        lock (_state)
        {
            if (prefs.Choice == PushChoice.Yes)
            {
                return;
            }

            prefs.Topic = null;
            prefs.CleanupPending = false;
            prefs.InstallationSettled = true;
        }

        _log(left ? "clean-up done" : "clean-up done, topic dropped with the token");
    }

    // Slice 744: a no given to an older version registered an iPhone with the push service; deleted once, tried again at the next start when it failed.
    private async Task DeleteLeftoverAsync()
    {
        if (await TryAsync(service.DeleteLeftoverInstallationAsync, "delete-leftover"))
        {
            prefs.InstallationSettled = true;
            _log("leftover installation settled");
        }
    }

    private async Task<bool> ApplyAsync(TopicChange change, string why)
    {
        if (change.IsNone)
        {
            _log($"{why} topic unchanged");
            return true;
        }

        if (change.Unsubscribe is { } old)
        {
            if (!await TryAsync(() => service.UnsubscribeAsync(old), $"{why} leave {old}"))
            {
                return false;
            }

            prefs.Topic = null;
            _log($"{why} left {old}");
        }

        if (change.Subscribe is { } wanted)
        {
            if (!await TryAsync(() => service.SubscribeAsync(wanted), $"{why} join {wanted}"))
            {
                return false;
            }

            prefs.Topic = wanted;
            _log($"{why} joined {wanted}");
        }

        return true;
    }

    private async Task<bool> TryAsync(Func<Task> call, string what)
    {
        try
        {
            await call();
            return true;
        }
        catch (Exception exception)
        {
            // no-fallback: the failed call is retried at the next start (the saved value did not change); the debug log names it
            _log($"{what} failed: {exception.GetType().Name}");
            return false;
        }
    }
}
