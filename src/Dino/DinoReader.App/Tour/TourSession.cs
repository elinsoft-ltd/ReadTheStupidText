using System.Diagnostics;
using DinoReader.Core;
using Microsoft.Extensions.DependencyInjection;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader;

/// <summary>
/// The five-step tour after setup (Slice 701 part D): the saved progress (<see cref="TourProgress"/>), the layer and the hold on the lock's clock, for the one gallery page that carries it. Main thread only.
/// The owner's rule, kept by construction: the grown-up lock is never left open. The layer stands only while a target was measured this very pass (<see cref="TourOverlay.Place"/>); the lock's hold is
/// <see cref="TourLock"/>, a function of which surfaces are on screen, and every way out (the page leaves, the shelf locks, an error, a target that cannot be measured) hides the layer's parts (the layer itself stays on the page, laid out,
/// until the page leaves or an error takes it off) and lets the hold go; only the first quick looks after setup or a tapped step keep a short bridging hold (<see cref="TourSurface.Between"/>).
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
	private static readonly TourSheetHold Sheet = new();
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

	/// <summary>A setup page is the root: the tour holds the lock's clock from here (it only matters once the shelf is unlocked).</summary>
	public static void EnterSetup() => TourLock.Enter(TourSurface.Setup);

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
			Sheet.Clear();
			TourLock.ReleaseAll();
		}
	}

	/// <summary>The shelf locked (the clock ran out, a tap, leaving the app): the layer and the hold go; the saved step stays.</summary>
	public static void OnLocked()
	{
		Remove();
		Sheet.Clear();
		TourLock.ReleaseAll();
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

	/// <summary>The real control of <paramref name="step"/> was pressed. Ignored unless that is the step the tour is at. T5 is <see cref="LockPressed"/>.</summary>
	public static void Tapped(TourStep step)
	{
		if (Progress.Current != step || step == TourStep.Lock)
		{
			return;
		}

		if (step == TourStep.BookMenu)
		{
			Sheet.Arm(); // the sheet this tap opened (and only that one) holds the lock's clock while it is open
		}

		Progress.Advance(step); // the next step is counted when its layer shows, never here
		_prepared = null;
		TourLock.Enter(TourSurface.Between); // the hold goes on across the gap: the old layer's goes first below, the next one's (or the quick looks') takes over
		TakeDown(); // the next step's target is looked for from scratch: the ring comes back only when it is on screen and measured
		Evaluate();
	}

	/// <summary>
	/// The lock was pressed while unlocked. At T5 this ends the tour, in this order: the layer and the hold go, "done" is stored, "done" is counted; the caller then locks. A kill between any two of these never replays the tour
	/// and never leaves the shelf open (a new process starts locked). At any other step it does nothing.
	/// </summary>
	public static void LockPressed(bool busy)
	{
		if (!TourSteps.LockEndsTour(Progress.Current, IsOverlayUp, busy))
		{
			return; // T5's layer is not on screen, or another action runs: the press locks the shelf and the tour stays at T5
		}

		Remove();
		TourLock.ReleaseAll();
		if (Progress.Complete())
		{
			Count(TourUsage.Done);
			TourLog("done");
		}
	}

	private static void Evaluate()
	{
		try
		{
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
		Sheet.Clear();
		TourLock.Leave(TourSurface.Overlay);
		TourLock.Leave(TourSurface.StepSurface);
		TourLock.Leave(TourSurface.Setup);
		TourLock.Leave(TourSurface.BookOnItsWay);
		TourLock.Leave(TourSurface.Between);
		_failures++;
	}

	private static void EvaluateCore()
	{
		TourHost? host = _host;
		if (host is null || _failures >= MaxFailures)
		{
			TourLock.Leave(TourSurface.Between);
			return;
		}

		TourStep? step = Progress.Current;
		bool grownUp = host.IsGrownUp();
		SyncStepSurface(host, grownUp && step is not null);
		if (step is not { } now || !grownUp || host.IsBlocked())
		{
			TourLock.Leave(TourSurface.BookOnItsWay);
			TourLock.Leave(TourSurface.Between);
			Remove();
			LeaveSetup();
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
		bool placed = target is not null && layer.Place(now, target, host.ChipOf());
		bool waiting = !placed && TourBookWait.Holds(now, host.BooksInFront(), host.AnyBookReady(), host.Arrivals());
		_misses = placed || waiting ? 0 : _misses + 1; // Slice 596: no back-off while the book downloads, so the ring comes as soon as it lands
		if (waiting)
		{
			TourLock.Enter(TourSurface.BookOnItsWay); // before the layer's hold goes, so the clock never runs between the two
		}

		if (placed)
		{
			if (!TourLock.IsOn(TourSurface.Overlay))
			{
				TourLog($"shown step={TourSteps.NumberOf(now)}");
			}

			TourLock.Enter(TourSurface.Overlay); // before the setup's hold is let go of, so the clock never runs between the two
			CountOnce(now); // counted only now that the layer shows
			TourLock.Leave(TourSurface.Between);
		}
		else
		{
			TakeDown(); // no measured target: no dimming layer, and the tour looks again at the next pass
			KeepBridge(); // for the first quick looks the hold goes on, so it does not drop for one poll after setup or between steps
		}

		if (!waiting)
		{
			TourLock.Leave(TourSurface.BookOnItsWay); // it landed (or failed): the full time again, and the layer's own hold once the ⋮ is measured
		}

		LeaveSetup(!placed && TourPoll.Bridges(_misses));
	}

	private static void KeepBridge()
	{
		if (TourPoll.Bridges(_misses))
		{
			TourLock.Enter(TourSurface.Between);
		}
		else
		{
			TourLock.Leave(TourSurface.Between); // the target never came: the normal lock clock, and the tour goes on looking
		}
	}

	private static void LeaveSetup(bool keep = false)
	{
		if (!keep)
		{
			TourLock.Leave(TourSurface.Setup);
		}
	}

	private static void SyncStepSurface(TourHost host, bool wanted)
	{
		if (wanted && Sheet.Update(host.StepSurfaceOpen()))
		{
			TourLock.Enter(TourSurface.StepSurface);
		}
		else
		{
			if (!wanted)
			{
				Sheet.Clear();
			}

			TourLock.Leave(TourSurface.StepSurface);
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
		TourOverlay? overlay = _overlay;
		TourLock.Leave(TourSurface.Overlay);
		overlay?.Hide();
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

	// The unlock ends every hold in the clock (LockClock): a hold taken at the setup's end is renewed, one the shelf's lock ended is not wanted again.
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
					if (mode.IsGrownUp)
					{
						TourLock.Renew();
					}
					else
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

	/// <summary>The flows' expect-log markers (RTST-TEST tag) and the debug line: <c>[Tour] step 3 reached</c>, <c>[Tour] shown step=3</c>, <c>[Tour] hold taken</c>, <c>[Tour] hold released</c>, <c>[Tour] done</c>.</summary>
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
