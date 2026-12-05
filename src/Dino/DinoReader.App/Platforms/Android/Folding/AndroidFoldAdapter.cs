using Android.App;
using Android.Content.Res;
using AndroidX.Core.Content;
using AndroidX.Core.Util;
using AndroidX.Window.Java.Layout;
using AndroidX.Window.Layout;
using DinoReader.Core;
using Microsoft.Maui.Storage;

namespace DinoReader.Folding;

/// <summary>
/// Slice 403 item 2: Jetpack WindowManager tells <see cref="FoldState"/> where the fold is. A foldable's inner screen reports a FoldingFeature (its bounds are the hinge); the cover reports none, so the
/// device is remembered once a fold was seen (<see cref="SeenKey"/>) and a later window with no fold is its outer screen. A phone or tablet never reports one and stays <see cref="FoldScreen.None"/>.
/// Debug log lines: <c>[Fold] state</c> on every change.
/// </summary>
internal sealed class AndroidFoldAdapter : Java.Lang.Object, IConsumer
{
	public const string SeenKey = "dino.fold.seen";

	private readonly Activity _activity;
	private readonly WindowInfoTrackerCallbackAdapter _adapter;

	public AndroidFoldAdapter(Activity activity)
	{
		_activity = activity;
		_adapter = new WindowInfoTrackerCallbackAdapter(WindowInfoTracker.Companion.GetOrCreate(activity));
	}

	public void Start() => _adapter.AddWindowLayoutInfoListener(_activity, ContextCompat.GetMainExecutor(_activity)!, this);

	public void Stop() => _adapter.RemoveWindowLayoutInfoListener(this);

	// IConsumer's one method; the generic type is erased, so the value is cast.
	public void Accept(Java.Lang.Object? value)
	{
		if (value is WindowLayoutInfo info)
		{
			Apply(info);
		}
	}

	/// <summary>
	/// The activity's configuration changed (a fold or unfold, a resize): the cached window layout is classified again against the new size. WindowManager's callback and this one are not ordered, so the
	/// size the activity reported last is kept and used by both, and whichever runs second sees the right size (review 1 #5).
	/// </summary>
	public void OnConfigurationChanged(Configuration config)
	{
		_size = (config.ScreenWidthDp, config.ScreenHeightDp);
		if (_info is not null && !FoldLayout.AndroidLayoutIsStale(config.ScreenWidthDp, _info.DisplayFeatures.OfType<IFoldingFeature>().Any()))
		{
			Apply(_info); // review 2 #3: a wide window with a no-fold layout waits for WindowManager's own callback instead of publishing a wide outer screen
		}
	}

	private WindowLayoutInfo? _info;
	private (double Width, double Height)? _size;
	private bool _reported;

	// A device that never reported a fold is FoldScreen.None, which is also the start state: it is written on the first emission only, so a later one (resume, multi-window, a configuration change)
	// never overwrites what the Debug fold-state hook set on a plain-screen emulator (review 1 #10). A foldable's very first launch on its cover is None until it was unfolded once: nothing tells it apart before.
	private void SetNoneOnce()
	{
		if (_reported)
		{
			return;
		}

		_reported = true;
		FoldState.Set(FoldScreen.None, null);
	}

	private void Apply(WindowLayoutInfo info)
	{
		_info = info;
		double density = _activity.Resources?.DisplayMetrics?.Density ?? 1;
		double width = _size?.Width ?? _activity.Resources?.Configuration?.ScreenWidthDp ?? 0;
		double height = _size?.Height ?? _activity.Resources?.Configuration?.ScreenHeightDp ?? 0;
		IFoldingFeature? fold = info.DisplayFeatures.OfType<IFoldingFeature>().FirstOrDefault();
		bool seen = Preferences.Default.Get(SeenKey, false);
		if (fold is null && !seen)
		{
			SetNoneOnce();
			return;
		}

		if (fold is not null && !seen)
		{
			Preferences.Default.Set(SeenKey, true);
		}

		FoldScreen screen = FoldLayout.AndroidScreenOf(width, height, fold is not null);
		FoldGutter? gutter = fold is null || fold.Orientation != FoldingFeatureOrientation.Vertical
			? null
			: new FoldGutter((fold.Bounds.CenterX()) / density, fold.Bounds.Width() / density);
		_reported = true;
		FoldState.Set(screen, gutter);
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Fold] state device={screen.Device} inner={screen.IsInner} gutter={(gutter is { } g ? $"{g.X:0.#}/{g.Width:0.#}" : "none")}");
#endif
	}
}
