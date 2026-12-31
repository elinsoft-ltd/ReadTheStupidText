using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;

namespace DinoReader;

/// <summary>
/// The shelf's reorder mode (Slice 264, mock Batch 47 frames 173 to 176): a state of the gallery, drawn as a layer over it with its own ink bar (Cancel left, "Reorder", Done), a hint, and the books in a grid
/// that wiggle. Nothing is selected first (Slice 628): a drag of any book (a touch held still for half a second, then moved, on Android and iOS, Slice 665; a plain mouse drag on Windows) shows the spot it would land in, lit, while the
/// others slide to make room. It works on an in-memory order and owns nothing stored: Done hands the order to the page, which is the only thing that saves; Cancel and closing save nothing.
/// Positions are computed by <see cref="ShelfOrderGrid"/> and the move by <see cref="ShelfOrder.MoveToSlot"/>; the layout never mirrors.
/// </summary>
internal sealed class ShelfReorderView : Grid
{
	private const double HeaderHeight = 44;
	private const double HeaderPadding = 10; // above and below it in the ink bar
	private const double TitleSpacing = WindowShapeSeam.ReorderTitleSpacing; // the row gap in Core is computed against this spacing
	internal const double EdgeBand = 72; // the Debug hook reorder-drag refuses a drop inside it
	private const double EdgeStep = 36;
	private const double BottomRoom = 24;
	private const double MinWidthChange = 1;
	private const double PictureReloadWidthChange = 16; // a tile this much wider or narrower than the one its picture was decoded for gets the picture loaded again
	private double _lastLayoutWidth;
	private double _decodedTileWidth;
	private bool _edgeScrolling;
	private const uint DropSettleMs = 150;
	private const int HideSourceDelayMs = 100;

	private readonly AbsoluteLayout _surface = new() { FlowDirection = FlowDirection.LeftToRight, VerticalOptions = LayoutOptions.Start }; // Start: with few books the surface (HeightRequest = the grid's height) is shorter than the viewport and the ScrollView centred it (Slice 321)
	private readonly ScrollView _scroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Never };
	private readonly Label _cancelLabel = new() { AutomationId = "ReorderCancel" };
	private readonly Label _titleLabel = new();
	private readonly Label _doneLabel = new();
	private readonly Label _hint = new();
	private readonly Grid _hintHost = new() { SafeAreaEdges = SafeAreaEdges.None }; // the layer keeps the insets; full width (SetReach) the hint keeps the sides itself
	private double _reach; // Slice 714: how far down the bar and the hint reach at least (0: their own height, and the layer keeps every inset)
	private readonly List<ReorderEntry> _entries = [];
	private Border _lit = null!;
	private ShelfOrderGrid _grid;
	private WindowShapeSeam.ShelfGeometry _geometry; // copied from the shelf list (Slice 319): its margins and columns
	private double _titleHeight;
	private int _titleLines; // as many as the shelf's own tiles (ShelfTitleRules.TileSizesOf)
	private ReorderEntry? _dragged;
	private readonly ShelfCoverGuard _cover = new(); // Slice 788: which cover the system drag hid, and every way its end can be lost (Core)
	private IDispatcherTimer? _coverWatch;
	private readonly ShelfDragSession _drag = new(); // the drag's end decisions (undo on cancel, keep a landed drop, either event order) live here in Core
	private bool _closing;
	private int _kbIndex = -1; // the spot the keyboard focus is on; -1 until a key is pressed
	private readonly ReorderUsageSession _usage = new();
	private readonly ReorderFrameProbe _frames;
	private bool _keyboardHolding; // Space lifted the focused cover and the arrows carry it
	private IReadOnlyList<StoryTile>? _pending; // Slice 382: the covers wait here until the scroll has a width, so each picture loads at its real size
	private sealed record TileBuild(IReadOnlyList<StoryTile> Tiles) { public int Next { get; set; } } // Slice 624: the covers still to be built, one per dispatch, so the open never freezes the main thread for the whole shelf
	private TileBuild? _build;
	private int _bookCount; // all the books of this open, built or not: the grid's height and the slot maths never depend on how many covers exist yet
	private bool IsBuilding => _pending is not null || _build is not null;
	private const int PanTickMs = 50;
	private bool _pointerDrag; // the drag is a touch pan (Android, iOS): the lifted cover itself follows the finger; the system drag (Windows) draws its own picture
	private double _panCoverX;
	private double _panCoverY;
	private double _panTouchX;
	private double _panTouchY;
	private double _panScrollY;
	private double _panDx;
	private double _panDy;
	private Func<ReorderFinger?>? _panFinger; // Slice 628: the platform's live finger position on the surface (null where the platform gives none)
	private IDispatcherTimer? _panTimer;
	private IDispatcherTimer? _spaceHold; // Slice 665: Space is down on a resting cover and the hold time has not passed yet

	public ShelfReorderView()
	{
		_frames = new ReorderFrameProbe(OnFramesMeasured, OnOpenMeasured);
		IsVisible = false;
		BackgroundColor = DinoTokens.Get(DinoTokens.Sand);
		AutomationId = "ReorderView";
		RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star)];
		FlowDirection = FlowDirection.LeftToRight;
		this.Add(Header(), 0, 0);
		_hint.FontSize = 13.5;
		_hint.TextColor = DinoTokens.Get(DinoTokens.Body);
		_hint.AutomationId = "ReorderHint";
		_hintHost.Children.Add(_hint);
		this.Add(_hintHost, 0, 1);
		var drop = new DropGestureRecognizer { AllowDrop = true };
		drop.DragOver += OnDragOver;
		drop.Drop += (_, _) =>
		{
#if DINO_TEST_BOOKS
			if (Testing.ReorderLostEndHook.DropsEnd(Testing.ReorderLostEndPlan.DropEvent)) { return; }
#endif
			ApplyDragOutcome(_drag.Drop(Environment.TickCount64));
		};
		_surface.GestureRecognizers.Add(drop);
		_scroll.Content = _surface;
		_scroll.SizeChanged += OnScrollSizeChanged;
		_scroll.Scrolled += (_, _) => ApplyWiggleWindow(); // Slice 624: a book scrolling into the window starts wiggling, one scrolling out stops
		TraceSize("scroll", _scroll);
		TraceSize("surface", _surface);
		this.Add(_scroll, 0, 2);
	}

	/// <summary>Raised by Done with the new order of the book ids; the page saves it and closes the mode.</summary>
	public event Func<IReadOnlyList<string>, Task>? DoneRequested;

	/// <summary>Raised by Cancel: the page closes the mode and saves nothing.</summary>
	public event Action? CancelRequested;

	/// <summary>The book ids in the order shown now.</summary>
	public IReadOnlyList<string> Order => (_pending ?? _build?.Tiles) is { } unbuilt
		? [.. unbuilt.Select(t => t.Story.Id)] // the covers are not (all) built yet: nothing was moved, the order is the one the mode opened with, never a short list
		: [.. _entries.OrderBy(e => e.Slot).Select(e => e.Id)];

	/// <summary>
	/// Slice 714 (the outer Duo): with a <paramref name="reach"/> above 0 the grid runs the window's full width and starts at least that far down, below the clock and the camera ring, while Cancel, Done and the hint keep clear
	/// of the system's right column. 0: the whole layer keeps clear of every inset, as on every other device.
	/// </summary>
	public void SetReach(double reach)
	{
		if (_reach == reach)
		{
			return;
		}

		_reach = reach;
		bool full = reach > 0;
		SafeAreaEdges = full ? new SafeAreaEdges(SafeAreaRegions.None, SafeAreaRegions.Container, SafeAreaRegions.None, SafeAreaRegions.Container) : SafeAreaEdges.Container; // the bar is a Layout, so its own default (Container) then keeps Cancel and Done clear
		_hintHost.SafeAreaEdges = full ? new SafeAreaEdges(SafeAreaRegions.Container, SafeAreaRegions.None, SafeAreaRegions.Container, SafeAreaRegions.None) : SafeAreaEdges.None;
		_hintHost.MinimumHeightRequest = full ? Math.Max(0, reach - HeaderHeight - (2 * HeaderPadding)) : -1;
		if (full)
		{
			_scroll.SafeAreaEdges = SafeAreaEdges.None; // a ScrollView's own default would take the side inset off its content again
		}
		else
		{
			_scroll.ClearValue(ScrollView.SafeAreaEdgesProperty);
		}
	}

	private Grid Header()
	{
		var bar = new Grid { BackgroundColor = DinoTokens.Get(DinoTokens.Ink), Padding = new Thickness(8, HeaderPadding), ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)] };
		_cancelLabel.FontSize = 15;
		_cancelLabel.FontAttributes = FontAttributes.Bold;
		_cancelLabel.TextColor = Colors.White;
		_cancelLabel.VerticalOptions = LayoutOptions.Center;
		_cancelLabel.Padding = new Thickness(10, 0);
		_cancelLabel.MinimumHeightRequest = HeaderHeight;
		_cancelLabel.VerticalTextAlignment = TextAlignment.Center;
		Taps.AddTap(_cancelLabel, () => { CancelRequested?.Invoke(); return Task.CompletedTask; }, UiControls.Cancel);
		_titleLabel.FontSize = 19;
		_titleLabel.FontAttributes = FontAttributes.Bold;
		_titleLabel.TextColor = Colors.White;
		_titleLabel.HorizontalTextAlignment = TextAlignment.Center;
		_titleLabel.VerticalOptions = LayoutOptions.Center;
		_titleLabel.LineBreakMode = LineBreakMode.TailTruncation;
		_titleLabel.MaxLines = 1;
		SemanticProperties.SetHeadingLevel(_titleLabel, SemanticHeadingLevel.Level1);
		_doneLabel.FontSize = 15;
		_doneLabel.FontAttributes = FontAttributes.Bold;
		_doneLabel.TextColor = DinoTokens.Get(DinoTokens.Ink);
		_doneLabel.VerticalOptions = LayoutOptions.Center;
		var done = new Border
		{
			HeightRequest = HeaderHeight, BackgroundColor = Colors.White, StrokeThickness = 0, Padding = new Thickness(20, 0), AutomationId = "ReorderDone",
			StrokeShape = new RoundRectangle { CornerRadius = HeaderHeight / 2 }, Content = _doneLabel,
		};
		Taps.AddTap(done, () => DoneRequested is { } requested ? requested(Order) : Task.CompletedTask, UiControls.Done);
		bar.Add(_cancelLabel, 0, 0);
		bar.Add(_titleLabel, 1, 0);
		bar.Add(done, 2, 0);
		return bar;
	}

	/// <summary>Shows the mode over the gallery with <paramref name="tiles"/> in their shelf order. Slice 628: however the mode is entered, no book starts lifted; every tile is the same size and wiggles, and a plain drag moves any of them.</summary>
	public void Open(IReadOnlyList<StoryTile> tiles, WindowShapeSeam.ReorderLayerShape shape, double titleHeight, int titleLines)
	{
		ReorderTrace.Step($"view open begin books={tiles.Count}");
		_frames.Start(); // before the tiles are built: a freeze while building them is the first frame gap
		ClearEntries();
		_lastLayoutWidth = 0; // a second open at the same width, or a first show at width 0, must still lay the tiles out
		_geometry = shape.Grid; // the mock's grid for this platform (Slice 321)
		ApplyHint(shape.Hint);
		_titleHeight = ScaledTitleHeight(titleHeight);
		_titleLines = titleLines;
		_bookCount = tiles.Count;
		_closing = false;
		_kbIndex = -1;
		_keyboardHolding = false;
		_cancelLabel.Text = AppResources.Common_Cancel;
		_titleLabel.Text = AppResources.Gallery_Reorder;
		_doneLabel.Text = AppResources.Common_Done;
		_hint.Text = AppResources.Gallery_ReorderHint;
		SemanticProperties.SetDescription(_cancelLabel, _cancelLabel.Text);
		_grid = FitGrid(Math.Max(_scroll.Width, 1), titleHeight);
		_lit = ShelfReorderTiles.LitSpot(_grid.TileWidth, _grid.TileHeight - TitleSpacing - titleHeight);
		_lit.IsVisible = false;
		_surface.Children.Add(_lit);
		TraceSize("lit", _lit);
		DebugLog($"perf switches {ReorderPerfSwitches.Current.Describe()}"); // Slice 624 item 1: which costs the reorder-perf hook left on for this open
		BuildOrWait(tiles);
		IsVisible = true;
		Dispatcher.Dispatch(Relayout);
		ReorderTrace.Step("view open end");
		BeginUsage(tiles);
	}

	// Slice 382, the blurred covers on the first open: the scroll is hidden until the first Open, so its width is 0 and the tiles were built 1 dp wide; the cover pictures decode to the size of
	// the view they are first set on (the platform image loader downsamples to it) and were never decoded again when the grid was laid out at the real width. Build the tiles only once the scroll has a width.
	private void BuildOrWait(IReadOnlyList<StoryTile> tiles)
	{
		if (_scroll.Width > 0)
		{
			StartBuild(tiles);
			return;
		}

		_pending = tiles;
		DebugLog("covers wait for the scroll width");
	}

	// Slice 624: the tiles are built once, at the real width, one per dispatch from the first book on (the top rows, which are on screen, come first), so a frame can be drawn between two covers; each cover's picture is set once, at its tile size.
	private void StartBuild(IReadOnlyList<StoryTile> tiles)
	{
		_decodedTileWidth = _grid.TileWidth;
		_build = new TileBuild(tiles);
		BuildNextTile(_build);
	}

	private void BuildNextTile(TileBuild build)
	{
		if (_build != build)
		{
			return; // the mode closed or opened again while this step waited
		}

		int i = build.Next++;
		AddEntry(build.Tiles[i], i);
		if (build.Next < build.Tiles.Count)
		{
			Dispatcher.Dispatch(() => BuildNextTile(build));
			return;
		}

		_build = null;
		ApplyWiggleWindow();
		ReorderLog.Summary($"tiles built tiles={_entries.Count} width={_scroll.Width:0}");
		DebugLog($"covers built at width {_scroll.Width:0}");
	}

	private void AddEntry(StoryTile tile, int index)
	{
		Grid view = ShelfReorderTiles.Build(tile, _grid, _titleHeight, _titleLines, TitleSpacing, Sirous.Reading.Mobile.Shared.Waiting.ReduceMotion.IsOn);
		var entry = new ReorderEntry(tile, view, index); // Slice 628: never lifted at the start
		_entries.Add(entry);
		AttachGestures(entry);
		_surface.Children.Add(view);
		TraceSize($"tile{index}", view);
		ShelfReorderTiles.ApplyLift(entry);
		LayOutEntry(entry);
		ApplyWiggleWindow(); // Slice 624: only the books on screen (and a row each side) wiggle; the rest start when they scroll in
	}

	// Sizes one tile and puts it at its spot (its layout bounds at the home spot, its translation to the slot).
	private void LayOutEntry(ReorderEntry entry)
	{
		entry.View.WidthRequest = _grid.TileWidth;
		entry.View.HeightRequest = _grid.TileHeight;
		(double x, double y) = _grid.Origin(entry.HomeIndex);
		AbsoluteLayout.SetLayoutBounds(entry.View, new Rect(x, y, _grid.TileWidth, _grid.TileHeight));
		Place(entry, animate: false);
	}

	// Slice 624: starts the wiggle of a book that entered the window and stops that of one that left it; a book being dragged keeps its own. Cheap enough for every scroll event (one pass over the entries, work only on a change).
	private void ApplyWiggleWindow()
	{
		if (_entries.Count == 0 || _grid.Columns < 1)
		{
			return;
		}

		(int first, int end) = ReorderWiggleWindow.Slots(_grid, _bookCount, _scroll.ScrollY, _scroll.Height);
		int started = 0;
		int stopped = 0;
		foreach (ReorderEntry entry in _entries)
		{
			bool inWindow = (entry.Slot >= first && entry.Slot < end) || entry == _dragged || entry.Lifted; // a held (lifted) book keeps wiggling wherever it is (Slice 382)
			int change = SetInWiggleWindow(entry, inWindow);
			started += change > 0 ? 1 : 0;
			stopped += change < 0 ? 1 : 0;
		}

		if (started + stopped > 0)
		{
			DebugLog($"wiggle window slots {first + 1}-{end} started={started} stopped={stopped}"); // the device check reads which path ran
		}
	}

	// Moves one book into or out of the wiggle window: +1 when a wiggle was started, -1 when stopped, 0 for no change. A book in the window whose start was skipped (its view was not visible when the stagger timer fired) is started again on the next call.
	private int SetInWiggleWindow(ReorderEntry entry, bool inWindow)
	{
		if (inWindow && entry.InWiggleWindow)
		{
			bool startPending = entry.WiggleDelay?.IsRunning ?? false;
			if (ShelfReorderTiles.IsWiggling(entry) || startPending || Sirous.Reading.Mobile.Shared.Waiting.ReduceMotion.IsOn)
			{
				return 0;
			}

			ShelfReorderTiles.StartWiggle(entry, entry.Slot, Dispatcher);
			return 0;
		}

		if (inWindow == entry.InWiggleWindow)
		{
			return 0;
		}

		entry.InWiggleWindow = inWindow;
		if (inWindow)
		{
			ShelfReorderTiles.StartWiggle(entry, entry.Slot, Dispatcher);
			return 1;
		}

		ShelfReorderTiles.StopWiggle(entry);
		return -1;
	}

	private void AttachGestures(ReorderEntry entry)
	{
		// Slice 628: no tap recognizer; a tap does nothing, there is no select step, a plain drag moves any book.
#if ANDROID || IOS
		ReorderPanCallbacks? callbacks = null;
		callbacks = new ReorderPanCallbacks((x, y) => PanBegin(entry, x, y, callbacks!), PanMove, cancelled => PanEnd(entry, cancelled));
		ReorderTouchPan.Attach(entry.View, _surface, _scroll, callbacks); // Slice 382, Slice 665: a touch drags only after it stays still for ReorderHold.HoldMs (a quick swipe scrolls the shelf); Slice 628: the finger is read on the surface itself
#else
		var drag = new DragGestureRecognizer { CanDrag = true };
		drag.DragStarting += (_, e) => StartDrag(entry, e);
		drag.DropCompleted += (_, _) =>
		{
#if DINO_TEST_BOOKS
			if (Testing.ReorderLostEndHook.DropsEnd(Testing.ReorderLostEndPlan.DropCompletedEvent)) { return; }
#endif
			ApplyDragOutcome(_drag.Completed(Order, Environment.TickCount64));
		};
		entry.View.GestureRecognizers.Add(drag);
#endif
#if WINDOWS
		entry.View.HandlerChanged += (_, _) => DinoCursor.Set(entry.View, DinoCursorShape.OpenHand); // an open hand over every cover (Windows)
#endif
	}

	/// <summary>
	/// Windows keyboard (mock Batch 47 frame 176): an arrow key moves the focus ring over the covers (the first press shows it on the first book); Space held for half a second (Slice 665) lifts the focused cover, the arrows then carry it,
	/// and a press of Space drops it. Esc and Enter are Cancel and Done and are handled by the page. False for a key that is not ours.
	/// </summary>
	public bool HandleKey(DinoKeyAction action)
	{
		if (IsBuilding && action is DinoKeyAction.ReorderToggle or DinoKeyAction.ReorderLeft or DinoKeyAction.ReorderRight or DinoKeyAction.ReorderUp or DinoKeyAction.ReorderDown)
		{
			return true; // Slice 624: the covers are still being built (a moment): a key has no book to act on yet
		}

		if (action == DinoKeyAction.ReorderToggle)
		{
			PressSpace();
			return true;
		}

		if (action == DinoKeyAction.ReorderHoldEnd)
		{
			StopSpaceHold(); // Space let go before half a second: nothing was picked up
			return true;
		}

		if (action is DinoKeyAction.ReorderLeft or DinoKeyAction.ReorderRight or DinoKeyAction.ReorderUp or DinoKeyAction.ReorderDown)
		{
			StopSpaceHold(); // an arrow while Space is still being held: the hold is over, or the timer would lift the book the arrow moved to
			MoveByKey(action);
			return true;
		}

		return false;
	}

	private ReorderEntry? AtSlot(int slot) => _entries.FirstOrDefault(e => e.Slot == slot);

	/// <summary>Re-fits the open mode to a new window shape (a rotation or a resize); nothing when it is closed.</summary>
	public void Reshape(WindowShapeSeam.ReorderLayerShape shape)
	{
		WindowShapeSeam.ShelfGeometry geometry = shape.Grid;
		if (!IsVisible || geometry.Columns < 1)
		{
			return;
		}

		ApplyHint(shape.Hint);
		bool sameWholeDp = WholeDp(geometry) == WholeDp(_geometry);
		_geometry = geometry; // always stored, so a later width-triggered Relayout never fits with stale exact margins
		if (sameWholeDp)
		{
			return;
		}

		Relayout();
		_lastLayoutWidth = -1; // a rotation lands here before the scroll has its new width: the next width change, however small, must lay out again
	}

	// Slice 746 a: the shelf measures its title lines at the unscaled size (a fixed line height, see DesktopTips.LineHeight), so on Windows at a larger text size the reorder tile reserves the scaled height; 1 elsewhere.
	private static double ScaledTitleHeight(double measured) => Math.Ceiling(measured * DesktopTips.TextScale);

	/// <summary>Takes the shelf's newly measured title height and line count into the open mode (a fold or unfold, a font size change); nothing when it is closed, the next Open brings them.</summary>
	public void ResizeTitles(double titleHeight, int titleLines)
	{
		if (!IsVisible)
		{
			return;
		}

		_titleHeight = ScaledTitleHeight(titleHeight);
		_titleLines = titleLines;
		foreach (ReorderEntry entry in _entries)
		{
			ShelfReorderTiles.ResizeTitle(entry, _titleHeight, titleLines);
		}

		DebugLog($"titles resized lines={titleLines} height={titleHeight:0}");
		Relayout();
	}

	// The grid floors its tile to whole dp, so a value that moves by a fraction (the Windows side margin above 1600 dp) is not a new layout: only the decision to lay out again compares
	// the WHOLE geometry (every value, columns included) in whole dp; the layout itself uses the exact values. Floor, as the shelf's own tile width does.
	private static WindowShapeSeam.ShelfGeometry WholeDp(WindowShapeSeam.ShelfGeometry g) =>
		new(Math.Floor(g.Left), Math.Floor(g.Top), Math.Floor(g.Right), g.Columns, Math.Floor(g.GapX), Math.Floor(g.GapY), Math.Floor(g.FoldGap));

	// The mock's grid starts right under the hint (top 0 on phone and Windows); a tablet's geometry already carries the shelf's old top inset (Slice 321).
	private ShelfOrderGrid FitGrid(double width, double titleHeight) =>
		ShelfOrderGrid.Fit(width, _geometry.Columns, _geometry.Left, _geometry.Right, _geometry.Top, _geometry.GapX, _geometry.GapY, titleHeight, TitleSpacing, _geometry.FoldGap);

	private void ApplyHint(WindowShapeSeam.ReorderHint hint)
	{
		_hint.FontSize = hint.FontSize;
		_hint.Padding = new Thickness(hint.Left, hint.Top, hint.Right, hint.Bottom);
	}

	// Slice 665: Space down on a carried cover drops it at once; on a resting one it must stay down for ReorderHold.HoldMs before the cover is lifted (a shorter press does nothing).
	private void PressSpace()
	{
		if (_keyboardHolding)
		{
			ToggleKeyboardLift();
			return;
		}

		StopSpaceHold();
		IDispatcherTimer timer = Dispatcher.CreateTimer();
		timer.Interval = TimeSpan.FromMilliseconds(ReorderHold.HoldMs);
		timer.IsRepeating = false;
		timer.Tick += (_, _) =>
		{
			ClearSpaceHold(); // a completed hold is not "stopped": only a real cancel logs that
			DebugLog($"keyboard hold {ReorderHold.HoldMs} ms reached: lift");
			ToggleKeyboardLift();
		};
		_spaceHold = timer;
		timer.Start();
	}

	private void StopSpaceHold()
	{
		if (ClearSpaceHold())
		{
			DebugLog("keyboard hold stopped");
		}
	}

	// True when a hold was pending; ends it without a log line.
	private bool ClearSpaceHold()
	{
		if (_spaceHold is null)
		{
			return false;
		}

		_spaceHold.Stop();
		_spaceHold = null;
		return true;
	}

	private void ToggleKeyboardLift()
	{
		if (_kbIndex < 0)
		{
			_kbIndex = 0; // no book starts lifted (Slice 628), so Space starts on the first book
		}

		if (AtSlot(_kbIndex) is not { } entry)
		{
			return;
		}

		_keyboardHolding = !_keyboardHolding;
		if (_keyboardHolding)
		{
			foreach (ReorderEntry other in _entries)
			{
				SetLifted(other, other == entry);
			}
		}
		else
		{
			SetLifted(entry, false); // covers lifted by other means are left as they are
			NoteMoved();
		}

		ShowKeyboardFocus();
		DebugLog($"key {(_keyboardHolding ? "lift" : "drop")} {_kbIndex + 1}");
	}

	private void MoveByKey(DinoKeyAction arrow)
	{
		int from = _kbIndex;
		_kbIndex = from >= 0 ? from : 0; // the first key shows the ring on the first book, as Space would start from
		int target = ShelfOrderKeys.Target(_kbIndex, _entries.Count, _geometry.Columns, arrow);
		if (from >= 0 && target != _kbIndex && _keyboardHolding && AtSlot(_kbIndex) is { } held)
		{
			ApplyOrder(ShelfOrder.MoveToSlot(Order, held.Id, target));
			NoteMoved(); // a lifted arrow move changes the order now, so Cancel or a lock after it still counts it
			DebugLog($"key move {_kbIndex + 1} to {target + 1}");
		}

		if (from >= 0)
		{
			_kbIndex = target;
		}

		ShowKeyboardFocus();
	}

	// The focus ring is the lit spot, on the focused slot; a lifted cover needs none.
	private void ShowKeyboardFocus()
	{
		_lit.IsVisible = _kbIndex >= 0 && !_keyboardHolding;
		PlaceLit(Math.Max(_kbIndex, 0), animate: true);
	}

	/// <summary>Hides the mode and forgets its state; nothing is saved here. <paramref name="saved"/> says the page saved the order first (Done), for the usage count.</summary>
	public void Close(bool saved)
	{
		ReorderTrace.Step("view close begin");
		_closing = true;
		RestoreHiddenCover(); // Slice 788: a drag whose end never came must not leave its cover hidden
		EndUsage(saved);
		ClearEntries();
		_drag.Reset();
		IsVisible = false;
		ReorderTrace.Step("view close end");
	}

	private void ClearEntries()
	{
		foreach (ReorderEntry entry in _entries)
		{
			ShelfReorderTiles.StopWiggle(entry);
		}

		_entries.Clear();
		_pending = null;
		_build = null; // a build step still waiting finds it gone and stops
		StopPanTimer();
		StopSpaceHold();
		_pointerDrag = false;
		_panFinger = null;
		if (_lit is not null) // the first Open clears before it makes the lit spot (device run 2026-11-15: a null _lit threw and the reorder mode never opened)
		{
			_lit.IsVisible = false; // review #6: a drag torn down mid-flight leaves no lit spot behind
		}
		_surface.Children.Clear();
		_dragged = null; // one rule (review #4/#5): a drag in flight when its entries go away ends as cancelled, never a drop: nothing is applied, the order is the one the next Open brings, and a late Ended(cancelled) finds no drag; the ShelfDragSession is reset only in Close and Begin (Core CLAUDE.md), so a late Drop after a rebuild is still judged by it
	}

	// Only a change of the scroll's width re-lays out (a height-only change, or a scrollbar flicker under 1 dp, must not feed back into the surface size: Windows threw a layout cycle).
	private void OnScrollSizeChanged(object? sender, EventArgs e)
	{
		if (_pending is not null && !IsVisible)
		{
			_pending = null; // review #7: the layer was hidden before the scroll got a width; nothing waits for it
		}

		if (_pending is { } pending && _scroll.Width > 0)
		{
			_pending = null;
			_grid = FitGrid(_scroll.Width, _titleHeight);
			StartBuild(pending);
		}

		if (Math.Abs(_scroll.Width - _lastLayoutWidth) >= MinWidthChange)
		{
			Relayout();
		}
		else
		{
			ApplyWiggleWindow(); // a height-only change (the keyboard, a bar) shows more or fewer rows
		}
	}

	// Sizes and places every tile from the scroll view's width; a rotation or the first show lands here, and nothing is animated.
	// Slice 264 diagnosis: names the element and its size on every size change.
	[System.Diagnostics.Conditional("DEBUG"), System.Diagnostics.Conditional("DINO_TEST_BOOKS")] // compiled out of store builds: no handlers, no strings
	private static void TraceSize(string name, VisualElement element) =>
		element.SizeChanged += (_, _) => ReorderTrace.Step($"size {name} {element.Width:0.##}x{element.Height:0.##} req={element.WidthRequest:0.##}x{element.HeightRequest:0.##}");

	private void Relayout()
	{
		if (_closing || _entries.Count == 0 || _scroll.Width <= 0)
		{
			return;
		}


		_lastLayoutWidth = _scroll.Width;
		ReorderTrace.Step($"relayout scroll={_scroll.Width:0.##}x{_scroll.Height:0.##} surface={_surface.Width:0.##}x{_surface.Height:0.##}");
		_grid = FitGrid(_scroll.Width, _titleHeight);
		_surface.HeightRequest = _grid.ContentHeight(_bookCount) + BottomRoom;
		double coverHeight = _grid.TileHeight - TitleSpacing - _titleHeight;
		_lit.WidthRequest = _grid.TileWidth;
		_lit.HeightRequest = coverHeight;
		AbsoluteLayout.SetLayoutBounds(_lit, new Rect(_grid.Origin(0).X, _grid.Origin(0).Y, _grid.TileWidth, coverHeight));
		foreach (ReorderEntry entry in _entries)
		{
			LayOutEntry(entry);
		}

		if (_dragged is not null || _kbIndex >= 0)
		{
			PlaceLit(_dragged?.Slot ?? _kbIndex, animate: false); // the lit spot and the keyboard ring are the same element and follow the new columns
		}

		ReloadPicturesIfResized();
		ApplyWiggleWindow(); // the rows moved or the viewport changed
	}

	// Slice 382: a picture decodes to the size of the cover it is set on, so a rotation or a window resize that changes the tile width needs the pictures loaded again at the new size, after this layout pass.
	private void ReloadPicturesIfResized()
	{
		if (Math.Abs(_grid.TileWidth - _decodedTileWidth) < PictureReloadWidthChange)
		{
			return;
		}

		_decodedTileWidth = _grid.TileWidth;
		Dispatcher.Dispatch(() =>
		{
			foreach (ReorderEntry entry in _entries)
			{
				ShelfReorderTiles.ReloadCover(entry);
			}
		});
	}

	// A view sits in its layout bounds at its home spot and moves to its slot with its translation; a lifted book rides 10 dp up.
	private void Place(ReorderEntry entry, bool animate)
	{
		(double x, double y) = _grid.Origin(entry.Slot);
		(double homeX, double homeY) = _grid.Origin(entry.HomeIndex);
		double tx = x - homeX;
		double ty = y - homeY - (entry.Lifted ? ShelfReorderTiles.LiftRise : 0);
		entry.View.AbortAnimation("TranslateTo");
		if (animate)
		{
			_ = entry.View.TranslateToAsync(tx, ty, ShelfReorderTiles.SlideMs, Easing.CubicOut);
			return;
		}

		entry.View.TranslationX = tx;
		entry.View.TranslationY = ty;
	}

	private void PlaceLit(int slot, bool animate)
	{
		(double x, double y) = _grid.Origin(slot);
		(double homeX, double homeY) = _grid.Origin(0);
		_lit.AbortAnimation("TranslateTo");
		if (animate)
		{
			_ = _lit.TranslateToAsync(x - homeX, y - homeY, ShelfReorderTiles.SlideMs, Easing.CubicOut);
			return;
		}

		_lit.TranslationX = x - homeX;
		_lit.TranslationY = y - homeY;
	}

	private void SetLifted(ReorderEntry entry, bool lifted)
	{
		if (entry.Lifted == lifted)
		{
			return;
		}

		entry.Lifted = lifted;
		ShelfReorderTiles.Raise(entry.View, lifted);
		ShelfReorderTiles.ApplyLift(entry);
		Place(entry, animate: true); // a lifted book keeps wiggling (Slice 382)
	}

	private void StartDrag(ReorderEntry entry, DragStartingEventArgs e)
	{
		if (IsBuilding)
		{
			e.Cancel = true; // the covers are still being built: the order is not complete yet
			return;
		}

		e.Data.Text = entry.Id;
		RestoreHiddenCover(); // Slice 788: the lift of a new book means an earlier drag lost its end: show its cover again first
		_dragged = entry;
		CoverLift lift = _cover.Lift(entry.Id, Environment.TickCount64);
		_drag.Begin(Order);
		_kbIndex = -1; // the mouse takes over from the keyboard
		_keyboardHolding = false;
		SetLifted(entry, false);
		_lit.IsVisible = true;
		PlaceLit(entry.Slot, animate: false);
		Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(HideSourceDelayMs), () =>
		{
			if (_dragged == entry && _cover.ShouldHide(lift.Serial)) // Slice 788: never a drag that ended, nor a second lift of the same book
			{
				StartCoverWatch();
				entry.View.Opacity = 0; // the system's drag picture is the lifted book; its own spot is the lit one
			}
		});
		DebugLog($"drag start {entry.Id} from {entry.Slot + 1}");
#if DINO_TEST_BOOKS
		Testing.ReorderLostEndHook.NoteStart(entry.Slot + 1);
#endif
	}

	// Slice 382, Android and iOS: the touch drag. The lifted cover itself follows the finger (scale 1.10, shadow, still wiggling); the lit spot and the sliding follow the finger's slot as with the system drag.
	private bool PanBegin(ReorderEntry entry, double touchX, double touchY, ReorderPanCallbacks callbacks)
	{
		if (_dragged is not null || _closing || IsBuilding)
		{
			return false; // while the covers are still being built the order is not complete: no drag
		}

		_dragged = entry;
		_pointerDrag = true;
		_panFinger = callbacks.Finger;
		_drag.Begin(Order);
		_kbIndex = -1;
		_keyboardHolding = false;
		foreach (ReorderEntry other in _entries)
		{
			SetLifted(other, other == entry);
		}

		ApplyWiggleWindow(); // a book un-lifted off screen stops wiggling
		(_panCoverX, _panCoverY) = _grid.Origin(entry.Slot);
		(_panTouchX, _panTouchY) = (touchX, touchY);
		_panScrollY = _scroll.ScrollY;
		(_panDx, _panDy) = (0, 0);
		_lit.IsVisible = true;
		PlaceLit(entry.Slot, animate: false);
		StartPanTimer();
		DebugLog($"drag start {entry.Id} from {entry.Slot + 1} touch");
		DebugLog($"drag finger source={(_panFinger?.Invoke() is { } f ? $"native surface={f.SurfaceY:0} view={f.ViewportY:0}" : "offset")} scrollY={_scroll.ScrollY:0} cover={_panCoverY:0}"); // Slice 628: the device check compares the finger's surface row with the cover's
		DebugLog($"drag wiggle {entry.Id} running={ShelfReorderTiles.IsWiggling(entry)} reduceMotion={Sirous.Reading.Mobile.Shared.Waiting.ReduceMotion.IsOn} scale={entry.View.Scale:0.00}");
		PanUpdate(edgeScroll: false);
		return true;
	}

	private void PanMove(double dx, double dy)
	{
		(_panDx, _panDy) = (dx, dy);
		PanUpdate(edgeScroll: false); // only the timer scrolls at the edge, so the speed does not follow the touch event rate
	}

	private void PanUpdate(bool edgeScroll)
	{
		if (_dragged is not { } entry || !_pointerDrag)
		{
			return;
		}

		(double fx, double fy, double viewportY) = CurrentFinger();
		(double homeX, double homeY) = _grid.Origin(entry.HomeIndex);
		entry.View.AbortAnimation("TranslateTo");
		entry.View.TranslationX = fx - _panTouchX - homeX;
		entry.View.TranslationY = fy - _panTouchY - homeY;
		MoveTarget(_grid.SlotAt(fx, fy, _bookCount));
		if (edgeScroll)
		{
			ScrollNearEdge(viewportY);
		}
	}

	// Slice 628: where the finger is on the grid surface and in the scroll's visible part, read from the platform's own touch position against the surface and scroll views (the scroll offset is
	// then never needed); only a platform that gave no live position falls back to the offset maths of the first touch plus the scroll since.
	private (double X, double Y, double ViewportY) CurrentFinger()
	{
		if (_panFinger?.Invoke() is { } live)
		{
			return (live.SurfaceX, live.SurfaceY, live.ViewportY);
		}

		(double x, double y) = ReorderPan.FingerOnSurface(_panCoverX, _panCoverY, _panTouchX, _panTouchY, _panDx, _panDy, _scroll.ScrollY - _panScrollY);
		return (x, y, ReorderPan.ViewportY(y, _scroll.ScrollY));
	}

	// Ended by the finger lifting (a drop) or by the system taking the touch (a cancel: the old order comes back). Nothing when no touch drag is running (a tap, or a pan that never began).
	private void PanEnd(ReorderEntry entry, bool cancelled)
	{
		if (_dragged != entry || !_pointerDrag) // an end from a torn-down entry's pan (review #5) never touches another cover's drag
		{
			return;
		}

		StopPanTimer();
		if (!cancelled)
		{
			PanUpdate(edgeScroll: false); // the slot under the finger now, not the one from the last move or timer tick (the shelf may have scrolled since)
		}

		long now = Environment.TickCount64;
		ApplyDragOutcome(cancelled ? _drag.Completed(Order, now) : _drag.Drop(now));
		DebugLog($"drag end {(cancelled ? "cancelled" : "drop")}");
	}

	// A finger held still near an edge sends no moves, so a timer keeps the edge scroll going.
	private void StartPanTimer()
	{
		StopPanTimer();
		IDispatcherTimer timer = Dispatcher.CreateTimer();
		timer.Interval = TimeSpan.FromMilliseconds(PanTickMs);
		timer.Tick += (_, _) => PanUpdate(edgeScroll: true);
		_panTimer = timer;
		timer.Start();
	}

	private void StopPanTimer()
	{
		_panTimer?.Stop();
		_panTimer = null;
	}

	private void OnDragOver(object? sender, DragEventArgs e)
	{
		_cover.NoteActivity(Environment.TickCount64);
		if (_dragged is null)
		{
			return;
		}

		if (e.GetPosition(_surface) is { } point)
		{
			MoveTarget(_grid.SlotAt(point.X, point.Y, _bookCount));
		}

		if (e.GetPosition(_scroll) is { } inView)
		{
			ScrollNearEdge(inView.Y);
		}
	}

	// Dragging near the top or bottom edge scrolls the grid.
	private void ScrollNearEdge(double y)
	{
		if (y < EdgeBand)
		{
			StartEdgeScroll(Math.Max(0, _scroll.ScrollY - EdgeStep));
		}
		else if (y > _scroll.Height - EdgeBand)
		{
			StartEdgeScroll(_scroll.ScrollY + EdgeStep);
		}
	}

	// At most one edge scroll in flight: DragOver fires faster than a scroll finishes, and overlapping ones would pile up and speed the scroll with the event rate.
	private async void StartEdgeScroll(double y)
	{
		if (_edgeScrolling)
		{
			return;
		}

		_edgeScrolling = true;
		try
		{
			await _scroll.ScrollToAsync(0, y, false);
		}
		catch (Exception ex)
		{
			// no-fallback: the list simply does not scroll this tick; drag-reorder still works
			DebugLog($"edge scroll failed: {ex.GetType().Name}"); // an async void must never take the app down
		}
		finally
		{
			_edgeScrolling = false;
		}
	}

	private void MoveTarget(int slot)
	{
		if (_dragged is null || slot == _dragged.Slot)
		{
			return;
		}

		ApplyOrder(ShelfOrder.MoveToSlot(Order, _dragged.Id, slot));
		PlaceLit(_dragged.Slot, animate: true);
		DebugLog($"target {_dragged.Slot + 1}");
	}

	// Gives every book the slot of its id in the list; the others slide there, the dragged one jumps (it is not shown).
	private void ApplyOrder(IReadOnlyList<string> ids)
	{
		List<string> list = [.. ids];
		foreach (ReorderEntry entry in _entries)
		{
			int slot = list.IndexOf(entry.Id);
			if (slot < 0 || slot == entry.Slot)
			{
				continue;
			}

			entry.Slot = slot;
			if (entry == _dragged && _pointerDrag)
			{
				continue; // the finger carries it
			}

			Place(entry, animate: entry != _dragged);
		}

		ApplyWiggleWindow(); // a book that slid into or out of the visible rows
	}

	// Slice 298: the drop and drop-completed events only go to ShelfDragSession (Core, unit-tested, any event order); this applies what it decides.
	private void ApplyDragOutcome(ShelfDragOutcome outcome)
	{
		if (outcome.Order is { } order)
		{
			ApplyOrder(order);
		}

		if (outcome.EndVisual)
		{
			EndDrag();
			NoteMoved();
		}
	}

	private void EndDrag()
	{
		if (_dragged is not { } entry)
		{
			return;
		}

		_cover.End();
		StopCoverWatch();
		bool pointer = _pointerDrag;
		_pointerDrag = false;
		_panFinger = null;
		_dragged = null;
		_lit.IsVisible = false;
		entry.View.Opacity = 1;
		if (pointer)
		{
			SetLifted(entry, false); // scale and shadow back; the wiggle never stopped
		}

		entry.View.AbortAnimation("TranslateTo");
		(double x, double y) = _grid.Origin(entry.Slot);
		(double homeX, double homeY) = _grid.Origin(entry.HomeIndex);
		_ = entry.View.TranslateToAsync(x - homeX, y - homeY, DropSettleMs, Easing.CubicOut);
		if (!pointer && entry.InWiggleWindow && !ShelfReorderTiles.IsWiggling(entry))
		{
			ShelfReorderTiles.StartWiggle(entry, entry.Slot, Dispatcher); // the wiggle never stops during a drag (Slice 382): restarting a running one would jerk the dropped cover
		}

		ApplyWiggleWindow(); // the dropped book is no longer exempt from the window

		DebugLog($"dropped at {entry.Slot + 1}");
	}

	// Slice 604: the usage counts of one visit (entered, moved, left, slow) and the [Reorder] summary lines a store build prints.
	private void BeginUsage(IReadOnlyList<StoryTile> tiles)
	{
		_usage.Open([.. tiles.Select(t => t.Story.Id)]);
		UiUsage.ReorderEntered(tiles.Count);
		ReorderLog.Summary($"open books={tiles.Count} width={_scroll.Width:0}");
	}

	/// <summary>Ends the frame window early (the gallery left the screen: background or lock), so the time away never counts as dropped frames.</summary>
	public void StopFrames()
	{
		_frames.Stop();
		AbandonDrag(); // Slice 788: the gallery left the screen, so a system drag cannot go on and its end is lost (a window that only loses focus does not come here: the cover watch handles that)
	}

	// Slice 788: a hidden cover whose drag ended with neither Drop nor DropCompleted. The mode closing and the next lift only show the cover; AbandonDrag also ends the drag as a cancelled one.
	private void RestoreHiddenCover()
	{
		StopCoverWatch();
		ReorderEntry? entry = _cover.HiddenId is { } id ? _entries.FirstOrDefault(e => e.Id == id) : null;
		if (_cover.Abandon() is not null)
		{
			UiUsage.ReorderCoverRestored();
			DebugLog("cover restored");
		}

		if (entry is not null)
		{
			entry.View.Opacity = 1;
		}
	}

	/// <summary>Slice 788: the drag's end was lost (the gallery left the screen, or no mouse button is held and the drag went quiet, as after a focus loss): end it as a cancelled drag (the order from before the lift comes back) and show the cover.</summary>
	public void AbandonDrag()
	{
		if (_dragged is null || _pointerDrag)
		{
			return; // a touch pan (Android, iOS) never hides a cover and ends through its own events
		}

		RestoreHiddenCover();
		_dragged.View.Opacity = 1;
		ApplyDragOutcome(_drag.Completed(Order, Environment.TickCount64));
		if (_dragged is not null)
		{
			EndDrag(); // the session had already ended (a drop landed): only the visual is left
		}
	}

	private void StartCoverWatch()
	{
#if WINDOWS
		StopCoverWatch();
		IDispatcherTimer timer = Dispatcher.CreateTimer();
		timer.Interval = TimeSpan.FromMilliseconds(500);
		timer.Tick += (_, _) =>
		{
			if (_cover.IsLost(Environment.TickCount64, ReorderNative.MouseButtonDown()))
			{
				AbandonDrag();
			}
		};
		_coverWatch = timer;
		timer.Start();
#endif
	}

	private void StopCoverWatch()
	{
		_coverWatch?.Stop();
		_coverWatch = null;
	}

	private void NoteMoved()
	{
		if (_usage.NoteOrder(Order))
		{
			UiUsage.ReorderMoved();
		}
	}

	private void EndUsage(bool saved)
	{
		_frames.Stop();
		if (_usage.Close(Order, saved) is { } moved)
		{
			UiUsage.ReorderLeft(moved);
			ReorderLog.Summary($"close moved={moved} tiles={_entries.Count}");
		}
	}

	private void OnFramesMeasured(ReorderFrameMeter meter, bool complete)
	{
		ReorderLog.Summary($"frames open={meter.Dropped}/{meter.Total} stall={meter.OpenStallMs:0} steady={meter.SteadyDropped}/{meter.SteadyTotal} complete={complete} slow={meter.IsSlow}"); // dropped/total; stall in ms
	}

	// Slice 624: the open phase is judged when its 3 s have passed, not at the end of the steady phase, so a user who leaves early still reports.
	private static void OnOpenMeasured(ReorderFrameMeter meter)
	{
		if (meter.IsSlow)
		{
			UiUsage.ReorderSlow();
		}
	}

	/// <summary>Debug-only (the shelf-reorder flow): moves the book at 1-based position <paramref name="from"/> to position <paramref name="to"/>, by the rule a drop uses; returns the ids in the new order.</summary>
	internal string DebugMove(int from, int to)
	{
		List<string> ids = [.. Order];
		if (from < 1 || from > ids.Count || to < 1 || to > ids.Count || (IsBuilding && from != to))
		{
			return string.Empty;
		}

		ApplyOrder(ShelfOrder.MoveToSlot(ids, ids[from - 1], to - 1)); // the same rule a real drop and the arrow keys use
		return string.Join(",", Order);
	}

	// Debug builds only: the shelf-reorder flow reads these lines (RTST-TEST tag) to see which path ran.
	[System.Diagnostics.Conditional("DEBUG")]
	private static void DebugLog(string line)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Reorder] {line}");
#endif
	}
}

#if WINDOWS
// Slice 788: whether a mouse button is held, so a drag that went quiet with the button up is told from one the user still holds. GetAsyncKeyState reads the physical buttons and ignores the Windows "swap the buttons"
// setting (a left-handed user drags with the physical right button), so either button counts as held.
internal static class ReorderNative
{
	private const int VkLButton = 0x01;
	private const int VkRButton = 0x02;

	[System.Runtime.InteropServices.DllImport("user32.dll")]
	private static extern short GetAsyncKeyState(int vKey);

	public static bool MouseButtonDown() => IsDown(VkLButton) || IsDown(VkRButton);

	private static bool IsDown(int virtualKey) => (GetAsyncKeyState(virtualKey) & 0x8000) != 0;
}
#endif
