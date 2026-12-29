using DinoReader.Core;
using Xamarin.Android.InstallReferrer.Api;

namespace DinoReader;

/// <summary>
/// Slice 756: asks the Google Play app on the phone which link this install came from (Play's Install Referrer; it keeps the answer for 90 days). Only the
/// <see cref="InstallCampaign"/> value leaves this class: Play's text, its click ids and its timestamps are never kept, logged or sent.
/// </summary>
public sealed class InstallReferrerSource : IInstallSource
{
	private static readonly TimeSpan AnswerLimit = TimeSpan.FromSeconds(10);

	public async Task<string?> ReadAsync()
	{
		using InstallReferrerClient? client = InstallReferrerClient.NewBuilder(Android.App.Application.Context)?.Build();
		if (client is null)
		{
			return null;
		}

		var listener = new SetupListener();
		try
		{
			client.StartConnection(listener);
			int code = await listener.Answer.WaitAsync(AnswerLimit).ConfigureAwait(false); // the read below is a call to another app, so it never runs on the main thread
			return code == InstallReferrerClient.InstallReferrerResponse.Ok && client.InstallReferrer is { } details ? InstallCampaign.Of(details.InstallReferrer) : null;
		}
		finally
		{
			client.EndConnection();
		}
	}

	private sealed class SetupListener : Java.Lang.Object, IInstallReferrerStateListener
	{
		private readonly TaskCompletionSource<int> _answer = new(TaskCreationOptions.RunContinuationsAsynchronously);

		public Task<int> Answer => _answer.Task;

		public void OnInstallReferrerSetupFinished(int responseCode) => _answer.TrySetResult(responseCode);

		public void OnInstallReferrerServiceDisconnected() => _answer.TrySetResult(InstallReferrerClient.InstallReferrerResponse.ServiceDisconnected);
	}
}
