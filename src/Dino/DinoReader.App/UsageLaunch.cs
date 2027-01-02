using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// This launch's usage context (Slice 351): the install-age and launch-count buckets, worked out once at start from the first-launch day and launch count kept on the device
/// (never sent, no id), and the seconds since the launch started. One per process, like <see cref="UsageSession"/>. The two stored values go through <see cref="ILaunchStore"/>, so a test uses memory.
/// </summary>
public sealed class UsageLaunch
{
	private readonly Func<long> _tickMilliseconds;
	private readonly long _startedAt;
	private readonly ILaunchStore _store;

	/// <summary>Counts this launch: reads the stored first day and count, saves the new ones and keeps the buckets.</summary>
	public UsageLaunch(ILaunchStore store, DateOnly today, Func<long> tickMilliseconds)
	{
		_store = store;
		_tickMilliseconds = tickMilliseconds;
		_startedAt = tickMilliseconds();
		InstallAge = UsageSource.None;
		LaunchNo = UsageSource.None;
		try
		{
			LaunchHistory.Launch launch = LaunchHistory.Begin(store.FirstDay, store.Launches, today);
			InstallAge = launch.InstallAge;
			LaunchNo = launch.LaunchNo;
			store.Save(launch.FirstDay, launch.Number);
			ListenNo = UsageContext.ListenNoOf(store.Listens); // Slice 500
		}
		catch (Exception)
		{
			// no-fallback: the failure is kept in StoreFailed and UsageCounter reports it once it is built (a preference that cannot be read leaves the buckets "none", never stops the counter)
			StoreFailed = true;
		}
	}

	/// <summary>True when the stored launch history could not be read or saved (Slice 351): the buckets are then "none" or unsaved, and the counter reports it.</summary>
	public bool StoreFailed { get; private set; }

	/// <summary>
	/// Slice 500: the range (<see cref="UsageContext.ListenNoOf"/>) of how many listens this phone has had so far; the count itself stays in <see cref="ILaunchStore"/> and is never sent.
	/// "none" when the stored count could not be read or saved.
	/// </summary>
	public string ListenNo
	{
		get
		{
			lock (_listenGate)
			{
				return _listenNo;
			}
		}
		private set
		{
			lock (_listenGate)
			{
				_listenNo = value;
			}
		}
	}

	// Slice 512 (Slice 500 review): the read-add-save of a listen and the range every other thread's count stamps share one lock, so two listens cannot save the same number and a stamp never sees a half-made change.
	private readonly object _listenGate = new();
	private string _listenNo = UsageSource.None;

	/// <summary>Slice 500: counts one more listen (a book_listened) on this phone, saves it and updates <see cref="ListenNo"/>; the count is capped, so it never overflows.</summary>
	public void CountListen()
	{
		lock (_listenGate)
		{
			try
			{
				int listens = Math.Min(Math.Max(_store.Listens, 0), MaxListens - 1) + 1;
				_store.SaveListens(listens);
				_listenNo = UsageContext.ListenNoOf(listens);
			}
			catch (Exception)
			{
				// no-fallback: the failure is kept in StoreFailed and UsageCounter reports it once (a preference that cannot be saved leaves the range "none", never stops the counter)
				StoreFailed = true;
				_listenNo = UsageSource.None;
			}
		}
	}

	private const int MaxListens = 1_000_000;

	/// <summary>A <see cref="UsageContext"/> install-age bucket.</summary>
	public string InstallAge { get; private set; }

	/// <summary>A <see cref="UsageContext"/> launch-count bucket.</summary>
	public string LaunchNo { get; private set; }

	/// <summary>Whole seconds since this launch started, capped at a day.</summary>
	public int SinceLaunch() => UsageContext.SinceLaunchOf(TimeSpan.FromMilliseconds(_tickMilliseconds() - _startedAt));
}

/// <summary>
/// Slice 756: where this install came from (an <see cref="InstallCampaign"/> value): read once in the background, kept on the device, stamped on every later count and sent once as
/// <c>install_source</c>. One per process. A read that failed is tried again at the next launch, <see cref="MaxReads"/> times in all, and is then "unavailable".
/// A platform with no source (<paramref name="source"/> null) reads and sends nothing, so its counts carry no field at all.
/// </summary>
public sealed class InstallCampaignRun(IInstallCampaignStore store, IInstallSource? source, Action<string>? log = null)
{
	public const int MaxReads = 3;

	private readonly SemaphoreSlim _gate = new(1, 1);
	private volatile string? _campaign = StoredOrNull(store);
	private bool _readThisLaunch;
	private bool _sentThisLaunch;

	/// <summary>The value every count carries, or null while it is not known.</summary>
	public string? Campaign => _campaign;

	/// <summary>
	/// Reads the source if it is still unknown and hands it to <paramref name="send"/> (which says whether the count is settled) if that never happened. Does nothing while counts are off
	/// (<paramref name="countsOn"/>). Safe to call again, from any thread: the counter calls it at start and when a remote config arrives. Never throws.
	/// </summary>
	public async Task RunAsync(bool countsOn, Func<string, bool> send)
	{
		if (!countsOn)
		{
			return;
		}

		await _gate.WaitAsync().ConfigureAwait(false);
		try
		{
			await ReadOnceAsync().ConfigureAwait(false);
			SendOnce(send);
		}
		catch (Exception ex)
		{
			// no-fallback: counting is best effort; a preference that cannot be read or saved leaves the source unknown until the next launch
			log?.Invoke($"install campaign not stored {ex.GetType().Name}");
		}
		finally
		{
			_gate.Release();
		}
	}

	/// <summary>
	/// True only when a real remote config is held, says counts are on, and this launch was picked by the sample rate, besides the grown-up's switch. On iPhone the read is a send (the one-day token goes
	/// to our server), so nothing is read before a config arrives, while telemetry is off remotely, or on a launch the sample left out; a later picked launch reads it (the <c>Fetched</c> handler runs it again).
	/// </summary>
	public static bool MayRead(bool enabled, bool configKnown, TelemetryConfig telemetry, double roll) => enabled && configKnown && telemetry.Enabled && UsageBatch.Samples(telemetry, roll);

	/// <summary>True when counts are on but this launch was not picked by the sample rate: the one <c>install_source</c> is then settled unsent, since a later picked launch is weighted for it too.</summary>
	public static bool NotPicked(bool configKnown, TelemetryConfig telemetry, double roll) => configKnown && telemetry.Enabled && !UsageBatch.Samples(telemetry, roll);

	private async Task ReadOnceAsync()
	{
		if (source is null || _campaign is not null || _readThisLaunch)
		{
			return;
		}

		_readThisLaunch = true;
		string? value = await TryReadAsync(source).ConfigureAwait(false);
		if (value is null)
		{
			int failed = store.FailedReads + 1;
			store.SaveFailedReads(failed);
			log?.Invoke($"install campaign read failed {failed} of {MaxReads}");
			if (failed < MaxReads)
			{
				return;
			}

			value = InstallCampaign.Unavailable;
		}

		store.SaveCampaign(value);
		_campaign = value;
		log?.Invoke($"install campaign {value}");
	}

	private async Task<string?> TryReadAsync(IInstallSource from)
	{
		try
		{
			string? value = await from.ReadAsync().ConfigureAwait(false);
			return InstallCampaign.IsValue(value) ? value : null;
		}
		catch (Exception ex)
		{
			// no-fallback: a store that does not answer is a failed read, tried again at the next launch and counted as "unavailable" in the end
			log?.Invoke($"install campaign read threw {ex.GetType().Name}");
			return null;
		}
	}

	private void SendOnce(Func<string, bool> send)
	{
		if (_campaign is not { } campaign || _sentThisLaunch || store.CampaignSent || !send(campaign))
		{
			return;
		}

		_sentThisLaunch = true; // set first: a save that fails must not send it twice in one launch
		store.SaveCampaignSent();
	}

	private static string? StoredOrNull(IInstallCampaignStore from)
	{
		try
		{
			return InstallCampaign.IsValue(from.Campaign) ? from.Campaign : null;
		}
		catch (Exception)
		{
			// no-fallback: an unreadable preference is an unknown source; the counts go out without the field
			return null;
		}
	}
}

/// <summary>Slice 756: one platform's way to learn where the install came from. Gives an <see cref="InstallCampaign"/> value, or null when the store gave no answer; it may throw.</summary>
public interface IInstallSource
{
	Task<string?> ReadAsync();
}

/// <summary>Slice 756: what is kept about the install's source between launches (preferences on a device): the value itself, never the store's text.</summary>
public interface IInstallCampaignStore
{
	string? Campaign { get; }

	int FailedReads { get; }

	/// <summary>True once the one <c>install_source</c> of this install is settled.</summary>
	bool CampaignSent { get; }

	void SaveCampaign(string campaign);

	void SaveFailedReads(int failed);

	void SaveCampaignSent();
}

/// <summary>Where the first-launch day and the launch count live between launches (preferences on a device).</summary>
public interface ILaunchStore
{
	/// <summary>The day of the first launch (yyyy-MM-dd), or null before any launch.</summary>
	string? FirstDay { get; }

	/// <summary>How many launches were counted so far (0 before any).</summary>
	int Launches { get; }

	void Save(string firstDay, int launches);

	/// <summary>Slice 500: how many listens (book_listened) this phone has had so far (0 before any); kept on the device, never sent as a number.</summary>
	int Listens { get; }

	void SaveListens(int listens);
}
