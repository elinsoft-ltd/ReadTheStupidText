using DinoReader.Core;
using DinoReader.Resources.Strings;

namespace DinoReader;

// Slice 648c: the pill at the end of a card only says what the book costs or where it is (StorePills); it never buys. The rule is pure Core code; this file only binds it.
public sealed partial class StoreRow
{
	/// <summary>The pill the card shows: none while a download runs (the ring shows instead), else <see cref="StorePills.Of"/>.</summary>
	public StorePill Pill => IsDownloading ? StorePill.None : StorePills.Of(IsFree, _included, IsOnShelf, Price);

	/// <summary>Slice 776 part C: the row is On offer when its card shows a running offer (a price pill with the crossed-out normal price): the one rule the card and the book page draw, never a second one. A book the person owns or can open through Dino Plus shows no price pill, so it is not on offer.</summary>
	public bool IsOnOffer => Pill == StorePill.Price && PriceLook is { IsOffer: true };

	public bool PillPrice => Pill == StorePill.Price;

	public bool PillFree => Pill == StorePill.Free;

	public bool PillIncluded => Pill == StorePill.Included;

	public bool PillOnShelf => Pill == StorePill.OnYourShelf;

	/// <summary>The words of the pill (price, Free, Included, On your shelf); empty when there is none.</summary>
	public string PillText => Pill switch
	{
		StorePill.Free => AppResources.Store_Free,
		StorePill.Included => IncludedLabel,
		StorePill.OnYourShelf => AppResources.BookPage_OnYourShelf,
		StorePill.Price => Price,
		_ => string.Empty,
	};

	/// <summary>What a screen reader says for the card (Slice 648c review #6): the title, then the pill's words, or the download's percent while it runs (the old Get, Buy and Try again pills said these). It starts with the title, so a flow still taps the card by it.</summary>
	public string CardDescription => IsDownloading ? ProgressHint : NeedsNewerApp ? $"{Title}. {AppResources.Update_Title}" : PillText.Length > 0 ? Title + ", " + PillText : Title; // Slice 806 D3: the update words as the shelf's cover says them (ArrivingCover)

	private bool _needsNewerApp;

	/// <summary>Slice 806 D3: the cover says the app needs an update: only a newer app reads this book, and it is neither on the shelf nor on its way there.</summary>
	public bool NeedsNewerApp => _needsNewerApp && !IsOnShelf && !IsDownloading;

	/// <summary>Slice 806 D5: told by a card when its update words came up (true) or went away; the page counts them.</summary>
	public Action<StoreRow, bool>? UpdateWordsOnCard { get; set; }

	public void SetNeedsNewerApp(bool needs)
	{
		if (_needsNewerApp != needs)
		{
			_needsNewerApp = needs;
			RaisePill(); // its CardDescription redraws the card
		}
	}

	private void RaisePill() => Raise(nameof(PillPrice), nameof(PillFree), nameof(PillIncluded), nameof(PillOnShelf), nameof(CardDescription));
}
