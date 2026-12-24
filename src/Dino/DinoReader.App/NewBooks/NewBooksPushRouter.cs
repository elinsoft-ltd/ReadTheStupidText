using DinoReader.Core;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Usage;
#if DEBUG
using Sirous.Reading.Mobile.Shared.Testing;
#endif

namespace DinoReader;

/// <summary>
/// Slice 470 P3 and P4: a tapped "new books" notification arrives here from <c>MainActivity</c> (Android intent extras, cold or warm) or <c>AppDelegate</c> (iOS notification response, cold or warm) with the release time it announced.
/// Like <c>SonosLinkRouter</c>, a tap that comes before the window exists waits as pending; the handler (App.xaml.cs) shows the takeover for the books since that time, whatever was seen before.
/// While a tap is pending, the cold-start takeover stands aside (<see cref="TapPending"/>), so the two never show at once.
/// </summary>
internal static class NewBooksPushRouter
{
	private static Func<DateTimeOffset, Task>? _handler;
	private static DateTimeOffset? _pending;
	private static DateTimeOffset _pendingAt;
	private static bool _running;
	private static UsageCounter? _usage; // Slice 712: null until the app has its counter
	private static int _uncounted;       // Slice 712: taps received before the counter existed, counted once it does
	private static readonly object Gate = new(); // Receive runs on the UI thread, the handler loop on a pool thread: every read and write of the fields above goes through this lock (review 1 #5)

	/// <summary>True from a tap until its takeover was shown or given up, and for at most <see cref="NewBooksPushRules.TapPendingWindow"/> (review 2 #4: a tap nobody handles cannot hold the cold-start takeover back for the process).</summary>
	public static bool TapPending
	{
		get
		{
			lock (Gate)
			{
				return _pending is not null && NewBooksPushRules.TapStillPending(_pendingAt, DateTimeOffset.UtcNow);
			}
		}
	}

	/// <summary>The handler gave up (the shelf never showed): the tap no longer holds the cold-start takeover back (review 2 #3).</summary>
	public static void Abandon(DateTimeOffset since) => Settle(since);

	/// <summary>A tap from the platform: <paramref name="read"/> reads a value of the notification's data by key. A message with no release time is not a new-books tap and does nothing.</summary>
	public static void Receive(Func<string, string?> read)
	{
		if (!NewBooksPushRules.TryReadSince(read, out DateTimeOffset since))
		{
			return;
		}

		Receive(since);
	}

	public static void Receive(DateTimeOffset since)
	{
		Log($"tap since={since:O}");
		lock (Gate)
		{
			_pending = since;
			_pendingAt = DateTimeOffset.UtcNow;
			_uncounted++;
		}

		CountOpened();
		Deliver();
	}

	/// <summary>Slice 712: the app's counter exists; taps that started the app are counted now, once each.</summary>
	public static void AttachUsage(UsageCounter usage)
	{
		lock (Gate)
		{
			_usage = usage;
		}

		CountOpened();
	}

	// One new_books_notification_opened per tap, when the tap is received (or, for a tap that started the app, when the counter appears), never per try to show the pop-up. A failed count never stops the tap.
	private static void CountOpened()
	{
		UsageCounter? usage;
		int taps;
		lock (Gate)
		{
			usage = _usage;
			taps = usage is null ? 0 : _uncounted;
			_uncounted -= taps;
		}

		for (int i = 0; i < taps; i++)
		{
			try
			{
				usage!.RecordGeneral(DinoReader.Core.UsageEventName.NewBooksNotificationOpened, LanguageChoice.Current());
				Log("count new_books_notification_opened");
			}
			catch (Exception ex)
			{
				// no-fallback: a failed usage count must never stop the tap from showing its pop-up (Slice 712)
				Log($"count failed {ex.GetType().Name}");
			}
		}
	}

	public static void Attach(Func<DateTimeOffset, Task> handler)
	{
		lock (Gate)
		{
			_handler = handler;
		}

		Deliver();
	}

	public static void Detach(Func<DateTimeOffset, Task> handler)
	{
		lock (Gate)
		{
			if (ReferenceEquals(_handler, handler))
			{
				_handler = null;
			}
		}
	}

	private static void Deliver()
	{
		Func<DateTimeOffset, Task> handler;
		lock (Gate)
		{
			if (_handler is not { } attached || _pending is null || _running)
			{
				return;
			}

			handler = attached;
			_running = true; // set in the same critical section as the check: two callers never both start a run
		}

		_ = BackgroundWork.Run(FallbackArea.Store, () => RunAsync(handler), FallbackReason.StoreFailed);
	}

	// One handler run at a time; a second tap that arrives meanwhile replaces the pending time and is handled next.
	// The loop ends (and clears _running) inside the same critical section that finds nothing pending, so a tap that lands at that moment starts a new run. A handler that throws still settles its tap,
	// so TapPending cannot stay true (the cold-start takeover would then stand aside until a restart), and a newer tap that waited is handed on.
	private static async Task RunAsync(Func<DateTimeOffset, Task> handler)
	{
		bool ended = false;
		try
		{
			while (NextPending() is { } since)
			{
				try
				{
					await handler(since);
				}
				finally
				{
					Settle(since);
				}
			}

			ended = true;
		}
		finally
		{
			if (!ended)
			{
				lock (Gate)
				{
					_running = false;
				}

				Deliver();
			}
		}
	}

	private static DateTimeOffset? NextPending()
	{
		lock (Gate)
		{
			if (_pending is null)
			{
				_running = false;
			}

			return _pending;
		}
	}

	private static void Settle(DateTimeOffset since)
	{
		lock (Gate)
		{
			if (_pending == since)
			{
				_pending = null;
			}
		}
	}

	// Debug-only log marker (the device check reads which path ran); a release build compiles the call away.
	[System.Diagnostics.Conditional("DEBUG")]
	internal static void Log(string text)
	{
#if DEBUG
		TestHookLog.Write($"[NewBooksPush] {text}");
#endif
	}
}
