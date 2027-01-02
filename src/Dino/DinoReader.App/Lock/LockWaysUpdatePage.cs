using DinoReader.Core;
using DinoReader.Resources.Strings;
using Sirous.Reading.Application;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;

namespace DinoReader;

/// <summary>
/// Slice 826 part G (board UpgradeLock): the page people who already have the app meet at their first unlock after the update, in place of the queue's first step (<see cref="UnlockQueueStep.ChooseWays"/>, shown by the gallery over the shelf).
/// The heading, the intro line and the choose-your-ways control (<see cref="LockWaysControl"/>, all ways on at the start, nothing asked or saved until Continue) with the warning under it, and Continue, which runs <see cref="LockWaysSession.ContinueAsync"/>:
/// the phone's own box if face or fingerprint is on, then Make a passcode (no step bar) if passcode is on, then the ways are saved and counted. <see cref="Ended"/> is true after Continue saved, false when the page was left (Back, Esc,
/// or the lock closed: <see cref="Leave"/>), which saves nothing, so the page comes back at the next unlock. It counts <c>lock_ways_page</c> update: shown once, then continue or left once.
/// The views are made once in the constructor; nothing is added or removed while a layout pass runs.
/// </summary>
internal sealed class LockWaysUpdatePage : ContentPage, IDinoKeyTarget
{
	public const string PageId = "LockWaysUpdatePage";
	public const string TitleId = "LockWaysUpdateTitle";
	public const string IntroId = "LockWaysUpdateIntro";
	public const string ContinueId = "LockWaysUpdateContinue";
	private const double ColumnWidth = 560;
	private const double HeadingSize = 28;
	private const double IntroSize = 16;
	private const string IntroInk = "#5a5470";

	private readonly LockWaysSession _session;
	private readonly LockWaysEvents _events = UiUsage.LockWaysEvents();
	private readonly TaskCompletionSource<bool> _ended = new();
	private readonly BusyGuard _continueBusy = new();
	private readonly CoralButton _continue;
	private bool _loaded;
	private bool _shown;

	public LockWaysUpdatePage(IDeviceUnlock unlock, GrownUpMode mode)
	{
		_session = new LockWaysSession(unlock, LockWaysWhere.Update, saveAtOnce: false, firstShown: true, how => PasscodeMaker.MakeAsync(Navigation, mode, how, PasscodeWhere.Update), _events);
		NavigationPage.SetHasNavigationBar(this, false);
		SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.Container);
		BackgroundColor = DinoTokens.Get(DinoTokens.Cream);
		FlowDirection = UiFlow.Screen;
		AutomationId = PageId;
		_continue = UiUsage.Press(new CoralButton { AutomationId = ContinueId, Text = AppResources.Common_Continue }, UiControls.Continue, () => BackgroundWork.Run(FallbackArea.Ui, ContinueAsync));
		Content = BuildContent();
		_session.Changed += ShowWorking;
	}

	/// <summary>True when Continue saved the ways; false when the page was left with nothing saved. Completes once.</summary>
	public Task<bool> Ended => _ended.Task;

	/// <summary>Leaves the page with nothing saved (Back, Esc, or the lock closed): counted <c>left</c> once.</summary>
	public void Leave() => End(false);

	protected override void OnAppearing()
	{
		base.OnAppearing();
		if (!_shown)
		{
			_shown = true;
			_events.Page(LockWaysWhere.Update, LockWaysEnd.Shown);
		}

		if (!_loaded)
		{
			_loaded = true; // Make a passcode and the phone's box come and go over this page: the ways it holds are read once, never again
			BackgroundWork.Run(FallbackArea.Ui, _session.LoadAsync);
		}
	}

	protected override bool OnBackButtonPressed()
	{
		Leave();
		return true;
	}

	// Windows sends Esc to the top page, which is this modal: a page that is no key target gets no Back there.
	DinoScreen IDinoKeyTarget.Screen => DinoScreen.Other;

	bool IDinoKeyTarget.Handle(DinoKeyAction action, DinoKey key)
	{
		if (action != DinoKeyAction.Back)
		{
			return false;
		}

		Leave();
		return true;
	}

	private View BuildContent()
	{
		string title = AppResources.LockWays_UpdateTitle;
		var heading = new Label { AutomationId = TitleId, Text = title, FontSize = HeadingSize, FontAttributes = FontAttributes.Bold, FontFamily = DinoFonts.ForText(title, DinoFonts.Ui), LineHeight = 1.2, TextColor = DinoTokens.Get(DinoTokens.Ink), FlowDirection = UiFlow.ForText(title), HorizontalTextAlignment = TextAlignment.Start };
		SemanticProperties.SetHeadingLevel(heading, SemanticHeadingLevel.Level1);
		string intro = AppResources.LockWays_UpdateIntro;
		var line = new Label { AutomationId = IntroId, Text = intro, FontSize = IntroSize, TextColor = Color.FromArgb(IntroInk), FlowDirection = UiFlow.ForText(intro), HorizontalTextAlignment = TextAlignment.Start };
		var column = new VerticalStackLayout { Spacing = 12, Padding = new Thickness(20, 40, 20, 16), MaximumWidthRequest = ColumnWidth, HorizontalOptions = LayoutOptions.Center, Children = { heading, line, new LockWaysControl(_session, belowCards: null, extraWarning: AppResources.LockWays_ChangeAnyTime) } };
		var grid = new Grid { RowDefinitions = [new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto)] };
		grid.Add(new ScrollView { Content = column }, 0, 0); // a short screen scrolls the cards; Continue stays in reach under it
		_continue.Margin = new Thickness(20, 8, 20, 24);
		_continue.MaximumWidthRequest = ColumnWidth;
		_continue.HorizontalOptions = LayoutOptions.Fill;
		grid.Add(_continue, 0, 1);
		return grid;
	}

	private async Task ContinueAsync()
	{
		await _continueBusy.RunAsync(async () =>
		{
			if (!_ended.Task.IsCompleted && !_session.Working && await _session.ContinueAsync())
			{
				End(true);
			}
		});
	}

	private void End(bool saved)
	{
		if (_ended.TrySetResult(saved))
		{
			_events.Page(LockWaysWhere.Update, saved ? LockWaysEnd.Continue : LockWaysEnd.Left);
		}
	}

	// Continue cannot be pressed while a box, Make a passcode or a store is awaited.
	private void ShowWorking()
	{
		bool active = !_session.Working;
		if (_continue.Active != active)
		{
			_continue.Active = active;
		}
	}
}
