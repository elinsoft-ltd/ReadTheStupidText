using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// The one owner of the tour's hold on the lock's clock (Slice 701 part D4). Which surfaces are on screen is <see cref="TourLockHold"/> (Core, tested); this class turns "held" into at most one <see cref="LockHolds"/> token and
/// lets go of it in one place, <see cref="Sync"/>, whenever nothing is on screen any more. A lock or an unlock ends every hold in <see cref="LockClock"/> too, so a stale token can never keep the shelf open.
/// </summary>
internal static class TourLock
{
	private static readonly TourLockHold State = new();
	private static IDisposable? _token;

	/// <summary>True while a surface is on screen.</summary>
	public static bool Held => State.Held;

	public static bool IsOn(TourSurface surface) => State.IsOn(surface);

	public static void Enter(TourSurface surface)
	{
		State.Enter(surface);
		Sync();
	}

	public static void Leave(TourSurface surface)
	{
		State.Leave(surface);
		Sync();
	}

	/// <summary>Every way out that is not one surface's own: the shelf locked, the page went, an error.</summary>
	public static void ReleaseAll()
	{
		State.Clear();
		Sync();
	}

	/// <summary>The unlock ended every hold in the clock: drop the dead token and take a new one when a surface is still on screen.</summary>
	public static void Renew()
	{
		_token?.Dispose();
		_token = null;
		Sync();
	}

	// The only place a hold is taken or let go of. A hold only means something while unlocked (the clock ends holds on every lock and unlock).
	private static void Sync()
	{
		bool unlocked = IPlatformApplication.Current?.Services.GetService<GrownUpMode>()?.IsGrownUp == true;
		if (State.Held && unlocked && _token is null)
		{
			_token = LockHolds.Begin("tour");
			TourSession.TourLog("hold taken");
		}
		else if (!State.Held && _token is not null)
		{
			_token.Dispose();
			_token = null;
			TourSession.TourLog("hold released");
		}
	}
}
