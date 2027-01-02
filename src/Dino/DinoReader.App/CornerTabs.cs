using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;

namespace DinoReader;

/// <summary>
/// The one shelf's menu (Slice 418, mock L1 to L6, WL1, WL2): Books, Store, Settings and the lock, the lock last. A white bar along the bottom under 600 dp wide (the lock at the right), or rows in the cream rail from 600 with the lock as a
/// plain row at its foot. While locked Store and Settings are faded to 38 % but still answer a tap (the page shows its hint and pulses the lock); the lock is a closed ink lock labelled "Locked", or a bigger open brand-purple lock
/// labelled "Unlocked". One instance serves both shapes; <see cref="Apply"/> restyles it and the page moves it between the page and the rail. The AutomationIds keep the old ones (Store is <c>GalleryStore</c>, Settings
/// <c>GallerySettings</c>), the lock is <c>GalleryLock</c>. Layout never mirrors (Slice 96).
/// </summary>
internal sealed partial class CornerTabs : Grid
{
	private const int TabCount = 4;
	private const int LockIndex = 4;
	private static readonly CornerTab[] Tabs = [CornerTab.Books, CornerTab.Playlists, CornerTab.Store, CornerTab.Settings];
	private static readonly string[] TabControls = [UiControls.TabBooks, UiControls.TabPlaylists, UiControls.TabStore, UiControls.TabSettings];
	private static readonly string[] Ids = ["CornerTabBooks", "GalleryPlaylists", "GalleryStore", "GallerySettings", "GalleryLock"];
	private static readonly IconKind[] Icons = [IconKind.TabBooks, IconKind.TabPlaylists, IconKind.TabStore, IconKind.TabSettings];
	private static readonly string[] Hints = ["Ctrl+1", "Ctrl+2", "Ctrl+3", "Ctrl+4"];
	private static readonly Color SelectedInk = Color.FromArgb("#3f3bc4");
	private static readonly Color RailInk = Color.FromArgb("#3a3450");
	private static readonly Color RailHint = Color.FromArgb("#6f6884");
	private static readonly Color RailHover = Color.FromRgba(43 / 255.0, 37 / 255.0, 64 / 255.0, 0.06);
	private static readonly Color RailLine = Color.FromArgb("#f0d9b5");
	private static readonly Color BarLine = Color.FromArgb("#e8e1d3");
	private const double BarLabelGap = 2;
	private const double OpenBarLabelGap = 1;
	private const double FadedOpacity = 0.38; // Store and Settings while locked (decision 9)
	private const double LockedBarGlyph = 24;
	private const double OpenBarGlyph = 30;
	private const double RailGlyph = 26;
	private const double RailLockHeight = 52;
	private const double RailTipSize = 13;
	private const double RailLockSize = 16;
	private const int RailLabelLines = LabelFit.RailLines;

	// Slice 648 F1: the Windows corner's lock glyph is 28 (the boards); every other rail keeps 26.
	private double RailLockGlyphSize => _sizes.RailLockGlyph > 0 ? _sizes.RailLockGlyph : RailGlyph;

	private Border[] _roots = []; // this build's items and their hit buttons, made by NewItems for every build and never used by another one (Slice 746 line g)
	private Button[] _hits = [];
	private CornerTab _selected = CornerTab.Books;
	private bool _rail;
	private CornerSizes _sizes = CornerLayout.SizesOf(CornerLayout.ChromeOf(393, 852, false));
	private int _hovered = -1;
	private bool _wantRail; // what the page asked for; it is built by RebuildIfNeeded, only while this Grid has its native side
	private CornerSizes _wantSizes;
	private bool _fullWidth;
	private bool _wantFullWidth;
	private bool _textsDirty;
	private bool _locked = true;
	private LockGlyph? _lockGlyph;
	private Label? _lockLabel;
	private Label? _tip;
	private Label? _lockHint;
	private Label? _hintProbe; // Slice 830 D2: one always laid out, invisible label with the widest hint text; its drawn width is the room every hint needs, shown or hidden
	private CornerLayout.TipKey? _tipCutAt; // Slice 830 D3: what the tip was drawn with when it was found cut off at the rail's foot
	private Border? _lockBox;
	private Grid? _railBuild; // Slice 841: the rail's own grid, its rows' grid and scroll, and the spacing last applied to them
	private Grid? _railRows;
	private ScrollView? _railScroll;
	private BoxView? _railMore; // Slice 841: the shade at the scroll's bottom edge while there is more below
	private const double RailMoreFadeHeight = 28;
	private static readonly Color RailMoreShade = Color.FromArgb("#33000000");
	private CornerLayout.RailSpacing? _railSpacing;

	public CornerTabs()
	{
		_wantRail = _rail;
		SizeChanged += (_, _) => AskTipFitAfterArrange(rowHeightChanged: false); // Slice 746 line e: the rail's size changed
#if DEBUG
		SizeChanged += (_, _) => LogEdges();
#endif
		_wantSizes = _sizes;
		HandlerChanged += (_, _) => FitAllBarLabels(); // Slice 750 T2: the labels are fitted once the native side is there
		FlowDirection = FlowDirection.LeftToRight; // never mirrored (Slice 96)
		Rebuild();
	}

	// Slice 746 line g: Windows can refuse a view that was in an earlier build for good (COMException 0x800F1000), so every build has its own items, buttons and pulse ring, and none of them is ever put in again.
	// What a replaced build's views still raise (a size, the pointer, a click) is dropped: each handler asks IsCurrent first.
	private void NewItems()
	{
		Border[] roots = new Border[LockIndex + 1];
		Button[] hits = new Button[LockIndex + 1];
		for (int i = 0; i <= LockIndex; i++)
		{
			roots[i] = NewRoot(i);
			hits[i] = i == LockIndex ? NewLockHit(roots[i]) : NewTabHit(i, roots[i]);
		}

		(_roots, _hits, _hovered) = (roots, hits, -1); // the pointer enters the new item at its next move
		Pulse = new LockPulse();
	}

	private Border NewRoot(int i)
	{
		var root = new Border { StrokeThickness = 0, BackgroundColor = Colors.Transparent };
		root.SizeChanged += (_, _) => // the column's width is known only after layout
		{
			if (IsCurrent(i, root))
			{
				FitBarLabel(i);
				AskTipFitAfterArrange(rowHeightChanged: true); // Slice 821: a row that grew leaves the open lock's tip less height; the tip changes no row's height, so this cannot loop
			}
		};
		return root;
	}

	private Button NewTabHit(int i, Border root) => UiUsage.Press(NewHit(Ids[i]), TabControls[i], () => // Slice 352: counted before the tab changes
	{
		if (IsCurrent(i, root))
		{
			TabRequested?.Invoke(Tabs[i]);
		}
	});

	// OpenCorner is the one control name the Worker's closed list has for it: the lock opens or closes the grown-ups' places.
	private Button NewLockHit(Border root) => UiUsage.Press(NewHit(Ids[LockIndex]), UiControls.OpenCorner, () =>
	{
		if (IsCurrent(LockIndex, root))
		{
			LockRequested?.Invoke();
		}
	});

	private bool IsCurrent(int i, Border root) => ReferenceEquals(_roots[i], root);

	// Slice 704e E4: a bar label wider than its column ("Çalma listeleri") shrinks to fit on its one line; one that fits keeps the mock's size.
	/// <summary>Slice 830 A2: fits every name again from its full size, for a system text size that changed while the app was open (a name drawn smaller without the system's scale raises no size change of its own).</summary>
	public void RefitLabels() => FitAllBarLabels();

	private void FitAllBarLabels()
	{
		for (int i = 0; i <= LockIndex; i++)
		{
			FitBarLabel(i);
		}
	}

	private void FitBarLabel(int i)
	{
		if (Handler is null)
		{
			return; // Grid only while Handler is attached; HandlerChanged fits every label once it is
		}

		if (_sizes.TabStacked)
		{
			FitStackedLabel(i); // Slice 701 part E: the tour's narrow rail (Tour/CornerTabs.Stacked.cs)
			return;
		}

		if (_rail)
		{
			FitRailLabel(i);
			return;
		}

		double room = _roots[i].Width;
		if (room <= 0 || _roots[i].Content is not Grid content || content.Children[0] is not VerticalStackLayout column)
		{
			return;
		}

		FitBarNames(); // Slice 830 F4: every name of the bar is fitted together
	}

	// Slice 830 F4: each name keeps a clear gap (LabelFit.BarGap) to its neighbours; when one needs less, all names take the same smaller size (never dots, never a hidden name).
	private void FitBarNames()
	{
		var labels = new List<Label>();
		var naturals = new List<double>();
		var rooms = new List<double>();
		for (int i = 0; i <= LockIndex; i++)
		{
			if (_roots[i].Width > 0 && _roots[i].Content is Grid content && content.Children[0] is VerticalStackLayout column && column.Children[1] is Label label)
			{
				label.FontSize = _sizes.TabLabel; // measured at full size each time, so a wider column or a shorter word grows it back
				labels.Add(label);
				naturals.Add(label.Measure(double.PositiveInfinity, double.PositiveInfinity).Width);
				rooms.Add(_roots[i].Width);
			}
		}

		double size = LabelFit.BarSize(_sizes.TabLabel, naturals, rooms); // Slice 750 T2 floor still applies per name
		labels.ForEach(l => l.FontSize = size);
	}

	// Slice 821 item 2: a side-menu name may take two lines; one with a word too wide even for that (text size 225%, a long Turkish or German word) is drawn at the largest size at which every word is whole (LabelFit.RailFit).
	private void FitRailLabel(int i)
	{
		Label? label = i == LockIndex ? _lockLabel : _roots[i].Content is Grid row && row.Children.Count > 1 ? row.Children[1] as Label : null;
		double room = label?.Width ?? 0;
		if (label is null || room <= 0)
		{
			return;
		}

		double full = i == LockIndex ? RailLockSize : _sizes.TabLabelSize;
		Label? hint = RailHintOf(i);
		string name = label.Text ?? "";
		var fit = LabelFit.RailFit(full, name, room, hint is not null, hint?.IsVisible ?? false, _hintProbe?.Width ?? 0, _sizes.TabIconGap, (line, size, followSystem) => DrawnWidth(label, line, size, followSystem)); // from the full size each time, so a wider rail grows it back
		(label.Text, label.FontSize, label.FontAutoScalingEnabled) = (name, fit.FontSize, fit.FollowSystem);
		if (!fit.Known)
		{
			return; // not known yet (a size of 0): the label's or the hint's SizeChanged fits again
		}

#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Rail] fit item={Ids[i]} size={fit.FontSize:0.#} system={fit.FollowSystem} hint={fit.ShowHint}"); // which branch ran: full size, or the whole-word size drawn without the system's scale
#endif
		ApplyRailHint(i, label, hint, fit.ShowHint);
	}

	// The width a line is really drawn with. Always the ATTACHED label (a view never attached measures 0 on a device); the caller puts its text and size back before any layout runs.
	private static double DrawnWidth(Label label, string line, double size, bool followSystem)
	{
		label.Text = line;
		label.FontSize = size;
		label.FontAutoScalingEnabled = followSystem;
		return label.Measure(double.PositiveInfinity, double.PositiveInfinity).Width;
	}

	private Label? RailHintOf(int i) => i == LockIndex ? _lockHint : _roots[i].Content is Grid row && row.Children.Count > 2 ? row.Children[2] as Label : null;

	private void ApplyRailHint(int i, Label label, Label? hint, bool show)
	{
		if (hint is null)
		{
			return;
		}

		hint.IsVisible = show;
		if (DesktopTips.IsWindows)
		{
			DesktopTips.Set(_hits[i], show ? label.Text ?? "" : $"{label.Text} ({hint.Text})"); // the key stays findable when the hint is hidden, and the tooltip follows the label's text and the hint's return (review 2b #1)
		}
	}

	// Review 1 #2: the label's own width is known only after its arrangement, so the fit also runs when the label's width changes (once per width, so the font change cannot loop).
	private void WatchRailLabel(int i, Label label)
	{
		double fitted = -1;
		label.SizeChanged += (_, _) =>
		{
			if (IsCurrent(i, _roots[i]) && label.Width > 0 && Math.Abs(label.Width - fitted) > 0.5)
			{
				fitted = label.Width;
				FitRailLabel(i);
			}
		};
	}

	// Slice 830 D2: the room the hints need comes from one probe that is always laid out (never from a hidden hint, which raises no event when the text size changes); its SizeChanged fits every row again.
	private Label NewHintProbe()
	{
		string widest = Hints.Append(DinoKeyHint).OrderByDescending(hint => hint.Length).First();
		var probe = new Label { Text = widest, FontSize = 12, Opacity = 0, InputTransparent = true, HorizontalOptions = LayoutOptions.Start, VerticalOptions = LayoutOptions.Start };
		AutomationProperties.SetIsInAccessibleTree(probe, false);
		double fitted = -1;
		probe.SizeChanged += (_, _) =>
		{
			if (ReferenceEquals(probe, _hintProbe) && probe.Width > 0 && Math.Abs(probe.Width - fitted) > 0.5)
			{
				fitted = probe.Width;
				for (int i = 0; i <= LockIndex; i++)
				{
					FitRailLabel(i);
				}
			}
		};
		return probe;
	}

	private static Button NewHit(string automationId) =>
		new() { BackgroundColor = Colors.Transparent, TextColor = Colors.Transparent, BorderWidth = 0, Padding = 0, AutomationId = automationId };

	/// <summary>A tab was tapped (or clicked, or Enter on it); the page decides what a faded one does.</summary>
	public event Action<CornerTab>? TabRequested;

	/// <summary>The lock was tapped.</summary>
	public event Action? LockRequested;

	/// <summary>The amber ring that pulses around the lock's glyph when a faded tab is tapped (decision 9). It lives in the glyph's box, in both shapes; every build has its own.</summary>
	public LockPulse Pulse { get; private set; } = new();

	/// <summary>Pulses the ring around the lock for 2 seconds (nothing with reduce motion).</summary>
	public void PulseLock() => Pulse.Run();

	// The glyph and its pulse ring share the box.
	private Grid GlyphWithRing(LockGlyph glyph) => new() { Children = { glyph, Pulse.Ring } };

	public CornerTab Selected
	{
		get => _selected;
		set
		{
			if (_selected != value)
			{
				_selected = value;
				Restyle();
			}
		}
	}

	/// <summary>True while the shelf is locked: Store and Settings fade and the lock is the closed one.</summary>
	public bool Locked
	{
		get => _locked;
		set
		{
			if (_locked != value)
			{
				_locked = value;
				_tipCutAt = CornerLayout.CutAfter(_tipCutAt, lockChanged: true, rowHeightChanged: false);
				Restyle();
			}
		}
	}

	// Slice 774 part A: the open lock's tip no longer counts down ("Unlocked. Tap to lock."). The Debug hook lock-countdown mode=hide still empties it for a store shot.
	private static string TipText()
	{
		string text = AppResources.Lock_UnlockedA11y;
#if DEBUG
		return DinoReader.Testing.CountdownHidePlan.TextFor(text);
#else
		return text;
#endif
	}

	/// <summary>Whether the open lock's rail shows the "Locks itself in {0}s" line. The preview's own rail (Slice 648 F1) has no countdown to show.</summary>
	public bool ShowsLockTip { get; set; } = true;

	// Slice 746 line e: the open lock's tip shows only when the rail has the height for it (CornerLayout.RailTipFits); the tabs and the lock row never move.
	// The tip is measured from its text at the rail's width, also while hidden (made visible only for the measure; no layout pass runs in between), and
	// hiding it changes no height of the rail: the Star row takes what the foot leaves, so no size-changed loop.
	// Slice 830 F1: a size change is raised before the rail arranges its foot, so the tip's drawn bottom would mix its old position with the new height: the cut check runs after the pass.
	private void AskTipFitAfterArrange(bool rowHeightChanged)
	{
		_tipCutAt = CornerLayout.CutAfter(_tipCutAt, lockChanged: false, rowHeightChanged);
		if (Dispatcher is { } dispatcher)
		{
			dispatcher.Dispatch(AskTipFit);
		}
		else
		{
			AskTipFit();
		}
	}

	private void AskTipFit()
	{
		if (!_rail || _tip?.Handler is null)
		{
			return; // a tip with no native side cannot be measured; its HandlerChanged asks again (Slice 746 line g)
		}

		FitRailSpacing();
		bool want = !_locked && ShowsLockTip;
		CornerLayout.TipKey key = default;
		bool fits = want && Width > 0 && Height > 0 && TipFitsNow(out key) && CornerLayout.TipShown(true, _tipCutAt, key);
		if (fits && _tip.IsVisible && CornerLayout.TipIsCut(DrawnTipBottom(), Height))
		{
			_tipCutAt = key; // Slice 830 D3: drawn below the rail's foot: hidden until the rail's height, the text size or the lock state changes
			fits = false;
		}

		LogTip(fits);
		if (_tip.IsVisible != fits)
		{
			_tip.IsVisible = fits;
		}
	}

	// The tip's bottom as drawn, in the rail's own coordinates (the tip sits in the foot stack, which sits in the rail's last row).
	private double DrawnTipBottom() => (_tip!.Parent as View)?.Y + _tip.Y + _tip.Height ?? 0;

	[System.Diagnostics.Conditional("DEBUG")]
	private void LogTip(bool shown)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Rail] tip height={_tip!.Height:0.#} bottom={DrawnTipBottom():0.#} rail={Height:0.#} shown={shown}");
#endif
	}

	// The tip got its native side. During a build nothing is measured: the build's own Restyle asks when it is done. A replaced build's tip asks nothing.
	private void AskTipFitOnceBuilt(Label tip)
	{
		if (!_building && ReferenceEquals(tip, _tip))
		{
			AskTipFit();
		}
	}

	// Slice 841: where the window allows it every row and the lock foot show without a scroll: the gaps, then the rows' least height, tighten by CornerLayout.RailSpacingFor (never under 44 dp).
	// Only values of views that already exist are set (no child is added or removed), and only when they differ.
	private void FitRailSpacing()
	{
		if (!_rail || _railRows is null || _railBuild is null || Height <= 0 || _roots.Length <= LockIndex)
		{
			return;
		}

		double ownLock = Math.Max(_sizes.TabHeight, RailLockHeight);
		double tabLeast = _railSpacing?.TabHeight ?? _sizes.TabHeight;
		var grown = new double[TabCount];
		for (int i = 0; i < TabCount; i++)
		{
			grown[i] = _roots[i].Height > tabLeast + 0.5 ? _roots[i].Height : 0;
		}

		double lockNow = _roots[LockIndex].Height;
		double grownLock = lockNow > (_railSpacing?.LockHeight ?? ownLock) + 0.5 ? lockNow : 0;
		CornerLayout.RailSpacing spacing = CornerLayout.RailSpacingFor(Height, _sizes, ownLock, grownLock, grown);
		if (spacing == _railSpacing)
		{
			return;
		}

		_railSpacing = spacing;
		_railRows.RowSpacing = spacing.Gap;
		_railBuild.RowSpacing = spacing.Gap;
		for (int i = 0; i < TabCount; i++)
		{
			_roots[i].MinimumHeightRequest = spacing.TabHeight;
		}

		_roots[LockIndex].MinimumHeightRequest = spacing.LockHeight;
		Dispatcher?.Dispatch(ShowRailScrollsIfMore); // after the rows took their new heights
	}

	// Slice 841: when the rows still do not fit (large text) the scroll bar stays on, and the last row is cut where the window ends, so the menu never looks finished when it is not.
	private void ShowRailScrollsIfMore()
	{
		if (_railScroll is not { } scroll || _railRows is null)
		{
			return;
		}

		bool overflow = _railRows.Height > scroll.Height + 0.5;
		ScrollBarVisibility want = overflow ? ScrollBarVisibility.Always : ScrollBarVisibility.Default;
		if (scroll.VerticalScrollBarVisibility != want)
		{
			scroll.VerticalScrollBarVisibility = want;
		}

		bool more = overflow && scroll.ScrollY + scroll.Height < _railRows.Height - 1;
		if (_railMore is { } fade && fade.IsVisible != more)
		{
			fade.IsVisible = more;
		}
	}

	private bool TipFitsNow(out CornerLayout.TipKey key)
	{
		Label tip = _tip!;
		bool wasVisible = tip.IsVisible;
		tip.IsVisible = true;
		double height = tip.Measure(Width, double.PositiveInfinity).Height;
		tip.IsVisible = wasVisible;
		key = new CornerLayout.TipKey(Height, Math.Ceiling(height), _locked);
		double lockRow = Math.Max(Math.Max(_sizes.TabHeight, RailLockHeight), _roots[LockIndex].Height);
		return CornerLayout.RailTipFits(Height, _sizes, lockRow, Math.Ceiling(height), _roots[0].Height, _roots[1].Height, _roots[2].Height, _roots[3].Height); // Slice 821: the rows as tall as they are drawn
	}

	/// <summary>Asks for the tabs as the bottom bar (<paramref name="rail"/> false) or as the rail's rows, with <paramref name="sizes"/>. Only records the wish: the Grid is changed by <see cref="RebuildIfNeeded"/>.</summary>
	/// <param name="rail">The rail's rows, else the bottom bar.</param>
	/// <param name="sizes">The sizes to build with.</param>
	/// <param name="fullWidth">Slice 714 (<see cref="FoldLayout.ShelfIsFullWidth"/>): the bar's items run to the window's sides, not only its white background; the bottom inset is kept.</param>
	public void Apply(bool rail, CornerSizes sizes, bool fullWidth = false)
	{
		_wantRail = rail;
		_wantSizes = sizes;
		_wantFullWidth = fullWidth;
	}

	/// <summary>The app language changed: the labels and the screen-reader names follow it at the next <see cref="RebuildIfNeeded"/>.</summary>
	public void ApplyTexts() => _textsDirty = true;

	/// <summary>The shape or the words asked for are not built yet.</summary>
	public bool NeedsRebuild => _textsDirty || _wantRail != _rail || _wantSizes != _sizes || _wantFullWidth != _fullWidth;

	/// <summary>Builds what was asked for. The page calls it only while this Grid's Handler is attached (a Grid with no native side is not mutated).</summary>
	public void RebuildIfNeeded()
	{
		if (!NeedsRebuild)
		{
			return;
		}

		_rail = _wantRail;
		_sizes = _wantSizes;
		_fullWidth = _wantFullWidth;
		_textsDirty = true; // stays set if Rebuild throws, so the half-built Grid is built again
		_building = true;
		try
		{
			Rebuild();
			_textsDirty = false; // the build is committed only after it finished
		}
		finally
		{
			_building = false;
		}
	}

#if DEBUG
	private string? _edgesLine; // Slice 738 item 2 (Debug only): "[Fold] edges" = what a run judges the rule by, in window points

	private void LogEdges()
	{
		double left = double.NaN, safe = double.NaN, first = double.NaN;
		var (own, content) = (Handler?.PlatformView, _roots[0].Content?.Handler?.PlatformView);
#if IOS
		if (own is UIKit.UIView v && content is UIKit.UIView c && v.Window is { } w)
		{
			(left, first, safe) = (v.ConvertPointToView(CoreGraphics.CGPoint.Empty, null).X, c.ConvertPointToView(CoreGraphics.CGPoint.Empty, null).X, w.SafeAreaInsets.Left);
		}
#elif ANDROID
		if (own is Android.Views.View v && content is Android.Views.View c && v.IsAttachedToWindow)
		{
			int[] a = new int[2], b = new int[2];
			v.GetLocationInWindow(a);
			c.GetLocationInWindow(b);
			float d = v.Resources?.DisplayMetrics?.Density ?? 1f;
			(left, first, safe) = (a[0] / d, b[0] / d, (v.RootWindowInsets?.DisplayCutout?.SafeInsetLeft ?? 0) / d);
		}
#endif
		string line = $"[Fold] edges shape={(_rail ? "rail" : "bar")} left={left:0.#} width={Width:0.#} safeLeft={safe:0.#} firstContent={first:0.#}";
		if (line != _edgesLine)
		{
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write(_edgesLine = line);
		}
	}
#endif

	private bool _building; // Rebuild runs: its own final Restyle is the only one allowed while the Grid may be half-built

	private static string NameOf(CornerTab tab) => tab switch
	{
		CornerTab.Books => AppResources.Corner_TabBooks,
		CornerTab.Playlists => AppResources.Playlists_Title,
		CornerTab.Store => AppResources.Store_Title,
		_ => AppResources.Settings_Title,
	};

	private void Rebuild()
	{
		bool pulsing = Pulse.Ring.IsVisible; // a pulse that runs goes on around the new lock
		if (pulsing)
		{
			Pulse.Stop();
		}

		Children.Clear();
		(_tip, _lockHint, _lockGlyph, _lockLabel, _lockBox) = (null, null, null, null, null); // Slice 746 line g: a build that throws part-way leaves no view of an older build behind
		_hintProbe = null;
		_tipCutAt = null;
		NewItems();
		bool railShape = _rail || _sizes.TabStacked;
		RowDefinitions = [new RowDefinition(railShape ? GridLength.Star : GridLength.Auto)]; // the rail fills its column, the bar is as high as its items
		BackgroundColor = _rail ? Colors.Transparent : Colors.White;
		SafeAreaEdges = _rail ? new SafeAreaEdges(SafeAreaRegions.Container, SafeAreaRegions.None, SafeAreaRegions.None, SafeAreaRegions.None) : new SafeAreaEdges(SafeAreaRegions.None, SafeAreaRegions.Container, SafeAreaRegions.None, SafeAreaRegions.Container); // Slice 738: the bar's line and background run edge to edge, its items clear a side inset (BuildBar); the rail's background runs to the screen edge, its content clears a left safe area
		Padding = new Thickness(0);
		var build = new Grid { SafeAreaEdges = SafeAreaEdges.None }; // this Grid keeps the insets; put in when it is complete, as this Grid's only child
		BuildShape(build);
		Children.Add(build);
		ApplyFullWidthEdges(railShape);
		Restyle();
		if (pulsing)
		{
			Pulse.Run();
		}
	}

	private void BuildShape(Grid build)
	{
		if (_sizes.TabStacked)
		{
			BuildStackedRail(build);
		}
		else if (_rail)
		{
			BuildRail(build);
		}
		else
		{
			BuildBar(build);
		}
	}

	private void ApplyFullWidthEdges(bool railShape)
	{
		if (!railShape && _fullWidth)
		{
			ShelfEdges.Apply(this, edgeToEdge: true); // walks the descendants, which include the bar itself, so it sets the bar to None too
			SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.None, SafeAreaRegions.Container, SafeAreaRegions.None, SafeAreaRegions.Container); // after Apply: the bar keeps the home bar's bottom inset (Slice 714)
		}
	}

	private void BuildBar(Grid build)
	{
		build.RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto)];
		build.Add(new BoxView { Color = BarLine, HeightRequest = 1 }, 0, 0);
		var items = new Grid
		{
			ColumnSpacing = 0,
			Padding = new Thickness(_sizes.TabBar.Left, 0, _sizes.TabBar.Right, 0),
			SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.Container, SafeAreaRegions.None, SafeAreaRegions.Container, SafeAreaRegions.None),
			ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star)],
		};
		build.Add(items, 0, 1);
		for (int i = 0; i <= LockIndex; i++)
		{
			BuildBarItem(i);
			items.Add(_roots[i], i, 0);
		}
	}

	private void BuildRail(Grid build)
	{
		// Slice 841: the four rows sit in a ScrollView that takes the height the foot leaves, so at a large text size on a short window the rows scroll and the foot is never drawn over them.
		build.RowSpacing = _sizes.RailGap;
		build.RowDefinitions = [new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto)];
		_railBuild = build;
		_railSpacing = null;
		var rows = new Grid { RowSpacing = _sizes.RailGap, VerticalOptions = LayoutOptions.Start, RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto)] };
		for (int i = 0; i < TabCount; i++)
		{
			BuildRailItem(i);
			rows.Add(_roots[i], 0, i);
		}

		if (_sizes.TabHints)
		{
			_hintProbe = NewHintProbe();
			rows.Add(_hintProbe, 0, 0); // over the first row, smaller than it: it takes no room from the rows
		}

		_railRows = rows;
		var scroll = new ScrollView { Orientation = ScrollOrientation.Vertical, VerticalOptions = LayoutOptions.Fill, Content = rows };
		scroll.SizeChanged += (_, _) => ShowRailScrollsIfMore();
		scroll.Scrolled += (_, _) => ShowRailScrollsIfMore();
		rows.SizeChanged += (_, _) => ShowRailScrollsIfMore(); // the rows change height when the spacing tightens; the scroll's own height does not
		_railScroll = scroll;
		build.Add(scroll, 0, 0);
		_railMore = new BoxView { HeightRequest = RailMoreFadeHeight, VerticalOptions = LayoutOptions.End, InputTransparent = true, IsVisible = false, Background = new LinearGradientBrush([new GradientStop(Colors.Transparent, 0f), new GradientStop(RailMoreShade, 1f)], new Point(0, 0), new Point(0, 1)) };
		build.Add(_railMore, 0, 0); // a soft shade over the bottom edge while there is more below: a cue that shows on every platform, whatever the bar does

		BuildRailLock();
		var foot = new VerticalStackLayout { Spacing = CornerLayout.RailFootGap, Children = { new BoxView { Color = RailLine, HeightRequest = 1, Margin = new Thickness(0, 0, 0, CornerLayout.RailFootGap) }, _roots[LockIndex] }, VerticalOptions = LayoutOptions.End };
		var tip = new Label { Text = TipText(), FontSize = RailTipSize, TextColor = DinoTokens.Get(DinoTokens.Body), Padding = new Thickness(14, 0), IsVisible = false, AutomationId = "LockTip" };
		tip.HandlerChanged += (_, _) => AskTipFitOnceBuilt(tip);
		tip.SizeChanged += (_, _) => AskTipFitOnceBuilt(tip); // Slice 830 D3: what is really drawn is checked when the tip gets a size; one hide per key, so no loop
		_tip = tip;
		foot.Children.Add(tip);
		build.Add(foot, 0, 1);
	}

	private void BuildBarItem(int i)
	{
		Border root = _roots[i];
		string name = i == LockIndex ? AppResources.Lock_Locked : NameOf(Tabs[i]);
		_hits[i].Text = name;
		root.Content = i == LockIndex ? BuildBarLock() : BarContent(i, name);
		root.MinimumHeightRequest = CornerLayout.TabBarMinHeight(_sizes, BarLabelGap); // a bar tab grows with its label (font scale, Arabic and Farsi); only a least height is set
		root.StrokeShape = new RoundRectangle { CornerRadius = 0 };
		root.Padding = new Thickness(0, _sizes.TabBar.Top, 0, _sizes.TabBar.Bottom);
	}

	private View BarContent(int i, string name)
	{
		var icon = new IconView { Kind = Icons[i], Size = _sizes.TabIcon, StrokeWidth = 2.2, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
		var pill = new Border
		{
			WidthRequest = _sizes.TabPillWidth,
			HeightRequest = _sizes.TabPillHeight,
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = _sizes.TabPillHeight / 2 },
			HorizontalOptions = LayoutOptions.Center,
			Content = icon,
		};
		var label = new Label { Text = name, FontSize = _sizes.TabLabel, FontAttributes = FontAttributes.Bold, HorizontalTextAlignment = TextAlignment.Center, LineHeight = CornerLayout.TabLabelLineHeight, LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1 };
		var column = new VerticalStackLayout { Spacing = BarLabelGap, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, Children = { pill, label } };
		return new Grid { Children = { column, _hits[i] } };
	}

	// Mock L1 and L4: the glyph sits in its own box (30 x 28 closed, 34 x 30 open) with no background, over its label; the page lays the amber pulse ring into the box.
	private View BuildBarLock()
	{
		_lockGlyph = new LockGlyph(open: false, DinoTokens.Get(DinoTokens.Ink), LockedBarGlyph);
		_lockBox = new Border { StrokeThickness = 0, BackgroundColor = Colors.Transparent, HorizontalOptions = LayoutOptions.Center, StrokeShape = new RoundRectangle { CornerRadius = 15 }, Content = GlyphWithRing(_lockGlyph) };
		_lockLabel = new Label { FontSize = _sizes.TabLabel, HorizontalTextAlignment = TextAlignment.Center, LineHeight = CornerLayout.TabLabelLineHeight, LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1 };
		var column = new VerticalStackLayout { Spacing = BarLabelGap, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, Children = { _lockBox, _lockLabel } };
		return new Grid { Children = { column, _hits[LockIndex] } };
	}

	private void BuildRailItem(int i)
	{
		Border root = _roots[i];
		string name = NameOf(Tabs[i]);
		_hits[i].Text = name;
		root.Content = RailContent(i, name);
		root.MinimumHeightRequest = _sizes.TabHeight; // Slice 821 item 2: a two-line word grows the row
		root.StrokeShape = new RoundRectangle { CornerRadius = _sizes.TabRadius };
		root.Padding = new Thickness(_sizes.TabPadding, 0);
		if (DesktopTips.IsWindows)
		{
			WireHover(root, i);
			TipShortcut(_hits[i], name, Hints[i]);
		}
	}

	// Slice 648 F1: the boards draw no "Ctrl+1" words in the rail; the shortcut shows in the row's tooltip instead (DesktopTips, a no-op off Windows).
	private void TipShortcut(Button hit, string name, string shortcut)
	{
		if (!_sizes.TabHints)
		{
			DesktopTips.Set(hit, $"{name} ({shortcut})");
		}
	}

	private View RailContent(int i, string name)
	{
		var icon = new IconView { Kind = Icons[i], Size = _sizes.TabIcon, StrokeWidth = 2.2, VerticalOptions = LayoutOptions.Center };
		var label = new Label { Text = name, FontSize = _sizes.TabLabelSize, FontAttributes = FontAttributes.Bold, VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.WordWrap, MaxLines = RailLabelLines }; // Slice 821 item 2: two lines, then smaller (FitRailLabel), never cut with dots
		WatchRailLabel(i, label);
		var row = new Grid { ColumnSpacing = _sizes.TabIconGap, ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)] };
		row.Add(icon, 0);
		row.Add(label, 1);
		if (_sizes.TabHints)
		{
			row.Add(new Label { Text = Hints[i], FontSize = 12, FontAttributes = FontAttributes.None, TextColor = RailHint, VerticalOptions = LayoutOptions.Center }, 2);
		}

		row.Add(_hits[i], 0);
		SetColumnSpan((BindableObject)_hits[i], 3);
		return row;
	}

	// Mock WL1 and WL2: a plain row at the rail's foot (icon 26, the word, "Ctrl+L" on Windows), 52 high, under a thin line.
	private void BuildRailLock()
	{
		Border root = _roots[LockIndex];
		_hits[LockIndex].Text = AppResources.Lock_Locked;
		_lockGlyph = new LockGlyph(open: false, DinoTokens.Get(DinoTokens.Ink), RailLockGlyphSize);
		_lockLabel = new Label { FontSize = RailLockSize, VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.WordWrap, MaxLines = RailLabelLines };
		WatchRailLabel(LockIndex, _lockLabel);
		var row = new Grid { ColumnSpacing = _sizes.TabIconGap, ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)] };
		_lockBox = new Border { StrokeThickness = 0, BackgroundColor = Colors.Transparent, StrokeShape = new RoundRectangle { CornerRadius = 15 }, VerticalOptions = LayoutOptions.Center, Content = GlyphWithRing(_lockGlyph) };
		row.Add(_lockBox, 0);
		row.Add(_lockLabel, 1);
		_lockHint = _sizes.TabHints ? new Label { Text = DinoKeyHint, FontSize = 12, TextColor = RailHint, VerticalOptions = LayoutOptions.Center } : null;
		if (_lockHint is not null)
		{
			row.Add(_lockHint, 2);
		}

		row.Add(_hits[LockIndex], 0);
		SetColumnSpan((BindableObject)_hits[LockIndex], 3);
		root.Content = row;
		root.MinimumHeightRequest = Math.Max(_sizes.TabHeight, RailLockHeight); // Slice 821 F2: the row grows with its words
		root.HeightRequest = -1;
		root.StrokeShape = new RoundRectangle { CornerRadius = _sizes.TabRadius };
		root.Padding = new Thickness(_sizes.TabPadding, 0);
		if (DesktopTips.IsWindows)
		{
			WireHover(root, LockIndex);
			TipShortcut(_hits[LockIndex], AppResources.Lock_Locked, DinoKeyHint);
		}
	}

	private const string DinoKeyHint = "Ctrl+L"; // the key's own name, never translated (mock WL1, WL2)

	// Frame WL1: the pointer shades a row that is not selected.
	private void WireHover(Border root, int i)
	{
		var pointer = new PointerGestureRecognizer();
		pointer.PointerEntered += (_, _) => SetHover(root, i, i);
		pointer.PointerExited += (_, _) => SetHover(root, i, -1);
		root.GestureRecognizers.Add(pointer);
	}

	private void SetHover(Border root, int i, int hovered)
	{
		if (!IsCurrent(i, root))
		{
			return; // the pointer left an item of a replaced build
		}

		_hovered = hovered;
		Restyle();
	}

	private void Restyle()
	{
		if (_textsDirty && !_building)
		{
			return; // a build is pending or failed half-way: the Grid may not match the mode, and the next build restyles it
		}

		for (int i = 0; i < TabCount; i++)
		{
			bool selected = Tabs[i] == _selected;
			string name = NameOf(Tabs[i]);
			SemanticProperties.SetDescription(_hits[i], selected ? AppResources.Format(AppResources.Store_ChipSelected, name) : name); // the current tab is told to a screen reader, not only shown by colour
			_roots[i].Opacity = _locked && Tabs[i] != CornerTab.Books ? FadedOpacity : 1;
			if (_sizes.TabStacked)
			{
				RestyleStacked(i, selected);
			}
			else if (_rail)
			{
				RestyleRail(i, selected, hovered: i == _hovered && !selected);
			}
			else
			{
				RestyleBar(i, selected);
			}
		}

		RestyleLock();
	}

	private void RestyleBar(int i, bool selected)
	{
		_roots[i].BackgroundColor = Colors.Transparent; // the rail's selected or hovered fill must not stay when a tablet switches rail to bar (unlocking)
		Color ink = selected ? DinoTokens.Get(DinoTokens.Brand) : DinoTokens.Get(DinoTokens.Body);
		var column = (VerticalStackLayout)((Grid)_roots[i].Content!).Children[0];
		var pill = (Border)column.Children[0];
		pill.BackgroundColor = selected ? DinoTokens.Get(DinoTokens.BrandTint) : Colors.Transparent;
		((IconView)pill.Content!).Color = ink;
		((Label)column.Children[1]).TextColor = ink;
		FitBarLabel(i); // new words (language change) in a column of the same width raise no SizeChanged
	}

	// Mock WL1: the selected row is the light purple one with purple words; a plain row is ink 3a3450.
	private void RestyleRail(int i, bool selected, bool hovered)
	{
		_roots[i].BackgroundColor = selected ? DinoTokens.Get(DinoTokens.BrandTint) : hovered ? RailHover : Colors.Transparent;
		var row = (Grid)_roots[i].Content!;
		Color ink = selected ? SelectedInk : RailInk;
		((IconView)row.Children[0]).Color = ink;
		((Label)row.Children[1]).TextColor = ink;
	}

	// The lock: closed and ink ("Locked") or open and brand purple ("Unlocked", bold, a bigger glyph, mock L4); screen readers hear "Locked. Tap to unlock." or "Unlocked. Tap to lock.".
	private void RestyleLock()
	{
		if (_lockGlyph is null || _lockLabel is null)
		{
			return;
		}

		bool open = !_locked;
		Color colour = open ? DinoTokens.Get(DinoTokens.Brand) : DinoTokens.Get(DinoTokens.Ink);
		RestyleLockGlyph(open, colour);
		RestyleLockText(open, colour);
		RestyleLockLayout(open);
	}

	private void RestyleLockGlyph(bool open, Color colour)
	{
		double size = _rail ? RailLockGlyphSize : open ? OpenBarGlyph : LockedBarGlyph;
		_lockGlyph!.Set(open, colour, size);
		if (_lockBox is not null && !_rail)
		{
			_lockBox.WidthRequest = open ? 34 : 30;
			_lockBox.HeightRequest = open ? 30 : 28;
		}
	}

	private void RestyleLockText(bool open, Color colour)
	{
		_lockLabel!.Text = open ? AppResources.Lock_Unlocked : AppResources.Lock_Locked;
		_lockLabel.FontAttributes = open ? FontAttributes.Bold : FontAttributes.None;
		_lockLabel.TextColor = colour;
		_hits[LockIndex].Text = _lockLabel.Text;
		SemanticProperties.SetDescription(_hits[LockIndex], open ? AppResources.Lock_UnlockedA11y : AppResources.Lock_LockedA11y);
		FitBarLabel(LockIndex); // "Locked" and the bold "Unlocked" differ in width
	}

	private void RestyleLockLayout(bool open)
	{
		_roots[LockIndex].BackgroundColor = _rail && _hovered == LockIndex ? RailHover : Colors.Transparent;
		if (_rail)
		{
			if (_tip is not null)
			{
				_tip.Text = TipText();
				AskTipFit();
			}
		}
		else if (_lockLabel!.Parent is VerticalStackLayout column)
		{
			column.Spacing = open ? OpenBarLabelGap : BarLabelGap;
		}
	}
}
