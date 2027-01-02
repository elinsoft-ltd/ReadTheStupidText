using System.Net;
using System.Text;
using DinoReader.Core;
using DinoReader.Resources.Strings;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Application.Usage;
using Sirous.Reading.Mobile.Shared.Waiting;

namespace DinoReader;

/// <summary>
/// The Link screen (Slice 438): Sonos opens the app with a link code, the grown-up picks the story language (the reading language first) and presses
/// Connect; the app tells the Worker, then opens the Sonos address the Worker returns so Sonos can finish. Nothing about the child is sent: the code and the language.
/// </summary>
public partial class SonosLinkPage : ContentPage
{
	private const string SonosEndpoint = StoreClient.BaseAddress + "/sonos";
	private const string JsonMime = "application/json";
#if DEBUG
	// Slice 766 item 4: the test hand-back carries what the Worker's callback does (made-up values), so an emulator run shows the result path too.
	private const string TestLinkedBody = "test-linked";
	private const int TestReconnectMonths = 3;
	private const string TestCallbackTail = "/addAccount?code=00000000000000000000000000000000&state=sid%3D1%26hhid%3Dtest%26callbackPath%3D%2FaddAccount";
#endif
	private static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(20);
	private static readonly HttpClient Http = new(new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false }) { Timeout = Timeout.InfiniteTimeSpan };

	private readonly IReadOnlyList<string> _languages = SonosLink.LanguagesFor(LanguageChoice.Current());
	private readonly WaitController _wait;
	private readonly BookPurchases _purchases;
	private readonly GrownUpGate _gate;
	private readonly GrownUpMode _mode;
	private string _code = string.Empty;
	private bool _done;
	private Uri? _pendingCallback;
	private bool _connecting;
	private readonly BookSales _sales;
	private string? _sentProof;
	private string? _sentClaim;
	private string? _claim;
	private bool _claimResolved;
	private bool _handbackCounted;
	private bool _offerPlus; // Slice 771 C2: the store said there is no running plan: the button now takes the grown-up to Dino Plus and nothing is linked
	private bool _timeLeftAsked; // the quiet read for the time left runs once per page
	private bool _afterPlus; // the page came back from the Plus page: the next answer says whether Plus was taken
	private const string ReconnectKey = "dino.sonos.reconnect"; // the next reconnect date the Worker gave at the last Connect (a date only)
#if ANDROID
	private Android.App.Activity? _tripHost; // the Sonos app's waiting activity, kept by a trip to the Plus page (null when there was none)
	private bool _cancelling; // Slice 823: a Back that answers "cancelled" is running; a second Back does nothing
	private Android.App.Activity? _sonosHost; // the activity a Sonos app waits on, taken at every press before the gate (the page has no window any more if it is closed meanwhile)
#endif

	public SonosLinkPage(BookPurchases purchases, GrownUpGate gate, GrownUpMode mode, BookSales sales)
	{
		_purchases = purchases;
		_gate = gate;
		_mode = mode;
		_sales = sales;
		InitializeComponent();
		DirectTexts(); // before the handlers exist, so the app-wide first-letter rule leaves these texts alone
		LanguagePicker.ItemsSource = _languages.Select(code => LanguageNames.NativeName(code)).ToList();
		LanguagePicker.SelectedIndex = 0;
		WaitOverlay overlay = DinoWait.OverPage();
		LinkRoot.Children.Add(overlay);
		_wait = new WaitController(overlay);
		ShowReconnect();
#if WINDOWS
		ShowPhoneOnly(); // Slice 771 C4: Windows has no store proof for Sonos
#endif
	}

	// Slice 771c: every text of this page is in the app language and many begin with "Sonos" or "Dino Plus", so the direction comes from the language, never from the first letter. Only the texts take it; the layout never mirrors.
	private void DirectTexts()
	{
		FlowDirection direction = UiCulture.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
		foreach (Label label in new[] { OpenedLabel, TitleLabel, BodyLabel, LanguageLabel, NoteLabel, PlanLabel, ReconnectLabel, OfferLabel, ErrorLabel })
		{
			label.FlowDirection = direction;
			if (label.Text is { } own)
			{
				label.Text = Directed(own);
			}
		}

		ConnectButton.FlowDirection = direction;
		ConnectButton.Text = Directed(ConnectButton.Text);
	}

	// Android takes a paragraph's direction from its first strong letter even in a right-to-left label, so a Farsi or Arabic text is also isolated right to left (as the language card isolates a name).
	private static string Directed(string text) => UiCulture.IsRightToLeft ? LanguageCard.RtlIsolate + text + LanguageCard.PopDirection : text;

	private static string ShownDay(DateTimeOffset date) => SonosPlus.ShownDate(date, AppResources.Culture, TimeZoneInfo.Local);

#if WINDOWS
	private void ShowPhoneOnly()
	{
		ConnectButton.IsVisible = false;
		ShowError(AppResources.SonosPlus_PhoneOnly, "windows: connect from the phone");
	}
#endif

	// Review medium #1 of Slice 771 C: the page closes at once after a link, so the time left is read where it can be seen: a quiet store read starts when the page shows (no wait, no overlay, nothing sent) and the line appears as soon as the
	// store has given an end. A store that answers no plan, not known or nothing says nothing here; the press says it. Skipped while the paid books are off and on Windows.
	protected override void OnAppearing()
	{
		base.OnAppearing();
#if !WINDOWS
		if (!_timeLeftAsked && SonosPlus.PaidBooksOn(_sales.ConfigKnown, _sales.Enabled))
		{
			_timeLeftAsked = true;
			BackgroundWork.Run(FallbackArea.Store, ShowTimeLeftOnOpenAsync, FallbackReason.StoreFailed);
		}
#endif
	}

	private async Task ShowTimeLeftOnOpenAsync()
	{
		SonosPlanRead plan = await _purchases.ReadPlanForSonosAsync(CancellationToken.None);
		if (plan.Answer == SonosPlanAnswer.Plus)
		{
			await MainThread.InvokeOnMainThreadAsync(() => ShowTimeLeft(plan, new SonosConnectDates(null, null)));
		}
	}

	// Slice 771 C3: the 3-month rule is said on the page; a kept next date (made at the last Connect, from the Worker) is shown, and one that has passed says it is time. No kept date, none shown.
	private void ShowReconnect()
	{
		DateTimeOffset? kept = SonosPlus.ParseDate(Preferences.Default.Get(ReconnectKey, string.Empty));
		if (kept is not { } date)
		{
			return;
		}

		if (SonosPlus.ReconnectDue(date, DateTimeOffset.UtcNow))
		{
			ReconnectLabel.Text = Directed(AppResources.SonosPlus_ReconnectDue);
			UiUsage.ScreenOf(UiScreens.SonosLink, UiScreenActions.ReconnectShown);
			return;
		}

		ReconnectLabel.Text = Directed($"{AppResources.SonosPlus_Reconnect} {AppResources.Format(AppResources.SonosPlus_ReconnectOn, ShownDay(date))}");
	}

	/// <summary>Sets the link code this screen connects (the router calls it before the page is shown).</summary>
	public void Load(string code)
	{
		if (_connecting)
		{
			return;
		}

		if (_code != code)
		{
			_claim = null;
			_claimResolved = false;
			_pendingCallback = null;
			_handbackCounted = false;
		}

		_code = code;
		_done = false;
		_offerPlus = false;
		ErrorLabel.IsVisible = false;
		OfferLabel.IsVisible = false;
		if (SonosPlusTrip.Take(code) is { } trip)
		{
			// Slice 771 C2: back from the Plus page with the same link code and story language; the next press reads the store again
			_afterPlus = true;
			LanguagePicker.SelectedIndex = Math.Max(0, _languages.ToList().IndexOf(trip.Language));
#if ANDROID
			_tripHost = trip.Host as Android.App.Activity;
#endif
		}
	}

	private async void OnConnectClicked(object? sender, EventArgs e)
	{
		if (_done || _code.Length == 0)
		{
			return;
		}

		UiUsage.Tap(UiControls.Connect); // Slice 724 part D: counted only when the press starts a connect

		ErrorLabel.IsVisible = false;
		string language = _languages[Math.Max(0, LanguagePicker.SelectedIndex)];
		ConnectButton.IsEnabled = false;
		_connecting = true;
		try
		{
			await GateThenActAsync(language);
		}
		catch (Exception ex)
		{
			// no-fallback: an unexpected failure in the connect flow is shown to the grown-up as the could-not-reach line instead of ending the app
			ShowError(AppResources.SonosLink_Failed, $"unexpected {ex.GetType().Name}");
		}
		finally
		{
			_connecting = false;
			ConnectButton.IsEnabled = true;
		}
	}

	// Slice 766 item 6: the grown-up gate comes first, then the confirm (Sonos gets its token only now), then the hand-back. A gate that is left or failed sends nothing and leaves the page usable.
	private async Task GateThenActAsync(string language)
	{
#if ANDROID
		_sonosHost = SonosResult.WaitingHostOf(this) ?? _tripHost; // before the gate; review high #4: after a trip to Plus the window may not be the Sonos app's, so the activity kept by the trip answers
#endif
		if (!await PassGateAsync())
		{
			return;
		}

		await ActAfterGateAsync(language);
	}

	// What a press does once the gate is passed; only GateThenActAsync calls it.
	private async Task ActAfterGateAsync(string language)
	{
		if (_offerPlus)
		{
			await GoToPlusAsync(language); // buying Plus stays behind the gate
		}
		else if (_pendingCallback is { } pending)
		{
			await OpenSonosAsync(pending); // a hand-back that failed is tried again without a second confirm
		}
#if DEBUG
		else if (!_purchases.UsesPretendStore && DinoReader.Testing.SonosTestHandBack.TryTake())
		{
			Log("test hand-back"); // Slice 504 B4: no Worker, no store, no remembered proof; straight to the opening. With the pretend store on (Slice 771 C) the Plus rule runs first: see PlanAndConnectAsync
			await OpenSonosAsync(new Uri(DinoReader.Testing.SonosTestHandBack.Callback.OriginalString + TestCallbackTail));
		}
#endif
		else
		{
			await ConnectAsync(language);
		}
	}

	// Slice 504 (Kids category): leaving the app for Sonos is a link out, so a child who opened this screen must pass the grown-up gate first. Slice 766 item 6: it is asked before the confirm, so a child who stops at the gate
	// has told Sonos nothing and Sonos keeps getting its "not yet" answer. A passed gate is not remembered: every press asks again unless grown-up mode is on at that moment, since the shelf may have locked meanwhile and a child may hold the phone.
	private async Task<bool> PassGateAsync()
	{
		if (_mode.IsGrownUp || await _gate.RequestAsync(Navigation, GateOrigin.Other))
		{
			return true;
		}

		ConnectButton.Text = Directed(AppResources.SonosLink_TryAgain);
		Log("not connected: grown-up gate not passed");
		return false;
	}

	private async Task ConnectAsync(string language)
	{
		OfferLabel.IsVisible = false;
		PlanLabel.IsVisible = false;
		ConnectButton.Text = Directed(AppResources.SonosLink_Connect);
		bool paidBooksOn = SonosPlus.PaidBooksOn(_sales.ConfigKnown, _sales.Enabled);
		ConnectResult result;
		try
		{
			result = await _wait.RunAsync(WaitStage.GettingFile, AppResources.SonosLink_Connecting, canCancel: true, token => PlanAndConnectAsync(language, paidBooksOn, token));
		}
		catch (OperationCanceledException)
		{
			// no-fallback: Cancel on the wait; the grown-up stays on the screen and can press Connect again
			Log("cancelled");
			return;
		}

		CountAfterPlus(result.Plan.Answer);
		if (result.Plan.Answer == SonosPlanAnswer.Plus)
		{
			ShowTimeLeft(result.Plan, SonosPlus.DatesOf(result.Body)); // as soon as the store read gave an end, before anything is linked
		}

		if (result.Step == SonosConnectStep.OfferPlus)
		{
			OfferPlus("store says no plan", UiScreenActions.PlusOffered);
		}
		else if (result.Step == SonosConnectStep.TryAgain)
		{
			UiUsage.ScreenOf(UiScreens.SonosLink, UiScreenActions.StoreNotReached);
			ShowError(AppResources.SonosPlus_StoreNotReached, "store not reached");
			ConnectButton.Text = Directed(AppResources.SonosLink_TryAgain);
		}
		else
		{
			await HandleAnswerAsync(result, language);
		}
	}

	// Slice 771 C1: the store is asked first and the whole answer awaited (a non-interactive read ends only when the account's plans are known, Slice 754), then the confirm goes with the proof. Never without one while the paid books are on.
	private async Task<ConnectResult> PlanAndConnectAsync(string language, bool paidBooksOn, CancellationToken cancel)
	{
		SonosPlanRead plan = paidBooksOn ? await _purchases.ReadPlanForSonosAsync(cancel) : SonosPlanRead.Unknown;
		SonosConnectStep step = SonosPlus.StepFor(paidBooksOn, plan.Answer);
		if (step != SonosConnectStep.Send)
		{
			return new ConnectResult(step, plan, null, string.Empty);
		}

#if DEBUG
		if (_purchases.UsesPretendStore && DinoReader.Testing.SonosTestHandBack.TryTake())
		{
			return new ConnectResult(step, plan, HttpStatusCode.OK, TestLinkedBody); // Slice 771 C: the Plus rule ran against the pretend store; the Worker is not asked
		}
#endif
		if (plan.Answer == SonosPlanAnswer.Plus)
		{
			MainThread.BeginInvokeOnMainThread(() => ShowTimeLeft(plan, new SonosConnectDates(null, null))); // review high #2: the time left shows as soon as the store read gave an end, before the confirm (the page closes at once after a link)
		}

		string? proof = paidBooksOn ? plan.Proof : _purchases.SubscriptionProof; // paid books off: everything is free, a proof is sent only if there is one
		string? claim = await ClaimForThisCodeAsync();
		(HttpStatusCode? status, string body) answer = await SendConfirmAsync(language, proof, claim, cancel);
		_sentProof = answer.status == HttpStatusCode.OK && SonosLink.ProofStoredOf(answer.body) ? proof : null; // review 3, finding 1: remembered only when the Worker kept it
		_sentClaim = answer.status == HttpStatusCode.OK && SonosLink.ClaimStoredOf(answer.body) ? claim : null; // Slice 466 review medium #1: remembered only when the Worker kept the claim
		return new ConnectResult(step, plan, answer.status, answer.body);
	}

	private sealed record ConnectResult(SonosConnectStep Step, SonosPlanRead Plan, HttpStatusCode? Status, string Body);

	// After a trip to the Plus page the first answer says whether Plus was taken (a running plan now) or left alone (still none); an unknown answer says nothing yet.
	private void CountAfterPlus(SonosPlanAnswer answer)
	{
		if (!_afterPlus || answer == SonosPlanAnswer.NotKnown)
		{
			return;
		}

		_afterPlus = false;
		UiUsage.ScreenOf(UiScreens.SonosLink, answer == SonosPlanAnswer.Plus ? UiScreenActions.PlusTaken : UiScreenActions.PlusLeft);
	}

	private void OfferPlus(string marker, string action)
	{
		_offerPlus = true;
		OfferLabel.IsVisible = true;
		ConnectButton.Text = Directed(AppResources.SonosPlus_SeePlans);
		UiUsage.ScreenOf(UiScreens.SonosLink, action);
		Log(marker);
	}

	private async Task HandleAnswerAsync(ConnectResult result, string language)
	{
#if DEBUG
		if (result.Body == TestLinkedBody)
		{
			Log("test hand-back after the plus rule");
			RememberReconnect(new SonosConnectDates(null, DateTimeOffset.UtcNow.AddMonths(TestReconnectMonths)));
			await OpenSonosAsync(new Uri(DinoReader.Testing.SonosTestHandBack.Callback.OriginalString + TestCallbackTail));
			return;
		}
#endif
		switch (SonosPlus.AnswerOf((int?)result.Status, result.Body))
		{
			case SonosConnectAnswer.Expired:
				ShowError(AppResources.SonosLink_Expired, "expired");
				break;
			case SonosConnectAnswer.PlusNeeded:
				OfferPlus("worker says plus needed", UiScreenActions.PlusRefused); // the store read said otherwise (or the paid books are off here): the Worker's word is final, nothing is linked
				break;
			case SonosConnectAnswer.StoreBusy:
				ShowError(AppResources.SonosLink_Busy, "store busy"); // the store could not be asked (429, 503): never link without the proof, the grown-up tries again in a moment
				ConnectButton.Text = Directed(AppResources.SonosLink_TryAgain);
				break;
			case SonosConnectAnswer.Linked:
				await HandBackAsync(SonosLink.CallbackOf(result.Body)!, language, result); // Linked means CallbackOf found a Sonos address
				break;
			default:
				ShowError(AppResources.SonosLink_Failed, "failed");
				break;
		}
	}

	// Slice 466 item 1: a handle for this link, so a proof bought later is attached to the home with no relink; one per code, kept in SecureStorage until the link settles, so a retry (or a restart after a kill) never replaces it
	// (the Worker stores the claim each confirm sends, so a retry sends the same one). Storage design S4: null when the store cannot be read, so the home is linked without a claim.
	// Review high #5: that answer, null included, is settled once per code: an unreadable store is not asked again on a Connect retry, so a first confirm sent without a claim is never followed by one that creates a claim only in memory.
	private async Task<string?> ClaimForThisCodeAsync()
	{
		if (!_claimResolved)
		{
			_claim = await SonosLinkedProof.PendingClaimAsync(_code);
			_claimResolved = true;
		}

		return _claim;
	}

	private async Task<(HttpStatusCode? Status, string Body)> SendConfirmAsync(string language, string? proof, string? claim, CancellationToken cancel)
	{
		using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
		timeout.CancelAfter(CallTimeout);
		using var content = new StringContent(SonosLink.ConfirmBody(_code, language, proof, claim, AppInfo.Current.VersionString), Encoding.UTF8, JsonMime);
		try
		{
			using var request = new HttpRequestMessage(HttpMethod.Post, SonosEndpoint) { Content = content };
			StoreClient.Label.Apply(request); // Slice 786 F
			using HttpResponseMessage response = await Http.SendAsync(request, timeout.Token);
			return (response.StatusCode, await response.Content.ReadAsStringAsync(timeout.Token));
		}
		catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !cancel.IsCancellationRequested)
		{
			// no-fallback: an unreachable server or a timeout is shown to the grown-up as "could not reach", nothing is counted or sent
			return (null, ex.GetType().Name);
		}
	}

	private async Task HandBackAsync(Uri callback, string language, ConnectResult result)
	{
		await SonosLinkedProof.RememberAsync(_sentProof, _sentClaim); // C4: later renewals replace this proof at the Worker; a link made without one forgets the old one (review 1, finding 7)

		SonosConnectDates dates = SonosPlus.DatesOf(result.Body);
		RememberReconnect(dates);
		Log($"connected language={language}");
		await OpenSonosAsync(callback);
	}

	// Slice 771 C3: the next reconnect date is kept on the device (the page closes at once to return to Sonos and shows it the next time it opens); an answer without one keeps the old date, never a guess.
	private static void RememberReconnect(SonosConnectDates dates)
	{
		DateTimeOffset? kept = SonosPlus.ReconnectToKeep(dates, SonosPlus.ParseDate(Preferences.Default.Get(ReconnectKey, string.Empty)));
		if (kept is { } date)
		{
			Preferences.Default.Set(ReconnectKey, SonosPlus.DateText(date));
		}
	}

	// "Dino Plus: 23 days left, until 22 Jan 2027", or on the last day "Your current Dino Plus period ends today.": true for a renewing and a cancelled plan alike, as the app holds no auto-renew flag. The store read's end wins; the Worker's date fills in when the store gave none.
	private void ShowTimeLeft(SonosPlanRead plan, SonosConnectDates dates)
	{
		SonosTimeLeft left = SonosPlus.TimeLeftOf(plan.Ends ?? dates.PlanEndsAt, DateTimeOffset.UtcNow, TimeZoneInfo.Local);
		if (left.Ends is not { } ends)
		{
			PlanLabel.IsVisible = false;
			return;
		}

		PlanLabel.Text = Directed(left.Kind == SonosTimeLeftKind.EndsToday
			? AppResources.SonosPlus_EndsToday
			: left.Days == 1
				? AppResources.Format(AppResources.SonosPlus_DayLeft, ShownDay(ends))
				: AppResources.Format(AppResources.SonosPlus_DaysLeft, SonosPlus.ShownCount(left.Days, AppResources.Culture), ShownDay(ends)));
		PlanLabel.IsVisible = true;
	}

	// Slice 771 C2: the grown-up took the Plus offer. The link code and story language wait in the trip, the page leaves, and the Store tab shows the Plus page (its own back or a purchase brings the page back with the same code).
	private async Task GoToPlusAsync(string language)
	{
		UiUsage.ScreenOf(UiScreens.SonosLink, UiScreenActions.PlusOpened);
#if ANDROID
		SonosPlusTrip.Begin(_code, language, _sonosHost);
#else
		SonosPlusTrip.Begin(_code, language);
#endif
		StorePage.RequestPlans(); // before the tab switch, so the Store's Appearing finds it
		if (Navigation.NavigationStack.Contains(this))
		{
			await Navigation.PopAsync(animated: false);
		}

		if (!_mode.IsGrownUp)
		{
			_mode.Enter(); // review high #1: the gate answered yes but did not unlock the shelf, and a locked shelf shows no Store tab (an unlocked shelf keeps its lock clock and sees no second unlock)
		}

		_mode.SelectTab(CornerTab.Store);
		Log("to the plus page");
	}

	// The hand-back, after the gate and the confirm (Slice 766 item 6). The callback is kept until the return worked, so a failed one is tried again by the next Connect press without a second confirm;
	// _done is set only when it worked. `handback` is counted once per link, when the return starts (both routes), the endings below say how it ended.
	private async Task OpenSonosAsync(Uri callback)
	{
		_pendingCallback = callback;
		if (!_handbackCounted)
		{
			_handbackCounted = true;
			UiUsage.ScreenOf(UiScreens.SonosLink, UiScreenActions.Handback);
		}

#if ANDROID
		if (_sonosHost is { IsFinishing: false, IsDestroyed: false } sonosHost && SonosLink.HandBackOf(callback) is { } handBack)
		{
			if (await ReturnResultAsync(sonosHost, handBack))
			{
				_pendingCallback = null;
				_done = true;
			}

			return;
		}
#endif
		if (!await OpenCallbackAsync(callback))
		{
			return;
		}

		_pendingCallback = null;
		_done = true;
		await LeavePageAsync(animated: true);
	}

	private async Task LeavePageAsync(bool animated)
	{
		if (Navigation.NavigationStack.Contains(this))
		{
			await Navigation.PopAsync(animated);
		}
	}

	// Slice 766 item 6: opens the callback address. False from OpenAsync means nothing took the address, which is a failed hand-back like a throw: the grown-up stays on the screen and Connect tries again.
	private async Task<bool> OpenCallbackAsync(Uri callback)
	{
		try
		{
			if (await Launcher.Default.OpenAsync(callback))
			{
				UiUsage.ScreenOf(UiScreens.SonosLink, UiScreenActions.CallbackOpened);
				Log("sonos opened");
				return true;
			}

			ShowNotOpened("sonos not opened: nothing takes the address");
		}
		catch (Exception ex)
		{
			// no-fallback: Sonos could not be opened (the platform throws different types when no app handles the link); the grown-up sees the could-not-open-Sonos line and stays on the screen, and Connect tries the hand-back again
			ShowNotOpened($"sonos not opened {ex.GetType().Name}");
		}

		return false;
	}

	// Slice 771c: only the Sonos app could not be opened; the Worker was reached, so the line never says it was not
	private void ShowNotOpened(string marker)
	{
		UiUsage.ScreenOf(UiScreens.SonosLink, UiScreenActions.CallbackFailed); // Slice 780: every failed opening, a refusal by the system and a throw alike, Android and iOS
		ShowError(AppResources.SonosPlus_NotOpened, marker);
		ConnectButton.Text = Directed(AppResources.SonosLink_TryAgain);
	}

#if ANDROID
	// Slice 766 item 4: a Sonos app that started Dino for a result gets the values as that result, not as a callback address. The result is set first, so any way the activity ends from here still returns it;
	// the page leaves the stack before the finish, because finishing takes the window (and its stack) down.
	private async Task<bool> ReturnResultAsync(Android.App.Activity host, SonosHandBack handBack)
	{
		try
		{
			SonosResult.Set(host, handBack);
			await LeaveBeforeFinishAsync();
			host.Finish();
			UiUsage.ScreenOf(UiScreens.SonosLink, UiScreenActions.ResultReturned); // queued on the device at once; the process stays and sends it
			Log("result returned");
			return true;
		}
		catch (Exception ex)
		{
			// no-fallback: the result could not be handed over; the grown-up sees the could-not-open-Sonos line, as when Sonos cannot be opened, and Connect tries again
			UiUsage.ScreenOf(UiScreens.SonosLink, UiScreenActions.ResultFailed);
			ShowError(AppResources.SonosPlus_NotOpened, $"result not returned {ex.GetType().Name}");
			ConnectButton.Text = Directed(AppResources.SonosLink_TryAgain);
			return false;
		}
	}

	// Slice 780: the result is already set here, so a page that cannot leave the stack must not stop the activity from finishing (Sonos would keep waiting).
	private async Task LeaveBeforeFinishAsync()
	{
		try
		{
			await LeavePageAsync(animated: false);
		}
		catch (Exception ex)
		{
			// no-fallback: the finish that follows takes the window and its stack down anyway, and Sonos gets its result
			Log($"page not left before the finish {ex.GetType().Name}");
		}
	}

	// Slice 823: the Sonos app's waiting activity when Back may answer it, else null. The same source as a press (the window's activity, or the one a trip to Plus kept), never a finished or destroyed one.
	private Android.App.Activity? WaitingSonosHost() =>
		(SonosResult.WaitingHostOf(this) ?? _tripHost) is { IsFinishing: false, IsDestroyed: false } host ? host : null;

	// Slice 823: Back with a Sonos app waiting answers "cancelled", leaves the page and closes the window, so the person is in the Sonos app again. The result is set first, as in ReturnResultAsync.
	private async Task CancelToSonosAsync(Android.App.Activity host)
	{
		_cancelling = true;
		try
		{
			SonosResult.SetCancelled(host);
			await LeaveBeforeFinishAsync();
			host.Finish();
			UiUsage.ScreenOf(UiScreens.SonosLink, UiScreenActions.ResultCancelled); // queued on the device at once; the process stays and sends it
			Log("result cancelled");
		}
		catch (Exception ex)
		{
			// no-fallback: the cancelled result could not be set or the window not finished; the page leaves the stack as a plain Back does, so the person is not stuck on it
			Log($"result not cancelled {ex.GetType().Name}");
			await LeaveBeforeFinishAsync();
		}
		finally
		{
			_cancelling = false;
		}
	}

	// Slice 823: true when this Back was taken (answered, or swallowed because the first Back is still running).
	private bool TryCancelToSonos()
	{
		if (_cancelling)
		{
			return true;
		}

		if (_connecting || _done || WaitingSonosHost() is not { } host)
		{
			return false;
		}

		_ = BackgroundWork.Run(FallbackArea.Ui, () => CancelToSonosAsync(host)); // the method catches everything itself
		return true;
	}
#endif

	// Slice 823: the system Back and the navigation bar's arrow. Without a waiting Sonos app (Dino opened from its icon, or by a plain link) and while a connect runs, Back is what it was (Decision 169).
	protected override bool OnBackButtonPressed()
	{
#if ANDROID
		if (TryCancelToSonos())
		{
			return true;
		}
#endif
		return base.OnBackButtonPressed();
	}

	private void ShowError(string text, string marker)
	{
		ErrorLabel.Text = Directed(text);
		ErrorLabel.IsVisible = true;
		Log(marker);
	}

	private static void Log(string line)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[SonosLink] {line}");
#endif
	}
}

/// <summary>
/// Where a Sonos link goes (Slice 438): the platform handlers (Android intent, iOS URL scene) call <see cref="Receive"/> with whatever URL opened the app; a link code
/// reaches the window once it exists (a cold start waits for <see cref="Attach"/>), anything else is ignored.
/// </summary>
public static class SonosLinkRouter
{
	private static readonly SonosLinkSlot Slot = new();

	public static void Receive(string? link)
	{
		if (SonosLink.CodeOf(link) is not { } code)
		{
			return;
		}

		MainThread.BeginInvokeOnMainThread(() => Slot.Offer(code));
	}

	/// <summary>The window is up: sends a link that arrived before it, and every later one, to <paramref name="open"/>.</summary>
	public static void Attach(Action<string> open) => Slot.Attach(open);

	/// <summary>The window is going away: a link that arrives now waits for the next window (only if <paramref name="open"/> is still the attached one, so a newer window is not detached).</summary>
	public static void Detach(Action<string> open) => Slot.Detach(open);

	/// <summary>Slice 771 C2: the grown-up came back from the Plus page; the Connect page for the same code opens again (main thread).</summary>
	public static void Reopen(string code) => MainThread.BeginInvokeOnMainThread(() => Slot.Offer(code));
}

/// <summary>
/// The trip from the Connect page to the Dino Plus page and back (Slice 771 part C2): the link code and the story language wait here while the page is gone, so the Connect page that comes back holds the same ones. On Android the Sonos
/// app's waiting activity is the app's own window, which stays alive meanwhile, so the page finds it again at the next press. Main thread only.
/// </summary>
internal static class SonosPlusTrip
{
	private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10); // review high #3: a trip nobody comes back from dies by itself, whatever else did not run
	private static string? _code;
	private static string _language = string.Empty;
	private static bool _back;
	private static DateTimeOffset _begun;
#if ANDROID
	private static Android.App.Activity? _host;
#endif

	/// <summary>True from the press that opens Plus until the Connect page has come back and taken the trip, and for at most ten minutes.</summary>
	public static bool Pending => _code is not null && DateTimeOffset.UtcNow - _begun < Lifetime;

#if ANDROID
	public static void Begin(string code, string language, Android.App.Activity? host)
	{
		Begin(code, language);
		_host = host;
	}
#endif

	public static void Begin(string code, string language)
	{
		_code = code;
		_language = language;
		_back = false;
		_begun = DateTimeOffset.UtcNow;
#if ANDROID
		_host = null;
#endif
	}

	/// <summary>The Plus page is closed (back, or a purchase finished): the Connect page for the kept code opens again, unless the trip is over.</summary>
	public static void Return()
	{
		if (Pending && _code is { } code && !_back)
		{
			_back = true;
			SonosLinkRouter.Reopen(code);
		}
	}

	/// <summary>Ends a trip nobody came back from (the watch ran out); the code is left to expire as today.</summary>
	public static void Cancel()
	{
		_code = null;
#if ANDROID
		_host = null;
#endif
	}

	/// <summary>The kept story language for <paramref name="code"/> when the page opens after a trip, once; null for any other opening or a trip that is over.</summary>
	public static SonosTrip? Take(string code)
	{
		if (!Pending || _code != code || !_back)
		{
			return null;
		}

		_code = null;
#if ANDROID
		Android.App.Activity? host = _host;
		_host = null; // review medium small #4: a static activity is never kept past the trip
		return new SonosTrip(_language, host);
#else
		return new SonosTrip(_language, null);
#endif
	}
}

/// <summary>What a trip kept: the story language and, on Android, the Sonos app's waiting activity (an <c>Android.App.Activity</c>; null elsewhere).</summary>
internal sealed record SonosTrip(string Language, object? Host);
