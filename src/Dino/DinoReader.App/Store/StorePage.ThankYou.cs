using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Usage;
using UsageEventName = DinoReader.Core.UsageEventName;

namespace DinoReader;

// Slice 775 part D4 (mocks Thanks, ShelfAfter): "Thank you!" after a purchase the store finished. "Back to the shelf" locks Dino and puts the bought book first on the child's shelf; "Keep looking in the store" leaves it unlocked.
// The download goes on behind the page. A purchase that is waiting or being finished keeps today's screens (ThankYouRules.Shows).
public partial class StorePage
{
	private const double ThankYouCoverWidth = 190;
	private const double ThankYouCoverHeight = 253;
	private const double ThankYouCoverRadius = 20;
	private const double ThankYouButtonHeight = 56;
	private const double ThankYouSecondHeight = 52;
	private static readonly Color ThankYouCream = Color.FromArgb("#FFF6E6");
	private static readonly Color ThankYouInk = Color.FromArgb("#2b2540");
	private static readonly Color ThankYouMuted = Color.FromArgb("#5a5470");
	private static readonly Color ThankYouBrand = Color.FromArgb("#5B57E8");
	private static readonly Color ThankYouBrandEdge = Color.FromArgb("#3f3bc4");
	private static readonly Color ThankYouGreen = Color.FromArgb("#2E7D32");

	private Grid? _thankYou;
	private StoreRow? _thankYouRow;
	private readonly Image _thankYouCover = new() { Aspect = Aspect.AspectFill, AutomationId = "StoreThankYouCover" };
	private readonly Label _thankYouBody = new() { FontSize = 18, LineHeight = 1.4, TextColor = ThankYouMuted, HorizontalTextAlignment = TextAlignment.Center, Margin = new Thickness(0, 8, 0, 0), AutomationId = "StoreThankYouBody" };

	// The purchase ended Bought: the book downloads behind the page, and the page says thank you when the store really finished it.
	private void FinishBought(StoreRow row)
	{
		if (row.State == StoreRowState.Get)
		{
			_ = BackgroundWork.Run(FallbackArea.Store, () => GetAsync(row), FallbackReason.StoreFailed); // not awaited: the download goes on behind "Thank you!"
		}

#if DEBUG
		if (!ThankYouInTests)
		{
			return; // the older flows buy and go back: only a flow that says thanks=1 meets the page
		}
#endif
		StoreCardPlan plan = PlanHere(row.Item, row.State == StoreRowState.Downloaded);
		if (ThankYouRules.Shows(bought: true, plan.Action) && _mode.IsGrownUp)
		{
			ShowThankYou(row);
		}
	}

#if DEBUG
	/// <summary>Debug only (the <c>fake-purchases</c> hook's <c>thanks=1</c>): whether "Thank you!" shows after a pretend purchase.</summary>
	internal static bool ThankYouInTests { get; set; }
#endif

	private void ShowThankYou(StoreRow row)
	{
		_thankYouRow = row;
		Grid page = _thankYou ?? NewThankYou();
		FillThankYou(row);
		page.IsVisible = true;
		SyncCoveredPages(); // the pages under it leave the screen readers' and the keyboard's reach (no second Buy behind "Thank you!"); every later sync keeps them out (ThankYouShown)
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[ThankYou] shown id={row.Item.Id}");
#endif
	}

	private void HideThankYou()
	{
		if (_thankYou is { IsVisible: true } page)
		{
			page.IsVisible = false;
			SyncCoveredPages(); // the book page is reachable again, unless something else covers it
		}

		_thankYouRow = null;
	}

	private bool ThankYouShown => _thankYou is { IsVisible: true };

	// "Back to the shelf" or "Keep looking in the store": counted once, then the choice is made. The shelf locks the visit (the lock's own count says "after_buying") and the bought book comes first there.
	private void OnThankYouChoice(AfterPurchaseChoice choice)
	{
		StoreRow? row = _thankYouRow;
		HideThankYou();
		if (row is not null)
		{
			_usage.RecordShelfBook(UsageEventName.AfterPurchaseChoice, row.Item.Id, row.Item.Language, ThankYouRules.DetailOf(choice));
		}

		if (!ThankYouRules.Locks(choice))
		{
			return;
		}

		if (row is not null)
		{
			JustBoughtBooks.Add(row.Item.Id);
		}

		_mode.Lock(LockCloseDetail.AfterBuying);
	}

	private Grid NewThankYou()
	{
		var page = new Grid { IsVisible = false, BackgroundColor = ThankYouCream, AutomationId = "StoreThankYou", RowDefinitions = [new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto)] };
		Grid.SetRowSpan(page, Math.Max(StoreRoot.RowDefinitions.Count, 1));
		Grid.SetColumnSpan(page, Math.Max(StoreRoot.ColumnDefinitions.Count, 1));
		page.Add(NewThankYouWords(), 0, 0);
		page.Add(NewThankYouButtons(), 0, 1);
		// Into StoreRoot itself, never through one of its pages: a deferred page is out of the tree until first shown. Over every page, under the wait overlay and the result message.
		StoreRoot.Children.Insert(DeferredChildren.AddOnTop<IView>(_firstOrder, [.. StoreRoot.Children], page, _waitOverlay!, RestoreResultView), page);
		_thankYou = page;
		return page;
	}

	private VerticalStackLayout NewThankYouWords()
	{
		var cover = new Border { WidthRequest = ThankYouCoverWidth, HeightRequest = ThankYouCoverHeight, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = ThankYouCoverRadius }, Content = _thankYouCover };
		var badge = new Border { WidthRequest = 56, HeightRequest = 56, BackgroundColor = Color.FromArgb("#DFF5E3"), Stroke = ThankYouCream, StrokeThickness = 4, StrokeShape = new RoundRectangle { CornerRadius = 28 }, HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.End, Margin = new Thickness(0, 0, -16, -16), Content = new IconView { Kind = IconKind.Check, Color = ThankYouGreen, Size = 26, StrokeWidth = 3, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center } };
		var picture = new Grid { Children = { cover, badge }, HorizontalOptions = LayoutOptions.Center };
		var title = new Label { Text = AppResources.BookPage_ThankYou, FontSize = 32, FontAttributes = FontAttributes.Bold, TextColor = ThankYouInk, HorizontalTextAlignment = TextAlignment.Center, Margin = new Thickness(0, 36, 0, 0), AutomationId = "StoreThankYouTitle" };
		SemanticProperties.SetHeadingLevel(title, SemanticHeadingLevel.Level1);
		DinoFonts.ApplyBold(title);
		return new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Padding = new Thickness(28, 0), Children = { picture, title, _thankYouBody } };
	}

	private VerticalStackLayout NewThankYouButtons()
	{
		Button shelf = NewThankYouButton(AppResources.BookPage_ThankYouShelf, "StoreThankYouShelf", primary: true);
		shelf.Clicked += (_, _) => OnThankYouChoice(AfterPurchaseChoice.Shelf); // no-tap-count: counted as after_purchase_choice inside OnThankYouChoice
		Button store = NewThankYouButton(AppResources.BookPage_ThankYouStore, "StoreThankYouStore", primary: false);
		store.Clicked += (_, _) => OnThankYouChoice(AfterPurchaseChoice.Store); // no-tap-count: counted as after_purchase_choice inside OnThankYouChoice
		var hint = new Label { Text = AppResources.BookPage_ThankYouHint, FontSize = 15, LineHeight = 1.4, TextColor = ThankYouMuted, HorizontalTextAlignment = TextAlignment.Center, AutomationId = "StoreThankYouHint" };
		return new VerticalStackLayout { Spacing = 12, Padding = new Thickness(24, 0, 24, 34), Children = { shelf, store, hint } };
	}

	private static Button NewThankYouButton(string text, string id, bool primary) => new()
	{
		Text = text,
		AutomationId = id,
		HeightRequest = primary ? ThankYouButtonHeight : ThankYouSecondHeight,
		CornerRadius = (int)((primary ? ThankYouButtonHeight : ThankYouSecondHeight) / 2),
		FontSize = primary ? 18 : 17,
		FontAttributes = FontAttributes.Bold,
		BackgroundColor = primary ? ThankYouBrand : Color.FromArgb("#ECE7FF"),
		TextColor = primary ? Colors.White : ThankYouBrandEdge,
	};

	// The cover and the words of the book just bought: "<title> is on the shelf, and it stays yours."
	private void FillThankYou(StoreRow row)
	{
		_thankYouCover.Source = row.Cover;
		_thankYouBody.Text = AppResources.Format(AppResources.BookPage_ThankYouBody, row.Title);
		_thankYouBody.FlowDirection = UiFlow.ForText(row.Title);
	}
}

/// <summary>Slice 775 part D4: the store ids of the books bought in this run and sent to the shelf with "Back to the shelf". The child's shelf puts them first (<c>ShelfBooks.Build</c>'s <c>justBought</c>). Kept in memory for the run only.</summary>
public static class JustBoughtBooks
{
	private static readonly HashSet<string> Ids = new(StringComparer.OrdinalIgnoreCase);
	private static readonly Lock Gate = new();

	public static void Add(string storeId)
	{
		lock (Gate)
		{
			Ids.Add(storeId);
		}
	}

	/// <summary>A copy of the ids now, safe to hand to the shelf's builder.</summary>
	public static IReadOnlySet<string> Snapshot()
	{
		lock (Gate)
		{
			return new HashSet<string>(Ids, StringComparer.OrdinalIgnoreCase);
		}
	}
}
