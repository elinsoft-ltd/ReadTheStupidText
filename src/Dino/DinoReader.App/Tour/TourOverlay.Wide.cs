using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;

namespace DinoReader;

// Slice 701 part E: the layer on Windows (boards win_T1 to win_T5, the phone's pop-up beside the rail or under its target) and on an open foldable (boards duo_T1 to duo_T5, a bigger card on the other screen with a five-step bar and up to
// three rows). Where the parts stand is Core's TourWideLayout; the phone's and the iPad's layer never builds or changes anything here.
internal sealed partial class TourOverlay
{
	private const double PairedCorner = 22;
	private const double PairedSidePadding = 22;
	private const double PairedTopPadding = 20;
	private const double PairedSpacing = 10;
	private const double PairedTitleSize = 22;
	private const double PairedHintTop = 2;
	private const double HintTop = 4;
	private const int StepBarPlace = 0;
	private const int RowsPlace = 3; // under the bar, the title and the body, over the hint

	private bool _hasPointer = true; // false for the card on the other screen, which points at nothing
	private TourLook _look = TourLook.Phone;
	private TourStepBar? _stepBar;
	private TourCardRows? _rows;
	private string? _rowsFitted; // the words, width and room the rows' second lines were last judged for

	private VerticalStackLayout CardStack => (VerticalStackLayout)_card.Content!;

	// Gives the card the look of the window it stands in. Changed only when the look or the step did, so a repeat pass lays nothing out again.
	private TourStage Dress(TourStep step)
	{
		TourStage stage = TourWideLayout.StageOf(step, DesktopTips.IsWindows, FoldState.Screen, Width, Height, FoldState.Gutter, CornerLayout.NarrowRail + SideInsets.Of(this).Left);
		bool paired = stage.Look == TourLook.Paired;
		if (stage.Look != _look)
		{
			_look = stage.Look;
			StyleCard(paired);
		}

		if (paired)
		{
			_stepBar!.Show(TourSteps.NumberOf(step));
			_rows!.Show(step);
		}

		return stage;
	}

	private void StyleCard(bool paired)
	{
		if (paired && _stepBar is null)
		{
			CardStack.Insert(StepBarPlace, _stepBar = new TourStepBar());
			CardStack.Insert(RowsPlace, _rows = new TourCardRows());
		}

		if (_stepBar is not null && _rows is not null)
		{
			_stepBar.IsVisible = paired;
			_rows.IsVisible = paired && _rows.Count > 0;
		}

		CardStack.Spacing = paired ? PairedSpacing : CardSpacing;
		_card.Padding = paired ? new Thickness(PairedSidePadding, PairedTopPadding) : new Thickness(CardSidePadding, CardTopPadding);
		_card.StrokeShape = new RoundRectangle { CornerRadius = paired ? PairedCorner : CardCorner };
		_title.FontSize = paired ? PairedTitleSize : TitleSize;
		_hint.Margin = new Thickness(0, paired ? PairedHintTop : HintTop, 0, 0);
	}

	// Large text or a short screen: the rows keep their titles and leave out their second lines, so nothing of the card is cut off.
	private double FitRows(TourStage stage, double cardWidth, double cardHeight)
	{
		if (stage.Look != TourLook.Paired)
		{
			return cardHeight;
		}

		double room = TourWideLayout.PairedRoom(stage);
		string judged = $"{stage.Step}|{_title.Text}|{cardWidth}|{room}";
		if (_rowsFitted != judged)
		{
			_rowsFitted = judged;
			_rows!.ShowLines(true);
			cardHeight = _card.Measure(cardWidth, double.PositiveInfinity).Height;
		}

		if (cardHeight <= room)
		{
			return cardHeight;
		}

		_rows!.ShowLines(false);
		return _card.Measure(cardWidth, double.PositiveInfinity).Height;
	}

	/// <summary>The words of the card on an open foldable (boards duo_T1 to duo_T5); the titles are the phone's.</summary>
	internal static (string Title, string Body, string? Hint) PairedWordsOf(TourStep step) => step switch
	{
		TourStep.FreeBook => (AppResources.Tour_T1_Title, AppResources.Tour_T1_Body, AppResources.TourWide_T1_Hint),
		TourStep.BookMenu => (AppResources.Tour_T2_Title, AppResources.TourWide_T2_Body, AppResources.TourWide_T2_Hint),
		TourStep.Playlists => (AppResources.Playlists_Title, AppResources.TourWide_T3_Body, AppResources.Tour_T3_Hint),
		TourStep.Settings => (AppResources.Settings_Title, AppResources.TourWide_T4_Body, AppResources.Tour_T4_Hint),
		_ => (AppResources.Tour_T5_Title, AppResources.TourWide_T5_Body, AppResources.Tour_T5_Hint),
	};

#if DEBUG
#if DEBUG
	private string? _placedLine; // the last "[Tour] placed" line: one per change, not one per look
#endif

	// For the flows and a person with a log: which look was drawn, and where the ring and the pop-up stand.
	// Debug builds only, as the other test-hook log markers: a release build records nothing, so it builds no line on a layout pass (Slice 750 Q1).
	private void LogPlaced(TourStage stage, TourLayout layout)
	{
#if DEBUG
		string line = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"placed step={TourSteps.NumberOf(stage.Step)} look={stage.Look.ToString().ToLowerInvariant()} ring={layout.Hole.X:0},{layout.Hole.Y:0},{layout.Hole.Width:0}x{layout.Hole.Height:0} card={layout.Card.X:0},{layout.Card.Y:0},{layout.Card.Width:0}x{layout.Card.Height:0} side={layout.Side.ToString().ToLowerInvariant()}");
		if (line != _placedLine)
		{
			_placedLine = line;
			TourSession.TourLog(line);
		}
#endif
	}
}

/// <summary>The five thin segments at the top of the card on an open foldable; a screen reader hears "Tour step 2 of 5".</summary>
internal sealed class TourStepBar : Grid
{
	private const double Gap = 4;
	private const double Thick = 4;
	private const string Ahead = "#e6e0d4";

	private readonly BoxView[] _segments = new BoxView[TourSteps.Count];
	private int _step;

	public TourStepBar()
	{
		AutomationId = "TourStepBar";
		ColumnSpacing = Gap;
		HeightRequest = Thick;
		for (int i = 0; i < _segments.Length; i++)
		{
			ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
			_segments[i] = new BoxView { CornerRadius = Thick / 2 };
			this.Add(_segments[i], i, 0);
		}
	}

	public void Show(int step)
	{
		SemanticProperties.SetDescription(this, AppResources.Format(AppResources.TourWide_StepOf, step, TourSteps.Count));
		if (_step == step)
		{
			return;
		}

		_step = step;
		for (int i = 0; i < _segments.Length; i++)
		{
			_segments[i].Color = i < step ? DinoTokens.Get(DinoTokens.Brand) : Color.FromArgb(Ahead);
		}
	}
}
