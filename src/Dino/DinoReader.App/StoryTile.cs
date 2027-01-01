using System.ComponentModel;
using DinoReader.Core;
using DinoReader.Resources.Strings;

namespace DinoReader;

/// <summary>What the gallery grid binds to for one story: its cover, labels and the mode the "⋯" overlay follows.</summary>
public sealed record StoryTile(Story Story, Color CoverColour, string? CoverImagePath, GrownUpMode Mode) : INotifyPropertyChanged
{
	/// <summary>The title in the app language when the book has one (Slice 159); the story's own otherwise.</summary>
	public string? DisplayTitle { get; init; }

	public string Title => DisplayTitle ?? Story.Title;

	/// <summary>Slice 384: the subscription that opened this book has ended: greyed out on the parents' shelf with Subscribe again and Buy this book (the child's shelf does not get the tile at all).</summary>
	public bool IsLapsed { get; init; }

	/// <summary>The store's own price string for the book (Slice 398); null while the store has not given one.</summary>
	public string? BuyPrice { get; init; }

	private const double LockedCoverOpacity = 0.55;

	/// <summary>Slice 398 (mock SB6): a locked cover is dimmed to 55% (and greyed by <see cref="ShowGreyVeil"/>); the title and the two pills under it are not.</summary>
	public double TileOpacity => IsLapsed ? LockedCoverOpacity : 1.0;

	/// <summary>Slice 398: no "⋯" menu on a locked tile. Slice 418 decision 10: none on a locked shelf either. The gallery's own IsVisible binding replaces the overlay's root binding to Mode.IsGrownUp,
	/// so the lock has to be here; the tiles are built again on every lock change (OnModeChanged).</summary>
	public bool ShowMore => TileMenuRule.ShowMore(Mode.IsGrownUp, IsLapsed || IsArriving);

	/// <summary>Slice 775 C1: the child shelf's entry for a store book the tap only previews or downloads (also a locked copy); null for the family's own books and on the parents' shelf. It carries no price.</summary>
	public ShelfCover? Cover { get; init; }

	/// <summary>The "New" pill, top left, on a book never on this shelf (board Main).</summary>
	public bool ShowsNew => Cover is { IsNew: true };

	public string NewLabel => AppResources.Store_Tag_New;

	/// <summary>The small lock mark, bottom right, on every book a tap only previews; never for a Plus member, whose books open in full.</summary>
	public bool ShowsPreviewLock => Cover is { ShowsLock: true };

	/// <summary>Slice 596: the book is still on its way: a dark cover that brightens (<see cref="ArrivingCover"/>), no menu, and a tap only shakes it.</summary>
	public bool IsArriving { get; init; }

	/// <summary>Slice 801: the book is on the shelf but its sound in the reading language is not on the phone: its own tile, in its own place, with the dark cover. It keeps its "⋯" menu, its sheet and its
	/// place in Reorder; a tap or a read follows the door.</summary>
	public bool IsClosed { get; init; }

	/// <summary>Whether the tile draws the dark cover that brightens (<see cref="ArrivingCover"/>) in place of the plain one.</summary>
	public bool IsDarkCover => IsArriving || IsClosed;

	/// <summary>Slice 596: the book is on the shelf with its pictures and its sound.</summary>
	public bool IsReady => !IsArriving;

	/// <summary>Whether the book has an options sheet: not a locked one, not one that is still on its way.</summary>
	public bool OpensSheet => !IsLapsed && IsReady && Cover is null;

	/// <summary>Slice 398: MAUI has no greyscale filter for an image on every platform, so a locked cover gets a grey veil over it that takes the colour out as far as a veil can.</summary>
	public bool ShowGreyVeil => IsLapsed;

	/// <summary>Slice 398: what a screen reader says on a locked cover; the caption "Locked: the subscription ended" is not drawn (mock SB6).</summary>
	public string? CoverAccessibleName => IsLapsed ? $"{Title}. {LockedLabel}" : ShowsNew ? $"{Title}. {NewLabel}" : null;

	/// <summary>Slice 666 (Decision 177): the locked book never had a subscription open it (it was on the shelf from before the sale, or downloaded while free): its words must not say a subscription ended or "again".</summary>
	public bool IsUnbought { get; init; }

	/// <summary>Slice 793: only Dino Plus has the locked book: the tile offers the subscription and no Buy.</summary>
	public bool IsOnlyInPlus { get; init; }

	/// <summary>Whether the Buy pill shows among the pills (<see cref="ShowPills"/>).</summary>
	public bool ShowBuy => !IsOnlyInPlus;

	public string LockedLabel => (IsUnbought, IsOnlyInPlus) switch
	{
		(true, true) => AppResources.BookPage_PlusOnlyNote, // never "buy it" for a book nobody can buy
		(true, false) => AppResources.PaidShelf_Locked,
		_ => AppResources.Sub_Locked,
	};

	public string SubscribeAgainLabel => IsUnbought ? AppResources.PaidShelf_Subscribe : AppResources.Sub_Again;

	/// <summary>Slice 754 part D: the locked book was just bought (or a plan was) and the store has not listed it yet: one calm line in place of both pills.</summary>
	public bool IsFinishing { get; init; }

	public bool ShowPills => IsLapsed && !IsFinishing && Mode.IsGrownUp; // Slice 775 C3: the pills carry a price and a plan, so they exist only in the grown-ups' view, whatever else is set

	public string FinishingLabel => AppResources.DinoPlus_PurchaseFinishing;

	/// <summary>"Buy · £0.99" with the store's price (Slice 398); with no price known the plain "Buy this book".</summary>
	public string BuyThisLabel => BuyPrice is { Length: > 0 } price ? AppResources.Format(AppResources.Sub_BuyPrice, price) : AppResources.Sub_BuyThis;

	public bool HasImage => CoverImagePath is not null;

	public bool ShowGeneratedCover => CoverImagePath is null;

	private bool TitleIsRightToLeft => TextDirection.StartsRightToLeft(Title);

	/// <summary>Latin generated covers: white Andika on the saturated colour.</summary>
	public bool ShowLatinCoverTitle => ShowGeneratedCover && !TitleIsRightToLeft;

	/// <summary>Farsi and Arabic generated covers: dark Vazirmatn on a pale colour (Slice 96 mock).</summary>
	public bool ShowRtlCoverTitle => ShowGeneratedCover && TitleIsRightToLeft;

	/// <summary>The chosen colour, as a pale tint when a generated cover carries dark Farsi or Arabic text.</summary>
	public Color CoverFill => TitleIsRightToLeft && ShowGeneratedCover ? PaleTint(CoverColour) : CoverColour;

	public string RtlCoverFont => DinoFonts.PersianExtraBold; // the weight is in the file: no Bold attribute with it (Slice 750 S)

	/// <summary>The font of the title under the cover (Slice 323): Vazirmatn for a Farsi or Arabic title, as on the reading page, else the UI font of the screens. It follows the title's own direction, not the app language.
	/// The label's direction follows its own text through <c>TextFlowConverter</c>, so a right-to-left title sits at the right edge of its tile (Slice 698 A3).</summary>
	public string TitleFont => DinoFonts.ForText(Title, DinoFonts.Ui);

	/// <summary>The font of a left-to-right generated cover's title: Andika Bold, or the bundled Noto for Korean and Hindi (Slice 664 D1, G1).</summary>
	public string CoverFont => DinoFonts.ForText(Title, DinoFonts.ReadingBold);

	/// <summary>Andika Bold carries its weight in the file; a Noto takes the Bold attribute.</summary>
	public FontAttributes CoverWeight => DinoFonts.IsNoto(CoverFont) ?FontAttributes.Bold : FontAttributes.None;

	private const float TintTowardsWhite = 0.7f;

	private static Color PaleTint(Color colour) => new(
		colour.Red + (1 - colour.Red) * TintTowardsWhite,
		colour.Green + (1 - colour.Green) * TintTowardsWhite,
		colour.Blue + (1 - colour.Blue) * TintTowardsWhite);

	/// <summary>What a screen reader says on the cover's "⋯" dot (Slice 189).</summary>
	public string MoreHint => GalleryText.BookOptions(Title);

	/// <summary>Whether the cover wears the "You" chip (Slice 279, mock frame 188): the book holds at least one of the grown-up's recordings.</summary>
	public bool HasYourVoice => StoryRecordings.Count(Story) > 0;

	/// <summary>The chip's text, also what a screen reader says.</summary>
	public string YourVoiceLabel => AppResources.Record_You;

	/// <summary>Slice 601: one string of every value the tile templates bind, as computed now. The shelf compares it (with the story's own hash) to see whether a tile must be replaced, so a property added above that is not
	/// named here fails <c>StoryTileShownKeyGuardTests</c>. <see cref="Story"/> is covered by the story's hash; <see cref="Mode"/> by <see cref="CornerKey"/>, which the shelf compares apart.</summary>
	public string ShownKey => string.Join('|',
		Title, TileOpacity, ShowGreyVeil, CoverAccessibleName, LockedLabel, SubscribeAgainLabel, BuyThisLabel, BuyPrice, IsLapsed, IsUnbought, DisplayTitle,
		HasImage, CoverImagePath, ShowGeneratedCover, ShowLatinCoverTitle, ShowRtlCoverTitle, CoverFill, CoverColour, RtlCoverFont, TitleFont, CoverFont, CoverWeight,
		MoreHint, HasYourVoice, YourVoiceLabel, IsFinishing, ShowPills, IsOnlyInPlus, ShowBuy, FinishingLabel, IsArriving, IsReady, OpensSheet, ShowsNew, NewLabel, ShowsPreviewLock, Cover?.TapResult, Cover?.Listed?.Id, IsClosed, IsDarkCover);

	/// <summary>Slice 606: the values only the grown-ups' corner changes (the lock): kept out of <see cref="ShownKey"/> so leaving or entering the corner does not replace the tile (28 ms a tile on iOS, 633 ms for 20).
	/// The shelf compares this key apart and, when only it differs, calls <see cref="NotifyCornerChanged"/> on the tile on show: <see cref="ShowMore"/> reads the live <see cref="Mode"/>, so one property change redraws the "..." dot.</summary>
	public string CornerKey => string.Join('|', ShowMore, Mode.IsGrownUp);

	/// <summary>Raised by <see cref="NotifyCornerChanged"/> only; the tile template binds <see cref="ShowMore"/> and so follows it.</summary>
	public event PropertyChangedEventHandler? PropertyChanged;

	/// <summary>Slice 606: equality is the tile's values only; the synthesized one would also compare the event's backing delegate, so a bound tile would differ from an equal fresh one.</summary>
	public bool Equals(StoryTile? other) => other is not null
		&& Story == other.Story && CoverColour == other.CoverColour && CoverImagePath == other.CoverImagePath && Mode == other.Mode
		&& DisplayTitle == other.DisplayTitle && IsLapsed == other.IsLapsed && IsUnbought == other.IsUnbought && BuyPrice == other.BuyPrice && IsFinishing == other.IsFinishing
		&& IsOnlyInPlus == other.IsOnlyInPlus && IsArriving == other.IsArriving && IsClosed == other.IsClosed && Cover == other.Cover;

	public override int GetHashCode() => HashCode.Combine(Story, CoverColour, CoverImagePath, Mode, DisplayTitle, IsLapsed, HashCode.Combine(IsUnbought, BuyPrice, IsFinishing, IsArriving, IsClosed, IsOnlyInPlus));

	/// <summary>Slice 606: tells the bound tile that the corner changed (the "..." dot shows or hides) without replacing it.</summary>
	public void NotifyCornerChanged() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ShowMore)));

	public static StoryTile From(Story story, IStoryLibrary library, GrownUpMode mode, string? displayTitle = null, bool lapsed = false, string? buyPrice = null, bool unbought = false, bool finishing = false, bool onlyInPlus = false)
	{
		string? image = library.TryResolveFile(story.Id, story.CoverImageFile);
		return new StoryTile(story, Color.FromArgb(CoverPalette.ColourAt(story.CoverColourIndex)), image, mode) { DisplayTitle = displayTitle, IsLapsed = lapsed, BuyPrice = buyPrice, IsUnbought = unbought, IsFinishing = finishing, IsOnlyInPlus = onlyInPlus };
	}

	private const string ArrivingPrefix = "arriving:"; // never a stored story's id, so the real tile takes the dark one's place when the book lands
	private const string StorePrefix = "store:"; // Slice 775 C1: likewise for a store book that is not on the device

	private static Story StoreStory(string prefix, StoreItem item, string title) =>
		new(prefix + item.Id, title, item.Language, DateTimeOffset.MinValue, [], [], CoverStyle.Colour, 0, string.Empty, SourceId: item.Id);

	/// <summary>Slice 596: the tile of a book that is not on the shelf yet: the store's cover and title over an empty story that only carries the book's store id.</summary>
	public static StoryTile Arriving(StoreItem item, string? coverPath, GrownUpMode mode, string title)
	{
		Story story = StoreStory(ArrivingPrefix, item, title);
		return new StoryTile(story, Color.FromArgb(CoverPalette.ColourAt(story.CoverColourIndex)), coverPath, mode) { DisplayTitle = title, IsArriving = true };
	}

	/// <summary>
	/// Slice 775 C1: the tile of a child-shelf book that is not owned (or is locked): the copy's own cover when the device has it (<paramref name="copy"/>), else the store's picture over an empty story that only carries the store id.
	/// It is never lapsed, so it has no grey veil, no pills and no price.
	/// </summary>
	public static StoryTile Previewing(ShelfCover cover, Story? copy, IStoryLibrary library, string? storeCover, GrownUpMode mode, string title)
	{
		Story story = copy ?? StoreStory(StorePrefix, cover.Listed!, title);
		string? image = copy is null ? storeCover : library.TryResolveFile(copy.Id, copy.CoverImageFile) ?? storeCover;
		return new StoryTile(story, Color.FromArgb(CoverPalette.ColourAt(story.CoverColourIndex)), image, mode) { DisplayTitle = title, Cover = cover };
	}
}

/// <summary>Slice 398 (mock SB7): whether the device is offline, behind one seam so a Debug test hook can pretend (the real answer is the platform's network state).</summary>
public static class NetworkProbe
{
#if DEBUG
	private static Func<bool>? _override;

	/// <summary>Raised when the Debug <c>fake-offline</c> hook changes the pretend answer, so the open gallery works out its banners again.</summary>
	public static event EventHandler? OverrideChanged;

	/// <summary>Only the Debug <c>fake-offline</c> hook sets this; null = ask the platform.</summary>
	public static void SetOverride(Func<bool>? offline)
	{
		_override = offline;
		OverrideChanged?.Invoke(null, EventArgs.Empty);
	}

	public static bool IsOffline() => _override?.Invoke() ?? PlatformOffline();
#else
	public static bool IsOffline() => PlatformOffline();
#endif

	// Only None and Local (no way out to the internet) count as offline; Unknown and ConstrainedInternet (a captive portal, a limited route) are online for the notice, which says "No internet" and so must not lie while connected.
	private static bool PlatformOffline() => Connectivity.Current.NetworkAccess is NetworkAccess.None or NetworkAccess.Local;
}

/// <summary>Maps the Core layout (<see cref="GalleryLayout"/>) onto the grid's items.</summary>
public static class GalleryItems
{
	public static List<StoryTile> Build(IReadOnlyList<Story> stories, IStoryLibrary library, GrownUpMode mode, Func<Story, string>? titleOf = null, Func<Story, bool>? lapsedOf = null, Func<Story, string?>? priceOf = null, Func<Story, bool>? unboughtOf = null, Func<Story, bool>? finishingOf = null, Func<Story, bool>? onlyInPlusOf = null) =>
		GalleryLayout.Build(stories)
			.Select(e => StoryTile.From(e.Story, library, mode, titleOf?.Invoke(e.Story), lapsedOf?.Invoke(e.Story) ?? false, priceOf?.Invoke(e.Story), unboughtOf?.Invoke(e.Story) ?? false, finishingOf?.Invoke(e.Story) ?? false, onlyInPlusOf?.Invoke(e.Story) ?? false))
			.ToList();
}

/// <summary>Picks the story template for every item.</summary>
public sealed class GalleryTemplateSelector : DataTemplateSelector
{
	public DataTemplate? StoryTemplate { get; set; }

	protected override DataTemplate OnSelectTemplate(object item, BindableObject container) => StoryTemplate!;
}
