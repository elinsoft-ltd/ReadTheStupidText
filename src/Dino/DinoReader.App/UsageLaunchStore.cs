namespace DinoReader;

/// <summary>Slice 756: keeps where the install came from in local preferences: one <c>InstallCampaign</c> value, never the store's text.</summary>
public sealed class PreferencesInstallCampaignStore : IInstallCampaignStore
{
	private const string CampaignKey = "dino.usage.installcampaign";
	private const string FailedReadsKey = "dino.usage.installcampaign.failed";
	private const string SentKey = "dino.usage.installcampaign.sent";

	public string? Campaign => Preferences.Default.Get<string?>(CampaignKey, null);

	public int FailedReads => Preferences.Default.Get(FailedReadsKey, 0);

	public bool CampaignSent => Preferences.Default.Get(SentKey, false);

	public void SaveCampaign(string campaign) => Preferences.Default.Set(CampaignKey, campaign);

	public void SaveFailedReads(int failed) => Preferences.Default.Set(FailedReadsKey, failed);

	public void SaveCampaignSent() => Preferences.Default.Set(SentKey, true);
}

/// <summary>Keeps the launch history (Slice 351) in local preferences; it is never read by anything that sends.</summary>
public sealed class PreferencesLaunchStore : ILaunchStore
{
	private const string FirstDayKey = "dino.usage.firstday";
	private const string LaunchesKey = "dino.usage.launches";

	public string? FirstDay => Preferences.Default.Get<string?>(FirstDayKey, null);

	public int Launches => Preferences.Default.Get(LaunchesKey, 0);

	private const string ListensKey = "dino.usage.listens"; // Slice 500

	public int Listens => Preferences.Default.Get(ListensKey, 0);

	public void SaveListens(int listens) => Preferences.Default.Set(ListensKey, listens);

	public void Save(string firstDay, int launches)
	{
		Preferences.Default.Set(FirstDayKey, firstDay);
		Preferences.Default.Set(LaunchesKey, launches);
	}
}
