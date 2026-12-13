using DinoReader.Core.Playlists;

namespace DinoReader;

/// <summary>
/// Slice 477: what a platform shows and listens to while a book is read aloud with the phone locked: Android's media foreground service with its MediaSession and notification
/// (<c>Platforms/Android/ReadAloudService.cs</c>), iOS's Now Playing info and remote Play/Pause (<c>Platforms/iOS/IosNowPlaying.cs</c>). The Windows head has none (<see cref="Platform"/> stays null).
/// </summary>
internal interface IReadAloudPlatform
{
	/// <summary>Shows the card for the book (its title and cover file, null for none); <see cref="ReadAloudCard.Off"/> removes it and stops the service. <paramref name="immediate"/> is false for an Off the page saw while still live (it may be a gap between two reads, so the platform waits <see cref="ReadAloudRules.OffGrace"/>). Called on the main thread, only for the newest page's generation.</summary>
	void Show(ReadAloudCard card, string title, string? coverFile, long generation, bool immediate);

	/// <summary>Slice 598 item 11: <see cref="ReadAloudHost.Details"/> changed (the lock-screen switch flipped, the page moved, a new story): show it at once without a new card. Called on the main thread.</summary>
	void Refresh();
}

/// <summary>
/// Slice 598 item 11: what the lock screen shows beyond the title. <see cref="Mode"/> says whether this is a shelf book (the old card), a playlist with the card on, or a playlist with the card hidden; the rest feeds the card:
/// the "{playlist} · story n of m" line, which queue buttons exist, and the position in the book.
/// </summary>
internal sealed record ReadAloudDetails(LockScreenMode Mode, string Line, bool HasPrevious, bool HasNext, long PositionMs, long DurationMs, string? CoverFile)
{
	/// <summary>A book from the shelf: the Slice 477 card, nothing more.</summary>
	public static ReadAloudDetails ShelfBook { get; } = new(LockScreenMode.ShelfBook, string.Empty, false, false, 0, 0, null);
}

/// <summary>
/// The one meeting point between <c>ReadingPage</c> and the platform adapter. The platform sets <see cref="Platform"/> once at startup and raises <see cref="RaisePause"/> / <see cref="RaisePlay"/> (on the main thread)
/// for the lock screen's Pause and Play; the reading page listens only while it is on the navigation stack.
/// </summary>
internal static class ReadAloudHost
{
	/// <summary>The platform adapter; null where the platform has none (Windows) or before startup.</summary>
	public static IReadAloudPlatform? Platform { get; set; }

	public static event Action? PauseRequested;

	public static event Action? PlayRequested;

	/// <summary>Slice 598 item 11: the lock screen's "previous story" and "next story" (a playlist's card only).</summary>
	public static event Action? PreviousRequested;

	public static event Action? NextRequested;

	/// <summary>The "Show on the phone's lock screen" switch was flipped: a reading page that holds a card redraws it at once.</summary>
	public static event Action? SettingChanged;

	public static void RaiseSettingChanged() => SettingChanged?.Invoke();

#if DEBUG
	private static LockScreenMode? _loggedMode;

	private static void LogMode(ReadAloudDetails details)
	{
		if (_loggedMode != details.Mode)
		{
			_loggedMode = details.Mode;
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[ReadAloud] lock-screen mode {details.Mode}");
		}
	}
#endif

	/// <summary>What the lock screen shows beyond the title, set by the newest page just before the platform is told.</summary>
	public static ReadAloudDetails Details { get; private set; } = ReadAloudDetails.ShelfBook;

	private static long _generation;
	private static long _latest;

	/// <summary>A new generation for a page visit. The page sends every card with its own, and a card from an older visit is dropped, so a page left a moment ago cannot stop the read of the page that replaced it.</summary>
	public static long NextGeneration() => Interlocked.Increment(ref _generation);

	public static void Show(ReadAloudCard card, string title, ReadAloudDetails details, long generation, bool immediate)
	{
		if (ReadAloudRules.IsStaleGeneration(Interlocked.Read(ref _latest), generation))
		{
			return;
		}

		Interlocked.Exchange(ref _latest, generation);
		Details = details;
#if DEBUG
		LogMode(details);
#endif
		Platform?.Show(card, title, details.CoverFile, generation, immediate);
	}

	/// <summary>The details changed while the card stays (a page turned, the switch flipped): the platform redraws at once.</summary>
	public static void Refresh(ReadAloudDetails details, long generation)
	{
		if (ReadAloudRules.IsStaleGeneration(Interlocked.Read(ref _latest), generation) || details == Details)
		{
			return;
		}

		Details = details;
#if DEBUG
		LogMode(details);
#endif
		Platform?.Refresh();
	}

	public static void RaisePause() => PauseRequested?.Invoke();

	public static void RaisePlay() => PlayRequested?.Invoke();

	public static void RaisePrevious() => PreviousRequested?.Invoke();

	public static void RaiseNext() => NextRequested?.Invoke();

	/// <summary>The same two, from a platform callback on any thread (a MediaSession callback, a notification action, an iOS remote command).</summary>
	public static void RaisePauseOnMain() => MainThread.BeginInvokeOnMainThread(RaisePause);

	public static void RaisePlayOnMain() => MainThread.BeginInvokeOnMainThread(RaisePlay);

	public static void RaisePreviousOnMain() => MainThread.BeginInvokeOnMainThread(RaisePrevious);

	public static void RaiseNextOnMain() => MainThread.BeginInvokeOnMainThread(RaiseNext);
}
