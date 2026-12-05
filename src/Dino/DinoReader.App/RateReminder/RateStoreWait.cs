namespace DinoReader;

/// <summary>How a Rate Dino wait ended (Slice 503).</summary>
public enum RateStoreWaitResult
{
	Finished,
	TimedOut,
	CardGone,
}

/// <summary>
/// The Windows wait for the Store's rating dialog (Slice 503), plain .NET so it is tested on the real file. The wait ends when the dialog answers, after <c>timeout</c>, or when the card is gone (<c>cardGone</c> cancelled).
/// A wait that ended any way but Finished also switches the "still allowed" flag off, so the dialog's late answer never opens the Store's review page after the card closed.
/// </summary>
public static class RateStoreWait
{
	public static async Task<RateStoreWaitResult> RunAsync(Func<Func<bool>, Task> open, Func<bool> modeAllowed, TimeSpan timeout, CancellationToken cardGone)
	{
		if (cardGone.IsCancellationRequested)
		{
			return RateStoreWaitResult.CardGone; // the card left before the wait began: no Store dialog may open
		}

		bool abandoned = false;
		Task opening = open(() => !abandoned && modeAllowed());
		Observe(opening);
		try
		{
			await opening.WaitAsync(timeout, cardGone);
			return RateStoreWaitResult.Finished;
		}
		catch (TimeoutException)
		{
			// no-fallback: the Store never answered; the caller logs the result and the late dialog may open nothing
			abandoned = true;
			return RateStoreWaitResult.TimedOut;
		}
		catch (OperationCanceledException) when (cardGone.IsCancellationRequested)
		{
			// no-fallback: the card left while the dialog was up; the caller logs the result and the late dialog may open nothing
			abandoned = true;
			return RateStoreWaitResult.CardGone;
		}
	}

	// An abandoned dialog may still fault later: read the exception so it never becomes an unobserved task exception, and log it.
	private static void Observe(Task opening) => _ = opening.ContinueWith(
		t => System.Diagnostics.Debug.WriteLine($"Dino Reader rate store dialog failed later: {t.Exception?.GetBaseException().Message}"),
		CancellationToken.None,
		TaskContinuationOptions.OnlyOnFaulted,
		TaskScheduler.Default);
}
