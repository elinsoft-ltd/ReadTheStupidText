using DinoReader.Core;
using DinoReader.Resources.Strings;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Usage;
using WaitStage = Sirous.Reading.Application.Reading.WaitStage;

namespace DinoReader;

/// <summary>
/// Slice 470 item P5: the one-time offer for new-book alerts, asked once the Store list is drawn (the store is a grown-ups' place; the corner lock is open here). Yes asks the phone for permission and joins the topic;
/// No is final and the offer never returns (the Settings switch stays). A phone that refuses permission leaves the choice at "no" and shows the explanation.
/// </summary>
public partial class StorePage
{
	private bool _pushOfferStarted;

	private void OfferNewBooksPushOnce()
	{
		if (_pushOfferStarted || !NewBooksPushController.Available || !NewBooksPushRules.OfferDue(NewBooksPushController.Prefs.Choice))
		{
			return;
		}

		_pushOfferStarted = true;
		_ = BackgroundWork.Run(FallbackArea.Store, AskPushOfferAsync, FallbackReason.StoreFailed);
	}

	private async Task AskPushOfferAsync()
	{
		bool? yes = await MainThread.InvokeOnMainThreadAsync(AskOnPageAsync);
		if (yes is null)
		{
			return; // the page was gone: ask again next visit
		}

		if (yes == false)
		{
			await NewBooksPushController.TurnOffAsync();
			return;
		}

		// Review 1 #9: the phone's permission pop-up and the subscribe call can pass 500 ms; the shared wait overlay (shown only after 500 ms) names the wait.
		PushSwitchState state = await MainThread.InvokeOnMainThreadAsync(() => _wait.RunAsync(WaitStage.GettingFile, AppResources.Wait_Saving, canCancel: false, _ => NewBooksPushController.TurnOnAsync()));
		if (state == PushSwitchState.BlockedByPhone)
		{
			await MainThread.InvokeOnMainThreadAsync(() => AlertAsync(AppResources.NewBooksPush_DeniedBody));
		}
	}

	private async Task<bool?> AskOnPageAsync()
	{
		if (Window?.Page is not { } page)
		{
			return null;
		}

		return await LockHolds.WhileAsync("alert", () => page.DisplayAlertAsync(AppResources.NewBooksPush_OfferTitle, AppResources.NewBooksPush_OfferBody, AppResources.NewBooksPush_OfferYes, AppResources.NewBooksPush_OfferNo));
	}
}
