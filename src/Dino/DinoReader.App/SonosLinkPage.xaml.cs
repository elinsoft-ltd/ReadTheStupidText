using System.Net;
using System.Text;
using DinoReader.Core;
using DinoReader.Resources.Strings;
using Sirous.Reading.Application.Reading;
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
	private string? _sentProof;
	private string? _sentClaim;
	private string? _claim;
	private bool _claimResolved;
	private bool _proofSent;
	private bool _proofRefused;
	private bool _handbackCounted;
#if ANDROID
	private Android.App.Activity? _sonosHost; // the activity a Sonos app waits on, taken at every press before the gate (the page has no window any more if it is closed meanwhile)
#endif

	public SonosLinkPage(BookPurchases purchases, GrownUpGate gate, GrownUpMode mode)
	{
		_purchases = purchases;
		_gate = gate;
		_mode = mode;
		InitializeComponent();
		LanguagePicker.ItemsSource = _languages.Select(code => LanguageNames.NativeName(code)).ToList();
		LanguagePicker.SelectedIndex = 0;
		WaitOverlay overlay = DinoWait.OverPage();
		LinkRoot.Children.Add(overlay);
		_wait = new WaitController(overlay);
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
		ErrorLabel.IsVisible = false;
	}

	private async void OnConnectClicked(object? sender, EventArgs e)
	{
		if (_done || _code.Length == 0)
		{
			UiUsage.NoteGrownUp(); // nothing to connect: still a grown-up touch for the lock, but not counted
			return;
		}

		UiUsage.Tap(UiControls.Connect); // Slice 724 part D: counted only when the press starts a connect

		ErrorLabel.IsVisible = false;
		string language = _languages[Math.Max(0, LanguagePicker.SelectedIndex)];
		ConnectButton.IsEnabled = false;
		_connecting = true;
		try
		{
#if ANDROID
			_sonosHost = SonosResult.WaitingHostOf(this); // before the gate
#endif
			// Slice 766 item 6: the grown-up gate comes first, then the confirm (Sonos gets its token only now), then the hand-back. A gate that is left or failed sends nothing and leaves the page usable.
			if (!await PassGateAsync())
			{
				return;
			}

			if (_pendingCallback is { } pending)
			{
				await OpenSonosAsync(pending); // a hand-back that failed is tried again without a second confirm
			}
#if DEBUG
			else if (DinoReader.Testing.SonosTestHandBack.TryTake())
			{
				Log("test hand-back"); // Slice 504 B4: no Worker, no store, no remembered proof; straight to the opening (the gate was passed above)
				await OpenSonosAsync(new Uri(DinoReader.Testing.SonosTestHandBack.Callback.OriginalString + TestCallbackTail));
			}
#endif
			else
			{
				await ConnectAsync(language);
			}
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

	// Slice 504 (Kids category): leaving the app for Sonos is a link out, so a child who opened this screen must pass the grown-up gate first. Slice 766 item 6: it is asked before the confirm, so a child who stops at the gate
	// has told Sonos nothing and Sonos keeps getting its "not yet" answer. A passed gate is not remembered: every press asks again unless grown-up mode is on at that moment, since the shelf may have locked meanwhile and a child may hold the phone.
	private async Task<bool> PassGateAsync()
	{
		if (_mode.IsGrownUp || await _gate.RequestAsync(Navigation))
		{
			return true;
		}

		ConnectButton.Text = AppResources.SonosLink_TryAgain;
		Log("not connected: grown-up gate not passed");
		return false;
	}

	private async Task ConnectAsync(string language)
	{
		(HttpStatusCode? status, string body) answer;
		try
		{
			answer = await _wait.RunAsync(WaitStage.GettingFile, AppResources.SonosLink_Connecting, canCancel: true, token => PostAsync(language, token));
		}
		catch (OperationCanceledException)
		{
			// no-fallback: Cancel on the wait; the grown-up stays on the screen and can press Connect again
			Log("cancelled");
			return;
		}

		if (answer.status == HttpStatusCode.NotFound)
		{
			ShowError(AppResources.SonosLink_Expired, "expired");
		}
		else if (_proofSent && SonosProofRenewal.StoreBusy((int?)answer.status))
		{
			// review 3, finding 1: the store could not be asked (429, 503): never link without the proof here, the grown-up tries again in a moment.
			// Slice 466 item 8: only when a proof was sent; a 503 on a link with no proof is the Worker or its database, which the could-not-reach line below says
			ShowError(AppResources.SonosLink_Busy, "store busy");
			ConnectButton.Text = AppResources.SonosLink_TryAgain;
		}
		else if (answer.status != HttpStatusCode.OK || SonosLink.CallbackOf(answer.body) is not { } callback)
		{
			ShowError(AppResources.SonosLink_Failed, "failed");
		}
		else
		{
			await HandBackAsync(callback, language);
		}
	}

	// Slice 439: the Dino subscription's proof goes with the link, so the speakers play the paid books; without a subscription the home is linked with the free books only. A store read that has not run yet (the app was opened by Sonos)
	// is run here, inside the Connecting wait. The Worker refuses a proof that is not a subscription's (400) or that the store does not confirm as active (403): the home is then linked without one rather than not at all.
	private async Task<(HttpStatusCode? Status, string Body)> PostAsync(string language, CancellationToken cancel)
	{
		string? proof = await SubscriptionProofAsync(cancel);
		string? claim = await ClaimForThisCodeAsync();
		(HttpStatusCode? status, string body) answer = await SendConfirmAsync(language, proof, claim, cancel);
		if (proof is not null && answer.status is HttpStatusCode.BadRequest or HttpStatusCode.Forbidden)
		{
			Log("subscription proof refused, linking without it");
			proof = null;
			answer = await SendConfirmAsync(language, null, claim, cancel);
			_proofRefused = answer.status == HttpStatusCode.OK; // Slice 466 item 6: the home is linked free-only, so the grown-up is told before Sonos opens
		}
		else
		{
			_proofRefused = false;
		}

		_proofSent = proof is not null;
		_sentProof = answer.status == HttpStatusCode.OK && SonosLink.ProofStoredOf(answer.body) ? proof : null; // review 3, finding 1: remembered only when the Worker kept it
		_sentClaim = answer.status == HttpStatusCode.OK && SonosLink.ClaimStoredOf(answer.body) ? claim : null; // Slice 466 review medium #1: remembered only when the Worker kept the claim
		return answer;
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

	private async Task<string?> SubscriptionProofAsync(CancellationToken cancel)
	{
		await _purchases.RefreshLastListedAsync(cancel); // review 1, finding 8: always a fresh store read, so a subscription that lapsed since the last read is not sent

		string? proof = _purchases.SubscriptionProof;
		Log(proof is null ? "no subscription proof, linking for the free books" : "linking with the subscription proof");
		return proof;
	}

	private async Task<(HttpStatusCode? Status, string Body)> SendConfirmAsync(string language, string? proof, string? claim, CancellationToken cancel)
	{
		using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
		timeout.CancelAfter(CallTimeout);
		using var content = new StringContent(SonosLink.ConfirmBody(_code, language, proof, claim, AppInfo.Current.VersionString), Encoding.UTF8, JsonMime);
		try
		{
			using HttpResponseMessage response = await Http.PostAsync(SonosEndpoint, content, timeout.Token);
			return (response.StatusCode, await response.Content.ReadAsStringAsync(timeout.Token));
		}
		catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !cancel.IsCancellationRequested)
		{
			// no-fallback: an unreachable server or a timeout is shown to the grown-up as "could not reach", nothing is counted or sent
			return (null, ex.GetType().Name);
		}
	}

	private async Task HandBackAsync(Uri callback, string language)
	{
		await SonosLinkedProof.RememberAsync(_sentProof, _sentClaim); // C4: later renewals replace this proof at the Worker; a link made without one forgets the old one (review 1, finding 7)

		Log($"connected language={language}");
		if (_proofRefused)
		{
			Log("linked free-only, subscription not confirmed: told the grown-up");
			await DisplayAlertAsync(AppResources.SonosLink_Title, AppResources.SonosLink_FreeOnly, AppResources.Common_Ok);
		}

		await OpenSonosAsync(callback);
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
		if (Navigation.NavigationStack.Contains(this))
		{
			await Navigation.PopAsync();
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
			// no-fallback: Sonos could not be opened (the platform throws different types when no app handles the link); the grown-up sees the could-not-reach line and stays on the screen, and Connect tries the hand-back again
			ShowNotOpened($"sonos not opened {ex.GetType().Name}");
		}

		return false;
	}

	private void ShowNotOpened(string marker)
	{
		ShowError(AppResources.SonosLink_Failed, marker);
		ConnectButton.Text = AppResources.SonosLink_TryAgain;
	}

#if ANDROID
	// Slice 766 item 4: a Sonos app that started Dino for a result gets the values as that result, not as a callback address. The result is set first, so any way the activity ends from here still returns it;
	// the page leaves the stack before the finish, because finishing takes the window (and its stack) down.
	private async Task<bool> ReturnResultAsync(Android.App.Activity host, SonosHandBack handBack)
	{
		try
		{
			SonosResult.Set(host, handBack);
			if (Navigation.NavigationStack.Contains(this))
			{
				await Navigation.PopAsync(animated: false);
			}

			host.Finish();
			UiUsage.ScreenOf(UiScreens.SonosLink, UiScreenActions.ResultReturned); // queued on the device at once; the process stays and sends it
			Log("result returned");
			return true;
		}
		catch (Exception ex)
		{
			// no-fallback: the result could not be handed over; the grown-up sees the could-not-reach line, as when Sonos cannot be opened, and Connect tries again
			UiUsage.ScreenOf(UiScreens.SonosLink, UiScreenActions.ResultFailed);
			ShowError(AppResources.SonosLink_Failed, $"result not returned {ex.GetType().Name}");
			ConnectButton.Text = AppResources.SonosLink_TryAgain;
			return false;
		}
	}
#endif

	private void ShowError(string text, string marker)
	{
		ErrorLabel.Text = text;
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
}
