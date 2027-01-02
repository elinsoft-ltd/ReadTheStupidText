using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using DinoReader.BookStorage;
using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Net;
using Sirous.Reading.Application.Usage;
using WaitStage = Sirous.Reading.Application.Reading.WaitStage;
using Sirous.Reading.Mobile.Shared.Waiting;
using MainThreadSpans = DinoReader.Testing.MainThreadSpans; // Slice 601: Debug-only spans for the stall lines (a no-op in Release)

namespace DinoReader;

/// <summary>Where one store entry stands: on offer, being fetched, or already on the shelf.</summary>
public enum StoreRowState
{
	Get,
	Downloading,
	Downloaded,
	Failed,

	/// <summary>Slice 346: a sold book the store account does not own; the pill is Buy with the store's price.</summary>
	Buy,

	/// <summary>Slice 346: a sold book whose price is not known because the store has not answered (offline): a calm sand strip in the card, no button.</summary>
	ConnectToBuy,

	/// <summary>Slice 775 part D: a sold book the store answered about in full and has no product for (Plus only): no price, no strip, no button; the book page offers Preview and the Dino Plus card. Replaces "can't be bought right now" (Slice 358).</summary>
	PlusOnly,

	/// <summary>Slice 775 part D: a sold book with no price and no answer of its own: the page's own loading line or failure message says why, so the row shows no strip.</summary>
	Unpriced,

	/// <summary>Slice 346: a purchase waiting for approval.</summary>
	Waiting,

	/// <summary>Slice 754 part D: just bought, and the store has not listed it yet: a calm line on the book page, no button.</summary>
	Finishing,

	/// <summary>Slice 647 part C: a sold book whose price is still being asked for on the quiet retry schedule: a calm "checking prices" strip with a spinner, no button, no red note.</summary>
	PricesLoading,
}

/// <summary>What one store row binds to (mock frame T2): the entry's labels and its Get / progress / On the shelf state.</summary>
public sealed partial class StoreRow(StoreItem item, bool onShelf) : INotifyPropertyChanged
{
	private const int PercentScale = 100;

	private StoreRowState _state = onShelf ? StoreRowState.Downloaded : StoreRowState.Get;
	private double _progress;
	private ImageSource? _cover;
	private string _price = string.Empty;
	private HttpError? _error;

	public event PropertyChangedEventHandler? PropertyChanged;

	/// <summary>The book as it is drawn: the shop's row (<see cref="Listed"/>), and once its page was opened what only the page shows (<see cref="HoldDetails"/>). A download asks for its own fields (<see cref="StoreClient.EntryToFetch"/>).</summary>
	public StoreItem Item { get; private set; } = item;

	/// <summary>Slice 789 C2: the row as the shop's query gave it, so the next read of the list can tell whether this book changed.</summary>
	public StoreItem Listed { get; private set; } = item;

	private StoreItem? _details;

	/// <summary>Slice 789 C2: whether what only the book's page shows was read for this row.</summary>
	public bool HasDetails => _details is not null;

	/// <summary>Slice 789 C2: takes what the book's page shows beyond the card (the description, the pages, the sound's languages).</summary>
	/// <returns>True when the page shows something else than before, so it is drawn again.</returns>
	public bool HoldDetails(StoreItem details)
	{
		_details = details;
		StoreItem whole = BookItemMap.WithDetails(Listed, details);
		if (BookItemMap.Same(Item, whole))
		{
			return false;
		}

		Item = whole;
		return true;
	}

	/// <summary>
	/// Slice 754 B1: the server's entry of the same book takes the saved one's place in this row, so a card, a scroll position and an open book page stay where they are. A row that is downloading keeps the entry its download started with.
	/// </summary>
	/// <returns>True when the cover is another file than the one shown, so it is fetched again.</returns>
	public bool Update(StoreItem live)
	{
		if (IsDownloading)
		{
			return false;
		}

		bool newCover = live.Version != Item.Version || live.CoverUrl != Item.CoverUrl;
		Listed = live;
		Item = _details is { } details ? BookItemMap.WithDetails(live, details) : live; // the open page keeps its words until the new ones are read
		Raise(nameof(Title), nameof(TitleAlignsEnd), nameof(TitleFont), nameof(Detail), nameof(HasDetail), nameof(Credits), nameof(HasCredits), nameof(Badges), nameof(Meta), nameof(HasMeta), nameof(IsFree));
		RaisePill(); // its CardDescription redraws the card
		return newCover;
	}

	private bool _justArrived;

	/// <summary>Slice 470: the card sits in the "Just arrived" group; it gets the 2 px warm gold edge (the design's #FFD98A), every other card none.</summary>
	public bool IsJustArrived
	{
		get => _justArrived;
		set
		{
			if (_justArrived == value)
			{
				return; // Slice 606 part 2: every filter pass sets every row; a same value must not rebind each card's edge
			}

			_justArrived = value;
			Raise(nameof(EdgeBrush), nameof(EdgeThickness));
		}
	}

	private static readonly Brush JustArrivedEdge = new SolidColorBrush(Color.FromArgb("#FFD98A"));
	private const double JustArrivedEdgeThickness = 2;

	public Brush EdgeBrush => _justArrived ? JustArrivedEdge : Brush.Transparent;

	public double EdgeThickness => _justArrived ? JustArrivedEdgeThickness : 0;

	/// <summary>The title in the app language (Slice 159): the listing's <c>titles</c>, else the shipped-titles table, else the listing's own title.</summary>
	public string Title => ShopText.Title; // Slice 698 A1: book content follows the story language, app text stays in the app language

	/// <summary>The title, credits and "about this book" text in the shop's story language, read through the one rule the tests run (<see cref="ShopStoryLanguage.TextOf"/>); the card and the book page both use it.</summary>
	public ShopStoryLanguage.BookText ShopText => TextFor(StoryLanguages.Pick(), LanguageChoice.Current());

	private (StoreItem Item, string Pick, string App, ShopStoryLanguage.BookText Text)? _shopText; // Slice 750 R2: Title and Credits read this on every bind; it is rebuilt only when the book, the story language or the app language changes

	private ShopStoryLanguage.BookText TextFor(string pick, string app)
	{
		if (_shopText is { } kept && ReferenceEquals(kept.Item, Item) && kept.Pick == pick && kept.App == app)
		{
			return kept.Text;
		}

		ShopStoryLanguage.BookText text = ShopStoryLanguage.TextOf(Item, pick, app, ShippedTitles.ShownInStore);
		_shopText = (Item, pick, app, text);
		return text;
	}

	/// <summary>Slice 698 A3: a right-to-left title (and the pill under it) aligns to the right edge of its card; the card itself never mirrors.</summary>
	public bool TitleAlignsEnd => ShopStoryLanguage.AlignsEnd(Title);

	/// <summary>Titles in Farsi and Arabic are set in Vazirmatn and run right to left, as the mock's Farsi row does.</summary>
	public string TitleFont => DinoFonts.ForText(Title, DinoFonts.Ui);

	/// <summary>The detail line, "Ages 5–8 · 7 min" (Slice 397, mock SB1): the age range leads the length (each part is left out when the server gave none).</summary>
	public string Detail => StoreText.Detail(Item);

	/// <summary>The sub-line under the title: the credit line in the app language (Slice 192: <c>creditsByLanguage</c>, else <c>credits</c>), or the language in its own name when the story has none.</summary>
	public string Credits => ShopText.Credits ?? StoreText.Language(Item);

	/// <summary>The tag badges above the title (Slice 260): at most two, in list order; none for an untagged book or an older Worker.</summary>
	public IReadOnlyList<StoreTag> Badges => Item.Badges;

	/// <summary>The line under the credits on a card (frame T2, Slice 397 mock): "Ages 5–8 · 6 min"; empty when the server gave neither.</summary>
	public string Meta => StoreText.Detail(Item);

	public bool HasDetail => Detail.Length > 0;
	public bool HasMeta => Meta.Length > 0;
	public bool HasCredits => Credits.Length > 0;

	public string GetHint => _state == StoreRowState.Buy ? AppResources.Format(AppResources.Store_BuyStory, Title, _price) : StoreText.GetHint(Title);

	public string ProgressHint => StoreText.ProgressHint(Title, ProgressText);

	/// <summary>Slice 364 (mock S1): the brand Get pill, for a book that can be fetched now.</summary>
	public bool IsGet => _state == StoreRowState.Get;

	/// <summary>The sold book's button: the store's own price with a cart glyph (mock S1b); it stays under a 402 strip.</summary>
	public bool IsBuy => _state == StoreRowState.Buy;

	/// <summary>The tinted Try again button at the end of a failed row (mock S2); a book the store no longer has gets none (mock S3).</summary>
	public bool IsTryAgain => _state == StoreRowState.Failed && _error?.Kind != HttpErrorKind.NotFound;

	/// <summary>The green Free tag after the length (mock S1): a book that is not sold, whether or not it is on the shelf yet.</summary>
	public bool IsFree => Item.Sale == BookSale.Free;

	public string GetLabel => AppResources.Store_Get;

	private bool _included;

	/// <summary>Slice 397 (mock SB3, SB4): the tint "Included" tag after the length of a paid book the subscription opens (the brand Get stays instead of a price).</summary>
	public bool IsIncluded => _included && _state is StoreRowState.Get or StoreRowState.Downloading or StoreRowState.Downloaded;

	public string IncludedLabel => AppResources.Store_Included;

	public string TryAgainLabel => AppResources.Store_TryAgain;

	/// <summary>A sold book with nothing to press because its purchase waits for approval (or is being finished, Slice 754 part D): one calm line on the book page.</summary>
	public bool HasNote => _state is StoreRowState.Waiting or StoreRowState.Finishing;

	public string NoteText => _state == StoreRowState.Finishing ? AppResources.DinoPlus_PurchaseFinishing : AppResources.Store_Waiting;

	/// <summary>Slice 358 (mock S3): the store did not answer, so a sold book has no price; the sand strip with the cloud glyph. A server error strip, when there is one, says it instead.</summary>
	public bool HasSandNote => _state == StoreRowState.ConnectToBuy && !HasError;

	/// <summary>Slice 647 part C: the price is still being asked for on the quiet schedule; the sand strip with a spinner and "Checking prices…".</summary>
	public bool IsPricesLoading => _state == StoreRowState.PricesLoading;

	public string PricesLoadingText => AppResources.Wait_CheckingPrices;

	/// <summary>Slice 775 part D: the store answered in full and has no product for this sold book: Preview and the Dino Plus card, no single price and no strip.</summary>
	public bool IsPlusOnly => _state == StoreRowState.PlusOnly;

	public bool IsDownloading => _state == StoreRowState.Downloading;

	public bool IsOnShelf => _state == StoreRowState.Downloaded;

	/// <summary>0 to 1, for the ring (mock S1c).</summary>
	public double Progress => _progress;

	// Slice 346 E3: while the download waits for the store to catch up with the purchase the row says so (the shared "checking your purchases" text) instead of a stuck 0%.
	public string ProgressText => _cancelling ? CancellingText : _waitingForStore ? AppResources.Wait_CheckingPurchases : string.Create(AppResources.Culture, $"{(int)(_progress * PercentScale)}%");

	// Slice 346 review pass 6: after Cancel the row stays Downloading, disabled, showing the ring and a bare ellipsis (no new copy string) until the cancelled download has really ended; only then does it replan.
	private const string CancellingText = "…";
	private bool _waitingForStore;
	private bool _cancelling;
	private readonly DownloadCancelSlot _downloadCancel = new();

	/// <summary>Slice 346 review #3: shown only while the download waits for the store to catch up with the purchase, so the long wait can be stopped; the row then waits for the download to end and returns to its state before the tap, with no error.</summary>
	public bool IsWaitingForStore => _waitingForStore && IsDownloading && !_cancelling;

	/// <summary>Slice 739 D1: true from the grown-up's Cancel until the cancelled download has really ended; the book page then shows no Cancel.</summary>
	public bool IsCancelling => _cancelling;

	/// <summary>Starts a download of this row and returns the token its Cancel (<see cref="CancelDownload"/>) trips.</summary>
	public CancellationToken BeginDownload()
	{
		Run++;
		return _downloadCancel.Begin();
	}

	/// <summary>The number of the row's current download (Slice 346 review pass 7 #5): a wait report carries the number of the run that sent it, so a late report of an earlier run is ignored.</summary>
	public int Run { get; private set; }

	/// <summary>Slice 346 review (check2 #2, pass 5 #7): the end of this row's download (called from its <c>finally</c>, after the download's task ended) disposes only its own source. Both run on the UI thread.</summary>
	public void EndDownload(CancellationToken own) => _downloadCancel.End(own);

	/// <summary>Trips the running download and shows the disabled "cancelling" state; the row is freed by the download's own end, never here.</summary>
	public void CancelDownload()
	{
		if (!IsDownloading || _cancelling)
		{
			return;
		}

		_cancelling = true;
		_downloadCancel.Cancel();
		Raise(nameof(ProgressText), nameof(ProgressHint), nameof(CardDescription), nameof(IsWaitingForStore));
	}

	/// <summary>A wait report that arrives after the row left Downloading (a late report of a finished download) is ignored, so it cannot bring the wait label back over a final state.</summary>
	public void SetWaitingForStore(bool waiting, int run)
	{
		if (!IsDownloading || run != Run)
		{
			return;
		}

		_waitingForStore = waiting;
		Raise(nameof(ProgressText), nameof(ProgressHint), nameof(CardDescription), nameof(IsWaitingForStore));
	}

	public ImageSource? Cover
	{
		get => _cover;
		set => Set(ref _cover, value, nameof(Cover));
	}

	public StoreRowState State => _state;

	/// <summary>Slice 357: why the last Get failed, shown under the row while the row offers a button again; cleared when a download starts or the book is on the shelf.</summary>
	public HttpError? Error => _error;

	public bool HasError => _error is not null && _state is StoreRowState.Get or StoreRowState.Failed or StoreRowState.Buy or StoreRowState.ConnectToBuy or StoreRowState.PlusOnly or StoreRowState.Unpriced or StoreRowState.PricesLoading;

	public string ErrorText => _error is null ? string.Empty
		: HasBoughtItAlready && BookAccess.OnlyInPlus(Item) ? AppResources.BookPage_PlusOnlyNote // Slice 793: never "buy this book first" for a book nobody can buy
		: StoreText.ErrorMessage(_error);

	/// <summary>Slice 396 (mock RR4): the 402 strip ("You need to buy this book first.") carries the Restore link after the sentence, for a family that bought it already.</summary>
	public bool HasBoughtItAlready => _error?.Kind == HttpErrorKind.PaymentRequired;

	/// <summary>The strip's sentence with the gap before the link (the red strip's first span).</summary>
	public string ErrorLead => HasBoughtItAlready ? ErrorText + " " : ErrorText;

	public string BoughtItAlreadyText => HasBoughtItAlready ? AppResources.Store_BoughtItAlready : string.Empty;

	/// <summary>Mock S3: no answer at all is the calm sand strip; every server answer is the red one.</summary>
	public bool HasCalmError => HasError && _error?.Kind == HttpErrorKind.Offline;

	public bool HasRedError => HasError && _error?.Kind != HttpErrorKind.Offline;

	/// <summary>The error is part of the state: a call that ends the row in a failed or error-carrying state passes it, every other call passes none and so clears it (Slice 357 review).</summary>
	public void SetState(StoreRowState state, HttpError? error = null)
	{
		_state = state;
		_progress = 0;
		_waitingForStore = false;
		_cancelling = false;
		_error = error;

		Raise(nameof(Error), nameof(HasError), nameof(HasCalmError), nameof(HasRedError), nameof(ErrorText), nameof(ErrorLead), nameof(HasBoughtItAlready), nameof(BoughtItAlreadyText), nameof(IsGet), nameof(IsBuy), nameof(IsTryAgain), nameof(IsFree), nameof(IsIncluded), nameof(GetLabel), nameof(Price), nameof(GetHint), nameof(HasNote), nameof(NoteText), nameof(HasSandNote), nameof(IsPricesLoading), nameof(IsPlusOnly), nameof(PriceLook), nameof(IsDownloading), nameof(IsOnShelf), nameof(Progress), nameof(ProgressText), nameof(ProgressHint), nameof(IsWaitingForStore));
		RaisePill();
	}

	/// <summary>Completes when the row is no longer downloading (at once when it is not), or when <paramref name="cancel"/> is cancelled; never throws, the caller reads the state afterwards (Slice 364 restore).</summary>
	public Task WhenNotDownloadingAsync(CancellationToken cancel)
	{
		if (!IsDownloading || cancel.IsCancellationRequested)
		{
			return Task.CompletedTask;
		}

		var done = new TaskCompletionSource();
		PropertyChangedEventHandler? handler = null;
		CancellationTokenRegistration registration = cancel.Register(() =>
		{
			PropertyChanged -= handler;
			done.TrySetResult();
		});
		handler = (_, _) =>
		{
			if (IsDownloading)
			{
				return;
			}

			PropertyChanged -= handler;
			registration.Dispose();
			done.TrySetResult();
		};
		PropertyChanged += handler;
		return done.Task;
	}

	/// <summary>The store's own formatted price for a sold book (Slice 346); empty otherwise.</summary>
	public string Price => _price;

	private BookPriceLook? _priceLook;

	/// <summary>Slice 775 part D: the price with its crossed-out normal price when it is a real offer; null while the book has no price.</summary>
	public BookPriceLook? PriceLook => _priceLook;

	/// <summary>Shows what <see cref="BookAccess"/> decided for this row. A download that is running or has just failed is never overwritten.</summary>
	public void Apply(StoreCardPlan plan, bool included = false)
	{
		using var span = MainThreadSpans.Measure("StoreRow.Apply");
		if (_state == StoreRowState.Downloading || (_state == StoreRowState.Failed && plan.Action != StoreAction.OnShelf))
		{
			return;
		}

		_included = included;
		_price = plan.Price ?? string.Empty;
		_priceLook = BookPriceLook.Of(plan.Price, plan.Detail); // Slice 775 part D: the offer look of the one shared view (the store's rows and the book page)
		SetState(plan.Action switch
		{
			StoreAction.OnShelf => StoreRowState.Downloaded,
			StoreAction.Buy => StoreRowState.Buy,
			StoreAction.ConnectToBuy => StoreRowState.ConnectToBuy,
			StoreAction.NotForSaleNow => plan.PlusOnly ? StoreRowState.PlusOnly : StoreRowState.Unpriced,
			StoreAction.PricesLoading => StoreRowState.PricesLoading,
			StoreAction.Waiting => StoreRowState.Waiting,
			StoreAction.Finishing => StoreRowState.Finishing,
			_ => StoreRowState.Get,
		});
#if DEBUG
		if (_state is StoreRowState.ConnectToBuy or StoreRowState.PlusOnly or StoreRowState.Unpriced or StoreRowState.PricesLoading or StoreRowState.Finishing)
		{
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[StoreSale] row state={_state}");
		}
#endif
	}

	public void SetProgress(double progress)
	{
		_progress = Math.Clamp(progress, 0, 1);
		Raise(StoreRowChange.Progress, StoreRowChange.ProgressText, StoreRowChange.ProgressHint, StoreRowChange.CardDescription); // Slice 739 A3: the four names a listener may treat as a progress-only step (Core, with the test)
	}

	private void Set<T>(ref T field, T value, string name)
	{
		field = value;
		Raise(name);
	}

	private void Raise(params string[] names)
	{
		foreach (string name in names)
		{
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
		}
	}
}

/// <summary>The store's copy that is composed from numbers or names, in the UI language.</summary>
public static class StoreText
{
	public static string Language(StoreItem item) =>
		LanguageNames.All.Any(l => l.Code == item.Language) ? LanguageNames.NativeName(item.Language) : item.Language;

	private const string DetailSeparator = " · ";

	public static string Detail(StoreItem item) =>
		string.Join(DetailSeparator, new[] { Ages(item), Length(item) }.Where(part => part.Length > 0));

	public static string Ages(StoreItem item) =>
		item.AgeMin is { } min && item.AgeMax is { } max ? AgesOf(min, max) : string.Empty;
	private static string AgesOf(int min, int max) =>
		min == max ? AppResources.Format(AppResources.Store_AgeSingle, min) : AppResources.Format(AppResources.Store_Ages, min, max);

	public static string Length(StoreItem item) =>
		item.Minutes is { } minutes ? AppResources.Format(AppResources.Store_LengthMinutes, minutes) : string.Empty;

	public static string AgeRange(int min, int max) => AgesOf(min, max);

	public static string GetHint(string title) => AppResources.Format(AppResources.Store_GetStory, title);

	/// <summary>
	/// The text for a failed server call (Slice 357), in the UI language: one translated line per status kind, "You're offline" for no answer, and for a 400 the server's own English
	/// sentence as it is (the general server text when it sent none). Every 5xx and any other 4xx show the general text.
	/// </summary>
	public static string ErrorMessage(HttpError error) => error.Kind switch
	{
		HttpErrorKind.Offline => AppResources.Store_OfflineTitle,
		HttpErrorKind.BadRequest => error.Message ?? AppResources.Error_Server,
		HttpErrorKind.NotFound => AppResources.Error_BookGone,
		HttpErrorKind.PaymentRequired => AppResources.Error_PaymentRequired,
		HttpErrorKind.TooManyRequests => AppResources.Error_TooManyTries,
		_ => AppResources.Error_Server, // Slice 364 (mock S2): every 5xx and any other 4xx (401, 403 too) say the server had a problem
	};

	public static string ProgressHint(string title, string percent) => title + " " + percent;

	/// <summary>The restore's "nothing found" message (Slice 396, mock RR3): names the store account the platform buys with (Apple ID, Microsoft account, else Google account).</summary>
	public static string NothingBoughtLine(DevicePlatform platform)
	{
		if (platform == DevicePlatform.iOS || platform == DevicePlatform.MacCatalyst)
		{
			return AppResources.Store_NothingBought_Apple;
		}

		return platform == DevicePlatform.WinUI ? AppResources.Store_NothingBought_Microsoft : AppResources.Store_NothingBought_Google;
	}

	/// <summary>Slice 461: the "nothing found" message: the account line, then a line pointing back to the free books already on the shelf. Composed here; the backend only reports the state.</summary>
	public static string NothingFoundMessage(DevicePlatform platform, bool freeBooksOnShelf = true) =>
		freeBooksOnShelf
			? SentenceJoin.Join(NothingBoughtLine(platform), AppResources.Store_NothingBought_FreeBooks, AppResources.Culture.TwoLetterISOLanguageName) // ja and zh carry no space between sentences; AppResources.Culture is the app language, which an async flow keeps
			: NothingBoughtLine(platform);
}

/// <summary>
/// The corner's Store tab (Slice 92, mock screens 21-23; a tab of the grown-ups' corner since Slice 325 part B, frame T2): lists what <see cref="StoreClient"/> finds, and a
/// Get downloads one into the library through Slice 91's importer. Offline and empty are calm states of their own. Leaving the
/// tab does not stop a download: it finishes into the library, and only a real failure ends it (the row then offers Try again). The gallery keeps this one view for the corner's life, so
/// the rows, the filter and a running download survive a switch to another tab.
/// </summary>
public partial class StorePage : ContentView, ICornerTabView
{
	private readonly StoreClient _client;
	private readonly GrownUpMode _mode;
	private readonly UsageCounter _usage;
	private const int CoverParallelism = 4;
	private const string WifiOffGlyphKey = "WifiOffGlyph";
	private const string ServerErrorGlyphKey = "ServerErrorGlyph";

	private readonly BusyGuard _busy = new();
	private readonly List<StoreRow> _allRows = []; // the one set of rows: the home, All books and the book page all draw from it, so a price, a ring or a shelf state changes everywhere at once
	private CancellationTokenSource _lifetime = new();
	private CancellationTokenSource? _restoreRun; // the one restore run of this visit: a new run or Disappearing cancels it, and a cancelled run never shows a result message (Slice 364 review)
	private CancellationTokenSource? _messageTimer; // the 5 second life of the result message (Slice 396); a new message or leaving the tab ends it
#if DEBUG
	private const int MessageSeconds = 30; // Debug only (Slice 465): Maestro's slow screen dumps (3-12 s, slower on a phone) outlast the 5 s life, so the flows' asserts after the message appeared found it gone
#else
	private const int MessageSeconds = 5;
#endif
	private bool _loaded;
	private bool _loading;
	private bool _loadCancelled; // Slice 593: the last load ended cancelled; set when it ends, cleared when the next one starts

#if DINO_STALL_SPANS
	// Slice 606: the page's own measure and arrange passes (the whole Store tree is inside them), only wrapped for the stall lines' spans; the 782 ms at a lapse had its time here, in no span.
	protected override Size MeasureOverride(double widthConstraint, double heightConstraint)
	{
		using var span = MainThreadSpans.Measure("StorePage.Measure");
		return base.MeasureOverride(widthConstraint, heightConstraint);
	}

	protected override Size ArrangeOverride(Rect bounds)
	{
		using var span = MainThreadSpans.Measure("StorePage.Arrange");
		return base.ArrangeOverride(bounds);
	}
#endif

	public StorePage(StoreClient client, GrownUpMode mode, UsageCounter usage, ExternalActivityGuard external, PreviewStore previewStore, IServiceProvider services)
	{
		_previewStore = previewStore; // Slice 648 E3
		_services = services;
		using var buildSpan = MainThreadSpans.Measure("StorePage.Build"); // Slice 606: the constructor on the main thread (cold start and the first Store tab)
		InitializeComponent();
		AddBookLikeSeeAll(); // Slice 698 C3: before the bold pass, so its words take the face the XAML's do
		DinoReader.Testing.StallSpanProbe.Watch(this, "Store"); // Slice 672
		StoreRoot.SizeChanged += OnStoreRootSizeChanged; // Slice 648 F2: an open pop-up follows the window's new size after a turn or resize
		ListPanel.SizeChanged += OnListPanelSizeChanged; // Slice 648 F3: the home's list is cut at the bar's top, worked out from where the list really is
		BookHeaderGrid.SizeChanged += OnBookHeaderSizeChanged; // Slice 648 F1 (review 1 item 7): the Windows buttons column is capped at 420 from the details column's left edge
		DinoFonts.ApplyBoldTree(this); // Slice 648 D item 3: the XAML's bold Fredoka words take the SemiBold face; the dynamic ones are covered where they are set
		TrialReminderHost.ScheduleFailed += ShowReminderFailedLine; // Slice 777 part B: the Store tab lives as long as the app
		DeferHiddenPages(); // Slice 672 item 2: the pages hidden at first opening get their platform handlers only when first shown
		_external = external;
		_client = client;
		_mode = mode;
		_usage = usage;
		_prices = new StorePriceCoordinator(PriceLookupTimeout, ReplanWhileShowingAsync, ReportPriceLookupFault);
		_listRun = new StoreListRun<StoreListing>(client.AskListAsync, listing => listing.Status == StoreLoadStatus.Ok, client.SavedListAsync, Task.Delay, BackOnline.WaitAsync,
			(ask, networkReturned) => LogList($"ask again n={ask} networkReturned={networkReturned}"),
			(listing, tryNo) => client.ReportListFailure(listing, tryNo)); // Slice 754 E: one failed load is one count, not one per try
		_visitCounts = new ShopVisitCounts((name, detail) => _usage.RecordShop(name, detail), () => TimeSpan.FromMilliseconds(Environment.TickCount64));
		BuildShopLanguageButtons(); // Slice 698 B1: the story-language button of the home, All books and the book page
		RenderStore();
		WaitOverlay overlay = DinoWait.OverPage(); // Slice 346: a purchase or a restore waits for the store; over 500 ms shows the shared wait overlay
		Grid.SetRowSpan(overlay, 2);
		Grid.SetColumnSpan(overlay, 3); // Slice 648 F3: in two panes the wait (and its Cancel) covers both, so Buy and Preview at the right cannot be tapped during it
		StoreRoot.Children.Insert(StoreRoot.Children.IndexOf(RestoreResultView), overlay); // under the result message, which stays pinned above everything
		_waitOverlay = overlay;
		_wait = new WaitController(overlay);
		HandlerChanged += OnHandlerChanged;
	}

	// Slice 672 item 2: All books, the filter sheet, the book page, the Plus page and the member sheet start hidden. A hidden child of the tree still got its platform handlers on the first Store opening (ApplyTab.HostContent 594 ms
	// on the CI simulator), so they stay out of StoreRoot until ShowPage first shows them, back at their first place in the stack. Their fields and bindings work while they are out; only the platform views wait.
	private readonly HashSet<View> _deferredPages = [];
	private List<IView> _firstOrder = [];

	private void DeferHiddenPages()
	{
		_firstOrder = [.. StoreRoot.Children];
		foreach (View page in new View[] { AllBooksPage, FilterSheetView, BookPage, PlusPage, MemberSheetView })
		{
			_deferredPages.Add(page);
			StoreRoot.Children.Remove(page);
		}
	}

	// The one way a hidden page is shown: puts it into the tree on the first time, then makes it visible.
	private void ShowPage(View page)
	{
		if (_deferredPages.Remove(page))
		{
			using var span = MainThreadSpans.Measure("StorePage.AttachPage"); // Slice 672: the one-time handler cost moved here
			StoreRoot.Children.Insert(DeferredChildren.InsertIndex(_firstOrder, [.. StoreRoot.Children], page), page);
		}

		page.IsVisible = true;
	}

	// Check2 #7: the page is destroyed (its handler goes away): the long-lived BookPurchases must not keep it alive. Appearing subscribes again if it is ever shown again.
	private void OnHandlerChanged(object? sender, EventArgs e)
	{
		if (Handler is null)
		{
			_onScreen = false;
			EndVisitCounts(); // Slice 754 E3
			StoryLanguages.PickChanged -= OnStoryPickChanged; // Slice 698 A4: a destroyed page must not stay subscribed
			ClearOnScreen();
			_client.Sales.Purchases.Changed -= OnPurchasesChanged;
			_client.Sales.ConfigChanged -= OnConfigChanged; // Slice 754 B3
			_client.ListChanged -= OnListChanged; // Slice 789 C2
			_client.ReleaseArrivals(TakeArrivedBook); // Slice 754 part D
		}
	}

	private readonly WaitController _wait;
	private readonly ExternalActivityGuard _external;

	// The store said something new (a book bought or redeemed outside the app, a pending purchase approved): every row follows it.
	// Check8 #7: a change that comes while the tab is hidden (also after a failed first load) is only remembered; the next Appearing replans, so no row keeps a stale Buy pill for an owned book.
	private void OnPurchasesChanged(object? sender, EventArgs e)
	{
		using var span = MainThreadSpans.Measure("StorePage.OnPurchasesChanged");
		if (!_onScreen)
		{
			_purchasesChangedWhileHidden = true;
			return;
		}

		MainThread.BeginInvokeOnMainThread(() => _ = BackgroundWork.Run(FallbackArea.Store, ReplanRowsAsync, FallbackReason.StoreFailed));
	}

	private bool _onScreen;
	private bool _purchasesChangedWhileHidden;

	// Slice 754 B3: whether the shop's own pages show books as sold: the switch once it is known, and "sold" while the settings have not arrived, so a paid book never shows Get and then turns into Buy.
	// Only the shop, its book page and the Dino Plus page read this; shelf books, updates and locks keep BookSales.SwitchKnownOn (off while unknown).
	private bool SoldHere => _client.Sales.EnabledForOffer;

	// BookSales.PlanFor by the shop's own rule above; the card, the book page and the page-wide price message all plan here, so they always agree.
	private StoreCardPlan PlanHere(StoreItem item, bool onShelf)
	{
		PurchaseSnapshot snapshot = _client.Sales.Purchases.Snapshot;
		if (_client.Sales.IsKept(item.Id, onShelf))
		{
			return BookAccess.Plan(false, item, onShelf, _client.Sales.Purchases.OwnedShown, snapshot.Pending, BookAccess.PriceOf(item, snapshot.Prices)); // Slice 773: a kept free book is never offered for sale
		}

		// Slice 775 part D: a book is Plus only only once this session's price read has really ended, so a store that has not answered keeps the connect note; the offer comes from the details of that read
		return BookAccess.Plan(SoldHere, item, onShelf, _client.Sales.Purchases.OwnedShown, snapshot.Pending, BookAccess.PriceOf(item, snapshot.Prices), _client.Sales.Purchases.Answer, lapsed: _client.Sales.IsLocked(item.Id), finishing: _client.Sales.IsFinishing(item),
			detail: BookAccess.DetailOf(item, _client.Sales.Purchases.LiveDetails), priceRead: _client.Sales.Purchases.PriceReadEnded);
	}

	private bool IsIncludedHere(StoreItem item) => BookAccess.IsSold(SoldHere, item) && _client.Sales.SubscriptionActive;

	// Slice 754 B3: the settings arrived (or changed) while the shop is open: every row, the Restore link and the plans follow them, and the prices are read quietly. While hidden it is remembered like a purchase change.
	private void OnConfigChanged(object? sender, EventArgs e)
	{
		if (!_onScreen)
		{
			_purchasesChangedWhileHidden = true;
			return;
		}

		MainThread.BeginInvokeOnMainThread(() => _ = BackgroundWork.Run(FallbackArea.Store, RedrawForSettingsAsync, FallbackReason.StoreFailed));
	}

	private async Task RedrawForSettingsAsync()
	{
		LogList($"settings arrived sold={SoldHere}");
		await ReplanRowsAsync();
		if (_allRows.Count > 0)
		{
			_ = StartSilentPriceRefresh();
		}
	}

	private static readonly ShopStoryLanguage.Counted ShopLanguageCounted = new(); // Slice 698 A5: once per language per app run

	// Slice 698 A4: the story language changed (here, on the shelf or in a preview): the shop's titles, credits and text are drawn again on the UI thread, through the caches keyed on the story language.
	private void OnStoryPickChanged(string language) => MainThread.BeginInvokeOnMainThread(RedrawForStoryLanguage);

	private void RedrawForStoryLanguage()
	{
		if (Handler is null || !_onScreen)
		{
			return; // Slice 698 A5: a hidden shop neither redraws nor counts; the next AppearingAsync does both
		}

		CountShopStoryLanguage();
		ApplyShopLanguageButtons();
		MarkReaders(); // Slice 806 D3: a book can need a newer app in one language and not in the next
		RenderHome();
		DinoFonts.ApplyBoldTree(HomeStack); // as in RenderStore: the rebuilt headings and "See all" take the SemiBold face (All books and the book page bold their own)
		RenderAllBooksIfOpen();
		if (_searchOpen)
		{
			RenderSearch(); // Slice 776: the results, their names and the languages line follow the picked language
		}

		if (_authorPickOpen)
		{
			RenderAuthorPick(); // Slice 776 part C: so do the writers' names and their order
		}

		if (_bookOpen && _bookRow is { } row)
		{
			FillBookHeader(row);
			RefreshBookPage();
		}
	}

	// Slice 698 A5: `store_story_language`, when the shop shows a story language other than the app language; once per language per run, never about a book.
	private void CountShopStoryLanguage()
	{
		string shown = ShopStoryLanguage.ContentLanguage(StoryLanguages.Pick(), LanguageChoice.Current());
		if (ShopLanguageCounted.ShouldCount(shown, LanguageChoice.Current(), _onScreen && _allRows.Count > 0)) // an offline shop shows no books, so counts nothing; the load counts it once rows arrive
		{
			_usage.RecordGeneral(DinoReader.Core.UsageEventName.StoreStoryLanguage, shown);
		}
	}

	private async Task ReplanRowsAsync()
	{
		try
		{
			HashSet<string> onShelf = await _client.InstalledIdsAsync();
			using var span = MainThreadSpans.Measure(nameof(ReplanRowsAsync)); // the main-thread part, after the await
			foreach (StoreRow row in _allRows.ToList())
			{
				row.Apply(PlanHere(row.Item, onShelf.Contains(row.Item.Id)), IsIncludedHere(row.Item));
				MarkReader(row);
			}

			ApplyPurchaseChrome();
		}
		catch (Exception ex)
		{
			Debug.WriteLine($"Dino Reader store replan failed: {ex}");
			_client.Fallbacks.ReportStore(FallbackArea.Store, FallbackReason.StoreFailed, PageFailed); // the rows keep what they show until the next visit
		}
	}

	// The Restore link on the Store's first line shows only while books are sold; the footer line then says purchases go through the store account.
	private void ApplyPurchaseChrome()
	{
		bool sold = SoldHere;
		RestoreLinkRow.IsVisible = sold;
		FooterLabel.Text = sold ? AppResources.Store_FooterPaid : AppResources.Store_Footer;
		ApplySubscriptionCard();
		ApplyPricesNotice();
		RenderHomeAfterPriceRead(); // Slice 776 part C: a late offer brings (or takes away) the On offer row without drawing the other rows again
		RenderAllBooksIfOpen(); // a shelf or price change can move a book in or out of "Not on my shelf" and changes the strips
		if (_onScreen)
		{
			ShowPlansIfRequested(); // a "See plans" that arrived before the switch was read opens now
		}
	}

	// Slice 647 part C: when no sold book has a price and the quiet retries are over, one message with Try again at the top of the list replaces the red note on every book (DinoPlus_PricesFailed, the Plus page's own words).
	// While the retries run the one "Checking prices…" strip at the top of the list says so (PricesLoadingBlock); a single book without a price among priced ones keeps its own red note.
	private void ApplyPricesNotice()
	{
		PriceNotice notice = PriceNoticeNow();
		PricesNoticeView view = PricesNoticeView.Of(notice); // Slice 633 item 14: the decision is in Core (Slice 754 part D: one block, with the message of the store's answer)
		bool failed = view.Failed;
		bool loading = view.Loading;
		ShowNoticeText(notice);
		CountIfPaymentsBlocked(notice); // Slice 754 E3
		CountOffer();
#if DEBUG
		bool failedWasShown = PricesFailedBlock.IsVisible;
		bool loadingWasShown = PricesLoadingBlock.IsVisible;
#endif
		if (PricesNoticeView.Changes(PricesFailedBlock.IsVisible, failed))
		{
			PricesFailedBlock.IsVisible = failed;
#if DEBUG
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[StorePrices] failed notice shown={failed}"); // the committed flow reads this to prove which branch ran
#endif
		}

		if (PricesNoticeView.Changes(PricesLoadingBlock.IsVisible, loading))
		{
			PricesLoadingBlock.IsVisible = loading;
#if DEBUG
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[StorePrices] loading notice shown={loading}"); // the committed flow reads this to prove the strip ran
#endif
		}

		RefreshBookPage(); // an open book page redraws when the price state changes (its message, strip and Plus price follow the same notice)
#if DEBUG
		if ((failed && !failedWasShown) || (loading && !loadingWasShown))
		{
			_lastDuoLine = null; // Slice 824: a message that newly appears writes its [StoreDuo] line again, also when the text is the same (strip replaced by message)
		}
#endif
		ScheduleDuoLog();
	}

	// Slice 647 part C: Try again on the failure message reads the prices at once and runs the whole 2, 5, 15 s schedule again; the rows say "Checking prices…" meanwhile and the message goes away.
	private async void OnPricesTryAgainClicked(object? sender, EventArgs e)
	{
		await BackgroundWork.Run(FallbackArea.Store, () =>
		{
			UiUsage.Tap(UiControls.Retry);
			_client.Sales.RetryPricesNow();
			return Task.CompletedTask;
		}, FallbackReason.StoreFailed);
	}

	// Slice 648 D1: the subscription card is gone from the store (the member badge, the member sheet and the Dino Plus page are the plan's surfaces); the plan is still worked out here, from the same rule (SubscriptionCard.Choose),
	// so the badge, the sheet, the Plus page and the book page follow the store's answer.
	private void ApplySubscriptionCard()
	{
		bool sold = SoldHere;
		IReadOnlyDictionary<string, string> prices = _client.Sales.Purchases.Snapshot.Prices;
		string? monthly = prices.GetValueOrDefault(SubscriptionProducts.Monthly);
		string? yearly = prices.GetValueOrDefault(SubscriptionProducts.Yearly);
		bool active = sold && _client.Sales.SubscriptionActive;
		BookPurchases purchases = _client.Sales.Purchases;
		int locked = _client.Sales.LapsedCount();
		SubscriptionCardPlan plan = DinoReader.Core.SubscriptionCard.Choose(sold, purchases.Subscription.Record, active, purchases.Snapshot.TrialAvailable, monthly, yearly, locked, DateTimeOffset.UtcNow);
		_cardShowsPlans = plan.ShowPlans;
		_planShowsTrial = plan.PlansHaveTrial;
		ApplyDinoPlusSurfaces(plan); // Slice 648 part B: the member badge, the member sheet and the Plus page follow the same plan (the page's own redraw records the plans shown)
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Subscription] plan visible={plan.Visible} active={active} monthly={BookAccess.HasPrice(monthly)} yearly={BookAccess.HasPrice(yearly)} kind={plan.Kind} save={plan.SaveTag?.ToString() ?? "none"} trial={plan.PlansHaveTrial} locked={plan.LockedCount}");
#endif
	}

	// Slice 455: the plans were shown to the grown-up: one count per plan, once per visit to the Store (the page redraws many times; a price that only arrives later in the visit counts then), with the offer the plans promise.
	// Slice 648 D1: the plans show only on the Dino Plus page now (the card is gone), so the count follows that page being open.
	private void RecordPlansShown(string? monthly, string? yearly)
	{
		if (!_onScreen || !_plusOpen || !_cardShowsPlans)
		{
			return;
		}

		IEnumerable<StoreItem> items = _allRows.Select(r => r.Item);
		BookPurchases purchases = _client.Sales.Purchases; // review 647bcd 9: the plans-shown counts use the store's live plan prices only; a saved price shows, but the plan could not be bought from it
		if (!_monthlyShownCounted && BookAccess.HasPrice(monthly) && purchases.HasLivePrice(SubscriptionProducts.Monthly))
		{
			_monthlyShownCounted = true; // one flag per plan: a price that arrives later in the visit still counts its own plan, once
			_client.Sales.Purchases.RecordShown(SubscriptionProducts.Monthly, items, _planShowsTrial);
		}

		if (!_yearlyShownCounted && BookAccess.HasPrice(yearly) && purchases.HasLivePrice(SubscriptionProducts.Yearly))
		{
			_yearlyShownCounted = true;
			_client.Sales.Purchases.RecordShown(SubscriptionProducts.Yearly, items, _planShowsTrial);
		}
	}

	private bool _monthlyShownCounted; // both reset when the tab goes off screen
	private bool _yearlyShownCounted;
	private bool _cardShowsPlans;
	private bool _planShowsTrial = true;

	// Slice 384: opens the store's own purchase sheet for the plan (behind the grown-ups gate like a book); the wait overlay shows past 500 ms. Cancelled changes nothing; a failure says so plainly. Whatever the sheet
	// did, the store is read again and every row and the card follow it (a subscription that started opens the paid books for download at once).
	private async Task SubscribeAsync(string plan)
	{
		HideRestoreMessage();
		if (!await SellsHereAsync())
		{
			return; // Slice 754 B3: the settings say nothing is sold
		}

		bool trialPromised = _planShowsTrial; // what the card promised when it was pressed
		if (!await HasLivePlanPriceAsync(plan))
		{
			return; // only a saved price was on screen and no live one came: Cancel, leaving, the lock, or the message and its Try again have ended the press
		}

		if (await CheckOwnedFirstAsync(plan) is { } settled) // Slice 754
		{
			await OfferSubscribeAgainAsync(plan, settled);
			return;
		}

		bool withTrial = _planShowsTrial; // the buy follows what the card promises now (review 4): an Ended card shows no trial, so the sheet starts none; read after the live price is in
		if (withTrial != trialPromised || !SoldHere)
		{
			_client.Sales.Purchases.CountLeftBeforeSheet(plan, _allRows.Select(r => r.Item), trialPromised); // Slice 754: a press that opened no sheet has its one outcome too
			return; // the live read changed the trial the card promised: the redrawn card shows the new offer and the sheet waits for a new press (slice design, 2026-12-19); Slice 754 B3: or the settings arrived meanwhile and nothing is sold
		}

		BuyOutcome outcome = await _wait.RunAsync(WaitStage.GettingFile, AppResources.Wait_BuyingBook, canCancel: false,
			_ => _client.Sales.Purchases.BuyAsync(plan, _allRows.Select(r => r.Item), CancellationToken.None, withTrial, ownedChecked: true));
		await ReplanRowsAsync();
		if (_mode.IsGrownUp && outcome == BuyOutcome.Failed)
		{
			await AlertAsync(AppResources.Store_BuyFailed);
		}

		await OfferSubscribeAgainAsync(plan, outcome); // Slice 754: the sheet call itself may not reach the store, now that an unanswered check goes on to it
	}

	// Review 647bcd 9: a saved plan price may be on the card, but a plan can be bought only after a live read (Play's offer tokens exist only then). With no live price for the plan, the store is asked first under the wait overlay;
	// if it still has none, the existing "Couldn't reach the store" dialog offers Try again (the same Continue again), never a generic buy failure.
	private async Task<bool> HasLivePlanPriceAsync(string plan)
	{
		BookPurchases purchases = _client.Sales.Purchases;
		if (purchases.HasLivePrice(plan))
		{
			return true;
		}

		while (true)
		{
			// The page's one way to wait for prices (WaitForPricesAsync and the price coordinator: 25 s limit, Cancel, leaving the page, never beside a Restore). Busy (a Restore or redeem runs) comes back as Done with no live price: the message below, never a silent press.
			PriceWait wait = await _wait.RunAsync(WaitStage.GettingFile, AppResources.Wait_CheckingPrices, canCancel: true,
				waitCancel => WaitForPricesAsync(_allRows.Select(r => r.Item).ToList(), waitCancel, _lifetime.Token));
			if (wait is PriceWait.Cancelled or PriceWait.Left || !_mode.IsGrownUp)
			{
				return false; // no-fallback: Cancel, leaving the page or the grown-up lock coming back ends the press silently (the lookup goes on and its answer lands on the page)
			}

			await ReplanRowsAsync();
			if (!_mode.IsGrownUp)
			{
				return false; // no-fallback: locked again during the replan: no dialog and no sheet
			}

			if (purchases.HasLivePrice(plan))
			{
				return true;
			}

			if (!await AskPlanPriceAgainAsync(purchases) || !_mode.IsGrownUp)
			{
				return false; // Cancel on the dialog, or locked while it was open
			}
		}
	}

	// "Couldn't reach the store" only when the store was not reached; any other answer without the plan's price says the Plus page's own message for it (Slice 754 part D: payments blocked and purchases turned off have theirs).
	// All offer Try again and Cancel; Try again repeats the wait (the loop above).
	private Task<bool> AskPlanPriceAgainAsync(BookPurchases purchases)
	{
		DinoPlusHold hold = DinoPlusPage.HoldOf(purchases.Answer, purchases.Finishing);
		CountIfPaymentsBlocked(hold); // Slice 754 E3
		return AskTryAgainAsync(purchases.Answer == StoreAnswer.NotReached ? null : PurchaseText.Of(hold));
	}

	private async void OnSubscriptionTermsTapped(object? sender, TappedEventArgs e)
	{
		await BackgroundWork.Run(FallbackArea.Store, () =>
		{
			if (!_external.IsActive)
			{
				UiUsage.Tap(UiControls.Terms); // Slice 724 part C: not counted while another link or store sheet is open (the press does nothing)
			}

			return Launcher.Default.OpenAsync(new Uri(SubscriptionLinks.TermsFor(_client.Sales.Purchases.StoreName))); // a website is outside the guard (Slice 774): leaving for it locks
		}, FallbackReason.StoreFailed);
	}

	private async void OnSubscriptionPrivacyTapped(object? sender, TappedEventArgs e)
	{
		await BackgroundWork.Run(FallbackArea.Store, () =>
		{
			if (!_external.IsActive)
			{
				UiUsage.Tap(UiControls.Privacy);
			}

			return Launcher.Default.OpenAsync(new Uri(SubscriptionLinks.Privacy)); // a website: outside the guard, locks
		}, FallbackReason.StoreFailed);
	}

	private async void OnSubscriptionManageTapped(object? sender, EventArgs e)
	{
		await BackgroundWork.Run(FallbackArea.Store, () =>
		{
			if (!_external.IsActive)
			{
				UiUsage.Tap(UiControls.ManageSubscription);
			}

			return ManageSubscriptionAsync();
		}, FallbackReason.StoreFailed);
	}

	// Slice 384: false means the store's sheet or page failed (BookPurchases has reported it): the grown-up is told. A tap while the store's sheet is already open does nothing.
	private async Task ManageSubscriptionAsync()
	{
		if (_external.IsActive)
		{
			return;
		}

		bool opened = await _external.RunSheetAsync(_client.Sales.Purchases.ManageSubscriptionAsync);
		if (!opened)
		{
			await AlertAsync(AppResources.Store_ManageFailed);
		}
	}

	/// <summary>The Store tab is on screen: the list loads the first time; later it only picks up the covers a tab switch cut short. A download that was running is not touched.</summary>
	public async void Appearing()
	{
		await BackgroundWork.Run(FallbackArea.Store, AppearingAsync, FallbackReason.StoreFailed);
	}

	private async Task AppearingAsync()
	{
		_onScreen = true;
		_onScreenStore = this;
		BeginVisitCounts(); // Slice 754 E3: a visit already open (a page went away over the shop) goes on
		_client.Sales.Purchases.Changed -= OnPurchasesChanged; // never twice, whatever the host raises
		_client.Sales.Purchases.Changed += OnPurchasesChanged;
		_client.Sales.ConfigChanged -= OnConfigChanged; // never twice
		_client.Sales.ConfigChanged += OnConfigChanged; // Slice 754 B3
		_client.ListChanged -= OnListChanged; // never twice
		_client.ListChanged += OnListChanged; // Slice 789 C2
		_client.TakeArrivals(TakeArrivedBook); // Slice 754 part D: a bought book the store lists late downloads on its own row
		StoryLanguages.PickChanged -= OnStoryPickChanged; // never twice
		StoryLanguages.PickChanged += OnStoryPickChanged;
		CountShopStoryLanguage();
		ApplyShopLanguageButtons(); // Slice 698 B1: the story languages may have changed in Settings while the shop was away
		AcceptNewBooksHandOff(); // Slice 470
		ApplyTourHomeTop(); // Slice 778: a scroll the tour asked for while this tab was still hidden
		RenderStore();
		ScheduleDuoLog();
		ShowPlansIfRequested(); // Slice 621
		_client.Sales.RefreshConfigOnStoreTab(); // quiet, never awaited, at most once per 10 minutes
		if (_lifetime.IsCancellationRequested)
		{
			_lifetime = new CancellationTokenSource();
		}

		if (_loading)
		{
			if (!_loadToken.IsCancellationRequested)
			{
				return; // the first load is still running: a second appearance must not start another one over the same rows (check2 #6: the hidden-change flag stays set for the next appearance)
			}

			await _loadRun; // the page was left during that load: it ends at once (its wait stops on leaving), then this appearance loads again
			if (_loading)
			{
				return;
			}
		}

		bool changedWhileHidden = _purchasesChangedWhileHidden;
		_purchasesChangedWhileHidden = false;
		if (!_loaded || _listFailed) // Slice 754 B2: a visit that ended on the error page asks again on the next one
		{
			await RunLoadAsync();

			bool restoreAfterLoad = TakeRestoreRequest(); // Slice 399: the one place a request is consumed after a load; the wait text shows at once
			if (_loaded && (SoldHere || changedWhileHidden))
			{
				await ReplanRowsAsync(); // a purchase change that came while the list loaded (or while the tab was hidden) shows on the first rows too
			}

			if (restoreAfterLoad)
			{
				await RestoreNowAsync();
			}
		}
		else
		{
			CountListShown(); // Slice 754 E3: the list of an earlier visit is on screen at once
			bool restoreAfterRefresh = TakeRestoreRequest(); // Slice 399: the already-loaded Store shows "Restoring…" before the refresh below, which can take a network round trip
			// Leaving the page may have cut the cover fetches short: pick the missing ones up again.
			_ = BackgroundWork.Run(FallbackArea.Store, () => LoadCoversAsync(_allRows.Where(r => r.Cover is null).ToList(), _lifetime.Token), FallbackReason.StoreFailed);
			await RefreshOnShelfAsync();
			await ReplanRowsAsync(); // the shelf refresh above may have changed rows (a removed book shows Get again), and the price read below can time out or fail: plan them whatever it does
			DrawOwedListChange(); // Slice 789 C2: the list changed while the shop was hidden
			Task<LookupResult>? refresh = StartSilentPriceRefresh(); // never awaited by the list: it stays usable while the store account answers
			if (_savedShown)
			{
				FollowLiveList(_listRun.AskAsync(_lifetime.Token), _lifetime.Token); // Slice 754 B1: still the saved list (the last visit's asking ended with it)
			}

			if (restoreAfterRefresh)
			{
				if (refresh is not null)
				{
					await refresh; // Restore never runs on the state from before this refresh (it would also wait its turn, but the rows are then already current)
				}

				await RestoreNowAsync();
			}
		}
	}

	// Silent: no overlay, no notice and the list stays whatever the store account does; a book bought or redeemed elsewhere shows as owned without Restore (raises Changed), and a failure leaves the rows as they are.
	// The coordinator plans the rows once when the read finished. Null when books are not sold (nothing to ask). It never faults, so a caller that drops the task loses nothing.
	private Task<LookupResult>? StartSilentPriceRefresh() =>
		SoldHere ? RefreshPrices(_allRows.Select(r => r.Item)) : null;

	// The tab view outlives a visit, so a book removed in Books meanwhile must show its Get pill again: every row that is not downloading follows the library.
	private async Task RefreshOnShelfAsync()
	{
		Dictionary<StoreRow, StoreRowState> before = _allRows.ToDictionary(r => r, r => r.State);
		HashSet<string> onShelf;
		try
		{
			onShelf = await _client.InstalledIdsAsync();
		}
		catch (Exception ex)
		{
			Debug.WriteLine($"Dino Reader store shelf refresh failed: {ex}");
			_client.Fallbacks.ReportStore(FallbackArea.Store, FallbackReason.StoreFailed, PageFailed); // the rows keep their last state until the next visit
			return;
		}

		foreach (StoreRow row in _allRows.ToList())
		{
			// A download that ran or finished while the shelf was read is newer than the snapshot: leave it be.
			if (row.IsDownloading || !before.TryGetValue(row, out StoreRowState was) || was != row.State)
			{
				continue;
			}

			row.Apply(PlanHere(row.Item, onShelf.Contains(row.Item.Id)), IsIncludedHere(row.Item)); // Get, On the shelf, Buy or a note, by the shelf and the store's answer (a failed download keeps Try again)
			MarkReader(row);
		}
	}

	/// <summary>The tab went off screen (another tab, the shelf): cover fetches stop. A download keeps running into the library and only a real failure ends it.</summary>
	public void Disappearing()
	{
		HideRestoreMessage(); // a restore message is for the visit it ran in
		ClearOnScreen();
		_restoreRun?.Cancel(); // a running restore stops fetching and shows no line (its downloads may still finish, as a row's do)
		_onScreen = false; // the subscription stays: a change while hidden is remembered (check8 #7)
		EndVisitCounts(); // Slice 754 E3
		_monthlyShownCounted = false; // Slice 455: the next visit shows the card again
		_yearlyShownCounted = false;
		_plansRequested = false; // a request that never found the switch known belongs to this visit
		ClosePlusPage(); // Slice 648 part B: the page and the sheet belong to the visit
		CloseMemberSheet();
		CloseBookPage(); // Slice 648 part C: so does the book page
		CloseFilterSheet(); // Slice 648 part D: and All books with its filters; the next visit starts at the home
		CloseAllBooks();
		_lifetime.Cancel();
	}

	private CancellationToken _loadToken; // the page lifetime the running load started under: cancelled means that load is stale (its page visit was left)
	private Task _loadRun = Task.CompletedTask;

	// The one place a load starts: _loading and _loaded always end consistent, whatever path the load ends by.
	private Task RunLoadAsync()
	{
		_loading = true;
		_loadCancelled = false;
		_savedShown = false;
		_listFailed = false;
		_loadToken = _lifetime.Token;
		_loadRun = LoadAndRecordAsync();
		return _loadRun;
	}

	private async Task LoadAndRecordAsync()
	{
		try
		{
			_loaded = await LoadAsync();
			_loadCancelled = !_loaded; // the load ended cancelled (price wait or page left): no rows to restore against until the next load
		}
		finally
		{
			_loading = false;
		}

		DrawOwedListChange(); // Slice 789 C2: a change of the list that came while this load was drawing
	}

	/// <summary>Loads and shows the list; false when the page was left first, so the next appearance loads again. Runs from async void
	/// handlers, so any other failure ends on the calm offline screen instead of crashing the app.</summary>
	private async Task<bool> LoadAsync()
	{
		CancellationToken cancel = _lifetime.Token;
		Show(LoadingView);
		try
		{
			// Slice 754 B1, B2: past 500 ms the shared overlay says the books are being fetched; Cancel stops the asking. After 3 s without an answer, or at the first failure, the saved list takes over (StoreListRun).
			StoreListAnswer<StoreListing> first = await _wait.RunAsync(WaitStage.GettingFile, AppResources.StoreHome_GettingBooks, canCancel: true, stop => _listRun.FirstAsync(stop, cancel));
			LogList($"shown={first.First}");
			if (first.List is not { } listing)
			{
				ShowOffline(null); // no-fallback: the grown-up tapped Cancel and no list is saved; the next appearance loads again
				return false;
			}

			switch (first.First)
			{
				case StoreListFirst.Saved:
					await ShowSavedAsync(listing.Items, cancel);
					FollowLiveList(first.Later!, cancel);
					return true;
				case StoreListFirst.Failed:
					_listFailed = true;
					ShowOffline(listing.Error);
					_ = BackgroundWork.Run(FallbackArea.Store, () => LoadWhenBackOnlineAsync(cancel), FallbackReason.StoreFailed);
					return true;
				default:
					return await ShowItemsAsync(listing.Items, cancel);
			}
		}
		catch (OperationCanceledException)
		{
			// no-fallback: the page was left or the load was replaced by a newer one
			return false;
		}
		catch (Exception ex)
		{
			Debug.WriteLine($"Dino Reader store load failed: {ex}");
			_client.Fallbacks.ReportStore(FallbackArea.Store, FallbackReason.StoreFailed, PageFailed); // Slice 275: an unexpected failure (not the network) shows the offline view
			ShowOffline(null);
			return true;
		}
	}

	private readonly StoreListRun<StoreListing> _listRun;
	private bool _savedShown; // Slice 754 B1: the rows are the phone's saved list; the server's is still owed
	private bool _listFailed; // Slice 754 B2: every ask failed with nothing saved; the error page is up

	[Conditional("DEBUG")]
	private static void LogList(string line)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[StoreList] {line}");
#endif
	}

	// Slice 754 B1: the saved list, drawn like a live one but with no price wait in front of it: the kept prices show at once and the store account is asked quietly. Not a visit for the new-books count: these books were seen before.
	private async Task ShowSavedAsync(IReadOnlyList<StoreItem> items, CancellationToken cancel)
	{
		HashSet<string> onShelf = await _client.InstalledIdsAsync();
		IReadOnlyList<StoreItem> rows = await ReadShopAsync(items);
		_savedShown = true;
		DrawRows([.. InShopOrder(rows).Select(item => NewRow(item, onShelf))]);
		Show(ListPanel);
		CountListShown();
		_ = StartSilentPriceRefresh();
		StartCovers(_allRows.ToList(), cancel);
	}

	private void FollowLiveList(Task<StoreListing> asking, CancellationToken visit) =>
		_ = BackgroundWork.Run(FallbackArea.Store, () => FollowLiveListAsync(asking, visit), FallbackReason.StoreFailed);

	// Slice 754 B1: behind the saved list the server is asked until it answers: the schedule, then again each time the network returns, for as long as this visit lasts.
	private async Task FollowLiveListAsync(Task<StoreListing> asking, CancellationToken visit)
	{
		while (true)
		{
			if (await AnsweredAsync(asking, visit) is { Status: StoreLoadStatus.Ok } live)
			{
				if (live.Items.Count > 0) // an empty answer never replaces the saved books
				{
					await ReplaceSavedAsync(live.Items, visit);
				}

				return;
			}

			try
			{
				await BackOnline.WaitAsync(visit);
			}
			catch (OperationCanceledException)
			{
				// no-fallback: the page was left; the next appearance asks again
				return;
			}

			LogList("saved shown, network returned: ask again");
			asking = _listRun.AskAsync(visit);
		}
	}

	// Null when the asking was stopped: by leaving the page, or by Cancel on the first wait.
	private static async Task<StoreListing?> AnsweredAsync(Task<StoreListing> asking, CancellationToken visit)
	{
		try
		{
			return await asking;
		}
		catch (OperationCanceledException)
		{
			// no-fallback: nothing failed; the saved list stays, and the loop above waits for the network or ends with the visit
			return null;
		}
	}

	// Slice 754 B1: the live list takes the saved one's place quietly. The rows of the same books are kept (their entry is updated), so the open book page and the scroll stay; books that were added, removed or moved wait until All books is closed.
	// Slice 789 C2: only the changed books are drawn again (Store/StorePage.ListChange.cs); a live list that says the same as the saved one draws nothing.
	private async Task ReplaceSavedAsync(IReadOnlyList<StoreItem> items, CancellationToken visit)
	{
		if (!await RedrawListAsync(items, visit, () => _savedShown))
		{
			return; // the page was left (the next appearance asks again) or another load took over
		}

		_savedShown = false;
		NewBooksFlow.RecordStoreVisit(items); // Slice 470: the live list is drawn now
		LogList($"replaced saved books={_allRows.Count}");
		_ = StartSilentPriceRefresh();
	}

	// Completes when All books is closed (at once when it is not open) or the page is left.
	private async Task AllBooksClosedAsync(CancellationToken visit)
	{
		if (!_allBooksOpen)
		{
			return;
		}

		LogList("replace waits for All books to close");
		var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		void Changed()
		{
			if (!_allBooksOpen)
			{
				closed.TrySetResult();
			}
		}

		SubPageChanged += Changed;
		using CancellationTokenRegistration left = visit.Register(() => closed.TrySetResult());
		await closed.Task;
		SubPageChanged -= Changed;
	}

	// Slice 754 B2: the error page is up; the network's return loads again by itself, as Try again would.
	private async Task LoadWhenBackOnlineAsync(CancellationToken visit)
	{
		try
		{
			await BackOnline.WaitAsync(visit);
		}
		catch (OperationCanceledException)
		{
			// no-fallback: the page was left; the next appearance loads again
			return;
		}

		if (_listFailed && !visit.IsCancellationRequested)
		{
			LogList("error page, network returned: load again");
			await TryAgainClickedAsync();
		}
	}

	// Slice 461: free books first (BookAccess.FreeFirst), so the first rows are the ones that need no price.
	private IReadOnlyList<StoreItem> InShopOrder(IReadOnlyList<StoreItem> items) => BookAccess.FreeFirst(SoldHere, items, item => item);

	// Slice 789 C2: a load's rows and search words, read from the database; a change told before this read is in it.
	private async Task<IReadOnlyList<StoreItem>> ReadShopAsync(IReadOnlyList<StoreItem> answered)
	{
		_listChangeOwed = false;
		ShopList shop = await _client.ShopAsync(answered);
		_searchTexts = TextsInShopOrder(shop);
		return shop.Items;
	}

	// The search, the author picker and the author pages list books in the cards' order (free books first), as they did when they read the rows.
	private IReadOnlyList<StoreItem> TextsInShopOrder(ShopList shop)
	{
		Dictionary<string, int> place = [];
		foreach (StoreItem item in InShopOrder(shop.Items))
		{
			place.TryAdd(item.Id, place.Count);
		}

		return [.. shop.Texts.OrderBy(text => place.GetValueOrDefault(text.Id, int.MaxValue))];
	}

	private void DrawRows(IReadOnlyList<StoreRow> rows)
	{
		_allRows.Clear();
		_allRows.AddRange(rows);
		CountShopStoryLanguage();
		ApplyPurchaseChrome();
		RenderStore();
	}

	private void StartCovers(IReadOnlyList<StoreRow> rows, CancellationToken cancel) =>
		_ = BackgroundWork.Run(FallbackArea.Store, () => LoadCoversAsync(rows, cancel), FallbackReason.StoreFailed);

	// Slice 357: the offline panel for no answer, or for no known reason; when the server did answer with an error, the same panel carries that error's own text instead of "You're offline" (Try again stays).
	private void ShowOffline(HttpError? error)
	{
		ApplyPurchaseChrome(); // Restore and Redeem stay reachable on the offline screen too
		bool serverAnswered = error is { Kind: not HttpErrorKind.Offline };
		// A server answer is not "you're offline": it has its own icon and title, and the error's text (the translated line, or a 400's own sentence) is the body.
		OfflineTitleLabel.Text = serverAnswered ? AppResources.Store_ServerErrorTitle : AppResources.Store_OfflineTitle;
		OfflineBodyLabel.Text = serverAnswered ? StoreText.ErrorMessage(error!) : AppResources.Store_OfflineBody;
		string glyphKey = serverAnswered ? ServerErrorGlyphKey : WifiOffGlyphKey;
		OfflineIcon.Data = (Microsoft.Maui.Controls.Shapes.Geometry)new Microsoft.Maui.Controls.Shapes.PathGeometryConverter().ConvertFromInvariantString((string)Resources[glyphKey])!;
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[StoreError] list kind={error?.Kind.ToString() ?? "none"}");
#endif
		Show(OfflineView);
	}

	// False when the grown-up cancelled the price wait: the offline view is up and the next appearance loads again, as after a left page.
	private async Task<bool> ShowItemsAsync(IReadOnlyList<StoreItem> items, CancellationToken cancel)
	{
		HashSet<string> onShelf = await _client.InstalledIdsAsync();
		bool pricesFailed = false;
		if (_client.Sales.SwitchKnownOn)
		{
			// Slice 461: the prices come from the store account and can take seconds; past 500 ms the shared wait overlay says so, so no price slot ever shows empty while they load.
			// Cancel stops the wait and leaves the store on its calm offline view (Try again stays), so a stalled store account never traps the grown-up behind the overlay. The overlay always ends with the wait (WaitController's finally).
			PriceWait outcome = await _wait.RunAsync(WaitStage.GettingFile, AppResources.Wait_CheckingPrices, canCancel: true,
				waitCancel => WaitForPricesAsync(items, waitCancel, cancel)); // the grown-up opened the store page: the store may be asked in full (iOS replays the account's purchases once per run)
			if (outcome == PriceWait.Left)
			{
				return false; // no-fallback: the page was left; the next appearance loads again
			}

			if (outcome == PriceWait.Cancelled)
			{
				ShowOffline(null); // no-fallback: the grown-up tapped Cancel on the price wait; the lookup goes on and a Try again joins it
				return false;
			}

			pricesFailed = outcome == PriceWait.Failed; // the lookup already reported its fault (FallbackArea.Store); the free books still show, and the next visit's refresh asks again
		}

		IReadOnlyList<StoreItem> ordered = InShopOrder(await ReadShopAsync(items)); // Slice 789 C2: the rows come from the database, which holds the answer now
		if (cancel.IsCancellationRequested)
		{
			return false; // no-fallback: the page was left during the read; the next appearance loads again
		}

#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[StoreOrder] free={ordered.Count(i => i.Sale == BookSale.Free)} sold={ordered.Count(i => i.Sale == BookSale.Paid)} firstFree={ordered.Count > 0 && ordered[0].Sale == BookSale.Free}");
#endif
		DrawRows([.. ordered.Select(item => NewRow(item, onShelf))]);
		Show(_allRows.Count == 0 ? EmptyView : ListPanel);
		CountListShown();
		NewBooksFlow.RecordStoreVisit(items); // Slice 470: only a list that loaded and was drawn counts as seen (the 7 days are not touched)
		if (pricesFailed)
		{
			ShowRestoreMessage(AppResources.Store_OfflineTitle, RestoreMessageKind.Notice); // the books that need a price have none yet; the free ones read as usual
		}

		if (!_client.Sales.ConfigKnown)
		{
			_ = StartSilentPriceRefresh(); // Slice 754 B3: the settings have not arrived, so no price wait held the list up; the sold books' prices are asked for quietly
		}

		StartCovers(_allRows.ToList(), cancel);
		return true;
	}

	private enum PriceWait { Done, Failed, Cancelled, Left }

	// Play answers within 15 s and StoreKit within 20 s; past this the lookup is treated as hung, the wait ends on the offline notice and Try again starts a fresh lookup.
	private static readonly TimeSpan PriceLookupTimeout = TimeSpan.FromSeconds(25);

	// The one owner of every read of the store account: load, Appearing refresh, redeem and Restore all go through it, so a second read never runs beside it and the rows are planned once per read.
	private readonly StorePriceCoordinator _prices;

	// The coordinator's one replan path; a page that was left skips it (the next Appearing plans the rows again).
	private Task ReplanWhileShowingAsync() => _lifetime.IsCancellationRequested ? Task.CompletedTask : ReplanRowsAsync();

	private Task<LookupResult> RefreshPrices(IEnumerable<StoreItem> items)
	{
		List<StoreItem> listed = items.ToList();
		return _prices.RefreshAsync(() => _client.Sales.Purchases.RefreshAsync(listed, CancellationToken.None, interactive: true));
	}

	private void ReportPriceLookupFault(Exception ex)
	{
		Debug.WriteLine($"Dino Reader store price lookup failed: {ex}");
		_client.Fallbacks.ReportStore(FallbackArea.Store, FallbackReason.StoreFailed, PageFailed); // a fault is not a Cancel: the offline view, reported
	}

	// Waits for the lookup, or for the grown-up's Cancel, or for the page to be left; the first to finish wins, a finished lookup over a simultaneous Cancel. Cancel and leaving only stop the waiting: the lookup keeps running (until its timeout) and a later wait joins it.
	private async Task<PriceWait> WaitForPricesAsync(IReadOnlyList<StoreItem> items, CancellationToken waitCancel, CancellationToken pageCancel)
	{
		Task<LookupResult> lookup = RefreshPrices(items);
		TaskCompletionSource stop = new(TaskCreationOptions.RunContinuationsAsynchronously);
		using CancellationTokenRegistration onCancel = waitCancel.Register(() => stop.TrySetResult());
		using CancellationTokenRegistration onLeave = pageCancel.Register(() => stop.TrySetResult());
		await Task.WhenAny(lookup, stop.Task);
		if (lookup.IsCompleted)
		{
			LookupResult result = await lookup; // never faults: the lookup reports its own failure; a timeout is a failure too
			return result is LookupResult.Done or LookupResult.Busy ? PriceWait.Done : PriceWait.Failed; // Busy: a Restore or redeem is running, the store is not offline; the free list shows and that read plans the rows when it ends
		}

		return pageCancel.IsCancellationRequested ? PriceWait.Left : PriceWait.Cancelled;
	}

	private StoreRow NewRow(StoreItem item, HashSet<string> onShelf)
	{
		var row = new StoreRow(item, onShelf.Contains(item.Id));
		row.Apply(PlanHere(item, onShelf.Contains(item.Id)), IsIncludedHere(item));
		MarkReader(row);
		return row;
	}

	// Slice 648 D: the one path that draws the store from the rows (load, Appearing, a new-books hand-off, a lock): the just-arrived edge, then the home (it rebuilds its rows only when what they hold changed), then All books when it is open.
	private void RenderStore()
	{
		using var span = MainThreadSpans.Measure(nameof(RenderStore));
		ApplyJustArrived();
		using (MainThreadSpans.Measure("RenderStore.Home"))
		{
			RenderHome();
		}

		using (MainThreadSpans.Measure("RenderStore.Bold"))
		{
			DinoFonts.ApplyBoldTree(HomeStack); // the rows, tiles and "All books" are built or retexted by RenderHome
		}

		using (MainThreadSpans.Measure("RenderStore.AllBooks"))
		{
			RenderAllBooksIfOpen();
		}

		using (MainThreadSpans.Measure("RenderStore.RightPane"))
		{
			SyncRightPane(); // Slice 648 F3: the home's first book, in two panes
		}

		MainThreadSpans.AfterLayout(nameof(RenderStore), this); // Debug: the platform layout that follows (the 738 ms at a lapse was in no span)
	}

	// Covers arrive a few at a time after the list is on screen; a cover that cannot be fetched leaves the plain placeholder.
	private async Task LoadCoversAsync(IReadOnlyList<StoreRow> rows, CancellationToken cancel)
	{
		using var gate = new SemaphoreSlim(CoverParallelism);
		await Task.WhenAll(rows.Select(row => LoadCoverAsync(row, gate, cancel)));
	}

	private async Task LoadCoverAsync(StoreRow row, SemaphoreSlim gate, CancellationToken cancel)
	{
		try
		{
			await gate.WaitAsync(cancel);
			try
			{
				string? path = await _client.CoverPathAsync(row.Item, cancel);
				if (path is not null)
				{
					row.Cover = ImageSource.FromFile(path); // a cover that cannot be fetched leaves what the card shows (Slice 754 B1: the saved book's cover)
					PlusCoverArrived(); // Slice 777: the Dino Plus page copies the covers, so an open one is told
				}
			}
			finally
			{
				gate.Release();
			}
		}
		catch (OperationCanceledException)
		{
			// no-fallback: the page was left; the next appearance picks up the rest.
		}
		catch (Exception ex)
		{
			_client.Fallbacks.ReportStore(FallbackArea.Store, FallbackReason.StoreFailed, PageFailed); // Slice 275: the cover stays a tinted block; the book itself is unaffected
			Debug.WriteLine($"Dino Reader store cover failed: {ex.Message}");
		}
	}

	private void Show(View visible)
	{
		foreach (View view in new View[] { LoadingView, ListPanel, OfflineView, EmptyView })
		{
			view.IsVisible = view == visible;
		}

		SyncPaneLine(); // Slice 648 F3 (D2): the line shows only while panes have content, never across the loading, offline or empty state
		SyncRightPane(); // Slice 648 F3: the home opens the first book at the right once it shows; the offline and empty cards close a peek (SyncRightPane never calls Show)

		DinoFonts.ApplyBoldTree(visible); // the offline and empty words are set before this runs
		PlacePurchaseFooter(visible == OfflineView ? OfflineFooterSlot : HomeFooterSlot); // Restore purchases and the footer note sit at the end of the home, or of the offline view while that shows
		ScheduleDuoLog();
	}

	// Review s648d 3: a page that lies under another one (the home under All books, the filter sheet, the book page, the Plus page or the member sheet; All books under the sheet, the book page or the Plus page; the book page under the Plus page)
	// leaves the accessibility tree with its children, so TalkBack, VoiceOver and UI Automation see only the top page. Maestro on Android also reads views marked not important for accessibility, so the covered page stays in its hierarchy: the flows scope their selectors to the top page (childOf). It stays visible and laid out, so its scroll position stays.
	private void SyncCoveredPages()
	{
		StoreCovered covered = StorePaneRules.Covered(
			allBooks: AllBooksPage.IsVisible,
			filterSheet: FilterSheetView.IsVisible,
			bookPage: BookPage.IsVisible, // in two panes too: it spans all three columns
			search: SearchPage.IsVisible,
			authorPick: _authorPickOpen, // Slice 776 part C: the writers' list lies over the filter sheet (or the panel in All books)
			plus: PlusPage.IsVisible || MemberSheetView.IsVisible || ThankYouShown); // Slice 775 D4 (review 2 #1): "Thank you!" is a full page over everything, like the Plus page: every sync keeps what lies under it out of reach
		CoveredView.SetHidden(FilterSheetView, covered.FilterSheet);
		CoveredView.SetHidden(SearchPage, covered.Search); // Slice 776: under a book or the Plus page
		CoveredView.SetHidden(ListPanel, covered.Home);
		CoveredView.SetHidden(TwoPaneTitle, covered.Home); // Slice 769 B1: the home's own title and member badge row (with the language button) lie under the same pages as the list
		CoveredView.SetHidden(MemberBadgeRow, covered.Home);
		CoveredView.SetHidden(AllBooksPage, covered.AllBooks); // the filter panel is its child
		CoveredView.SetHidden(BookPage, covered.BookPage);
		SyncPaneLine();
		ReportSubPage();
		LogPanes();
		CountTopRowsShown(); // Slice 776 part C: a home drawn under another page is counted when it is uncovered
	}

	/// <summary>Slice 648 D item 1: true while All books, a book page or the Dino Plus page covers the home (the filter sheet and the member sheet are bottom sheets, not sub pages). The gallery hides the bar's header row meanwhile.</summary>
	public bool SubPageOpen => _allBooksOpen || (_bookOpen && !_peek) || _plusOpen || _searchOpen; // the right pane's first book (nobody tapped it) is the home, not a sub page

	/// <summary>A sub page opened or closed (every way: Back, Android Back, a tab change, a lock, a purchase that closes the Plus page).</summary>
	public event Action? SubPageChanged;

	private (bool Open, bool Aside, bool Bar)? _subPageReported;

	// The gallery lays out again when a sub page opens or closes, when the header's stepping aside changes (two panes) or when the bar's visibility changes (Slice 648 F3, D4).
	private void ReportSubPage()
	{
		(bool, bool, bool) now = (SubPageOpen, HeaderStepsAside, BarShown);
		if (_subPageReported == now)
		{
			return;
		}

		_subPageReported = now;
		ApplyShopLanguageButtons(); // two panes draw the home's own button, one pane leaves it to the header
		SubPageChanged?.Invoke();
	}

	private void PlacePurchaseFooter(VerticalStackLayout slot) => slot.MoveInto(PurchaseFooter);

	// Slice 648c: the card's Get, Buy, Try again and Cancel handlers moved to the book page's main button (Store/StorePage.BookPage.cs), which runs the same code.

	// Slice 346: Buy opens the store's own sheet (the grown-up corner is behind the gate; mode is re-checked after each wait). Cancelled and failed change nothing; a bought book downloads as any other.
	private async Task BuyAsync(StoreRow row)
	{
		string? product = row.Item.Products.FirstOrDefault(p => !SubscriptionProducts.Is(p)); // the book's own product (or a bundle), never a subscription plan
		if (product is null)
		{
			return;
		}

		if (await ReadOwnListBehindWaitAsync(row, AppResources.Wait_BuyingBook) == DownloadOutcome.Cancelled || KeptForNewerApp(row))
		{
			return; // Slice 806 D2: nobody pays for a book this app cannot read; a list that could not be read again leaves the buy as it always was
		}

		HideRestoreMessage(); // a buy changes what the last restore counted
		if (!await SellsHereAsync())
		{
			return; // Slice 754 B3: nothing is charged for a book the settings give for free
		}

		_client.Sales.Purchases.RecordShown(product, _allRows.Select(r => r.Item)); // Slice 455: the paid book's buy prompt opened (once per press, as the Gallery's lapsed-book Buy does)
		BuyOutcome? settled = await CheckOwnedFirstAsync(product); // Slice 754: what the account owns comes before the sheet
		if (settled is null && !SoldHere)
		{
			_client.Sales.Purchases.CountLeftBeforeSheet(product, _allRows.Select(r => r.Item), _planShowsTrial);
			await ReplanRowsAsync();
			return; // Slice 754 B3: the settings arrived during the check and give the book for free: no sheet
		}

		BuyOutcome outcome = settled ?? await _wait.RunAsync(WaitStage.GettingFile, AppResources.Wait_BuyingBook, canCancel: false,
			_ => _client.Sales.Purchases.BuyAsync(product, _allRows.Select(r => r.Item), CancellationToken.None, ownedChecked: true));
		await ReplanRowsAsync();
		if (!_mode.IsGrownUp)
		{
			return;
		}

		if (outcome == BuyOutcome.Failed)
		{
			await AlertAsync(AppResources.Store_BuyFailed);
		}
		else if (outcome == BuyOutcome.NotForSale)
		{
			await AlertAsync(AppResources.BookPage_PlusOnlyNote); // Slice 775 D2: the store has no product for it: only Dino Plus has this book
		}
		else if (outcome == BuyOutcome.StoreUnreachable)
		{
#if DEBUG
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[StoreBuy] unreachable dialog row={row.State}"); // the committed flow reads this to prove the "Couldn't reach the store" dialog opened and which state the row kept
#endif
			if (await AskTryAgainAsync())
			{
				await BuyAsync(row);
			}
		}
		else if (outcome == BuyOutcome.Bought)
		{
			FinishBought(row); // Slice 775 D4: the download goes on behind "Thank you!"
		}
		else if (await SayPaymentAnswerAsync(outcome))
		{
			await BuyAsync(row);
		}
	}

	// Slice 754 B3: a Buy or Subscribe never waits for the settings (nothing user-facing awaits the remote config). While they are unknown the press goes on as if books are sold and they are fetched behind it;
	// known and off redraws the rows (the book is free now) and sells nothing.
	private async Task<bool> SellsHereAsync()
	{
		_ = BackgroundWork.Run(FallbackArea.Store, _client.Sales.RefreshUnknownConfigAsync, FallbackReason.StoreFailed); // returns at once when they are known
		if (SoldHere)
		{
			return true; // no await on this path: nothing between the press and the store's sheet can change the trial or the lock
		}

		await ReplanRowsAsync();
		return false;
	}

	// Slice 647a: the store could not be asked for the book's product: say so and offer the same Buy again.
	private async Task<bool> AskTryAgainAsync(string? message = null) =>
		Window?.Page is { } page && await page.DisplayAlertAsync(AppResources.Store_Title, message ?? AppResources.Store_Unreachable, AppResources.Store_TryAgain, AppResources.Common_Cancel);

	private Task AlertAsync(string message) =>
		Window?.Page is { } page ? page.DisplayAlertAsync(AppResources.Store_Title, message, AppResources.Common_Ok) : Task.CompletedTask;

	private async void OnRestorePurchasesClicked(object? sender, EventArgs e)
	{
		await BackgroundWork.Run(FallbackArea.Store, () =>
		{
			UiUsage.Tap(UiControls.Restore); // Slice 352
			return RestoreNowAsync();
		}, FallbackReason.StoreFailed);
	}

	// Slice 396: the 402 strip's "Bought it already? Restore purchases" and Ctrl+R run the very restore the first line runs.
	// The tap lands on the whole strip (a bigger target, one accessibility action); only a strip that carries the link (a 402) acts.
	private async void OnBoughtItAlreadyTapped(object? sender, TappedEventArgs e)
	{
		await BackgroundWork.Run(FallbackArea.Store, () =>
		{
			bool strip = (sender as BindableObject)?.BindingContext is StoreRow { HasBoughtItAlready: true };
			if (strip)
			{
				UiUsage.Tap(UiControls.Restore);
			}

			return strip ? RestoreNowAsync() : Task.CompletedTask;
		}, FallbackReason.StoreFailed);
	}

	private bool _restoring; // a restore is going: the first line already says "Restoring…", so a second tap (or Ctrl+R) is the same restore and is not started again

	private static DateTime? _restoreRequestedAtUtc; // Slice 399: Settings asked for a restore at this UTC time; the Store tab consumes it once. Main thread only.

	/// <summary>
	/// Slice 399: Settings' Restore purchases row. The Store tab owns the restore (its wait text, its result message, its error): this only leaves one request carrying its UTC time, which the tab
	/// consumes at the end of a completed load while it shows, or on an Appearing that finds the catalog loaded. A request older than 30 s is dropped silently. Main thread only.
	/// </summary>
	public static void RequestRestore() => _restoreRequestedAtUtc = DateTime.UtcNow;

	// The one place a request is consumed. Returns true when a restore must run now (its wait text already shows). Off screen the request stays for the next Appearing (or expires);
	// a request that cannot run (catalog not loaded, grown-up gate not met) shows the restore-failed notice; a restore already running answers it.
	private bool TakeRestoreRequest()
	{
		TimeSpan? age = _restoreRequestedAtUtc is { } askedAt ? DateTime.UtcNow - askedAt : null;
		RestoreRequestAction action = StoreRestoreRules.RequestAction(age, _onScreen, _loaded, _mode.IsGrownUp, _restoring); // Slice 555: the decision is in Core
		if (action == RestoreRequestAction.Ignore)
		{
			return false;
		}

		_restoreRequestedAtUtc = null; // every other answer consumes the request (an expired one is dropped silently)
		switch (action)
		{
			case RestoreRequestAction.ShowNotice:
				ShowRestoreMessage(AppResources.Store_OfflineTitle, RestoreMessageKind.Notice); // the notice the Restore link shows when the store could not be asked
				return false;
			case RestoreRequestAction.Run:
				HideRestoreMessage();
				ShowRestoring(true);
				return true;
			default:
				return false; // expired, or the running restore's message is the answer
		}
	}

	// Slice 396 review: one restore at a time, visible from the tap (spinner) and queued behind a buy or a redeem that holds the guard, never dropped. Only the ask-the-store part holds the guard;
	// the book downloads that follow run outside it, so Buy, Subscribe and Redeem keep working while they arrive.
	private async Task RestoreNowAsync()
	{
		if (_restoring)
		{
			return;
		}

		if (_loadCancelled)
		{
			ShowRestoreMessage(AppResources.Store_OfflineTitle, RestoreMessageKind.Notice); // Slice 593: a cancelled price wait leaves no rows: a queued restore says so rather than "Nothing found" over an empty list (a load still running does not set this)
			return;
		}

		_restoring = true;
		HideRestoreMessage(); // the last restore's message never outlives the next try, even when the grown-up gate ends it early
		_restoreRun?.Dispose();
		_restoreRun = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
		ShowRestoring(true);
		try
		{
			await RestorePurchasesAsync(_restoreRun.Token);
		}
		catch (OperationCanceledException) when (_restoreRun is { IsCancellationRequested: true })
		{
			// no-fallback: the grown-up left the tab or started a newer restore; nobody is waiting for a message. Any other cancel (a timeout) goes to the catch-all below. (Slice 396 review check2 #2)
		}
		catch (Exception ex)
		{
			_client.Fallbacks.ReportStore(FallbackArea.Store, FallbackReason.StoreFailed, PageFailed); // Slice 396: a restore that throws shows the "could not ask the store" notice, never a crash from the async-void handlers
			Debug.WriteLine($"Dino Reader store restore failed: {ex}");
			RestoreFailureNotice notice = StoreRestoreRules.FailureNotice(ex is HttpRequestException, _restoreRun is not { IsCancellationRequested: false });
			if (notice != RestoreFailureNotice.None)
			{
				ShowRestoreMessage(notice == RestoreFailureNotice.Offline ? AppResources.Store_OfflineTitle : AppResources.Error_Server, RestoreMessageKind.Notice); // Slice 396 review #3: only a network error says "offline"; nothing shows once the tab is gone
			}
		}
		finally
		{
			_restoring = false;
			ShowRestoring(false);
		}
	}

	private static StorePage? _onScreenStore; // the Store tab while it shows (Appearing to Disappearing), so the Windows head's Ctrl+R finds it without the gallery

	private void ClearOnScreen()
	{
		if (ReferenceEquals(_onScreenStore, this))
		{
			_onScreenStore = null;
		}
	}

	/// <summary>
	/// Ctrl+R on the Windows head (Slice 396): runs Restore from the Store tab, as the first line's link does. Returns whether the key was used: false when the Store tab is not showing or books are not sold
	/// (the Restore link is then not shown either).
	/// </summary>
	public static bool TryRestoreFromKeyboard()
	{
		if (_onScreenStore is not { RestoreLinkRow.IsVisible: true } store || !store._mode.IsGrownUp || DinoKeyTargets.TopPage(store.Window) is not GalleryPage)
		{
			return false; // not showing, not the grown-ups' corner, or a gate, a book or another page is on top of the tab
		}

		store.RestoreFromKeyboard();
		return true;
	}

	private async void RestoreFromKeyboard()
	{
		await BackgroundWork.Run(FallbackArea.Store, RestoreFromKeyboardAsync, FallbackReason.StoreFailed);
	}

	private async Task RestoreFromKeyboardAsync()
	{
		UiUsage.Tap(UiControls.Restore);
		await RestoreNowAsync();
	}

	// Slice 396 (mock RR1): the first line's icon turns into a spinner and its text into "Restoring…" while the run goes; the rest of the Store stays usable.
	private void ShowRestoring(bool running)
	{
		RestoreLineIcon.IsVisible = !running;
		RestoreSpinner.IsVisible = running;
		RestoreSpinner.IsRunning = running;
		RestoreLineLabel.Text = running ? AppResources.Store_Restoring : AppResources.Store_RestorePurchases;
	}

	// One owner of a restore: the run's token is linked to this visit, a new run cancels the old one and Disappearing cancels it. The message appears only when the run finishes un-cancelled.
	// Slice 396 (mock RR1): the first line shows "Restoring…" with a spinner for the run and the Store stays usable, so the wait overlay is not used.
	private async Task RestorePurchasesAsync(CancellationToken cancel)
	{
		PurchaseSnapshot? snapshot = null;
		Task<PurchaseSnapshot>? lateCall = null; // a store call that outlived the exclusive cap: it is not cancelled, so its answer is waited for and applied (Slice 461 review 12)
		await _busy.RunWhenFreeAsync(async () =>
		{
			// Slice 461: an exclusive read of the one price coordinator: it waits for a refresh that is running (never beside it) and plans the rows once when the store answered.
			List<StoreItem> items = _allRows.Select(r => r.Item).ToList();
			Task<PurchaseSnapshot>? call = null;
			LookupResult read = await _prices.ReadExclusiveAsync(() => call = _client.Sales.Purchases.RestoreAsync(items, CancellationToken.None)); // Slice 461 review: the exclusive read has its own generous cap (not the 25 s price timeout) so a sign-in sheet may take longer
			switch (StoreRestoreRules.ReadStep(read == LookupResult.Done, read == LookupResult.TimedOut, call is { IsCompleted: false }, cancel.IsCancellationRequested, _mode.IsGrownUp)) // Slice 555: the decision is in Core
			{
				case RestoreReadStep.UseSnapshot:
					snapshot = await call!;
					break;
				case RestoreReadStep.WaitForLateAnswer:
					lateCall = call; // the sign-in sheet may still be open: the guard was held to the cap and ends with it (the queue is free from here); the purchases service keeps the late answer whatever page shows, the shelf step below runs only while this visit lasts
					Debug.WriteLine("Dino Reader store restore: exclusive cap passed, waiting for the late answer");
					break;
				case RestoreReadStep.ShowNotice:
					ShowRestoreMessage(AppResources.Store_OfflineTitle, RestoreMessageKind.Notice); // the store could not be asked (the lookup reported why)
					break;
			}
		}, cancel); // Slice 396 review #1: leaving the tab ends a restore that is still queued behind a buy
		if (lateCall is not null)
		{
			snapshot = await AwaitLateRestoreAsync(lateCall, cancel);
		}

		switch (StoreRestoreRules.SnapshotStep(snapshot is not null, snapshot?.Reachable ?? false, _mode.IsGrownUp, cancel.IsCancellationRequested))
		{
			case RestoreSnapshotStep.ShowNotice:
				ShowRestoreMessage(AppResources.Store_OfflineTitle, RestoreMessageKind.Notice); // the store could not be asked: the message says so rather than "nothing found"
				break;
			case RestoreSnapshotStep.PutOnShelf:
				await PutRestoredBooksOnShelfAsync(cancel);
				break;
		}
	}

	private async Task<PurchaseSnapshot?> AwaitLateRestoreAsync(Task<PurchaseSnapshot> late, CancellationToken cancel)
	{
		try
		{
			PurchaseSnapshot snapshot = await late.WaitAsync(cancel);
			Debug.WriteLine("Dino Reader store restore: late answer applied");
			return snapshot;
		}
		catch (OperationCanceledException) when (cancel.IsCancellationRequested)
		{
			// no-fallback: the grown-up left the tab; the store call keeps running, the purchases service merges its late answer into what is owned and the coordinator plans the rows again, so nothing is lost
			return null;
		}
		catch (Exception ex)
		{
			_client.Fallbacks.ReportStore(FallbackArea.Store, FallbackReason.StoreFailed, PageFailed);
			Debug.WriteLine($"Dino Reader store restore failed late: {ex}");
			if (StoreRestoreRules.LateFailureShowsNotice(cancel.IsCancellationRequested, _mode.IsGrownUp))
			{
				ShowRestoreMessage(AppResources.Store_OfflineTitle, RestoreMessageKind.Notice);
			}

			return null;
		}
	}

	// Slice 364 (mock S3, "They're on the shelf"): every bought book that is not on the shelf is fetched, one at a time with its own progress (a Failed row too); a bought book already arriving is awaited
	// and counted like the fetched ones. A Get tap that lands while the run is going is awaited, never started twice.
	private async Task PutRestoredBooksOnShelfAsync(CancellationToken cancel)
	{
		IReadOnlySet<string> ownedNow = _client.Sales.Purchases.Snapshot.Owned;
		List<StoreRow> bought = _allRows.Where(r => BookAccess.BoughtProduct(r.Item, ownedNow) is not null && StoreRowRestore.NeedsFetch(_client.Sales.PlanFor(r.Item, onShelf: false))).ToList(); // Slice 384: Restore brings back bought books only; a subscription opens the rest on demand, never all at once
		List<StoreRow> arriving = bought.Where(r => r.State is StoreRowState.Get or StoreRowState.Failed or StoreRowState.Downloading).ToList();
		int alreadyDownloading = arriving.Count(r => r.IsDownloading);
		foreach (StoreRow row in arriving)
		{
			if (row.IsDownloading)
			{
				await row.WhenNotDownloadingAsync(cancel);
			}
			else if (row.State is StoreRowState.Get or StoreRowState.Failed)
			{
				await GetAsync(row); // re-checked now: a row fetched by hand meanwhile (Downloaded) is not fetched again
			}

			if (cancel.IsCancellationRequested || !_mode.IsGrownUp)
			{
				return; // the grown-up left the tab or the corner: no line for a run nobody is watching
			}
		}

		int arrived = arriving.Count(r => r.State == StoreRowState.Downloaded);
		bool catalogOwnsBook = _allRows.Any(r => BookAccess.BoughtProduct(r.Item, ownedNow) is not null); // the store's own owned list counts even for a book the catalog does not show; all on the shelf already is "restored", not "nothing bought"
		// Slice 555: StoreRestoreRules decides (an empty catalog with something owned says nothing rather than guess; else StoreRowRestore.LineFor counts). Slice 384: Restore also brings back a running subscription
		RestoreLine line = StoreRestoreRules.ShelfLine(_allRows.Count, ownedNow.Count, _client.Sales.SubscriptionActive, catalogOwnsBook, arriving.Count, alreadyDownloading, arrived);
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[StoreRestore] toFetch={arriving.Count - alreadyDownloading} downloading={alreadyDownloading} arrived={arrived} line={line}");
#endif
		ShowRestoreLine(line, arrived);
	}

	private void ShowRestoreLine(RestoreLine line, int arrived)
	{
		switch (line)
		{
			case RestoreLine.RestoredOne:
				ShowRestoreMessage(AppResources.Store_Restored_One, RestoreMessageKind.Restored);
				break;
			case RestoreLine.RestoredMany:
				ShowRestoreMessage(AppResources.Format(AppResources.Store_Restored_Other, arrived), RestoreMessageKind.Restored);
				break;
			case RestoreLine.SubscriptionBack:
				ShowRestoreMessage(AppResources.Sub_Active, RestoreMessageKind.Restored);
				break;
			case RestoreLine.AllOnShelf:
				ShowRestoreMessage(AppResources.Store_OnShelf, RestoreMessageKind.Restored);
				break;
			case RestoreLine.NothingFound:
				ShowRestoreMessage(StoreText.NothingFoundMessage(DeviceInfo.Platform, _allRows.Any(r => r.Item.Sale == BookSale.Free && r.State == StoreRowState.Downloaded)), RestoreMessageKind.NothingFound);
				break;
			default:
				HideRestoreMessage(); // every book failed: the rows' own strips say why
				break;
		}
	}

	/// <summary>The look of the dark message (Slice 396): a green check, an amber alert with the Redeem a code action, or an amber alert alone.</summary>
	private enum RestoreMessageKind
	{
		Restored,
		NothingFound,
		Notice,
	}

	// Slice 396 (mock RR2, RR3): a dark message pinned above the tab bar for MessageSeconds, then it goes by itself; a new message, a buy or leaving the tab ends it earlier.
	private void ShowRestoreMessage(string text, RestoreMessageKind kind)
	{
		_messageTimer?.Cancel();
		_messageTimer?.Dispose();
		_messageTimer = new CancellationTokenSource();
		bool restored = kind == RestoreMessageKind.Restored;
		RestoreResultLabel.Text = text;
		RestoreResultIcon.Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString((string)Resources[restored ? "CheckGlyph" : "AlertGlyph"])!;
		RestoreResultIcon.Stroke = (Color)Resources[restored ? "MessageGreen" : "MessageAmber"];
		RestoreResultIcon.StrokeThickness = restored ? 3 : 2.2;
		RestoreRedeemAction.IsVisible = kind == RestoreMessageKind.NothingFound;
		RestoreResultView.IsVisible = true;
		ScheduleDuoLog();
		SemanticScreenReader.Announce(text); // a screen reader user hears the result that disappears after MessageSeconds
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[StoreRestore] message={kind} text={text}");
#endif
		_ = BackgroundWork.Run(FallbackArea.Store, () => HideRestoreMessageLaterAsync(_messageTimer.Token), FallbackReason.StoreFailed);
	}

	private async Task HideRestoreMessageLaterAsync(CancellationToken token)
	{
		try
		{
			await Task.Delay(TimeSpan.FromSeconds(MessageSeconds), token);
			RestoreResultView.IsVisible = false;
		}
		catch (OperationCanceledException)
		{
			// no-fallback: a newer message or a hide replaced this one; the timer of that one hides it.
		}
	}

	private void HideRestoreMessage()
	{
		_messageTimer?.Cancel();
		RestoreResultView.IsVisible = false;
	}

	private async void OnRedeemCodeClicked(object? sender, EventArgs e)
	{
		await BackgroundWork.Run(FallbackArea.Store, () => _busy.RunAsync(() =>
		{
			UiUsage.Tap(UiControls.Pick); // Slice 352: the redeem-code button (the code itself is typed on the store's own screen, never seen here)
			return RedeemCodeAsync();
		}), FallbackReason.StoreFailed);
	}

	private async Task RedeemCodeAsync()
	{
		HideRestoreMessage(); // a redeemed code changes what the last restore counted
		await _external.RunSheetAsync(_client.Sales.Purchases.RedeemCodeAsync); // the store's own redeem screen
		if (await RefreshAfterRedeemAsync() == LookupResult.Failed) // a code redeemed there shows as owned without pressing Restore (the coordinator plans the rows once it is read; a read that passed its cap keeps running and its late answer plans them, so no "offline" for a code that was in fact redeemed)
		{
			ShowRestoreMessage(AppResources.Store_OfflineTitle, RestoreMessageKind.Notice); // the store could not be asked
		}
	}

	// The store can take up to 15 s (Play) or 20 s (StoreKit) to answer: past 500 ms the shared wait overlay shows (Slice 346).
	// An exclusive read: a refresh already running began before the redeem, so it is waited out and the store is read afresh; a fault or timeout is reported by the lookup and leaves the rows as they were.
	private Task<LookupResult> RefreshAfterRedeemAsync()
	{
		List<StoreItem> items = _allRows.Select(r => r.Item).ToList();
		return _wait.RunAsync(WaitStage.GettingFile, AppResources.Wait_CheckingPurchases, canCancel: false,
			_ => _prices.ReadExclusiveAsync(() => _client.Sales.Purchases.RefreshAsync(items, CancellationToken.None))); // Slice 754: not interactive, so it ends only when what the account owns is in; a redeem may wait for a sign-in sheet: the generous exclusive cap, so the overlay always ends
	}

	// settleFirst false (the tour, which leaves the Store at once): the book is queued before any wait; the download waits for the purchase read itself.
	private async Task GetAsync(StoreRow row, bool settleFirst = true)
	{
		if (KeptForNewerApp(row))
		{
			return; // Slice 806 D4: the one check behind Get, the download after buying, "Thank you!", a restore and the tour; the page and the card say why
		}

		row.SetState(StoreRowState.Downloading);
		// The filters in use when Get was tapped, not when the download ends (Slice 134). Slice 776 part C: the Author filter is back, so the author value is real; the age value reads the new 1-5 and 6-9 filters through the same Age group.
		bool ageFilterSet = _selection.Has(StoreFilterGroup.Age);
		bool authorFilterSet = _selection.Has(StoreFilterGroup.Author);
		DownloadOutcome outcome = DownloadOutcome.Failed;
		CancellationToken cancel = row.BeginDownload();
		int run = row.Run;
		try
		{
			if (settleFirst)
			{
				await SettlePurchasesBehindWaitAsync();
			}

			outcome = await _client.Background.AddFromStoreAsync(row.Item, new Progress<double>(row.SetProgress), new Progress<bool>(waiting => row.SetWaitingForStore(waiting, run)), cancel); // Slice 596: every book goes through the one queue
		}
		catch (Exception ex)
		{
			_client.Fallbacks.ReportStore(FallbackArea.Store, FallbackReason.StoreFailed, PageFailed); // Slice 275: StoreClient reports the failures it catches; this is anything else, and the row offers Try again
			Debug.WriteLine($"Dino Reader store download failed: {ex}");
		}
		finally
		{
			row.EndDownload(cancel);
			// Only a finished download shows Downloaded and is counted (Slice 134: which filters were set, not their values); a failed one offers Try again.
			if (outcome == DownloadOutcome.Done)
			{
				_usage.RecordStoreDownload(row.Item, ageFilterSet, authorFilterSet);
			}

			if (row.Run == run)
			{
				await ShowDownloadResultAsync(row, outcome); // an older run's end must not reset a row a newer run now owns (Slice 346 check4 #8)
			}
		}
	}

	// A storage error while asking counts as "not installed": the replan that follows corrects the row.
	private async Task<bool> IsOnShelfAsync(StoreRow row)
	{
		try
		{
			return (await _client.InstalledIdsAsync()).Contains(row.Item.Id);
		}
		catch (Exception ex)
		{
			Debug.WriteLine($"Dino Reader could not read the shelf after a cancel: {ex.Message}");
			_client.Fallbacks.ReportStore(FallbackArea.Store, FallbackReason.StoreFailed, PageFailed);
			return false;
		}
	}

	// Slice 357: a failed Get says why under the row (the server's answer, in the app's language) and offers Try again. A 402 ("You need to buy this book first") goes back to the row's plan, so the Buy button shows where the book can be bought.
	private async Task ShowDownloadResultAsync(StoreRow row, DownloadOutcome outcome)
	{
		if (outcome == DownloadOutcome.Done)
		{
			row.SetState(StoreRowState.Downloaded);
#if DEBUG
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[StoreGet] done id={row.Item.Id}"); // the store-get-gate flow's expect-log marker (Slice 638, RTST-TEST tag)
#endif
			return;
		}

		if (outcome == DownloadOutcome.Cancelled)
		{
			// Slice 346 review pass 5 #5, pass 6: this runs only after the cancelled download has ended (the row stayed Downloading, disabled, until now), so no Get can have joined it.
			// a cancel is not a failure; the row goes back to what is installed (Downloaded for a book already on the shelf, else Get), then the plan decides the rest, with no error
			row.SetState(await IsOnShelfAsync(row) ? StoreRowState.Downloaded : StoreRowState.Get);
			await ReplanRowsAsync();
			return;
		}

		HttpError? error = outcome == DownloadOutcome.Failed ? _client.DownloadErrorFor(row.Item.Id) : null;
		Debug.WriteLine($"Dino Reader store row {row.Item.Id} failed: {error?.Kind.ToString() ?? "no server answer"}");
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[StoreError] row kind={error?.Kind.ToString() ?? "none"}");
#endif
		if (error?.Kind == HttpErrorKind.PaymentRequired)
		{
			await ShowPaymentRequiredAsync(row, error);
			return;
		}

		row.SetState(StoreRowState.Failed, error);
	}

	// The plan decides what the row offers now: where the book can be bought it shows Buy (or Connect to buy) with the message under it. Where the plan still says Get or Waiting
	// there is no way to buy from here, so the row keeps Try again with the message rather than a Get pill that can only fail the same way.
	private async Task ShowPaymentRequiredAsync(StoreRow row, HttpError error)
	{
		row.SetState(StoreRowState.Get);
		await ReplanRowsAsync();
		if (row.State == StoreRowState.Downloaded)
		{
			return; // the replan found the book on the shelf after all
		}

		if (row.State is StoreRowState.Buy or StoreRowState.ConnectToBuy or StoreRowState.PlusOnly or StoreRowState.Unpriced or StoreRowState.PricesLoading or StoreRowState.Finishing)
		{
			row.SetState(row.State, error); // review 647bcd 5: a row that says "Checking prices..." keeps that, never a Try again that can only fail the same way
			return;
		}

		row.SetState(StoreRowState.Failed, error);
	}

	// Slice 346 (review): with the switch on, a download first waits for the store's purchase read (up to 25 s); past 500 ms the shared wait overlay says what is awaited. With the switch off this returns at once.
	private async Task SettlePurchasesBehindWaitAsync()
	{
		if (!_client.Sales.SwitchKnownOn)
		{
			return;
		}

		await _wait.RunAsync(WaitStage.GettingFile, AppResources.Wait_CheckingPurchases, canCancel: false, async _ =>
		{
			await _client.SettlePurchasesAsync(CancellationToken.None);
			return true;
		});
	}

	private async void OnTryAgainClicked(object? sender, EventArgs e)
	{
		await BackgroundWork.Run(FallbackArea.Store, () =>
		{
			UiUsage.Tap(UiControls.Retry); // Slice 352
			return TryAgainClickedAsync();
		}, FallbackReason.StoreFailed);
	}

	private async Task TryAgainClickedAsync()
	{
		if (_loading)
		{
			return; // an appearance load is running: a retry must not start a second LoadAsync over the same rows
		}

		await _busy.RunAsync(RunLoadAsync); // a successful retry counts as loaded, so the next appearance does not reload with a new price wait
	}
}
