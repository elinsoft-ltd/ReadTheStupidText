using DinoReader.Core;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Layouts;

namespace DinoReader;

/// <summary>
/// Slice 818: a centred, wrapping caption whose key is its own bordered cap (a Border with a Label) standing where the translation puts it, in left-to-right and right-to-left
/// sentences. A filled text Span drew its background away from its word in a right-to-left line on Windows. The words are laid out by <see cref="CaptionLinesLayout"/>; a screen reader
/// gets the whole sentence as one description.
/// </summary>
public sealed class CaptionHint : ContentView
{
	private const double KeyCapFont = 13;
	private const double KeyCapRadius = 6;
	private const double KeyCapBorder = 1;
	private const double WordGap = 2; // half of the space between two runs, on each side
	private const double KeyCapPaddingAcross = 7;
	private const double KeyCapPaddingDown = 1;
	private const string KeyCapEdge = "#e2dacb";
	private static readonly Color KeyCapFill = Colors.White;

	private readonly CaptionLinesLayout _lines = new() { FlowDirection = UiFlow.Screen };

	public static readonly BindableProperty FontSizeProperty = BindableProperty.Create(nameof(FontSize), typeof(double), typeof(CaptionHint), 15d);
	public static readonly BindableProperty TextColorProperty = BindableProperty.Create(nameof(TextColor), typeof(Color), typeof(CaptionHint), Colors.Black);

	private string _caption = string.Empty;
	private string _key = string.Empty;
	private double _lineHeight = -1;
	private bool _rtl;

	public double FontSize
	{
		get => (double)GetValue(FontSizeProperty);
		set => SetValue(FontSizeProperty, value);
	}

	public Color TextColor
	{
		get => (Color)GetValue(TextColorProperty);
		set => SetValue(TextColorProperty, value);
	}

	/// <summary>The line height multiple of the words (the same meaning as a Label's); set before or after the text.</summary>
	public double LineHeight
	{
		get => _lineHeight;
		set
		{
			_lineHeight = value;
			Rebuild();
		}
	}

	/// <summary>Shows the caption with <paramref name="key"/> drawn as a key cap; a caption without the key shows as plain text.</summary>
	public void ShowCaption(string caption, string key)
	{
		_caption = caption;
		_key = key;
		Rebuild();
	}

	/// <summary>Shows plain text, with no cap.</summary>
	public void ShowPlain(string text) => ShowCaption(text, string.Empty);

	private void Rebuild()
	{
		_lines.Children.Clear();
		// The line takes its direction from its own text, as every text element does (Slice 96). The layouts stay left to right (UiFlow.Screen) and a right-to-left caption has its runs
		// placed from the right and the pieces inside each run reversed, so the order never depends on how a platform treats FlowDirection.
		_rtl = UiFlow.ForText(_caption) == FlowDirection.RightToLeft;
		_lines.RightToLeft = _rtl;
		CaptionParts parts = CaptionParts.Split(_caption, _key);
		if (parts.Key.Length == 0)
		{
			Content = Plain(_caption);
		}
		else
		{
			foreach (IReadOnlyList<CaptionPiece> run in parts.Runs())
			{
				_lines.Children.Add(Run(run));
			}

			Content = _lines;
		}

		SemanticProperties.SetDescription(this, _caption); // one whole sentence for a screen reader
	}

	private View Run(IReadOnlyList<CaptionPiece> run)
	{
		// A run whose edge touches the next one with no space in the translation (Japanese, Chinese) gets no gap: a space is never added.
		double gap = run.Any(piece => piece.Touching) ? 0 : WordGap;
		var row = new HorizontalStackLayout { Spacing = 0, Padding = new Thickness(gap, 0), FlowDirection = UiFlow.Screen };
		foreach (CaptionPiece piece in _rtl ? run.Reverse() : run)
		{
			row.Children.Add(piece.IsKey ? Cap(piece.Text) : Word(piece.Text));
		}

		AutomationProperties.SetIsInAccessibleTree(row, false);
		return row;
	}

	private Label Plain(string text)
	{
		Label label = Word(text);
		label.HorizontalTextAlignment = TextAlignment.Center;
		label.LineBreakMode = LineBreakMode.WordWrap;
		label.HorizontalOptions = LayoutOptions.Fill;
		return label;
	}

	private Label Word(string text)
	{
		var label = new Label { Text = text, FontSize = FontSize, TextColor = TextColor, VerticalTextAlignment = TextAlignment.Center };
		if (_lineHeight > 0)
		{
			label.LineHeight = _lineHeight;
		}

		AutomationProperties.SetIsInAccessibleTree(label, false);
		return label;
	}

	private static Border Cap(string key)
	{
		var label = new Label { Text = key, FontSize = KeyCapFont, FontAttributes = FontAttributes.Bold, TextColor = DinoTokens.Get(DinoTokens.Ink), VerticalTextAlignment = TextAlignment.Center };
		var cap = new Border
		{
			Content = label,
			BackgroundColor = KeyCapFill,
			Stroke = Color.FromArgb(KeyCapEdge),
			StrokeThickness = KeyCapBorder,
			StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(KeyCapRadius) },
			Padding = new Thickness(KeyCapPaddingAcross, KeyCapPaddingDown),
			VerticalOptions = LayoutOptions.Center,
		};
		AutomationProperties.SetIsInAccessibleTree(cap, false);
		AutomationProperties.SetIsInAccessibleTree(label, false);
		return cap;
	}
}

/// <summary>
/// The runs of a caption in centred lines, as high as those lines and no higher (Slice 818). Not a FlexLayout: inside a ScrollView that does not scroll MAUI measures with an endless width,
/// which a wrapping FlexLayout takes as no width at all, so it asked for one line per word and kept that height.
/// </summary>
internal sealed class CaptionLinesLayout : Layout
{
	public bool RightToLeft { get; set; }

	protected override ILayoutManager CreateLayoutManager() => new Manager(this);

	private sealed class Manager(CaptionLinesLayout layout) : ILayoutManager
	{
		public Size Measure(double widthConstraint, double heightConstraint)
		{
			foreach (IView run in layout)
			{
				run.Measure(double.PositiveInfinity, double.PositiveInfinity);
			}

			CaptionLines lines = Pack(widthConstraint);
			return new Size(lines.Width, lines.Height); // whatever height is offered
		}

		public Size ArrangeChildren(Rect bounds)
		{
			CaptionLines lines = Pack(bounds.Width);
			for (int i = 0; i < layout.Count; i++)
			{
				CaptionSpot spot = lines.Spots[i];
				layout[i].Arrange(new Rect(new Point(bounds.X + spot.X, bounds.Y + spot.Y), layout[i].DesiredSize));
			}

			return bounds.Size;
		}

		private CaptionLines Pack(double width) =>
			CaptionLines.Pack([.. layout.Select(run => new CaptionRunSize(run.DesiredSize.Width, run.DesiredSize.Height))], width, layout.RightToLeft);
	}
}
