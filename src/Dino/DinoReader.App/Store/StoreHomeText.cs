using DinoReader.Core;
using DinoReader.Resources.Strings;

namespace DinoReader;

/// <summary>Slice 648 D: the words of the store home, All books and the filters that are composed from the rules' data (the backend and Core return data; the UI composes the copy, in the app's language).</summary>
public static class StoreHomeText
{
	/// <summary>A choice's name, as a chip, the count line and a spoken name say it: "Kids' favourite", "Bedtime", "Ages 3–5", "Free", "Not on my shelf".</summary>
	public static string Name(StoreChoice choice, Func<string, string>? writerShown = null)
	{
		if (choice.AsTag is { } tag)
		{
			return TagName(tag);
		}

		if (choice.AsTheme is { } theme)
		{
			return ThemeName(theme);
		}

		if (choice.AsAge is { } age)
		{
			return string.Create(AppResources.Culture, $"{age.Min}\u2013{age.Max}"); // the board's "1–5" and "6–9": numbers only
		}

		if (choice.AsAuthor is { } writer)
		{
			return writerShown?.Invoke(writer) ?? writer; // the name in the story language, never the key
		}

		return choice.Group == StoreFilterGroup.Paperback ? AppResources.StoreHome_PaperbackAvailable : PriceName(choice.AsPrice);
	}

	private static string PriceName(StorePriceChoice? price) => price switch
	{
		StorePriceChoice.NotOnShelf => AppResources.StoreHome_NotOnShelf,
		StorePriceChoice.OnOffer => AppResources.StoreHome_OnOffer,
		_ => AppResources.Store_Free,
	};

	public static string TagName(StoreTag tag) => tag switch
	{
		StoreTag.New => AppResources.Store_Tag_New,
		StoreTag.KidsFavourite => AppResources.Store_Tag_KidsFavourite,
		_ => AppResources.Store_Tag_Popular,
	};

	public static string ThemeName(StoreThemeChoice theme) => theme switch
	{
		StoreThemeChoice.Bedtime => AppResources.StoreHome_ThemeBedtime,
		StoreThemeChoice.Animals => AppResources.StoreHome_ThemeAnimals,
		StoreThemeChoice.Funny => AppResources.StoreHome_ThemeFunny,
		StoreThemeChoice.FairyTales => AppResources.StoreHome_ThemeFairyTales,
		_ => AppResources.StoreHome_ThemeShortReads,
	};

	/// <summary>The name on a theme tile: the theme's, or "Free" for the Free tile.</summary>
	public static string TileName(StoreTile tile) => StoreHome.FilterOf(tile) is var choice && choice.AsTheme is { } theme ? ThemeName(theme) : AppResources.Store_Free;

	/// <summary>"9 books" or "1 book" (the count line).</summary>
	public static string Books(int count) => count == 1 ? AppResources.StoreHome_CountOne : AppResources.Format(AppResources.StoreHome_CountBooks, count);

	/// <summary>"Show 3 books" or "Show 1 book" (the filter sheet's button; N is the live count).</summary>
	public static string Show(int count) => count == 1 ? AppResources.StoreHome_ShowOne : AppResources.Format(AppResources.StoreHome_ShowBooks, count);

	/// <summary>The title of a highlight row.</summary>
	public static string RowTitle(StoreHighlightRow row) => row switch
	{
		StoreHighlightRow.JustArrived => AppResources.Store_JustArrived,
		StoreHighlightRow.KidsFavourites => AppResources.StoreHome_KidsRow,
		_ => AppResources.Store_Tag_Popular,
	};

	/// <summary>The line under a highlight row's title.</summary>
	public static string RowLine(StoreHighlightRow row) => row switch
	{
		StoreHighlightRow.JustArrived => AppResources.StoreHome_NewLine,
		StoreHighlightRow.KidsFavourites => AppResources.StoreHome_KidsLine,
		_ => AppResources.StoreHome_PopularLine,
	};

	/// <summary>The AutomationId of a highlight row's "See all": StoreSeeAllNew, StoreSeeAllFavourites, StoreSeeAllPopular.</summary>
	public static string SeeAllId(StoreHighlightRow row) => row switch
	{
		StoreHighlightRow.JustArrived => "StoreSeeAllNew",
		StoreHighlightRow.KidsFavourites => "StoreSeeAllFavourites",
		_ => "StoreSeeAllPopular",
	};

	/// <summary>The AutomationId of a filter choice's chip, after "FilterChip" (on the list) or "FilterSheet" (in the sheet): the tag, theme or price name, or "Age3to5".</summary>
	public static string ChoiceId(StoreChoice choice) => choice.Group switch
	{
		StoreFilterGroup.Age => "Age" + choice.Key.Replace("-", "to"),
		StoreFilterGroup.Author => "Author", // the chip is the one Author row; the writer's name is never part of an id
		_ => choice.Key,
	};

	/// <summary>The title of a top row of the home (Slice 776 part C, board Main).</summary>
	public static string TopRowTitle(StoreTopRow row) => row switch
	{
		StoreTopRow.Free => AppResources.StoreHome_FreeBooks,
		StoreTopRow.OnOffer => AppResources.StoreHome_OnOffer,
		_ => AppResources.StoreHome_Paperbacks,
	};

	/// <summary>The line under a top row's title.</summary>
	public static string TopRowLine(StoreTopRow row) => row switch
	{
		StoreTopRow.Free => AppResources.StoreHome_FreeLine,
		StoreTopRow.OnOffer => AppResources.StoreHome_OnOfferLine,
		_ => AppResources.StoreHome_PaperbacksLine,
	};

	/// <summary>The AutomationId of a top row's "See all": StoreSeeAllFree, StoreSeeAllOnOffer, StoreSeeAllPaperbacks.</summary>
	public static string TopSeeAllId(StoreTopRow row) => row switch
	{
		StoreTopRow.Free => "StoreSeeAllFree",
		StoreTopRow.OnOffer => "StoreSeeAllOnOffer",
		_ => "StoreSeeAllPaperbacks",
	};

	/// <summary>Whether an AutomationId is one of the top rows' own (<see cref="TopRowId"/>).</summary>
	public static bool IsTopRowId(string? id) => id is not null && Enum.GetValues<StoreTopRow>().Any(row => TopRowId(row) == id);

	/// <summary>The AutomationId of a top row itself, for a flow to find it (and for the home to find the one row it redraws).</summary>
	public static string TopRowId(StoreTopRow row) => "StoreRow" + row;
}
