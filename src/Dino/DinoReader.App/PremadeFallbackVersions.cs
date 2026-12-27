using DinoReader.Core;
using Sirous.Reading.Application;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;

namespace DinoReader;

/// <summary>The book text version and the audio pack version installed on the phone; null when there is none or it could not be read.</summary>
public readonly record struct InstalledBookVersions(int? Text, int? Pack);

/// <summary>
/// Slice 622 item 2: the one lookup of the versions a <c>premade_audio</c> fallback row carries, so the first row of a session has them whichever caller reports first (one silent piece, a whole read, a pack missing on play).
/// The pack version can wait behind a pack swap (<c>AudioPackStore</c>'s swap lock), so it is read off the caller's thread and the row is queued when it is known. Plain .NET, so the tests run the real file.
/// </summary>
public sealed class PremadeFallbackVersions(Func<string, int?> textVersion, Func<string, string, int?> packVersion, Action<string> log)
{
	private readonly object _gate = new();
	private Task _running = Task.CompletedTask;

	/// <summary>Calls <paramref name="queue"/> once with the versions installed for the book: at once for an own book (it has no store text or pack), else from a background thread. A failed lookup still queues the row, without that version.</summary>
	public void Then(string? sourceId, string language, Action<InstalledBookVersions> queue)
	{
		if (UsageEvent.ShelfId(sourceId) is not { } shelfId)
		{
			queue(default);
			return;
		}

		Task lookup = BackgroundWork.Run(FallbackArea.PremadeAudio, () => Task.Run(() => queue(Read(shelfId, BundledTranslations.Key(language)))));
		lock (_gate)
		{
			_running = _running.IsCompleted ? lookup : Task.WhenAll(_running, lookup);
		}
	}

	/// <summary>Completes when every row asked for so far is queued, or after <paramref name="limit"/>: a send never hangs on a long pack swap (the row then goes with the next send).</summary>
	public Task SettledAsync(TimeSpan limit)
	{
		lock (_gate)
		{
			return _running.IsCompleted ? Task.CompletedTask : Task.WhenAny(_running, Task.Delay(limit));
		}
	}

	private InstalledBookVersions Read(string shelfId, string language)
	{
		var versions = new InstalledBookVersions(OrNull("text", () => textVersion(shelfId)), OrNull("pack", () => packVersion(shelfId, language)));
		log($"fallback versions {shelfId}/{language}: text {Shown(versions.Text)}, pack {Shown(versions.Pack)}");
		return versions;
	}

	private int? OrNull(string what, Func<int?> read)
	{
		try
		{
			return read();
		}
		catch (Exception ex)
		{
			// no-fallback: this is the fallback's own report; the row goes out without the version that could not be read
			log($"fallback versions: the {what} version could not be read ({ex.GetType().Name})");
			return null;
		}
	}

	private static string Shown(int? version) => version is { } known ? $"v{known}" : "none";
}
