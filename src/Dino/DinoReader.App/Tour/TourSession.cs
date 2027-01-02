using System.Diagnostics;
using DinoReader.Core;
using Microsoft.Extensions.DependencyInjection;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader;

/// <summary>
/// The two-stop tour after setup (Slice 701 part D, shortened by Slice 778): the saved progress (<see cref="TourProgress"/>) and the layer, for the one gallery page that carries it. Main thread only.
/// The layer stands only while a target was measured this very pass (<see cref="TourOverlay.Place"/>); every way out (the page leaves, the shelf locks, an error, a target that cannot be measured) hides the layer's parts (the layer itself stays on the page, laid out,
/// until the page leaves or an error takes it off). Since Slice 774 nothing holds a clock: one unlock lasts the visit.
/// A broken-off tour keeps its saved step and resumes at the next grown-up unlock of the page that carries it.
/// </summary>
internal static class TourSession
{
	private const int MaxFailures = 3;

	private static readonly TourProgress Progress = new(new PreferencesTourStore());
	private static readonly HashSet<TourStep> Counted = [];
	private static TourHost? _host;
	private static TourOverlay? _overlay;
	private static TourStep? _prepared;
	private static int _failures;
	private static bool _polling;
	private static bool _subscribed;
	private static int _misses;
	private static int _pollGeneration;
	private static readonly TourFreeBook FreeBook = new();
	private static readonly TourPullOnce Pulls = new();

	/// <summary>The step the tour is at, or null when it is done or has not begun.</summary>
	public static TourStep? Current => Progress.Current;

	/// <summary>True while the layer stands on screen (the page's Back and Esc then do nothing).</summary>
	public static bool IsOverlayUp => _overlay is { IsUp: true };

	/// <summary>Setup is over: the tour begins at T1 (once). True when a tour is pending now, which the setup's end answers by opening the Store unlocked.</summary>
	public static bool BeginAfterSetup()
	{
		FreeBook.Reset(); // a new tour: T1's shelf count starts again
		Progress.Begin(); // the step is counted when its layer shows (EvaluateCore), never before
		return Progress.IsPending;
	}

	/// <summary>True when the tour never began on this install (Slice 701 part F): an install from before the new setup, or a test reset.</summary>
	public static bool NeverStarted => Progress.NeverStarted;

	/// <summary>Slice 828: true when a tour is saved part way; the one-time message waits for it.</summary>
	public static bool IsPending => Progress.IsPending;

	/// <summary>
	/// Slice 701 part F: the first grown-up unlock of an install that never ran the new setup begins the tour at T1 (once; the saved step then resumes as after a setup). True when it began now. The page's pass
	/// that follows looks for the Store's "Free books" row and brings the Store to the front.
	/// </summary>
	public static bool BeginForOldInstall()
	{
		if (!Progress.NeverStarted || !Progress.Begin())
		{
			return false;
		}

		FreeBook.Reset();
		Changed();
		return true;
	}

	/// <summary>The gallery page appeared: it carries the tour from here until it disappears.</summary>
	public static void Attach(TourHost host)
	{
		Subscribe();
		_host = host;
		_failures = 0;
		_prepared = null;
		Evaluate();
		StartPolling();
	}

	/// <summary>The gallery page went (a book opened, another page on top, navigation): the layer and the hold go with it; the saved step stays.</summary>
	public static void Detach(TourHost host)
	{
		if (ReferenceEquals(_host, host))
		{
			_host = null;
			Remove();
		}
	}

	/// <summary>The shelf locked (the clock ran out, a tap, leaving the app): the layer and the hold go; the saved step stays.</summary>
	public static void OnLocked()
	{
		Remove();
		_prepared = null;
		Pulls.Reset(); // the next grown-up unlock may bring the Store to the front once more (Slice 750 Q1)
		FreeBook.Reset(); // and judges the shelf's free books afresh
	}

	/// <summary>A test hook set the tour back: the once-per-run memories start again.</summary>
	internal static void RewindForTest()
	{
		Pulls.Reset();
		FreeBook.Reset();
		Counted.Clear();
		_prepared = null;
		_host?.Relayout?.Invoke(); // Slice 760 item 20: the hook ends or resets the tour with no tap, so the shelf lays out again (no narrow rail left behind)
	}

	/// <summary>Something the tour watches changed (a size, a tab, a rebuilt shelf, the store's rows): look again now.</summary>
	public static void Changed()
	{
		bool backedOff = _misses > 0;
		_misses = 0;
		Evaluate();
		if (backedOff && _polling)
		{
			_polling = false; // the look already waiting was set for a long back-off: it is replaced by a quick one
			StartPolling();
		}
	}

	/// <summary>The real control of <paramref name="step"/> was pressed. Ignored unless that is the step the tour is at. The ⋮ of T2 is <see cref="MenuPressed"/>.</summary>
	public static void Tapped(TourStep step)
	{
		if (Progress.Current != step || step == TourStep.BookMenu)
		{
			return;
		}

		Progress.Advance(step); // the next step is counted when its layer shows, never here
		_prepared = null;
		TakeDown(); // the next step's target is looked for from scratch: the ring comes back only when it is on screen and measured
		Evaluate();
	}

	/// <summary>
	/// The ⋮ was pressed. At T2 with the layer up this ends the tour, in this order: "done" is stored, the layer and the hold go, "done" is counted; True then tells the caller to lock the shelf and not open the book's sheet.
	/// A kill between any two of these never replays the tour and never leaves the shelf open (a new process starts locked, and done is already stored). At any other step it does nothing and returns false.
	/// </summary>
	public static bool MenuPressed(bool busy)
	{
		if (!TourSteps.MenuEndsTour(Progress.Current, IsOverlayUp, busy))
		{
			return false; // T2's layer is not on screen, or another action runs: the ⋮ opens its sheet as any other and the tour stays at T2
		}

		bool ended = Progress.Complete();
		Remove();
		if (ended)
		{
			Count(TourUsage.Done);
			TourLog("done");
		}

		return true;
	}

	private static void Evaluate()
	{
		try
		{
			if (Progress.Settle())
			{
				TourLog("retired step settled as done"); // an older app saved step 3, 4 or 5: the tour counts as finished, saved as done once and counted never (Slice 778)
			}

			EvaluateCore();
		}
		catch (Exception ex)
		{
			DinoFallbacks.Report(FallbackArea.Ui, FallbackReason.TapFailed); // the layer goes down and the hold is let go of; the saved step stays
			Fail(ex);
		}
	}

	// A failure is reported and the layer is taken down; after three in a row the tour rests until the page appears again.
	private static void Fail(Exception ex)
	{
		Debug.WriteLine($"Dino Reader tour failed: {ex}");
		Remove();
		_failures++;
	}

	private static void EvaluateCore()
	{
		TourHost? host = _host;
		if (host is null || _failures >= MaxFailures)
		{
			return;
		}

		TourStep? step = Progress.Current;
		bool grownUp = host.IsGrownUp();
		if (step is not { } now || !grownUp || host.IsBlocked())
		{
			Remove();
			return;
		}

		if (now == TourStep.FreeBook && FreeBook.Landed(host.FreeShelf()))
		{
			Tapped(TourStep.FreeBook); // a free book is on the shelf by some other route: the step cannot be completed any more, so it is done
			return;
		}

		PrepareOnce(host, now);
		TourOverlay layer = Overlay(host); // on the page before the target is asked for: it needs a layout pass of its own before anything can be measured into it
		View? target = host.TargetOf(now);
		bool placed = target is not null && layer.Place(now, target);
		bool waiting = !placed && TourBookWait.Holds(now, host.BooksInFront(), host.AnyBookReady(), host.Arrivals());
		_misses = placed || waiting ? 0 : _misses + 1; // Slice 596: no back-off while the book downloads, so the ring comes as soon as it lands
		if (placed)
		{
			if (!IsOverlayUp)
			{
				TourLog($"shown step={TourSteps.NumberOf(now)}");
			}

			CountOnce(now); // counted only now that the layer shows
		}
		else
		{
			TakeDown(); // no measured target: no dimming layer, and the tour looks again at the next pass
		}
	}

	// T1 and T2 live on a tab: the page brings it to the front once per step, never again, so a person who goes elsewhere is not pulled back.
	private static void PrepareOnce(TourHost host, TourStep step)
	{
		if (_prepared == step)
		{
			return;
		}

		_prepared = step;
		if (step == TourStep.FreeBook && !Pulls.TryPull(step))
		{
			return; // the Store was brought to the front once in this run already
		}

		host.Prepare(step);
	}

	private static TourOverlay Overlay(TourHost host)
	{
		if (_overlay is { } existing && ReferenceEquals(existing.Parent, host.Layer))
		{
			return existing;
		}

		Remove();
		var overlay = new TourOverlay();
		Grid.SetRowSpan(overlay, Math.Max(1, host.Layer.RowDefinitions.Count));
		Grid.SetColumnSpan(overlay, Math.Max(1, host.Layer.ColumnDefinitions.Count));
		host.Layer.Children.Add(overlay);
		_overlay = overlay;
		return overlay;
	}

	// The ring goes and its hold with it; the layer stays on the page, laid out, for the next pass.
	private static void TakeDown()
	{
		_overlay?.Hide();
	}

	// The one place the layer leaves the page.
	private static void Remove()
	{
		TourOverlay? overlay = _overlay;
		TakeDown();
		_overlay = null;
		(overlay?.Parent as Grid)?.Children.Remove(overlay);
	}

	// One look every 400 ms while a page carries the tour: the target appears (the Store finished loading), moves (a turn, a fold, a text size) or goes (a scroll, a tab).
	private static void StartPolling()
	{
		if (_polling || _host is null)
		{
			return;
		}

		_polling = true;
		int generation = ++_pollGeneration;
		_host.Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(TourPoll.DelayMilliseconds(_misses)), () =>
		{
			if (generation == _pollGeneration)
			{
				Poll(); // a look that Changed replaced does nothing
			}
		});
	}

	private static void Poll()
	{
		_polling = false;
		if (_host is null)
		{
			return;
		}

		if (Progress.IsPending)
		{
			Evaluate();
		}

		StartPolling();
	}

	// A lock takes the layer down; an unlock needs nothing (Evaluate runs when the page appears).
	private static void Subscribe()
	{
		if (_subscribed || IPlatformApplication.Current?.Services.GetService<GrownUpMode>() is not { } mode)
		{
			return;
		}

		_subscribed = true;
		mode.PropertyChanged += (_, e) =>
		{
			if (e.PropertyName == nameof(GrownUpMode.IsGrownUp))
			{
				MainThread.BeginInvokeOnMainThread(() =>
				{
					if (!mode.IsGrownUp)
					{
						OnLocked();
					}
				});
			}
		};
	}

	private static void CountOnce(TourStep step)
	{
		if (Counted.Add(step))
		{
			Count(TourSteps.NameOf(step));
			TourLog($"step {TourSteps.NumberOf(step)} reached");
		}
	}

	/// <summary>The flows' expect-log markers (RTST-TEST tag) and the debug line: <c>[Tour] step 2 reached</c>, <c>[Tour] shown step=2</c>, <c>[Tour] hold taken</c>, <c>[Tour] hold released</c>, <c>[Tour] done</c>.</summary>
	internal static void TourLog(string line)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Tour] {line}");
#endif
		Debug.WriteLine($"Dino Reader tour {line}");
	}

	// A tour_step count; the counter itself drops it on a build that does not report (production builds only, as every event).
	private static void Count(string detail) =>
		IPlatformApplication.Current?.Services.GetService<UsageCounter>()?.RecordGeneral(UsageEventName.TourStep, LanguageChoice.Current(), detail);
}
