using DinoReader.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Controls.Shapes;
using Sirous.Reading.Mobile.Shared.Waiting;

namespace DinoReader;

/// <summary>The mouse cursors of the shelf's reorder mode (Slice 264, mock Batch 47 frame 176): an open hand while a cover is held or can be dragged, a closed hand once it is lifted. Only Windows draws them (<c>Platforms/Windows/DinoCursor.cs</c>).</summary>
internal enum DinoCursorShape
{
	Default,
	OpenHand,
	ClosedHand,
}

/// <summary>One book in the reorder mode (Slice 264): the tile, the spot it was laid out at and the spot it is in now.</summary>
internal sealed class ReorderEntry(StoryTile tile, Grid view, int homeIndex)
{
	public StoryTile Tile { get; } = tile;

	public Grid View { get; } = view;

	/// <summary>The grid spot the view's layout bounds sit at; the view moves from there with its translation.</summary>
	public int HomeIndex { get; } = homeIndex;

	/// <summary>The grid spot the book is in now (its place in the working order).</summary>
	public int Slot { get; set; } = homeIndex;

	/// <summary>Lifted only while it is being carried (a drag, or the keyboard's Space; never at the start, Slice 628): bigger, with a shadow, still, title hidden.</summary>
	public bool Lifted { get; set; }

	/// <summary>Bumped by every StartWiggle and StopWiggle: a delayed start whose number is no longer current has been cancelled.</summary>
	public int WiggleGeneration { get; set; }

	/// <summary>The timer of the one wiggle start still waiting for its stagger; stopped by the next start, by StopWiggle and so by Close.</summary>
	public IDispatcherTimer? WiggleDelay { get; set; }

	/// <summary>Slice 624: the book is in the wiggling window (on screen or one row above or below), so it wiggles; a book outside it stands still until it scrolls in.</summary>
	public bool InWiggleWindow { get; set; }

	public string Id => Tile.Story.Id;
}

/// <summary>
/// Release-visible trace of the reorder mode (Slice 264): on Windows a line in window-trace.log ("Reorder trace: step", step names only, never a title or text), nothing elsewhere.
/// Added because a Release build showed no [Reorder] log and the app died opening the mode on the VM.
/// </summary>
internal static class ReorderTrace
{
	public const string Prefix = "Reorder trace: ";

	[System.Diagnostics.Conditional("DEBUG"), System.Diagnostics.Conditional("DINO_TEST_BOOKS")] // the device-test switch: calls and their arguments are compiled out of a store build
	public static void Step(string step)
	{
#if WINDOWS
		WindowTrace.Write(Prefix + step);
#endif
	}
}

/// <summary>
/// Slice 604: the one line a store build prints for the reorder mode (logcat tag RTST, "[Reorder] ..."): counts and sizes only, never a title or id. Lets a log from any phone show whether the tiles were built.
/// </summary>
internal static class ReorderLog
{
	public static void Summary(string line)
	{
#if DEBUG && IOS
		// Slice 625: a simulator run can only read the test-hook log (no rolling log file in a Debug build, and Console output may not reach the unified log).
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Reorder] {line}");
#endif
		try
		{
			IPlatformApplication.Current?.Services.GetService<Sirous.Reading.Application.Logging.ISystemLog>()?.Info($"[Reorder] {line}");
		}
		catch (Exception)
		{
			// no-fallback: a log line never changes what the mode does
		}
	}
}

/// <summary>
/// Slice 604: feeds <see cref="ReorderFrameMeter"/> from the platform's frame callback (Android Choreographer, iOS CADisplayLink) for the open phase (<see cref="ReorderUsage.SlowWindowMs"/>) and the steady phase (<see cref="ReorderUsage.SteadyWindowMs"/>) of the mode;
/// calls <c>openOver</c> once with the meter when the open phase is over (the moment <c>reorder_slow</c> is judged), and <c>finished</c> once when the whole window ends, or when <see cref="Stop"/> ends it early. Main thread only. Windows measures nothing.
/// </summary>
internal sealed partial class ReorderFrameProbe(Action<ReorderFrameMeter, bool> finished, Action<ReorderFrameMeter> openOver)
{
	private const double FallbackFrameMs = 1000.0 / 60;
	private ReorderFrameMeter? _meter;
	private bool _openReported;

	public void Start()
	{
		Stop();
		_openReported = false;
		_meter = new ReorderFrameMeter(FallbackFrameMs); // the real interval is measured from the callbacks, never read from the screen's top refresh rate
		_meter.Begin(NowMs()); // before the tiles are built, so a freeze in that work is the first gap
		StartPlatform();
	}

	/// <summary>Ends a window still running (the mode closed first); reports it as cut short.</summary>
	public void Stop()
	{
		if (_meter is { } meter)
		{
			_meter = null;
			StopPlatform();
			finished(meter, false);
		}
	}

	private void OnFrame(double timestampMs)
	{
		if (_meter is not { } meter)
		{
			return;
		}

		bool over = meter.Add(timestampMs);
		if (!_openReported && meter.OpenPhaseOver)
		{
			_openReported = true;
			openOver(meter); // the open phase is judged here, so a user who leaves before the steady phase ends still reports
		}

		if (over)
		{
			_meter = null;
			StopPlatform();
			finished(meter, true);
		}
	}

#if ANDROID
	private FrameCallback? _callback;

	private static double NowMs() => Java.Lang.JavaSystem.NanoTime() / 1_000_000.0; // the Choreographer's frame time base

	private void StartPlatform()
	{
		_callback = new FrameCallback(this);
		Android.Views.Choreographer.Instance?.PostFrameCallback(_callback);
	}

	private void StopPlatform()
	{
		if (_callback is { } callback)
		{
			_callback = null;
			Android.Views.Choreographer.Instance?.RemoveFrameCallback(callback); // not disposed: this can run inside the callback's own DoFrame; the small wrapper is collected
		}
	}

	private sealed class FrameCallback(ReorderFrameProbe owner) : Java.Lang.Object, Android.Views.Choreographer.IFrameCallback
	{
		public void DoFrame(long frameTimeNanos)
		{
			owner.OnFrame(frameTimeNanos / 1_000_000.0);
			if (owner._callback == this)
			{
				Android.Views.Choreographer.Instance?.PostFrameCallback(this);
			}
		}
	}
#elif IOS
	private CoreAnimation.CADisplayLink? _link;

	private static double NowMs() => CoreAnimation.CAAnimation.CurrentMediaTime() * 1000.0; // the CADisplayLink timestamp's time base

	private void StartPlatform()
	{
		_link = CoreAnimation.CADisplayLink.Create(() => OnFrame(_link!.Timestamp * 1000.0)); // Create(System.Action) in the iOS pack; the link is read from the field
		_link.AddToRunLoop(Foundation.NSRunLoop.Main, Foundation.NSRunLoopMode.Common);
	}

	private void StopPlatform()
	{
		_link?.Invalidate();
		_link = null;
	}
#else
	private static double NowMs() => Environment.TickCount64;

	private void StartPlatform()
	{
		// Windows measures nothing: the meter never completes, so Stop reports an empty window, which is never slow
	}

	private void StopPlatform()
	{
	}
#endif
}

/// <summary>The views and motion of the reorder mode's tiles (Slice 264, mock Batch 47 frames 173 and 174).</summary>
internal static class ShelfReorderTiles
{
	public const double WiggleDegrees = 1.6;
	public const uint WigglePeriod = 520; // 0.26 s each way
	public const int WiggleStaggerMs = 70;
	public const double LiftScale = ShelfOrderGrid.LiftScale;
	public const double LiftRise = ShelfOrderGrid.LiftRise;
	public const uint SlideMs = 350;
	public const uint WiggleFrameMs = 33; // Slice 624: a 1.6 degree turn needs no more than 30 steps a second; 16 ms made every wiggling tile set its rotation (and so re-draw its clipped cover) 60 times a second
	public const string WiggleAnimation = "reorder-wiggle";
	public const string TileId = "ReorderTile"; // the Slice 625 hook finds the tiles by it
	private const string TitleId = "ReorderTileTitle";
	private const double CoverCorner = 16;
	private const double OutlineStroke = 2;
	private const double TitleSize = 12.5;
	private const double TitleLineHeight = 1.25; // the shelf's own title style (GalleryPage.xaml TileTitleFont)
	private const double GripDot = 3.5;
	private const double GripGap = 3;
	private const int RaisedDepth = 1; // see Raise
	private const string LiftShadowId = "ReorderLiftShadow";
	private const float ShadowAlpha = 0.32f;
	private const double ShadowOffset = 14;
	private static readonly Color ShadowInk = Color.FromArgb("#2b2540");

	/// <summary>A tile: the cover (as on the shelf), its title under it, and, with reduced motion, a dashed outline in place of the wiggle.</summary>
	public static Grid Build(StoryTile tile, ShelfOrderGrid grid, double titleHeight, int titleLines, double titleSpacing, bool outline)
	{
		var cover = new StoryCover { BindingContext = tile, InputTransparent = true, AutomationId = "ReorderCover", Opacity = tile.TileOpacity }; // Slice 398: a locked book keeps its 55% here, so it does not look like a normal draggable book
		var title = new Label
		{
			Text = tile.Title, FontFamily = tile.TitleFont, FontSize = TitleSize, FontAttributes = FontAttributes.Bold, LineHeight = DesktopTips.LineHeight(TitleLineHeight), MaxLines = titleLines,
			LineBreakMode = LineBreakMode.TailTruncation, HeightRequest = titleHeight, InputTransparent = true, AutomationId = TitleId,
		};
		var view = new Grid { RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto)], RowSpacing = titleSpacing, AutomationId = TileId, FlowDirection = FlowDirection.LeftToRight };
		ReorderPerfSwitches perf = ReorderPerfSwitches.Current; // Slice 624 item 1: all on in a Release build; the Debug hook reorder-perf switches a cost off to measure it
		if (perf.Shadow)
		{
			view.Add(LiftShadow(), 0, 0); // first, so it draws behind the cover
		}

		cover.DropEffectsForMeasuring(dropShadow: !perf.Shadow, dropClip: !perf.Clip);
		view.Add(cover, 0, 0);
		view.Add(title, 0, 1);
		if (outline)
		{
			view.Add(DashedOutline(Colors.Transparent, OutlineStroke), 0, 0);
		}

		SemanticProperties.SetDescription(view, tile.Title);
		view.WidthRequest = grid.TileWidth;
		view.HeightRequest = grid.TileHeight;
		return view;
	}

	/// <summary>Gives an open tile's title the shelf's new height and line count (Slice 714: a fold or unfold while the mode is open).</summary>
	public static void ResizeTitle(ReorderEntry entry, double titleHeight, int titleLines)
	{
		if (entry.View.Children.OfType<Label>().FirstOrDefault(l => l.AutomationId == TitleId) is { } title)
		{
			title.MaxLines = titleLines;
			title.HeightRequest = titleHeight;
		}
	}

	/// <summary>Loads the tile's cover picture again at the size the cover has now.</summary>
	public static void ReloadCover(ReorderEntry entry) => entry.View.Children.OfType<StoryCover>().FirstOrDefault()?.ReloadPicture();

	/// <summary>The lit target spot: Brand at 14% with a 3 dp dashed Brand ring, the size of a cover.</summary>
	public static Border LitSpot(double width, double height) => DashedOutline(Color.FromRgba(DinoTokens.Get(DinoTokens.Brand).Red, DinoTokens.Get(DinoTokens.Brand).Green, DinoTokens.Get(DinoTokens.Brand).Blue, 0.14), 3, width, height);

	private static Border DashedOutline(Color fill, double stroke, double width = -1, double height = -1) => new()
	{
		Stroke = DinoTokens.Get(DinoTokens.Brand),
		StrokeThickness = stroke,
		StrokeDashArray = [4, 3],
		BackgroundColor = fill,
		StrokeShape = new RoundRectangle { CornerRadius = CoverCorner },
		InputTransparent = true,
		WidthRequest = width,
		HeightRequest = height,
		VerticalOptions = height > 0 ? LayoutOptions.Start : LayoutOptions.Fill,
	};

	/// <summary>The six-dot grip of the sheet's Reorder row (two columns of three dots).</summary>
	public static View GripDots(Color colour)
	{
		var grid = new Grid { ColumnSpacing = GripGap, RowSpacing = GripGap, VerticalOptions = LayoutOptions.Center, InputTransparent = true };
		for (int i = 0; i < 6; i++)
		{
			var dot = new BoxView { Color = colour, WidthRequest = GripDot, HeightRequest = GripDot, CornerRadius = GripDot / 2 };
			grid.Add(dot, i % 2, i / 2);
		}

		return grid;
	}

	/// <summary>Starts the endless +-1.6 degree rotation, each cover 0.07 s after the one before; nothing under reduced motion. A lifted or dragged book wiggles too (Slice 382, the user's decision of 2026-11-14).</summary>
	public static void StartWiggle(ReorderEntry entry, int order, IDispatcher dispatcher)
	{
		if (ReduceMotion.IsOn || !ReorderPerfSwitches.Current.Wiggle)
		{
			return;
		}

		View view = entry.View;
		int generation = ++entry.WiggleGeneration;
		entry.WiggleDelay?.Stop(); // one waiting start per cover: rapid lift and drop replace it instead of queuing closures that outlive Close
		IDispatcherTimer timer = dispatcher.CreateTimer();
		timer.Interval = TimeSpan.FromMilliseconds(Math.Max(1, WiggleStaggerMs * (order % 8)));
		timer.IsRepeating = false;
		timer.Tick += (_, _) =>
		{
			timer.Stop();
			if (generation == entry.WiggleGeneration && view.IsVisible)
			{
				new Animation(t => view.Rotation = WiggleDegrees * Math.Sin(2 * Math.PI * t)).Commit(view, WiggleAnimation, WiggleFrameMs, WigglePeriod, Easing.Linear, repeat: () => true);
			}
		};
		entry.WiggleDelay = timer;
		timer.Start();
	}

	public static void StopWiggle(ReorderEntry entry)
	{
		entry.WiggleGeneration++; // cancels a start still waiting for its stagger
		entry.WiggleDelay?.Stop();
		entry.WiggleDelay = null;
		entry.View.AbortAnimation(WiggleAnimation);
		entry.View.Rotation = 0;
	}

	/// <summary>Whether the cover's wiggle animation is running now (the shelf-reorder flow's log line reads it).</summary>
	public static bool IsWiggling(ReorderEntry entry) => entry.View.AnimationIsRunning(WiggleAnimation);

	// Draws a lifted cover over its neighbours without moving it among the native children. MAUI applies ZIndex on Android (and iOS) by removing the native view and adding it again;
	// on Android that cancels the finger's touch on the cover, so a drag started there got no more moves and no drop (Slice 625, S21: every book but the last one).
	public static void Raise(View view, bool lifted)
	{
#if ANDROID
		if (view.Handler?.PlatformView is Android.Views.View native)
		{
			native.TranslationZ = lifted ? RaisedDepth : 0; // no shadow of its own: the tile has no background, so no outline
		}
#elif IOS
		if (view.Handler?.PlatformView is UIKit.UIView native)
		{
			native.Layer.ZPosition = lifted ? RaisedDepth : 0;
		}
#else
		view.ZIndex = lifted ? RaisedDepth : 0;
#endif
	}

	/// <summary>The lifted look (scale 1.10, shadow, title hidden, 10 dp up) or the resting one.</summary>
	public static void ApplyLift(ReorderEntry entry)
	{
		ReorderTrace.Step($"lift apply before lifted={entry.Lifted}");
		entry.View.Scale = entry.Lifted ? LiftScale : 1;
		ReorderTrace.Step("lift scale set");
		foreach (IView child in entry.View.Children)
		{
			ApplyLiftToChild(child, entry.Lifted);
		}

		ReorderTrace.Step("lift apply after");
	}

	// The shadow is a plain element behind the cover (no MAUI Shadow: it faults on Windows composition and would look different per platform); the title hides while lifted.
	private static void ApplyLiftToChild(IView child, bool lifted)
	{
		if (child is Border { AutomationId: LiftShadowId } shadow)
		{
			shadow.IsVisible = lifted;
		}
		else if (child is Label title)
		{
			title.Opacity = lifted ? 0 : 1;
		}
	}

	private static Border LiftShadow() => new()
	{
		AutomationId = LiftShadowId,
		BackgroundColor = ShadowInk.WithAlpha(ShadowAlpha),
		StrokeThickness = 0,
		StrokeShape = new RoundRectangle { CornerRadius = CoverCorner },
		TranslationY = ShadowOffset,
		InputTransparent = true,
		IsVisible = false,
	};
}

/// <summary>What a touch drag on a cover tells the reorder view (Slice 382). Positions are in dp. Began: where inside the cover the finger is, answers whether the drag was accepted (false: the touch is left alone); Moved: how far the finger has moved since Began; Ended: true when the system cancelled it.</summary>
internal sealed record ReorderPanCallbacks(Func<double, double, bool> Began, Action<double, double> Moved, Action<bool> Ended)
{
	/// <summary>Slice 628: set by the platform pan; the finger's position read now against the surface and the scroll's visible part, so the slot never depends on the scroll offset the view reports. Null when the platform has none.</summary>
	public Func<ReorderFinger?>? Finger { get; set; }
}

/// <summary>Slice 628: the finger on the grid surface (dp from its top-left) and its distance from the top of the scroll's visible part.</summary>
internal readonly record struct ReorderFinger(double SurfaceX, double SurfaceY, double ViewportY);

#if ANDROID || IOS
/// <summary>
/// The touch drag of the reorder mode on Android and iOS (Slice 382, hold added by Slice 665): in edit mode a touch on a cover that stays within the touch slop for <see cref="ReorderHold.HoldMs"/> picks the cover up, and it then follows the
/// finger in any direction; a touch that moves before that is a swipe: its vertical part scrolls the shelf and its sideways part does nothing. It is the platform's own touch, not a PanGestureRecognizer: that one reports totals relative to the cover,
/// which moves under the finger, and loses the touch to the scroll view. Once a drag runs the grid does not scroll under the finger (it still scrolls by the edge scroll of a drag). A tap still reaches the tap recognizer.
/// </summary>
internal static class ReorderTouchPan
{
#if DEBUG
	/// <summary>Slice 625 (Debug only): the callbacks of each tile, so the hook <c>reorder-drag</c> can run a drag where no tool can touch (the iOS simulator).</summary>
	internal static System.Runtime.CompilerServices.ConditionalWeakTable<View, ReorderPanCallbacks> DebugCallbacks { get; } = new();
#endif

	public static void Attach(View view, View surface, View scroll, ReorderPanCallbacks callbacks)
	{
#if DEBUG
		DebugCallbacks.AddOrUpdate(view, callbacks);
#endif
		IDisposable? attached = null; // the pan on the current native view; HandlerChanged fires on every connect and disconnect, so one is removed before the next is added
		view.HandlerChanged += (_, _) =>
		{
			attached?.Dispose();
			attached = Connect(view, surface, scroll, callbacks);
		};
	}

	// Debug builds only (Slice 665): the device checks read these lines (RTST-TEST tag) to see whether a touch became a swipe or a drag.
	[System.Diagnostics.Conditional("DEBUG")]
	private static void DebugLog(string line)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Reorder] {line}");
#endif
	}

	private static IDisposable? Connect(View view, View surface, View scroll, ReorderPanCallbacks callbacks)
	{
#if ANDROID
		if (view.Handler?.PlatformView is Android.Views.View native)
		{
			native.Clickable = true; // the view takes the touch-down itself, so the moves come to it whatever the other listeners answer
			return new AndroidPan(native, surface, scroll, callbacks);
		}
#else
		if (view.Handler?.PlatformView is UIKit.UIView native)
		{
			return new IosPan(native, surface, scroll, callbacks);
		}
#endif
		return null;
	}

#if ANDROID
	private sealed class AndroidPan : IDisposable
	{
		private const int NoPointer = -1;
		private readonly Android.Views.View _native;
		private readonly ReorderPanCallbacks _callbacks;
		private readonly float _density;
		private float _startX;
		private float _startY;
		private bool _dragging;
		private readonly double _thresholdDp;
		private int _pointerId = NoPointer;
		private readonly View _surface;
		private readonly View _scroll;
		private float _rawX; // the tracked finger on the screen, in px, as of the last event
		private float _rawY;
		private float _localX; // where the touch landed inside the cover, in dp
		private float _localY;
		private bool _swiped; // the touch moved before the hold time: no drag this touch
		private int _holdGeneration;
		private long _holdStartedAt;

		public AndroidPan(Android.Views.View native, View surface, View scroll, ReorderPanCallbacks callbacks)
		{
			_native = native;
			_surface = surface;
			_scroll = scroll;
			_callbacks = callbacks;
			_density = native.Context?.Resources?.DisplayMetrics?.Density ?? 1;
			_thresholdDp = ReorderPan.ThresholdFor(TouchSlopDp(native.Context, _density));
			callbacks.Finger = Finger;
			native.Touch += OnTouch;
		}

		// Slice 628: the finger's screen position against where the surface and the scroll's visible part are on the screen right now. The surface's screen position already carries the scroll,
		// so a book scrolled to the top of the visible part is hit where it is shown, whatever offset the scroll view reports.
		private ReorderFinger? Finger()
		{
			if (_surface.Handler?.PlatformView is not Android.Views.View surface || _scroll.Handler?.PlatformView is not Android.Views.View scroll)
			{
				return null;
			}

			int[] onSurface = new int[2];
			int[] onScroll = new int[2];
			surface.GetLocationOnScreen(onSurface);
			scroll.GetLocationOnScreen(onScroll);
			return new ReorderFinger((_rawX - onSurface[0]) / _density, (_rawY - onSurface[1]) / _density, (_rawY - onScroll[1]) / _density);
		}

		// Review check #1/medium #2 (Slice 665: after the hold, a finger that stayed within the slop; one that moved first is a swipe): the touch slop is what separates a tap from a drag. MAUI's tap recognizer on Android is a GestureDetector (TapAndPanGestureDetector), which stops reporting a single tap once the finger leaves the slop, so a touch that stays under it is still a tap; a drag's own Up is swallowed (Handled), so no synthetic Cancel is needed.
		private static double TouchSlopDp(Android.Content.Context? context, float density) =>
			context is null ? 0 : Android.Views.ViewConfiguration.Get(context)?.ScaledTouchSlop / (double)density ?? 0;

		public void Dispose()
		{
			_native.Touch -= OnTouch;
			End(cancelled: true); // the view went away mid-drag: the view puts the old order back
		}

		// Handled only while a drag runs: a touch that has not moved yet must still reach MAUI's other recognizers and the scroll (a plain touch lifts nothing, Slice 628), as LongPressBehavior.Android does.
		private void OnTouch(object? sender, Android.Views.View.TouchEventArgs e)
		{
			bool wasDragging = _dragging;
			if (e.Event is { } ev)
			{
				Handle(ev);
			}

			e.Handled = wasDragging || _dragging;
		}

		private void Handle(Android.Views.MotionEvent ev)
		{
			switch (ev.ActionMasked)
			{
				case Android.Views.MotionEventActions.Down:
					End(cancelled: true); // a drag that never got its Up or Cancel (a rebuild, a detached view) ends here, so the order is put back
					_pointerId = ev.GetPointerId(0);
					(_startX, _startY) = Raw(ev, 0);
					(_rawX, _rawY) = (_startX, _startY);
					(_localX, _localY) = (ev.GetX(0) / _density, ev.GetY(0) / _density);
					StartHold();
					break;
				case Android.Views.MotionEventActions.Move:
					Move(ev);
					break;
				case Android.Views.MotionEventActions.PointerUp when ev.GetPointerId(ev.ActionIndex) == _pointerId:
				case Android.Views.MotionEventActions.Up:
					End(cancelled: false);
					break;
				case Android.Views.MotionEventActions.Cancel:
					End(cancelled: true);
					break;
			}
		}

		// Slice 665: the scroll view (every ancestor, as ViewGroup passes the request up) must not take the touch from the cover once the drag runs; before that it may, so a swipe scrolls the shelf.
		private void HoldScroll() => _native.Parent?.RequestDisallowInterceptTouchEvent(true);

		// Slice 665: a touch is a drag only after it stays within the slop for ReorderHold.HoldMs. The timer asks the same pure decision the moves do; a newer touch or an end bumps _holdGeneration, so a stale timer does nothing.
		private void StartHold()
		{
			int generation = ++_holdGeneration;
			_swiped = false;
			_holdStartedAt = Environment.TickCount64;
			_surface.Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(ReorderHold.HoldMs), () => HoldElapsed(generation));
		}

		private void HoldElapsed(int generation)
		{
			if (generation != _holdGeneration || _dragging || _pointerId == NoPointer)
			{
				return;
			}

			double moved = Math.Sqrt(Math.Pow((_rawX - _startX) / _density, 2) + Math.Pow((_rawY - _startY) / _density, 2));
			// The timer can fire a few ms before the wall clock shows HoldMs; it fired for the full hold, so only the movement is judged here.
			if (ReorderHold.Decide(ReorderHold.HoldMs, moved, _thresholdDp) != ReorderHoldVerdict.Drag)
			{
				return;
			}

			_dragging = _callbacks.Began(_localX, _localY); // a refused begin (another drag runs) leaves the touch unhandled
			(_startX, _startY) = (_rawX, _rawY); // the moves are measured from where the drag began
			DebugLog($"touch hold {ReorderHold.HoldMs} ms reached: drag {(_dragging ? "starts" : "refused")}");
			if (_dragging)
			{
				HoldScroll();
			}
		}

		// The position of the tracked finger on the screen. API 29+ has GetRawX(index); below it RawX/RawY read pointer 0 only, so the other fingers are offset from it.
		private static (float X, float Y) Raw(Android.Views.MotionEvent ev, int index) =>
			OperatingSystem.IsAndroidVersionAtLeast(29)
				? (ev.GetRawX(index), ev.GetRawY(index))
				: (ev.GetX(index) + ev.RawX - ev.GetX(0), ev.GetY(index) + ev.RawY - ev.GetY(0));

		private void Move(Android.Views.MotionEvent ev)
		{
			int index = ev.FindPointerIndex(_pointerId);
			if (index < 0)
			{
				return;
			}

			(float rawX, float rawY) = Raw(ev, index);
			(_rawX, _rawY) = (rawX, rawY);
			double dx = (rawX - _startX) / _density;
			double dy = (rawY - _startY) / _density;
			if (!_dragging)
			{
				(_localX, _localY) = (ev.GetX(index) / _density, ev.GetY(index) / _density);
				EndHoldIfSwipe(dx, dy);
				return;
			}

			_callbacks.Moved(dx, dy);
		}

		// A move past the slop before the hold time is a swipe (Slice 665): the pending hold is dropped, the scroll view takes a vertical move and a sideways one does nothing.
		private void EndHoldIfSwipe(double dxDp, double dyDp)
		{
			double moved = Math.Sqrt(dxDp * dxDp + dyDp * dyDp);
			if (!_swiped && ReorderHold.Decide(Environment.TickCount64 - _holdStartedAt, moved, _thresholdDp) == ReorderHoldVerdict.Swipe)
			{
				_swiped = true;
				_holdGeneration++;
				DebugLog("touch moved before the hold: swipe, no drag");
			}
		}

		private void End(bool cancelled)
		{
			_pointerId = NoPointer;
			_holdGeneration++;
			if (_dragging)
			{
				_dragging = false;
				_callbacks.Ended(cancelled);
			}
		}
	}
#else
	// Slice 665: a long-press recognizer on the cover (MinimumPressDuration = ReorderHold.HoldSeconds). It begins only when the finger stays within AllowableMovement for that time and fails when it moves first, so the scroll view's own pan is not made to wait: a quick swipe scrolls the shelf, and once the press begins the drag follows the finger in any direction.
	private sealed class IosPan : IDisposable
	{
		private readonly UIKit.UILongPressGestureRecognizer _pan;
		private readonly UIKit.UIView _native;
		private readonly ReorderPanCallbacks _callbacks;
		private CoreGraphics.CGPoint _start;
		private bool _began;
		private UIKit.UIScrollView? _disabledScroll; // the scroll view this pan switched off at Began: the same one is switched back, never looked up again through Superview (null after a detach)

		private readonly View _surface;
		private readonly View _scroll;

		public IosPan(UIKit.UIView native, View surface, View scroll, ReorderPanCallbacks callbacks)
		{
			_native = native;
			_surface = surface;
			_scroll = scroll;
			_callbacks = callbacks;
			callbacks.Finger = Finger;
			_pan = new UIKit.UILongPressGestureRecognizer(OnPan)
			{
				NumberOfTouchesRequired = 1,
				MinimumPressDuration = ReorderHold.HoldSeconds,
				AllowableMovement = (nfloat)ReorderPan.ThresholdDp,
			};
			native.AddGestureRecognizer(_pan);
		}

		// Slice 628: the pan's touch in the surface's own coordinates (which already carry the scroll) and in the scroll's visible part (its location in the content less the content offset).
		private ReorderFinger? Finger()
		{
			if (_surface.Handler?.PlatformView is not UIKit.UIView surface || _scroll.Handler?.PlatformView is not UIKit.UIScrollView scroll)
			{
				return null;
			}

			CoreGraphics.CGPoint onSurface = _pan.LocationInView(surface);
			CoreGraphics.CGPoint onScroll = _pan.LocationInView(scroll);
			return new ReorderFinger(onSurface.X, onSurface.Y, onScroll.Y - scroll.ContentOffset.Y);
		}

		public void Dispose()
		{
			_native.RemoveGestureRecognizer(_pan);
			_pan.Dispose();
			End(cancelled: true);
		}

		private void OnPan(UIKit.UILongPressGestureRecognizer pan)
		{
			CoreGraphics.CGPoint inWindow = pan.LocationInView(null); // the window: it does not move with the cover
			switch (pan.State)
			{
				case UIKit.UIGestureRecognizerState.Began:
					_start = inWindow;
					CoreGraphics.CGPoint inCover = pan.LocationInView(_native);
					if (_callbacks.Began(inCover.X, inCover.Y))
					{
						DebugLog($"touch hold {ReorderHold.HoldMs} ms reached: drag starts");
						_began = true;
						_disabledScroll = FindScroll(_native);
						if (_disabledScroll is not null)
						{
							_disabledScroll.ScrollEnabled = false; // the scroll view's own pan must let go for the drag
						}
					}

					break;
				case UIKit.UIGestureRecognizerState.Changed when _began: // a refused begin (another cover is already dragged) moves nothing
					_callbacks.Moved(inWindow.X - _start.X, inWindow.Y - _start.Y);
					break;
				case UIKit.UIGestureRecognizerState.Ended:
				case UIKit.UIGestureRecognizerState.Cancelled:
					End(pan.State == UIKit.UIGestureRecognizerState.Cancelled);
					break;
			}
		}

		// Failed (a tap that never moved) is not an end: no drag began, so nothing is told and nothing is switched back.
		private void End(bool cancelled)
		{
			if (!_began)
			{
				return;
			}

			_began = false;
			if (_disabledScroll is not null)
			{
				_disabledScroll.ScrollEnabled = true;
				_disabledScroll = null;
			}

			_callbacks.Ended(cancelled);
		}

		private static UIKit.UIScrollView? FindScroll(UIKit.UIView from)
		{
			for (UIKit.UIView? v = from.Superview; v is not null; v = v.Superview)
			{
				if (v is UIKit.UIScrollView scroll)
				{
					return scroll;
				}
			}

			return null;
		}
	}
#endif
}
#endif
