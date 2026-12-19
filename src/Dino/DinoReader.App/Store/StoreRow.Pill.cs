using DinoReader.Core;
using DinoReader.Resources.Strings;

namespace DinoReader;

// Slice 648c: the pill at the end of a card only says what the book costs or where it is (StorePills); it never buys. The rule is pure Core code; this file only binds it.
public sealed partial class StoreRow
{
	/// <summary>The pill the card shows: none while a download runs (the ring shows instead), else <see cref="StorePills.Of"/>.</summary>
	public StorePill Pill => IsDownloading ? StorePill.None : StorePills.Of(IsFree, _included, IsOnShelf, Price);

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
	public string CardDescription => IsDownloading ? ProgressHint : PillText.Length > 0 ? Title + ", " + PillText : Title;

	private void RaisePill() => Raise(nameof(PillPrice), nameof(PillFree), nameof(PillIncluded), nameof(PillOnShelf), nameof(CardDescription));
}
