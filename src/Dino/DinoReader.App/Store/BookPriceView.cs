using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;

namespace DinoReader;

/// <summary>
/// Slice 775 part D (mocks Offer, PlusOnly): the one view that draws a paid book's price on the book page and in the store's rows. The price the buyer pays in bold; for a real offer (<see cref="BookPriceLook.IsOffer"/>) the normal price
/// crossed out in red before it and the "Offer" tag after it. It wraps onto a second line in a narrow card, never cuts a word. The author page (Slice 776) draws its prices through this view too.
/// </summary>
public sealed class BookPriceView : ContentView
{
	private const double CrossedScale = 0.8;
	private const double TagHeight = 22;
	private const double TagRadius = 11;
	private const double TagFont = 12;
	private const double Gap = 6;
	private static readonly Color CrossedInk = Color.FromArgb("#C62828");

	public BookPriceView(BookPriceLook look, double fontSize, Color ink, string crossedId = "StoreBookPriceCrossed", string tagId = "StoreBookOfferTag")
	{
		var line = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap, AlignItems = Microsoft.Maui.Layouts.FlexAlignItems.Center, JustifyContent = Microsoft.Maui.Layouts.FlexJustify.Start };
		if (look.CrossedOut is { } crossed)
		{
			line.Children.Add(Pad(new Label { Text = crossed, FontSize = fontSize * CrossedScale, TextColor = CrossedInk, TextDecorations = TextDecorations.Strikethrough, VerticalOptions = LayoutOptions.Center, AutomationId = crossedId }));
		}

		line.Children.Add(Pad(Bold(new Label { Text = look.Current, FontSize = fontSize, TextColor = ink, VerticalOptions = LayoutOptions.Center })));
		if (look.IsOffer)
		{
			line.Children.Add(NewTag(tagId));
		}

		Content = line;
		SemanticProperties.SetDescription(this, SpokenText(look));
	}

	/// <summary>What a screen reader says: the price, then "Offer" and the normal price when there is one.</summary>
	public static string SpokenText(BookPriceLook look) =>
		look.CrossedOut is { } crossed ? string.Join(", ", look.Current, AppResources.BookPage_Offer, crossed) : look.Current;

	private static Label Bold(Label label)
	{
		label.FontAttributes = FontAttributes.Bold;
		DinoFonts.ApplyBold(label);
		return label;
	}

	private static View Pad(View view)
	{
		view.Margin = new Thickness(0, 0, Gap, 0);
		return view;
	}

	private static Border NewTag(string id)
	{
		var word = new Label { Text = AppResources.BookPage_Offer, FontSize = TagFont, FontAttributes = FontAttributes.Bold, TextColor = Colors.White, VerticalOptions = LayoutOptions.Center };
		DinoFonts.ApplyBold(word);
		return new Border
		{
			MinimumHeightRequest = TagHeight,
			Padding = new Thickness(8, 0),
			BackgroundColor = CrossedInk,
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = TagRadius },
			Content = word,
			AutomationId = id,
			VerticalOptions = LayoutOptions.Center,
		};
	}
}
