#if DEBUG
using DinoReader.Core.MusicDownloads;

namespace DinoReader;

/// <summary>
/// Slice 656d: Debug-only holds for the music page. <see cref="Hold"/> opens a book-download scope so the music queue waits (every track keeps its state), and
/// <see cref="SetPercent"/> shows one track as Downloading at a fixed percent, so a flow can check the rows without a real download. Driven by the <c>music-queue</c>
/// and <c>music-percent</c> hooks (DinoTestCommands.MusicDownloads.cs).
/// </summary>
internal static class MusicDownloadTestHold
{
	private static readonly Dictionary<string, int> Fakes = [];
	private static IDisposable? _scope;

	public static event Action? Changed;

	public static void Hold()
	{
		_scope ??= BookDownloadSignal.Shared.Begin();
		Changed?.Invoke();
	}

	public static void Release()
	{
		_scope?.Dispose();
		_scope = null;
		lock (Fakes)
		{
			Fakes.Clear();
		}

		Changed?.Invoke();
	}

	public static void SetPercent(string id, int? percent)
	{
		lock (Fakes) // written from the hook thread, read on the main thread
		{
			if (percent is { } value)
			{
				Fakes[id] = value;
			}
			else
			{
				Fakes.Remove(id);
			}
		}

		Changed?.Invoke();
	}

	public static TrackDownloadState? Override(string id)
	{
		lock (Fakes)
		{
			return Fakes.TryGetValue(id, out int percent) ? TrackDownloadState.Downloading(percent) : null;
		}
	}
}
#endif
