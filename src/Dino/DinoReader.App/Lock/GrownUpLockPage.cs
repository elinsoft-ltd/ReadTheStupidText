using DinoReader.Core;
using DinoReader.Resources.Strings;
using Sirous.Reading.Application;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;

namespace DinoReader;

/// <summary>
/// Slice 826 E2: the Settings page "Grown-up lock" (board LockSettings): the intro line, the choose-your-ways control (<see cref="LockWaysControl"/>, each change saved at once) and "Change passcode", shown only while the passcode is on.
/// The page counts <c>lock_ways_page</c> when it is shown and when it is left; each save counts <c>lock_method_set</c> (where = settings). Nothing is saved because the page was opened.
/// </summary>
internal sealed class GrownUpLockPage : SettingsSubPage
{
	private const string IntroId = "LockWaysIntro";
	private const string ChangeRowId = "LockWaysChangePasscode";
	private const double IntroSize = 16;
	private const string IntroInk = "#5a5470";

	private readonly LockWaysSession _session;
	private readonly LockWaysEvents _events = UiUsage.LockWaysEvents();
	private readonly BusyGuard _changeBusy = new();
	private readonly View _changeCard;
	private bool _shown;

	public GrownUpLockPage(IDeviceUnlock unlock, GrownUpMode mode)
		: base(AppResources.LockWays_Title)
	{
		_session = new LockWaysSession(unlock, LockWaysWhere.Settings, saveAtOnce: true, firstShown: false, how => PasscodeMaker.MakeAsync(Nav, mode, how, PasscodeWhere.Settings), _events);
		_changeCard = SettingsRows.RowsCard([SettingsRows.NavRow(AppResources.LockWays_Change, null, _session.ChangePasscodeAsync, _changeBusy, automationId: ChangeRowId)]);
		Body.Children.Add(new Label { AutomationId = IntroId, Text = AppResources.LockWays_Intro, FontSize = IntroSize, TextColor = Color.FromArgb(IntroInk), FlowDirection = UiFlow.ForText(AppResources.LockWays_Intro), Padding = new Thickness(20, 10, 20, 0) });
		Body.Children.Add(new LockWaysControl(_session, _changeCard) { Padding = new Thickness(20, 4, 20, 0) });
		_session.Changed += ShowChange;
		ShowChange();
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		if (!_shown)
		{
			_shown = true;
			_events.Page(LockWaysWhere.Settings, LockWaysEnd.Shown);
		}

		BackgroundWork.Run(FallbackArea.Ui, _session.LoadAsync); // the phone's faces and the passcode are read again each time the page shows
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		if (_shown)
		{
			_shown = false;
			_events.Page(LockWaysWhere.Settings, LockWaysEnd.Left);
		}
	}

	// "Change passcode" shows only while the passcode is on.
	private void ShowChange() => _changeCard.IsVisible = LockWaysPlan.ChangePasscodeShown(_session.Ways);
}
