using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// The setup steps of Windows and an open foldable (Slice 701 part E, boards win_O1-O6 and duo_O1-O6): the logo or the step's picture fills the left, the step bar, heading, words and buttons stand on the right, and nothing stands on the fold between them.
/// The views stay in the hosts they were built in; only the cells change, so folding the device keeps every pick.
/// </summary>
internal sealed partial class OnboardingShell
{
	private const double PairedBarGap = 24;
	private const double PairedBlockGap = 10;
	private const int PictureColumn = 0;
	private const int StepColumn = 2;
	private const int PairedRows = 3;

	private OnboardingLogoPane? _logo;
	private Grid? _middleHost;
	private OnboardingShape? _pairedShape;

	/// <summary>True when the right view is the step's own picture, which then fills the left pane; false puts the Dino logo there and keeps the right view (the language buttons) in the step.</summary>
	public bool RightIsPicture { get; init; }

	/// <summary>The space round the picture in its pane: 16 on the boards, 0 for one that fills it.</summary>
	public double PictureMargin { get; init; }

	/// <summary>True when the foot is the whole step under the heading (the voice step), so it takes all the height there is.</summary>
	public bool FootFills { get; init; }

	/// <summary>True for the story languages step, whose logo the Duo draws a little larger.</summary>
	public bool Stories { get; init; }

	/// <summary>What only a paired page says between the heading and the buttons (the explaining rows); hidden everywhere else.</summary>
	public View? Middle
	{
		init
		{
			if (value is not null)
			{
				_middleHost = new Grid { IsVisible = false, Children = { value } };
				Children.Add(_middleHost);
			}
		}
	}

	// Everything the paired page shows or changes on top of the hosts, back to what the other shapes expect.
	private void ResetPaired()
	{
		_pairedShape = null;
		if (_headStack is not null)
		{
			_headStack.Spacing = StepBarGap;
		}

		if (_logo is not null)
		{
			_logo.IsVisible = false;
		}

		if (_middleHost is not null)
		{
			_middleHost.IsVisible = false;
		}
	}

	private void PlacePaired(OnboardingShape shape)
	{
		_pairedShape = shape;
		Padding = new Thickness(0);
		RowSpacing = ColumnSpacing = 0;
		_wash.IsVisible = false;
		ColumnDefinitions = [new ColumnDefinition(new GridLength(PictureWidth(shape))), new ColumnDefinition(new GridLength(shape.Gap)), new ColumnDefinition(GridLength.Star)];
		RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto)];
		if (_headStack is not null)
		{
			_headStack.Spacing = PairedBarGap;
		}

		PlacePicturePane(shape);
		PlaceStepPane(OnboardingLayout.PairedSizesOf(shape));
	}

	private void PlacePicturePane(OnboardingShape shape)
	{
		if (RightIsPicture)
		{
			_rightHost.Padding = new Thickness(PictureMargin);
			SetCell(_rightHost, 0, PictureColumn, PairedRows, 1);
			return;
		}

		if (_logo is null)
		{
			_logo = new OnboardingLogoPane();
			Children.Add(_logo);
		}

		_logo.IsVisible = true;
		_logo.Place(OnboardingLayout.LogoSizesOf(shape, Stories));
		SetCell(_logo, 0, PictureColumn, PairedRows, 1);
	}

	private void PlaceStepPane(PairedSizes sizes)
	{
		_leftHost.VerticalOptions = LayoutOptions.Start;
		_leftHost.Padding = new Thickness(sizes.Side, sizes.Top, sizes.Side, PairedBlockGap);
		SetCell(_leftHost, 0, StepColumn, 1, 1);
		_footHost.Padding = new Thickness(sizes.Side, FootFills ? 0 : PairedBlockGap, sizes.Side, sizes.Bottom);
		SetCell(_footHost, FootFills ? 1 : 2, StepColumn, FootFills ? 2 : 1, 1);
		if ((RightIsPicture ? _middleHost : _rightHost) is not { } middle)
		{
			return;
		}

		middle.IsVisible = true;
		middle.Padding = new Thickness(sizes.Side, 0);
		SetCell(middle, 1, StepColumn, 1, 1);
	}

	// The shape counts from the window's left edge (the fold does too); the shell starts after a side safe area, which is only known once it is laid out.
	private void SizePictureColumn()
	{
		if (_pairedShape is not { } shape || ColumnDefinitions.Count <= PictureColumn)
		{
			return;
		}

		double width = PictureWidth(shape);
		if (ColumnDefinitions[PictureColumn].Width.Value != width)
		{
			ColumnDefinitions[PictureColumn].Width = new GridLength(width);
		}
	}

	private double PictureWidth(OnboardingShape shape)
	{
		double inset = 0;
		for (Element? view = this; view is VisualElement element and not Page; view = view.Parent)
		{
			inset += element.X;
		}

		return OnboardingLayout.PairedPictureColumn(shape, inset);
	}
}
