namespace DinoReader;

/// <summary>Where the rate card is in its one life (Slice 503).</summary>
public enum RateCardPhase
{
	Showing,
	Holding,
	Closing,
	Closed,
}

/// <summary>What the page must do after a transition. Done in this order: cancel the Store wait, take the card off the screen, pop it, complete the result.</summary>
[Flags]
public enum RateCardEffects
{
	None = 0,
	CancelWait = 1,
	Pop = 2,
	Record = 4,
}

/// <summary>
/// The rate card's whole lifecycle as one small state machine (Slice 503), plain .NET so it is unit tested. There is one close path and every request goes through it; a request in a phase that cannot take it does nothing.
/// The first recorded outcome is the only one: a Rate that reached the Store stays Rate even if the parent then dismisses the card.
///
/// | Phase    | Press(choice)                          | Press(Rate), Windows            | Finish()     | Removed()                    | Popped() |
/// |----------|----------------------------------------|---------------------------------|--------------|------------------------------|----------|
/// | Showing  | Closing, outcome = choice, Pop+Record  | Holding, outcome = Rate, Record | none         | Closed, Record (Dismissed)   | none     |
/// | Holding  | Closing, outcome kept, CancelWait+Pop  | none (Rate taps are ignored)    | Closing, Pop | Closed, CancelWait           | none     |
/// | Closing  | none                                   | none                            | none         | Closed                       | Closed   |
/// | Closed   | none                                   | none                            | none         | none                         | none     |
///
/// Showing is the open card. Holding is Windows only: Rate Dino was tapped and the Store's dialog is pending. Closing means the card was asked to leave and waits only for its pop (another modal can still be on top of it,
/// so the pop can come later). Closed means the card is off the stack.
/// </summary>
public sealed class RateCardLifecycle
{
	public const int MaxPopAttempts = 3;

	public const int MaxWindowRetries = 20;

	private bool _recorded;
	private bool _windowAttached;
	private int _windowRetries;
	private int _popFailures;

	public RateCardPhase Phase { get; private set; } = RateCardPhase.Showing;

	/// <summary>True when every pop try failed: the card is Closed (nothing waits on it) but its page may still be on a modal stack, so the host shows no second card and a recovery pop runs at the next trigger, until <see cref="Popped"/> or <see cref="Removed"/> says it is off.</summary>
	public bool GivenUp { get; private set; }

	/// <summary>Closed and really off every modal stack.</summary>
	public bool IsOffStack => Phase == RateCardPhase.Closed && !GivenUp;

	/// <summary>The one outcome of this card, set by the first transition that decides it.</summary>
	public RateChoice? Outcome { get; private set; }

	/// <summary>A button, the scrim, Back, Esc or a lock asked for <paramref name="choice"/>. On Windows <paramref name="holdOnRate"/> keeps the card up after Rate.</summary>
	public RateCardEffects Press(RateChoice choice, bool holdOnRate)
	{
		switch (Phase)
		{
			case RateCardPhase.Showing when choice == RateChoice.Rate && holdOnRate:
				Phase = RateCardPhase.Holding;
				return Decide(RateChoice.Rate);
			case RateCardPhase.Showing:
				Phase = RateCardPhase.Closing;
				return Decide(choice) | RateCardEffects.Pop;
			case RateCardPhase.Holding when choice == RateChoice.Rate:
				return RateCardEffects.None;
			case RateCardPhase.Holding:
				Phase = RateCardPhase.Closing;
				return RateCardEffects.CancelWait | RateCardEffects.Pop;
			default:
				return RateCardEffects.None;
		}
	}

	/// <summary>True when <see cref="Press"/> would do something now: the open card takes every choice, the held Windows card every choice but Rate, and a closing or closed card none. A person's press is counted only then.</summary>
	public bool Accepts(RateChoice choice) => Phase == RateCardPhase.Showing || (Phase == RateCardPhase.Holding && choice != RateChoice.Rate);

	/// <summary>The Store wait ended on its own: the card leaves with the Rate already recorded.</summary>
	public RateCardEffects Finish()
	{
		if (Phase != RateCardPhase.Holding)
		{
			return RateCardEffects.None;
		}

		Phase = RateCardPhase.Closing;
		return RateCardEffects.Pop;
	}

	/// <summary>Something else took the card off the stack (the update page pops every modal): nothing is left to pop.</summary>
	public RateCardEffects Removed()
	{
		if (Phase == RateCardPhase.Closed)
		{
			GivenUp = false; // a card given up on that is on no stack any more is off for good
			return RateCardEffects.None;
		}

		RateCardEffects effects = Phase == RateCardPhase.Holding ? RateCardEffects.CancelWait : RateCardEffects.None;
		Phase = RateCardPhase.Closed;
		return effects | Decide(RateChoice.Dismissed);
	}

	/// <summary>
	/// The stale-card check, run at the next show check and when the app resumes. An Unloaded event never closes the card (it may only be a native detach: rotation, activity recreation, a window change);
	/// a card that is still Showing, Holding or Closing but is on no modal stack any more is gone for good, and is closed here (<see cref="Removed"/>: recorded as Dismissed when nothing was recorded yet). Closed once only.
	/// </summary>
	public RateCardEffects Recover(bool onAnyModalStack) => onAnyModalStack ? RateCardEffects.None : Removed();

	/// <summary>The pop threw. The card is still on the stack, so it stays Closing (the next pop trigger retries). Returns true while another try is allowed; after <see cref="MaxPopAttempts"/> failures the card is given up as Closed so nothing waits for ever.</summary>
	public bool PopFailed()
	{
		if (Phase != RateCardPhase.Closing)
		{
			return false;
		}

		if (++_popFailures < MaxPopAttempts)
		{
			return true;
		}

		Phase = RateCardPhase.Closed;
		GivenUp = true;
		return false;
	}

	/// <summary>The card waits under another modal and needs the window's ModalPopped event. True only the first time the window is there; a window that comes late attaches once, a second call or no window gives false.</summary>
	public bool TryAttachWindow(bool windowAvailable)
	{
		if (!windowAvailable || _windowAttached || IsOffStack)
		{
			return false;
		}

		_windowAttached = true;
		_windowRetries = 0;
		return true;
	}

	/// <summary>The window was let go (the card is Closed, or the page moved to another window): a later window attaches again.</summary>
	public void WindowReleased() => _windowAttached = false;

	/// <summary>A delayed look for a window that has not arrived: true while the card still waits to pop, no window is attached and fewer than <see cref="MaxWindowRetries"/> looks were made since the last attach.</summary>
	public bool TryWindowRetry()
	{
		if (!NeedsPop || _windowAttached || _windowRetries >= MaxWindowRetries)
		{
			return false;
		}

		_windowRetries++;
		return true;
	}

	/// <summary>The pop finished.</summary>
	public void Popped()
	{
		if (Phase == RateCardPhase.Closing)
		{
			Phase = RateCardPhase.Closed;
		}

		GivenUp = false; // a recovery pop that worked
	}

	/// <summary>The card still has a pop to make: it is Closing, or every try failed and the recovery waits for its next trigger.</summary>
	public bool NeedsPop => Phase == RateCardPhase.Closing || GivenUp;

	// The first outcome wins; Record is asked for once.
	private RateCardEffects Decide(RateChoice choice)
	{
		Outcome ??= choice;
		if (_recorded)
		{
			return RateCardEffects.None;
		}

		_recorded = true;
		return RateCardEffects.Record;
	}
}
