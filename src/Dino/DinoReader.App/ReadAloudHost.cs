namespace DinoReader;

/// <summary>
/// Slice 477: what a platform shows and listens to while a book is read aloud with the phone locked: Android's media foreground service with its MediaSession and notification
/// (<c>Platforms/Android/ReadAloudService.cs</c>), iOS's Now Playing info and remote Play/Pause (<c>Platforms/iOS/IosNowPlaying.cs</c>). The Windows head has none (<see cref="Platform"/> stays null).
/// </summary>
internal interface IReadAloudPlatform
{
	/// <summary>Shows the card for the book (its title and cover file, null for none); <see cref="ReadAloudCard.Off"/> removes it and stops the service. Called on the main thread.</summary>
	void Show(ReadAloudCard card, string title, string? coverFile);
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

	public static void Show(ReadAloudCard card, string title, string? coverFile) => Platform?.Show(card, title, coverFile);

	public static void RaisePause() => PauseRequested?.Invoke();

	public static void RaisePlay() => PlayRequested?.Invoke();

	/// <summary>The same two, from a platform callback on any thread (a MediaSession callback, a notification action, an iOS remote command).</summary>
	public static void RaisePauseOnMain() => MainThread.BeginInvokeOnMainThread(RaisePause);

	public static void RaisePlayOnMain() => MainThread.BeginInvokeOnMainThread(RaisePlay);
}
