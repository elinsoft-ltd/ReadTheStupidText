using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// Slice 830 D1: the gallery's invisible title sample. On Windows MAUI turns <see cref="Label.LineHeight"/> into a fixed number of pixels from the font size at that moment and a later
/// <see cref="Label.FontSize"/> change does not redo it, so the sample kept the XAML default's 17.5 a line while the titles drew 20. The line height is applied again whenever the size changes
/// and when the handler arrives, and the box is never lower than <see cref="ShelfTitleRules.MinTitleBox"/>. It changes only its own values, never children, so it is safe inside a layout pass, and
/// it depends only on its size and text, so it cannot loop.
/// </summary>
internal sealed class TitleProbeLabel : Label
{
	public TitleProbeLabel() => HandlerChanged += (_, _) => Refresh();

	protected override void OnPropertyChanged(string? propertyName = null)
	{
		base.OnPropertyChanged(propertyName);
		if (propertyName is nameof(FontSize) or nameof(Text))
		{
			Refresh();
		}
	}

	private void Refresh()
	{
		Handler?.UpdateValue(nameof(LineHeight)); // the line height is worked out again from the size set now (Windows)
		int lines = Math.Max(1, (Text ?? "").Split('\n').Length);
		double box = ShelfTitleRules.MinTitleBox(FontSize, lines);
		if (Math.Abs(MinimumHeightRequest - box) > 0.01)
		{
			MinimumHeightRequest = box;
		}

#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Titles] size={FontSize:0.#} lines={lines} scale={DesktopTips.TextScale:0.##} probe={Height:0.#} box={box:0.#}");
#endif
	}
}
