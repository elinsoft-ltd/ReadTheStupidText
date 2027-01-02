namespace DinoReader.Core;

/// <summary>The places in the queue of our own pages and cards a grown-up can meet after an unlock (Slice 826 part C), in the order they are offered.</summary>
public enum UnlockQueueStep
{
    /// <summary>The choose-your-ways page (Slice 826 part G). Empty place: nothing is ready for it yet.</summary>
    ChooseWays,

    /// <summary>The notifications question together with the old-install tour (Slice 629, Slice 701 part F): one step.</summary>
    NotifyAsk,

    /// <summary>The one-time message for people who already have the app (Slice 828). Empty place: nothing is ready for it yet.</summary>
    Message,

    /// <summary>The rate card (Slice 503), on its own words and timing.</summary>
    RateCard,
}

/// <summary>
/// One of our pages or cards per unlock (Slice 826 part C). <see cref="Pick"/> is the first step that is ready; a step that is not ready is passed over and never holds back a later one.
/// <see cref="TryTake"/> gives the unlock's one place to the step that asks for it: once any step took it, nothing else shows until the next <see cref="BeginUnlock"/>, also when that step was closed with nothing decided (it comes back at a later unlock).
/// To add a step (Slice 828's message): add a value to <see cref="UnlockQueueStep"/> in its place, and return its readiness from the <c>ready</c> callback.
/// </summary>
public sealed class UnlockQueue
{
    private static readonly UnlockQueueStep[] Order = Enum.GetValues<UnlockQueueStep>();
    private readonly object _gate = new();
    private UnlockQueueStep? _taken;

    /// <summary>A new unlock: the place is free again.</summary>
    public void BeginUnlock()
    {
        lock (_gate)
        {
            _taken = null;
        }
    }

    /// <summary>The first step in queue order that is ready, or null when none is.</summary>
    public static UnlockQueueStep? Pick(Func<UnlockQueueStep, bool> ready)
    {
        foreach (UnlockQueueStep step in Order)
        {
            if (ready(step))
            {
                return step;
            }
        }

        return null;
    }

    /// <summary>True, once per unlock, for the step that is the first ready one; false for every other step and for every later ask.</summary>
    public bool TryTake(UnlockQueueStep step, Func<UnlockQueueStep, bool> ready)
    {
        lock (_gate)
        {
            if (_taken is not null || Pick(ready) != step)
            {
                return false;
            }

            _taken = step;
            return true;
        }
    }
}
