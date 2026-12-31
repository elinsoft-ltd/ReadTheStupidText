using System.Diagnostics;

namespace DinoReader;

/// <summary>
/// Set while the app itself hands the screen to another activity. The window stops then, but the grown-up pages must stay: the grown-up is mid-task, not away. <see cref="DinoApp"/> skips its reset while <see cref="IsActive"/>.
/// <see cref="RunAsync"/> is for the camera, the file picker and the share sheet: the visit stays open for a quick return and ends after <see cref="DinoReader.Core.AwayTracker"/>'s 2 minutes away (Slice 691).
/// <see cref="RunSheetAsync"/> is for the store's own sheets (redeem a code, manage a subscription): inside the visit guard, no time limit (Slice 774 part A).
/// </summary>
public sealed class ExternalActivityGuard
{
	private int _depth;

	public bool IsActive => _depth > 0;

	/// <summary>Raised when the last activity returns, so the app can check how long it was away.</summary>
	public event Action? Ended;

	public Task<T> RunAsync<T>(Func<Task<T>> work) => RunCoreAsync(work, sheet: false);

	/// <summary>Runs one of the store's own sheets inside the visit guard: the app going to the background meanwhile does not lock, however long the sheet stays, and the guard ends on every path (done, failed, cancelled, thrown).</summary>
	public Task<T> RunSheetAsync<T>(Func<Task<T>> work) => RunCoreAsync(work, sheet: true);

	private async Task<T> RunCoreAsync<T>(Func<Task<T>> work, bool sheet)
	{
		_depth++;
		using IDisposable guard = sheet ? VisitGuard.Begin("sheet") : VisitGuard.None;
		try
		{
			return await work();
		}
		finally
		{
			_depth--;
			if (_depth == 0)
			{
				Ended?.Invoke();
			}
		}
	}
}

/// <summary>
/// The visit guard (Slice 774 part A): holds <see cref="DinoReader.Core.LockVisit"/> open against the app going to the background while one of the store's own sheets (buying, redeeming a code, managing a subscription) is open.
/// Each guard is a disposable; disposing twice ends it once. Two sheets in a row or nested count each; a lock ends every open guard, so a late dispose from before it does nothing. Android, iOS and Windows all go through here.
/// </summary>
internal static class VisitGuard
{
	/// <summary>A guard that holds nothing (used where no sheet is open).</summary>
	public static IDisposable None => NoGuard.Instance;

	/// <summary>Opens a guard until the returned value is disposed.</summary>
	public static IDisposable Begin(string reason)
	{
		GrownUpMode? mode = IPlatformApplication.Current?.Services.GetService<GrownUpMode>();
		if (mode is null)
		{
			return NoGuard.Instance;
		}

		int token = mode.Visit.BeginGuard();
		Log($"guard {reason}");
		return new Guard(mode, reason, token);
	}

	/// <summary>Holds the guard while <paramref name="work"/> runs; it ends on every path, a throw included.</summary>
	public static async Task<T> WhileAsync<T>(string reason, Func<Task<T>> work)
	{
		using IDisposable guard = Begin(reason);
		return await work();
	}

	private static void Log(string line)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Lock] {line}"); // the lock flows' expect-log markers (RTST-TEST tag)
#endif
		Debug.WriteLine($"Dino Reader lock {line}");
	}

	private sealed class Guard(GrownUpMode mode, string reason, int token) : IDisposable
	{
		private int _ended;

		public void Dispose()
		{
			if (Interlocked.Exchange(ref _ended, 1) == 0)
			{
				mode.Visit.EndGuard(token, DateTimeOffset.UtcNow);
				Log($"guard end {reason}");
			}
		}
	}

	private sealed class NoGuard : IDisposable
	{
		public static readonly NoGuard Instance = new();

		public void Dispose()
		{
			// nothing was guarded: no sheet, or the app has no services yet (a unit-test host)
		}
	}
}
