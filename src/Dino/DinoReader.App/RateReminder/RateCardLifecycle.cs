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
	private bool _recorded;

	public RateCardPhase Phase { get; private set; } = RateCardPhase.Showing;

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
			return RateCardEffects.None;
		}

		RateCardEffects effects = Phase == RateCardPhase.Holding ? RateCardEffects.CancelWait : RateCardEffects.None;
		Phase = RateCardPhase.Closed;
		return effects | Decide(RateChoice.Dismissed);
	}

	/// <summary>The pop finished.</summary>
	public void Popped()
	{
		if (Phase == RateCardPhase.Closing)
		{
			Phase = RateCardPhase.Closed;
		}
	}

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
