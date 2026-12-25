using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;

namespace DinoReader;

/// <summary>
/// Slice 470 item 4: the full-screen "new books" takeover (mock docs/design/dino-reader/2026-11-28-new-books). A NEW tag, the heading, 1 to 5 slots (covers, or 4 covers and a "+N" tile), the main button and "Back to books".
/// It has no close control and no lock icon: the main button, a cover and the tile ask for the grown-up lock through the openStore callback, the other button goes back to the shelf. Built in code, once per showing.
/// </summary>
internal sealed class NewBooksPage : ContentPage
{
	private const string PageColour = "#FFF6E6";
	private const string InkColour = "#2b2540";
	private const string SoftInkColour = "#5a5470";
	private const string TagFill = "#FFF0C2";
	private const string TagText = "#8A5A00";
	private const string BrandColour = "#5B57E8";
	private const string BrandDeepColour = "#3f3bc4";
	private const string TileFill = "#ECE7FF";
	private const double PadTop = 14;
	private const double PadSide = 20;
	private const double PadBottom = 34;
	private const double TagHeight = 26;
	private const double TagSpacing = 1.4;
	private const double HeadingSize = 30;
	private const double SubtitleSize = 16;
	private const double CoverRadius = 16;
	private const double TileDash = 2;
	private const double MoreCountSize = 30;
	private const double MoreWordSize = 14;
	private const double MainHeight = 56;
	private const double MainSize = 18;
	private const double MainShadowOffset = 4;
	private const double BackHeight = 52;
	private const double BackSize = 16;
	private const double BackIconSize = 20;
	private const double BackBorder = 2;
	private const double ButtonGap = 10;
	private const double HeaderGap = 8;
	private const double CoverCaptionGap = 8;
	private const double CoverTextHeightLines = 2;
	private const double CoverArea = 18;
	private const string PageId = "NewBooksPage";
	private const string CoverId = "NewBooksCover-";
	private const string MoreId = "NewBooksMore";
	private const string OpenStoreId = "NewBooksOpenStore";
	private const string BackId = "NewBooksBack";

	private readonly NewBooksSlots _slots;
	private readonly Func<string?, Task> _openStore;
	private readonly Func<Task> _back;
	private readonly BusyGuard _backing = new();
	private bool _backCounted;
	private bool _popped;

	public NewBooksPage(NewBooksSlots slots, Func<string?, Task> openStore, Func<Task> back, Func<StoreItem, Task<string?>> coverPath)
	{
		_slots = slots;
		_openStore = openStore;
		_back = back;
		AutomationId = PageId;
		FlowDirection = UiFlow.Screen;
		BackgroundColor = Color.FromArgb(PageColour);
		NavigationPage.SetHasNavigationBar(this, false);
		Content = BuildContent(coverPath);
	}

	// The on-screen Back and Android Back are one close: counted once and popped once, however many times they are pressed.
	// A press while the pop runs is dropped; a pop that failed leaves both Backs working.
	private Task BackAsync() => _backing.RunAsync(PopOnceAsync);

	private async Task PopOnceAsync()
	{
		if (_popped)
		{
			return;
		}

		if (!_backCounted)
		{
			_backCounted = true;
			UiUsage.Tap(UiControls.Back);
		}

		await _back();
		_popped = true;
	}

	protected override bool OnBackButtonPressed()
	{
		Sirous.Reading.Application.BackgroundWork.Run(
			Sirous.Reading.Application.Usage.FallbackArea.Ui, BackAsync, Sirous.Reading.Application.Usage.FallbackReason.TapFailed);
		return true;
	}

	private Grid BuildContent(Func<StoreItem, Task<string?>> coverPath)
	{
		var grid = new Grid { Padding = new Thickness(PadSide, PadTop, PadSide, PadBottom), RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto) } };
		grid.Add(BuildHeader(), 0, 0);
		grid.Add(new ScrollView { VerticalOptions = LayoutOptions.Center, Content = BuildSlots(coverPath) }, 0, 1);
		grid.Add(BuildButtons(), 0, 2);
		return grid;
	}

	private VerticalStackLayout BuildHeader()
	{
		var tag = new Border
		{
			HeightRequest = TagHeight, Padding = new Thickness(10, 0), StrokeThickness = 0, HorizontalOptions = LayoutOptions.Center,
			BackgroundColor = Color.FromArgb(TagFill), StrokeShape = new RoundRectangle { CornerRadius = TagHeight / 2 },
			Content = new Label { Text = AppResources.NewBooks_Tag, FontSize = 13, FontAttributes = FontAttributes.Bold, CharacterSpacing = TagSpacing, TextColor = Color.FromArgb(TagText), VerticalOptions = LayoutOptions.Center },
		};
		string heading = _slots.Total == 1 ? AppResources.NewBooks_HeadingOne : AppResources.Format(AppResources.NewBooks_HeadingMany, _slots.Total);
		var headingLabel = new Label { Text = heading, FontSize = HeadingSize, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb(InkColour), HorizontalTextAlignment = TextAlignment.Center };
		SemanticProperties.SetHeadingLevel(headingLabel, SemanticHeadingLevel.Level1);
		var subtitle = new Label { Text = AppResources.NewBooks_Subtitle, FontSize = SubtitleSize, TextColor = Color.FromArgb(SoftInkColour), HorizontalTextAlignment = TextAlignment.Center };
		return new VerticalStackLayout { Spacing = HeaderGap, Children = { tag, headingLabel, subtitle } };
	}

	private VerticalStackLayout BuildSlots(Func<StoreItem, Task<string?>> coverPath)
	{
		NewBooksLayoutSpec spec = NewBooksLayout.For(_slots.SlotCount, AvailableWidth());
		var area = new VerticalStackLayout { Spacing = NewBooksLayout.Gap, HorizontalOptions = LayoutOptions.Center, Padding = new Thickness(0, CoverArea) };
		SemanticProperties.SetDescription(area, AppResources.NewBooks_Section);
		var slots = new List<View>();
		for (int i = 0; i < _slots.Covers.Count; i++)
		{
			slots.Add(BuildCover(_slots.Covers[i], i, spec, coverPath));
		}

		if (_slots.MoreCount > 0)
		{
			slots.Add(BuildMoreTile(spec));
		}

		int next = 0;
		foreach (int inRow in NewBooksLayout.Rows(_slots.SlotCount))
		{
			var row = new HorizontalStackLayout { Spacing = NewBooksLayout.Gap, HorizontalOptions = LayoutOptions.Center };
			foreach (View slot in slots.Skip(next).Take(inRow))
			{
				row.Children.Add(slot);
			}

			next += inRow;
			area.Children.Add(row);
		}

		return area;
	}

	// Slice 470 review #1: the screen's width in dp less the page's side padding, so the cover rows scale down on a 360 dp phone instead of clipping.
	private static double AvailableWidth()
	{
		DisplayInfo display = DeviceDisplay.Current.MainDisplayInfo;
		return display.Density > 0 ? display.Width / display.Density - 2 * PadSide : 0;
	}

	private View BuildCover(StoreItem item, int index, NewBooksLayoutSpec spec, Func<StoreItem, Task<string?>> coverPath)
	{
		string title = ShippedTitles.ShownInStore(item, LanguageChoice.Current());
		var image = new Image { Aspect = Aspect.AspectFill };
		var cover = new Border
		{
			WidthRequest = spec.CoverWidth, HeightRequest = spec.CoverWidth * NewBooksLayout.CoverAspect, StrokeThickness = 0, Content = image,
			StrokeShape = new RoundRectangle { CornerRadius = CoverRadius }, BackgroundColor = DinoTokens.Get(DinoTokens.BrandTint), // the placeholder until the picture lands
		};
		Sirous.Reading.Application.BackgroundWork.Run(
			Sirous.Reading.Application.Usage.FallbackArea.Store, () => LoadCoverAsync(image, item, coverPath), Sirous.Reading.Application.Usage.FallbackReason.StoreUnreachable);
		View slot = Slot(cover, title, spec);
		slot.AutomationId = CoverId + index;
		SemanticProperties.SetDescription(slot, AppResources.Format(AppResources.NewBooks_CoverLabel, title));
		Taps.AddTap(slot, () => _openStore(item.Id), UiControls.Book); // Slice 724 part A: counted on the pop-up's own screen before the lock is asked for
		return slot;
	}

	private View BuildMoreTile(NewBooksLayoutSpec spec)
	{
		var tile = new Border
		{
			WidthRequest = spec.CoverWidth, HeightRequest = spec.CoverWidth * NewBooksLayout.CoverAspect, BackgroundColor = Color.FromArgb(TileFill),
			Stroke = Color.FromArgb(BrandColour), StrokeThickness = TileDash, StrokeDashArray = [4, 3], StrokeShape = new RoundRectangle { CornerRadius = CoverRadius },
			Content = new VerticalStackLayout
			{
				VerticalOptions = LayoutOptions.Center, HorizontalOptions = LayoutOptions.Center,
				Children =
				{
					new Label { Text = AppResources.Format(AppResources.NewBooks_MoreCount, _slots.MoreCount), FontSize = MoreCountSize, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb(BrandDeepColour), HorizontalTextAlignment = TextAlignment.Center },
					new Label { Text = AppResources.NewBooks_MoreWord, FontSize = MoreWordSize, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb(BrandDeepColour), HorizontalTextAlignment = TextAlignment.Center },
				},
			},
		};
		View slot = Slot(tile, AppResources.NewBooks_InStore, spec);
		slot.AutomationId = MoreId;
		SemanticProperties.SetDescription(slot, AppResources.Format(AppResources.NewBooks_MoreLabel, _slots.MoreCount));
		Taps.AddTap(slot, () => _openStore(null), UiControls.More);
		return slot;
	}

	// A picture (or the tile) with its caption under it, as wide as the picture.
	private static VerticalStackLayout Slot(View picture, string caption, NewBooksLayoutSpec spec) => new()
	{
		Spacing = CoverCaptionGap, WidthRequest = spec.CoverWidth,
		Children =
		{
			picture,
			new Label
			{
				Text = caption, FontSize = spec.TitleSize, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb(InkColour), HorizontalTextAlignment = TextAlignment.Center,
				MaxLines = (int)CoverTextHeightLines, LineBreakMode = LineBreakMode.TailTruncation, FlowDirection = UiFlow.ForText(caption),
			},
		},
	};

	// A cover that cannot be fetched keeps its placeholder; BackgroundWork reports the failure and the takeover still works.
	private static async Task LoadCoverAsync(Image image, StoreItem item, Func<StoreItem, Task<string?>> coverPath)
	{
		string? path = await coverPath(item);
		if (path is not null)
		{
			image.Source = ImageSource.FromFile(path);
		}
	}

	private VerticalStackLayout BuildButtons()
	{
		var main = new Border
		{
			HeightRequest = MainHeight, StrokeThickness = 0, BackgroundColor = Color.FromArgb(BrandColour), AutomationId = OpenStoreId,
			StrokeShape = new RoundRectangle { CornerRadius = MainHeight / 2 },
			Shadow = new Shadow { Brush = new SolidColorBrush(Color.FromArgb(BrandDeepColour)), Offset = new Point(0, MainShadowOffset), Radius = 0, Opacity = 1 },
			Content = new Label
			{
				Text = _slots.Total == 1 ? AppResources.NewBooks_SeeOne : AppResources.NewBooks_SeeMany, FontSize = MainSize, FontAttributes = FontAttributes.Bold, TextColor = Colors.White,
				HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center,
			},
		};
		SemanticProperties.SetDescription(main, _slots.Total == 1 ? AppResources.NewBooks_SeeOne : AppResources.NewBooks_SeeMany);
		Taps.AddTap(main, () => _openStore(null), UiControls.Main);
		return new VerticalStackLayout { Spacing = ButtonGap, Children = { main, BuildBackButton() } };
	}

	private Border BuildBackButton()
	{
		var back = new Border
		{
			HeightRequest = BackHeight, BackgroundColor = Colors.Transparent, Stroke = Color.FromArgb(InkColour), StrokeThickness = BackBorder, AutomationId = BackId,
			StrokeShape = new RoundRectangle { CornerRadius = BackHeight / 2 },
			Content = new HorizontalStackLayout
			{
				Spacing = ButtonGap, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center,
				Children =
				{
					new IconView { Kind = IconKind.TabBooks, Color = Color.FromArgb(InkColour), Size = BackIconSize, VerticalOptions = LayoutOptions.Center },
					new Label { Text = AppResources.NewBooks_Back, FontSize = BackSize, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb(InkColour), VerticalOptions = LayoutOptions.Center },
				},
			},
		};
		SemanticProperties.SetDescription(back, AppResources.NewBooks_Back);
		Taps.AddTap(back, BackAsync); // no-tap-count: BackAsync counts it once per close, shared with Android Back
		return back;
	}
}
