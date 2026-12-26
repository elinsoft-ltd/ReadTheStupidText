using DinoReader.Core;
using Microsoft.Maui.Controls.Shapes;

namespace DinoReader;

/// <summary>
/// Slice 698 B4 (boards 6 and 7): the free preview's two-way language switch on the picture, top-right: a white 94% pill (padding 4, radius 22) with one segment per language, 36 high, a 24 dp flag and the language's own name
/// (14/600); the chosen one is filled brand colour with white text. A tap calls <c>picked</c> with the language; the page decides whether it is kept (the sound must load first) and calls <see cref="Select"/>.
/// </summary>
public sealed class PreviewLanguageSwitch : Border
{
	private const double PillPadding = 4;
	private const double PillRadius = 22;
	private const double SegmentHeight = 36;
	private const double SegmentRadius = 18;
	private const double FlagSize = 24;
	private const double NameSize = 14;
	private const float PillAlpha = 0.94f;
	private static readonly Color Selected = Color.FromArgb("#5B57E8");

	private readonly List<(string Language, Border Segment, Label Name)> _segments = [];

	public PreviewLanguageSwitch(IReadOnlyList<string> languages, Func<string, Task> picked)
	{
		AutomationId = "ReadingPreviewLanguage";
		Padding = PillPadding;
		BackgroundColor = Colors.White.WithAlpha(PillAlpha);
		StrokeThickness = 0;
		StrokeShape = new RoundRectangle { CornerRadius = PillRadius };
		HorizontalOptions = LayoutOptions.End;
		VerticalOptions = LayoutOptions.Start;
		var row = new HorizontalStackLayout { Spacing = 0 };
		foreach (string language in languages)
		{
			row.Children.Add(Segment(language, picked));
		}

		Content = row;
	}

	private Border Segment(string language, Func<string, Task> picked)
	{
		string name = LanguageNames.NativeName(language);
		var label = new Label { Text = name, FontSize = NameSize, FontAttributes = FontAttributes.Bold, FontFamily = DinoFonts.ForText(name, DinoFonts.Ui), VerticalOptions = LayoutOptions.Center };
		DinoFonts.ApplyBold(label);
		var segment = new Border
		{
			HeightRequest = SegmentHeight,
			Padding = new Thickness(6, 0, 12, 0),
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = SegmentRadius },
			AutomationId = $"ReadingPreviewLanguage_{language}",
			Content = new HorizontalStackLayout
			{
				Spacing = 6,
				VerticalOptions = LayoutOptions.Center,
				Children = { new FlagRing(language, FlagSize, 1.5, Colors.Transparent), label },
			},
		};
		SemanticProperties.SetDescription(segment, name);
		Taps.AddLanguageTap(segment, () => picked(language)); // the page counts the choice once as the language tap; never a grown-up tap (Slice 418 decision 13)
		_segments.Add((language, segment, label));
		return segment;
	}

	/// <summary>Fills the segment of <paramref name="language"/> and leaves the others clear.</summary>
	public void Select(string language)
	{
		foreach ((string code, Border segment, Label name) in _segments)
		{
			bool on = code == language;
			segment.BackgroundColor = on ? Selected : Colors.Transparent;
			name.TextColor = on ? Colors.White : DinoTokens.Get(DinoTokens.Ink);
		}
	}
}
