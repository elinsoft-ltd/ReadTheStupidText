using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;
using Sirous.Reading.Application;

namespace DinoReader;

/// <summary>Slice 596: the views of the shelf's tiles that are on screen, held weakly (as <c>TileOverlay</c> does), so the page can tell one book's cover to redraw itself without building its tile again.</summary>
internal sealed class LiveTileViews<T>(Action<T> redraw)
	where T : Layout // a layout's iOS view is a MauiView, safe for Loaded and Unloaded (LifecycleSubscriptionTests, Slice 274)
{
	private readonly List<WeakReference<T>> _views = [];

	public void Watch(T view)
	{
		view.Loaded += (_, _) =>
		{
			Forget(view); // Loaded can come again without Unloaded
			_views.Add(new WeakReference<T>(view));
			redraw(view); // what changed while it was off the screen
		};
		view.Unloaded += (_, _) => Forget(view);
	}

	/// <summary>Every view on screen redraws itself: the page was away and heard nothing. Main thread only.</summary>
	public void RedrawAll()
	{
		foreach (WeakReference<T> reference in _views.ToList())
		{
			if (reference.TryGetTarget(out T? view))
			{
				redraw(view);
			}
		}
	}

	/// <summary>The views of the book <paramref name="bookId"/>. Main thread only.</summary>
	public IReadOnlyList<T> Of(string bookId)
	{
		List<T> found = [];
		foreach (WeakReference<T> reference in _views)
		{
			if (reference.TryGetTarget(out T? view) && view.BindingContext is StoryTile tile && string.Equals(tile.Story.SourceId, bookId, StringComparison.OrdinalIgnoreCase))
			{
				found.Add(view);
			}
		}

		return found;
	}

	private void Forget(T view) => _views.RemoveAll(reference => !reference.TryGetTarget(out T? live) || ReferenceEquals(live, view));
}

/// <summary>
/// Slice 596 (mock SD1, SD2, SD4): what lies over the cover of a book that is not on the shelf yet: the dark part, lit up clockwise from 12 o'clock in 5% steps, and on a failed one the round retry badge. Empty (no child views) on every
/// other tile. The clock is drawn, not laid out, so it never mirrors in Farsi or Arabic.
/// </summary>
internal sealed class ArrivingCover : Grid
{
	private const double BadgeSize = 44;
	private const double BadgeIcon = 22;
	private const double BadgeStroke = 2.4;
	private static readonly Color FailInk = Color.FromArgb("#A4462A");
	private const uint ShakeStepMs = 45;
	private const long OneTapMs = 300;
	private static readonly double[] ShakeSteps = [-6, 6, -4, 4, 0];
	private static readonly LiveTileViews<ArrivingCover> Live = new(cover => cover.Refresh());

	public static readonly BindableProperty CornerProperty = BindableProperty.Create(nameof(Corner), typeof(CornerRadius), typeof(ArrivingCover), new CornerRadius(16),
		propertyChanged: (view, _, corner) => ((ArrivingCover)view).ApplyCorner((CornerRadius)corner));

	private readonly ClockDrawable _clock = new();
	private GraphicsView? _face;
	private Border? _badge;
	private Label? _words; // Slice 801: the update words on the cover of a book whose sound only a newer app can take
	private bool _shaking;

	public ArrivingCover()
	{
		Live.Watch(this);
		BindingContextChanged += (_, _) => Refresh();
	}

	/// <summary>The cover's own corner (the page resource <c>TileCoverRadius</c>): the dark part ends where the cover does.</summary>
	public CornerRadius Corner
	{
		get => (CornerRadius)GetValue(CornerProperty);
		set => SetValue(CornerProperty, value);
	}

	/// <summary>The book's percent or state changed: its cover redraws itself.</summary>
	public static void RefreshBook(string bookId)
	{
		foreach (ArrivingCover cover in Live.Of(bookId))
		{
			cover.Refresh();
		}
	}

	/// <summary>The shelf is watched again: every cover shows where its book stands now.</summary>
	public static void RefreshAll() => Live.RedrawAll();

	/// <summary>A tap on a book that is not ready: a small shake of its cover, nothing else.</summary>
	public static void Shake(string bookId)
	{
		foreach (ArrivingCover cover in Live.Of(bookId))
		{
			BackgroundWork.Run(Sirous.Reading.Application.Usage.FallbackArea.Ui, cover.ShakeAsync, Sirous.Reading.Application.Usage.FallbackReason.TapFailed);
		}
	}

	private void Refresh()
	{
		if (BindingContext is not StoryTile { IsDarkCover: true, Story.SourceId: { } bookId } tile)
		{
			Clear();
			return;
		}

		ArrivingBook? queued = IPlatformApplication.Current?.Services.GetService<StoreClient>()?.Background.ArrivalOf(bookId);
		var closed = queued is null ? IPlatformApplication.Current?.Services.GetService<ShelfAudioPacks>()?.ClosedCoverOf(bookId) : null; // Slice 801: a shelf book the door keeps closed wears the same dark cover
		ArrivingBook? book = queued ?? closed?.Cover;
		bool newerApp = closed?.Reason == BookDoorReason.NewerApp;
		Build();
		_clock.Percent = book?.Percent ?? CoverProgress.Full; // out of the queue: its own tile takes this place in a moment
		_face!.Invalidate();
		bool failed = book?.State == QueuedBookState.Failed;
		ShowOnly(_words!, newerApp); // Slice 801: the sound exists only for a newer app: the cover says so, in the words of the update page
		ShowOnly(_badge!, failed);
		string spoken = newerApp ? $"{tile.Title}. {AppResources.Update_Title}"
			: failed ? AppResources.Format(AppResources.Shelf_DownloadFailed_A11y, tile.Title) : AppResources.Format(AppResources.Shelf_Downloading_A11y, tile.Title, _clock.Percent);
		SemanticProperties.SetDescription(_face, spoken); // Slice 832: on the dark face, not on this grid: a cover that is one spoken element hides the badge inside it from VoiceOver
		LogState(bookId, book?.State.ToString() ?? "Landed", closed?.Reason);
		LogAccessibility(bookId, failed);
		LogSize(bookId);
	}

	// Slice 832 item 3: the laid-out height of the picture's cover (this grid's parent) and of the dark part, so the simulator run can compare them (the dark part was about 18 pt taller on some iOS covers).
	private void LogSize(string bookId)
	{
#if DEBUG
		Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(400), () =>
		{
			if (_face is { } face && Parent is VisualElement cover)
			{
				Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[CoverSize] id={bookId} cover={cover.Height:0.#} dark={face.Height:0.#}");
			}
		});
#endif
	}

	/// <summary>Slice 832 item 3: this layer never asks the shared cell for height (on iOS a child's own desired height made the cell, and so the dark part, taller than the picture); it fills whatever the picture's cover decides.</summary>
	protected override Size MeasureOverride(double widthConstraint, double heightConstraint)
	{
		Size measured = base.MeasureOverride(widthConstraint, heightConstraint);
		return new Size(measured.Width, 0);
	}

	// Slice 832 item 1: says, once the platform views exist, whether the cover and its "Try again" badge are each their own VoiceOver element and whether the badge sits inside the cover's view.
	private void LogAccessibility(string bookId, bool failed)
	{
#if DEBUG && IOS
		Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(400), () =>
		{
			if (Handler?.PlatformView is not UIKit.UIView coverView)
			{
				return;
			}

			UIKit.UIView? badgeView = _badge?.Handler?.PlatformView as UIKit.UIView;
			string retry = badgeView is null ? "none" : badgeView.IsAccessibilityElement.ToString();
			string inside = badgeView is not null && badgeView.IsDescendantOfView(coverView) ? "True" : "False";
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[CoverA11y] id={bookId} failed={failed} cover={coverView.IsAccessibilityElement} retry={retry} retryInside={inside}");
		});
#endif
	}

	// Slice 801: in the cover only while it shows. On iOS a hidden view stays in the accessibility tree, so VoiceOver (and a simulator flow's tap) found "Try again" on every dark cover.
	private void ShowOnly(View view, bool shown)
	{
		if (shown == Children.Contains(view))
		{
			return;
		}

		if (shown)
		{
			Children.Add(view);
		}
		else
		{
			Children.Remove(view);
		}
	}

	private void Clear()
	{
		if (_face is null)
		{
			return;
		}

		SemanticProperties.SetDescription(_face, null);
		Children.Clear();
		_face = null;
		_badge = null;
		_words = null;
	}

	private void Build()
	{
		if (_face is not null)
		{
			return;
		}

		_face = new FaceView { Drawable = _clock, InputTransparent = true, BackgroundColor = Colors.Transparent };
		_badge = RetryBadge();
		_words = NewUpdateWords(AppResources.Update_Title);
		Children.Add(_face); // the words and the badge join only while they show (ShowOnly)
	}

	/// <summary>The dark layer's colour, which a store card's cover wears too (Slice 806 D3).</summary>
	internal static Color DarkLayer { get; } = Color.FromArgb("#C1121212");

	/// <summary>The update words over a dark cover: the shelf's (Slice 801) and a store card's (Slice 806 D3) are this one label, each with its own <paramref name="words"/>.</summary>
	internal static Label NewUpdateWords(string words) => new()
	{
		Text = words,
		TextColor = Colors.White,
		FontSize = 13,
		HorizontalTextAlignment = TextAlignment.Center,
		HorizontalOptions = LayoutOptions.Fill,
		VerticalOptions = LayoutOptions.Center,
		Margin = new Thickness(10, 0),
		InputTransparent = true,
		FlowDirection = UiFlow.ForText(words),
	};

	private Border RetryBadge()
	{
		var badge = new Border
		{
			AutomationId = "CoverRetry",
			WidthRequest = BadgeSize,
			HeightRequest = BadgeSize,
			BackgroundColor = Colors.White,
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = BadgeSize / 2 },
			HorizontalOptions = LayoutOptions.Center,
			VerticalOptions = LayoutOptions.Center,
			Content = new IconView { Kind = IconKind.Retry, Color = FailInk, Size = BadgeIcon, StrokeWidth = BadgeStroke, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center },
		};
		SemanticProperties.SetDescription(badge, AppResources.Store_TryAgain);
		Taps.AddTap(badge, RetryAsync, UiControls.CoverRetry);
		return badge;
	}

	/// <summary>The tap being handled was on a retry badge (some heads also hand it to the cover under the badge).</summary>
	public static bool JustRetried => Environment.TickCount64 < _retriedUntil;

	private static long _retriedUntil;

	private Task RetryAsync()
	{
		_retriedUntil = Environment.TickCount64 + OneTapMs;
		if ((BindingContext as StoryTile)?.Story.SourceId is { } bookId)
		{
			LogRetry(bookId);
			IPlatformApplication.Current?.Services.GetService<StoreClient>()?.Background.Retry(bookId);
			if (IPlatformApplication.Current?.Services.GetService<ShelfAudioPacks>() is { } packs && packs.ClosedCoverOf(bookId) is not null)
			{
				ShowOnly(_badge!, false); // Slice 801: the tap shows at once; taken away before the ask, so an ask that ends at once (no internet) draws the badge back
				packs.AskForSound(bookId, packs.OpeningLanguage(bookId)); // Slice 801: the retry badge of a closed shelf book asks for its sound again
			}
		}

		return Task.CompletedTask;
	}

	private void ApplyCorner(CornerRadius corner)
	{
		_clock.Corner = (float)corner.TopLeft;
		_face?.Invalidate();
	}

	private async Task ShakeAsync()
	{
		if (_shaking || Parent is not View cover)
		{
			return;
		}

		_shaking = true;
		try
		{
			foreach (double x in ShakeSteps)
			{
				await cover.TranslateToAsync(x, 0, ShakeStepMs, Easing.SinInOut);
			}
		}
		finally
		{
			cover.TranslationX = 0;
			_shaking = false;
		}
	}

	// Slice 801: tells a tap that never reached the badge from a retry that failed again.
	private static void LogRetry(string bookId)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[CoverRetry] tapped id={bookId}");
#endif
	}

	// Slice 801: a cover of a closed shelf book names why it is closed (offline and failed look the same); a queued book's line has no reason.
	private void LogState(string bookId, string state, BookDoorReason? reason)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[ShelfArriving] id={bookId} state={state} percent={_clock.Percent}{(reason is { } why ? $" reason={BookDoor.Word(why)}" : string.Empty)}");
#endif
	}

	/// <summary>Slice 832 item 3: the dark face asks for no size (as <c>SentenceMarkerView</c> does). An iOS view answers a measure with the frame it already has, which kept the grid's star row at that height, so the face stayed taller than the picture; Fill still stretches it over the cover.</summary>
	private sealed class FaceView : GraphicsView
	{
		protected override Size MeasureOverride(double widthConstraint, double heightConstraint)
		{
			base.MeasureOverride(widthConstraint, heightConstraint); // the platform view is still measured, as WinUI expects before an arrange
			return Size.Zero;
		}
	}

	// The mock darkens the cover itself (brightness .35, saturate .7). No head can filter a picture live, so the dark part is a near-black layer that lets the same share of the picture's light through.
	private sealed class ClockDrawable : IDrawable
	{
		public int Percent { get; set; }

		public float Corner { get; set; } = 16;

		public void Draw(ICanvas canvas, RectF dirtyRect)
		{
			IReadOnlyList<(double X, double Y)> dark = CoverProgress.DarkPart(Percent, dirtyRect.Width, dirtyRect.Height);
			if (dark.Count == 0)
			{
				return;
			}

			canvas.SaveState();
			var cover = new PathF();
			cover.AppendRoundedRectangle(dirtyRect, Corner);
			canvas.ClipPath(cover);
			canvas.FillColor = DarkLayer;
			canvas.FillPath(PathOf(dark, dirtyRect));
			canvas.RestoreState();
		}

		private static PathF PathOf(IReadOnlyList<(double X, double Y)> points, RectF bounds)
		{
			var path = new PathF();
			path.MoveTo(bounds.X + (float)points[0].X, bounds.Y + (float)points[0].Y);
			foreach ((double x, double y) in points.Skip(1))
			{
				path.LineTo(bounds.X + (float)x, bounds.Y + (float)y);
			}

			path.Close();
			return path;
		}
	}
}
