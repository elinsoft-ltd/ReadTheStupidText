using DinoReader.Resources.Strings;
using MainThreadSpans = DinoReader.Testing.MainThreadSpans; // Slice 601: Debug-only spans for the stall lines (a no-op in Release)

namespace DinoReader;

public partial class StoryCover : ContentView
{
	private const double DefaultShadowDepth = 4;

	/// <summary>How far down the cover's hard shadow falls, in dp: 4, and 5 on a tablet held upright (kids' shelf mock KT1). The gallery sets the page resource <c>TileShadowOffset</c> and the tile binds it here.</summary>
	public static readonly BindableProperty ShadowDepthProperty = BindableProperty.Create(
		nameof(ShadowDepth), typeof(double), typeof(StoryCover), DefaultShadowDepth, propertyChanged: (cover, _, depth) => ((StoryCover)cover).ApplyDepth((double)depth));

	private const int WaitShownAfterMs = 500;
	private IDispatcherTimer? _waitTimer;
	private long _loadStartedMs;

	public StoryCover()
	{
		using var span = MainThreadSpans.Measure("StoryCover.Ctor"); // Slice 601: counts the tile views made, shown on a stall line
		InitializeComponent();
		CoverPicture.PropertyChanged += OnPictureChanged;
#if DEBUG
		BindingContextChanged += (_, _) =>
		{
			using var bound = MainThreadSpans.Measure("Tile.Bound"); // Slice 601: counts the tiles bound (a cell reused for another tile counts again); not attached in Release
		};
#endif
		HandlerChanged += (_, _) =>
		{
			if (Handler is null)
			{
				StopWaitTimer(); // a cover that left the tree must not wake its spinner 500 ms later
			}
		};
	}

	/// <summary>Loads the cover picture again, at the size the cover has now (the platform loader decodes to the view's size; a resized tile would otherwise keep the old, blurred decode).</summary>
	public void ReloadPicture()
	{
		object? context = BindingContext;
		BindingContext = null;
		BindingContext = context;
	}

	/// <summary>Slice 624 item 1 (the Debug <c>reorder-perf</c> hook; both false in the app as shipped): takes the hard shadow and/or the rounded clip off this cover, so a device run can measure what they cost.</summary>
	public void DropEffectsForMeasuring(bool dropShadow, bool dropClip)
	{
		if (!dropShadow && !dropClip)
		{
			return;
		}

		var border = (Border)((AspectRatioView)Content).Content!;
		if (dropShadow)
		{
			border.Shadow = null!; // MAUI accepts a cleared shadow; the property is just not annotated nullable
		}

		if (dropClip)
		{
			border.StrokeShape = new Microsoft.Maui.Controls.Shapes.Rectangle(); // square corners: the platform clips to the shape, so no rounded clip
		}
	}

	private void StopWaitTimer()
	{
		_waitTimer?.Stop();
		_waitTimer = null;
	}

	private void OnPictureChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
	{
		using var span = MainThreadSpans.Measure(nameof(OnPictureChanged));
		if (e.PropertyName != Image.IsLoadingProperty.PropertyName)
		{
			return;
		}

		if (CoverPicture.IsLoading)
		{
			BeginWait();
		}
		else
		{
			EndWait();
		}
	}

	private void BeginWait()
	{
		_loadStartedMs = Environment.TickCount64;
		_waitTimer?.Stop();
		IDispatcherTimer timer = Dispatcher.CreateTimer();
		timer.Interval = TimeSpan.FromMilliseconds(WaitShownAfterMs);
		timer.IsRepeating = false;
		timer.Tick += (_, _) =>
		{
			timer.Stop();
			if (CoverPicture.IsLoading)
			{
				SemanticProperties.SetDescription(CoverWait, AppResources.Cover_Waiting); // what the spinner waits for, read by a screen reader (Slice 382)
				CoverWait.IsVisible = true;
				CoverWait.IsRunning = true;
			}
		};
		_waitTimer = timer;
		timer.Start();
	}

	private void EndWait()
	{
		StopWaitTimer();
		bool waited = CoverWait.IsVisible;
		CoverWait.IsRunning = false;
		CoverWait.IsVisible = false;
		if (CoverPicture.Source is not null)
		{
			LogShown(waited); // a cleared source is not a shown picture
		}
	}

	[System.Diagnostics.Conditional("DEBUG")]
	private void LogShown(bool waited)
	{
#if DEBUG
		string id = (BindingContext as StoryTile)?.Story.Id ?? "?";
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Cover] shown {id} in {Environment.TickCount64 - _loadStartedMs} ms waited={waited}"); // Slice 382: the shelf-reorder flow reads how long a cover took
#endif
	}

	public double ShadowDepth
	{
		get => (double)GetValue(ShadowDepthProperty);
		set => SetValue(ShadowDepthProperty, value);
	}

	private void ApplyDepth(double depth)
	{
		using var span = MainThreadSpans.Measure(nameof(ApplyDepth)); // Slice 601: Debug-only stall span
		CoverShadow.Offset = new Point(0, depth);
	}
}
