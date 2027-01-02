using System.ComponentModel;
using DinoReader.Core;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader;

/// <summary>
/// Slice 629 (mock <c>NotifyAskUnlock</c>): on an install that never answered about new book notifications, the first unlock covers the shelf with <see cref="OnboardingNotifyPage"/>, and (Slice 701 part F) an install whose tour never began then gets the tour (<see cref="NewBooksPushRules.UnlockSteps"/>). Locking (also by leaving the app) closes it with nothing decided, so it comes back at the next unlock.
/// </summary>
public partial class GalleryPage
{
	private const int NotifyAskRetryMilliseconds = 400;
	private const int NotifyAskMaxWaitMilliseconds = 10 * 60 * 1000; // a modal that stays up this long gives the offer up until the next unlock
	private bool _notifyAskOpen;
	private const int ChooseWaysCloseTries = 15; // about 6 seconds for a Make a passcode page over the update page to close
	private bool _chooseWaysOpen;

	private void AfterFirstUnlock()
	{
		if (UnlockQueueHost.TryTake(UnlockQueueStep.ChooseWays))
		{
			_ = BackgroundWork.Run(FallbackArea.Ui, RunChooseWaysAsync, FallbackReason.BackgroundFailed);
			return; // Slice 826 part G: the page after the update comes first, and it is the one page of this unlock: the notifications question and the old-install tour wait for the next one
		}

		var steps = NewBooksPushRules.UnlockSteps(NewBooksPushController.Available, NewBooksPushController.Prefs.Choice, NewBooksPushController.Prefs.OldPlayAsked, TourSession.NeverStarted);
		if (steps.Count > 0 && UnlockQueueHost.TryTake(UnlockQueueStep.NotifyAsk))
		{
			_ = BackgroundWork.Run(FallbackArea.Store, () => RunUnlockStepsAsync(steps), FallbackReason.StoreFailed);
			return; // one of our pages per unlock (Slice 826 part C)
		}

		if (UnlockQueueHost.TryTake(UnlockQueueStep.Message))
		{
			_ = BackgroundWork.Run(FallbackArea.Ui, RunChangesMessageAsync, FallbackReason.BackgroundFailed); // Slice 828
		}
	}

	// Slice 701 part F: an install that never ran the new setup gets, at its first grown-up unlock, the question (only if never answered) and then the tour. A lock that closes the question decides nothing: neither follows.
	private async Task RunUnlockStepsAsync(IReadOnlyList<UnlockStep> steps)
	{
		if (_notifyAskOpen)
		{
			return;
		}

		_notifyAskOpen = true;
		try
		{
			if (!await ShelfIsFreeAsync())
			{
				return; // the gate or another page is still up: the question waits for the next unlock
			}

			if (steps.Contains(UnlockStep.NotifyAsk) && !await ShowNotifyAskAsync())
			{
				return;
			}

			if (steps.Contains(UnlockStep.Tour))
			{
				await BeginOldInstallTourAsync();
			}
		}
		finally
		{
			_notifyAskOpen = false;
		}
	}

	// The shelf may have locked while the question was up or right after the answer: the tour then begins nothing (no saved T1, no count), and the next unlock offers it again.
	private Task BeginOldInstallTourAsync() => MainThread.InvokeOnMainThreadAsync(() =>
	{
		if (_mode.IsGrownUp && TourSession.BeginForOldInstall())
		{
			ApplyShape(); // no page closes here, so nothing else asks: an open foldable gets the tour's narrow rail from this pass
		}
	});

	// Waits for as long as the shelf stays unlocked: a modal that stays up past a few seconds no longer costs the offer until the next unlock. A lock or ten minutes end the wait (false).
	private async Task<bool> ShelfIsFreeAsync()
	{
		for (int waited = 0; waited < NotifyAskMaxWaitMilliseconds; waited += NotifyAskRetryMilliseconds)
		{
			await Task.Delay(NotifyAskRetryMilliseconds);
			if (!_mode.IsGrownUp)
			{
				return false;
			}

			if (_appeared && Navigation.ModalStack.Count == 0)
			{
				return true;
			}
		}

		return false;
	}

	// True when the grown-up answered; false when the page was closed with nothing decided.
	private async Task<bool> ShowNotifyAskAsync()
	{
		var closed = new TaskCompletionSource<bool?>();
		var page = new OnboardingNotifyPage(_services.GetRequiredService<StoreClient>(), _services.GetRequiredService<ExternalActivityGuard>(), _services.GetRequiredService<UsageCounter>(), onboarding: false, answer =>
		{
			closed.TrySetResult(answer);
			return Task.CompletedTask;
		});
		void CloseOnLock(object? sender, PropertyChangedEventArgs e)
		{
			if (!_mode.IsGrownUp)
			{
				ForgetUnlock(); // the gallery is covered and does not hear this lock: the next unlock must ask again
				closed.TrySetResult(null);
			}
		}

		_mode.PropertyChanged += CloseOnLock;
		try
		{
			await Navigation.PushModalAsync(page);
			bool? answer = await closed.Task;
			await MainThread.InvokeOnMainThreadAsync(async () =>
			{
				if (Navigation.ModalStack.Contains(page))
				{
					await Navigation.PopModalAsync();
				}
			});
			return answer is not null;
		}
		finally
		{
			_mode.PropertyChanged -= CloseOnLock;
		}
	}

	// Slice 826 part G: the page after the update covers the shelf once the shelf is free. Continue saves the ways; leaving it, or a lock that closes it, saves nothing, so it is due again at the next unlock (the queue's place is used either way).
	private async Task RunChooseWaysAsync()
	{
		if (_chooseWaysOpen)
		{
			return;
		}

		_chooseWaysOpen = true;
		try
		{
			if (await ShelfIsFreeAsync())
			{
				await ShowChooseWaysAsync();
			}
		}
		finally
		{
			_chooseWaysOpen = false;
		}
	}

	private async Task ShowChooseWaysAsync()
	{
		LockWaysUpdatePage page = await MainThread.InvokeOnMainThreadAsync(() => new LockWaysUpdatePage(_services.GetRequiredService<IDeviceUnlock>(), _mode));
		void CloseOnLock(object? sender, PropertyChangedEventArgs e)
		{
			if (!_mode.IsGrownUp)
			{
				ForgetUnlock(); // the gallery is covered and does not hear this lock: the next unlock must ask again
				page.Leave();
			}
		}

		_mode.PropertyChanged += CloseOnLock;
		try
		{
			if (!_mode.IsGrownUp)
			{
				ForgetUnlock(); // the lock closed while the page was made (review s826g-1 #2): nothing is pushed, the next unlock asks again
				return;
			}

			await Navigation.PushModalAsync(page);
			await page.Ended;
			await ClosePageAsync(page);
		}
		finally
		{
			_mode.PropertyChanged -= CloseOnLock;
		}
	}

	// Make a passcode may be open over the page when the lock closes (it dismisses itself): wait for it, then pop until the page itself is gone (review s826g-1 #1).
	private async Task ClosePageAsync(LockWaysUpdatePage page)
	{
		for (int tries = 0; tries < ChooseWaysCloseTries; tries++)
		{
			bool gone = await MainThread.InvokeOnMainThreadAsync(async () =>
			{
				if (!Navigation.ModalStack.Contains(page))
				{
					return true;
				}

				if (Navigation.ModalStack.LastOrDefault() == page)
				{
					await Navigation.PopModalAsync();
				}

				return !Navigation.ModalStack.Contains(page);
			});
			if (gone)
			{
				return;
			}

			await Task.Delay(NotifyAskRetryMilliseconds); // the passcode page above it is still closing
		}
	}
}
