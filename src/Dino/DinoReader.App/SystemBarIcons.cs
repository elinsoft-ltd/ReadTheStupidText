using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// Picks the status and navigation bar icon colour from the page background actually drawn under
/// the bars (Dino's cream and sand pages versus the bedtime palette), not from the system night
/// mode: only the reading screen follows the phone's dark mode. Android's MainActivity supplies
/// <see cref="Applier"/>; other platforms leave it null.
/// </summary>
internal static partial class SystemBarIcons
{
	private static bool? _darkIcons;
	private static bool _darkNavigation;

	/// <summary>Called with whether the status bar's icons and the navigation bar's icons should be dark (what is behind them is light).</summary>
	public static Action<bool, bool>? Applier { get; set; }

	/// <summary>Follows <paramref name="page"/>'s background, and for the status bar the picture under it when there is one; the gate (a scrim over the previous page) keeps the current icons.</summary>
	public static void ForPage(Page page)
	{
		if (page is GatePage || BackgroundOf(page) is not { } background)
		{
			return;
		}

		double? picture = (page as IPictureUnderStatusBar)?.PictureLuminance;
		double luminance = StatusBarIcons.RelativeLuminance(background.Red, background.Green, background.Blue);
		bool ink = page is IInkUnderStatusBar { InkUnderStatusBar: true };
		_darkIcons = StatusBarIcons.UseDarkIcons(ink, StatusBarIcons.IsLight(picture ?? luminance));
		_darkNavigation = picture is not null || _darkIcons.Value; // under a picture page the home bar lies on its light cream (Slice 794)
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[StatusBar] page={page.GetType().Name} bg={HexOf(background)} flag={ink} darkIcons={_darkIcons}"); // one line per apply: Slice 349's flow asserts the whole line (RTST-TEST tag)
		if (picture is { } under)
		{
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write(FormattableString.Invariant($"[StatusBar] picture luminance={under:0.000}"));
		}
#endif
		Reapply();
	}

	private static string HexOf(Color color) =>
		$"#{(int)Math.Round(color.Red * 255):X2}{(int)Math.Round(color.Green * 255):X2}{(int)Math.Round(color.Blue * 255):X2}";

	private static Color? BackgroundOf(Page page) =>
		page.BackgroundColor ?? (page.Background as SolidColorBrush)?.Color;

	/// <summary>Applies the last choice again, for when the system reset the bars (a UI mode change).</summary>
	public static void Reapply()
	{
		if (_darkIcons is { } dark)
		{
			Applier?.Invoke(dark, _darkNavigation);
			ApplyPlatform(dark);
		}
	}

	/// <summary>The iOS twin of <see cref="Applier"/> (Platforms/iOS; its home bar picks its own colour); other platforms do nothing.</summary>
	static partial void ApplyPlatform(bool darkIcons);
}

/// <summary>A page whose header is ink under the status bar (the grown-ups' corner on a phone held upright): its icons are light whatever its own background is.</summary>
internal interface IInkUnderStatusBar
{
	bool InkUnderStatusBar { get; }
}

/// <summary>A page that can show a picture under the status bar (Slice 794, the end page of a free preview): its icons follow that picture, not the page's colour.</summary>
internal interface IPictureUnderStatusBar
{
	/// <summary>The relative luminance of the picture behind the bar; null when no picture is there.</summary>
	double? PictureLuminance { get; }
}
