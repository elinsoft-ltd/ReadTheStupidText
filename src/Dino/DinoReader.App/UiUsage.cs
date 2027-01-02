using DinoReader.Core;
using Microsoft.Extensions.DependencyInjection;

namespace DinoReader;

/// <summary>
/// Slice 352: the screen the app is on. Pages report themselves through <see cref="Show"/> (most through <c>DinoApp</c>'s page-appearing hook and <see cref="ScreenOf"/>; the wizard and the grown-ups' corner name
/// their own). Every count is stamped with <see cref="Current"/> (<c>blob20</c>), and a screen change is one <c>screen</c> count with the action <c>shown</c>.
/// </summary>
internal static class UiScreen
{
	private static readonly UiScreenTracker Tracker = new();
	private static readonly object Gate = new();

	/// <summary>The screen now shown, or <see cref="UiScreens.None"/> before the first page.</summary>
	public static string Current
	{
		get
		{
			lock (Gate)
			{
				return Tracker.Current;
			}
		}
	}

	/// <summary>Makes <paramref name="screen"/> the current screen; counts <c>screen:shown</c> only when it changed.</summary>
	public static void Show(string screen, object? owner = null)
	{
		bool changed;
		lock (Gate)
		{
			changed = Tracker.Show(screen, owner);
		}

		if (changed && UiScreens.CountsShown(screen)) // Slice 724 part A: the new-books pop-up's showing is Slice 712's count, never a second one here
		{
			CountShown();
		}
	}

	private static readonly ShownCountedThisLaunch ShownCounted = new();

	/// <summary>Counts the current screen as shown; when the counter really recorded it, the launch count has nothing left to add.</summary>
	private static void CountShown()
	{
		if (UiUsage.Screen(UiScreenActions.Shown))
		{
			ShownCounted.Recorded();
		}
	}

	/// <summary>Called right after the launch's <c>app_opened</c> is counted: counts the current screen as shown unless a <c>screen:shown</c> was already recorded this launch (the first page appeared before the config said counting is on, so its count was dropped).</summary>
	public static void CountLaunchScreen()
	{
		if (UiScreens.CountsShown(Current) && ShownCounted.TryClaim())
		{
			UiUsage.Screen(UiScreenActions.Shown);
		}
	}

	/// <summary>The modal page <paramref name="modal"/> closed: puts the screen beneath it back (counted as shown) only when that modal is the one that showed the current screen and the page below raised no appearing event of its own.</summary>
	public static void ModalClosed(Page modal)
	{
		object closed = modal is NavigationPage { RootPage: { } root } ? root : modal;
		string? restored;
		string leaving;
		lock (Gate)
		{
			leaving = Tracker.Current;
			restored = Tracker.Restore(closed);
		}

		if (restored is not null && UiScreens.CountsShown(restored) && UiScreens.CountsRestoreAfter(leaving)) // a pop-up that is only a name leaves the screen beneath counted already
		{
			UiUsage.Screen(UiScreenActions.Shown);
		}
	}

	/// <summary>The screen a page of this type is, or null for a page that is not a screen of its own (a host page, a modal wrapper).</summary>
	public static string? ScreenOf(Page page) => page switch
	{
		FirstRunPage => UiScreens.FirstRun,
		ReadingPage => UiScreens.Reading,
		GatePage => UiScreens.Gate,
		RecordIntroPage => UiScreens.RecordIntro,
		RecordPage => UiScreens.Record,
		UpdatePage => UiScreens.Update,
		CloseQuestionPage => UiScreens.CloseQuestion,
		DropLanguageSheet => UiScreens.DropLanguage,
		RatePopupPage => UiScreens.RatePopup,
		NewBooksPage => UiScreens.NewBooks,
		LanguagePage => UiScreens.Language,
		BackupPage => UiScreens.Backup,
		StoryLanguagesPage => UiScreens.StoryLanguages,
		ReadingSpeedPage => UiScreens.ReadingSpeed,
		AnimalSoundsPage => UiScreens.AnimalSounds,
		MusicSettingsPage => UiScreens.Music,
		UsageCountsPage => UiScreens.UsageCounts,
		AboutPage => UiScreens.About,
		ReportProblemPage => UiScreens.ReportProblem,
		SonosLinkPage => UiScreens.SonosLink,
		GrownUpLockPage => UiScreens.GrownUpLock,
		LockWaysUpdatePage => UiScreens.GrownUpLock, // Slice 826 part G: the page after the update is the same control, counted on the same screen (its own end is lock_ways_page update)
		_ => null,
	};

	/// <summary>The gallery page's screen: the child's shelf, or the grown-ups' corner tab that is open.</summary>
	public static string OfGallery(bool grownUp, CornerTab tab) => !grownUp ? UiScreens.Shelf : tab switch
	{
		CornerTab.Store => UiScreens.CornerStore,
		CornerTab.Settings => UiScreens.CornerSettings,
		CornerTab.Playlists => UiScreens.CornerPlaylists,
		_ => UiScreens.CornerBooks,
	};
}

/// <summary>
/// Slice 352: the one way the app counts a screen action, a button press or a changed setting. Every method counts only closed values (<see cref="UiScreens"/>, <see cref="UiControls"/>, <see cref="UiSettings"/>), is about no book,
/// goes through <see cref="UsageCounter"/> (so the grown-up's switch, the remote <c>telemetry.enabled</c> and the production-build gate all apply), and never throws or changes what the control does.
/// <c>SilentButtonGuardTests</c> fails when a button or tap handler in this app has no call from here.
/// </summary>
internal static class UiUsage
{
	/// <summary>Counts <c>screen: &lt;current screen&gt;:&lt;action&gt;</c> (a <see cref="UiScreenActions"/> name).</summary>
	public static bool Screen(string action) => ScreenOf(UiScreen.Current, action);

	/// <summary>Counts <c>screen:&lt;screen&gt;:&lt;action&gt;</c> for a screen that is not the current one yet (the wizard names its own step); true when the counter queued it.</summary>
	public static bool ScreenOf(string screen, string action) =>
		screen != UiScreens.None && Record(UsageEventName.Screen, UiUsageDetail.Screen(screen, action));

	/// <summary>Counts a press of <paramref name="control"/> (a <see cref="UiControls"/> name) on the current screen.</summary>
	public static void Tap(string control)
	{
		string screen = UiScreen.Current;
		if (screen != UiScreens.None)
		{
			Record(UsageEventName.Tap, UiUsageDetail.Tap(screen, control));
		}
	}

	/// <summary>Slice 604: the reorder mode opened with <paramref name="books"/> books (counted as a bucket, never the number).</summary>
	public static void ReorderEntered(int books) => Record(UsageEventName.ReorderEntered, ReorderUsage.BookBucket(books));

	/// <summary>Slice 604: one drop or key move changed the order.</summary>
	public static void ReorderMoved() => Record(UsageEventName.ReorderMoved, string.Empty);

	/// <summary>Slice 604: the reorder mode closed; <paramref name="moved"/> is whether the order ended different from how it opened.</summary>
	public static void ReorderLeft(bool moved) => Record(UsageEventName.ReorderLeft, ReorderUsage.LeftDetail(moved));

	/// <summary>Slice 788: a cover the system drag hid had to be shown again because the drag's normal end never came.</summary>
	public static void ReorderCoverRestored() => Record(UsageEventName.ReorderCoverRestored, string.Empty);

	/// <summary>Slice 604: the first seconds of the reorder mode dropped more than a quarter of their frames.</summary>
	public static void ReorderSlow() => Record(UsageEventName.ReorderSlow, string.Empty);

	/// <summary>Slice 596: a background-download count (<see cref="UsageEventName.ShelfArrived"/>, <see cref="UsageEventName.DownloadPlan"/>, <see cref="UsageEventName.FirstDownload"/>, <see cref="UsageEventName.QualityUpgrade"/>) with its <see cref="DownloadUsage"/> detail, about no book.</summary>
	public static void Downloads(string name, string detail)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[DownloadUsage] {name} {detail}"); // for a scripted check: a Debug build never sends the count itself
#endif
		Record(name, detail);
	}

	/// <summary>Slice 774 part A: a visit's lock closed. One count per real change from open to locked; the detail is one of <see cref="LockCloseDetails"/>, never anything about the person.</summary>
	public static void LockClosed(LockCloseDetail detail) => Record(UsageEventName.LockClosed, LockCloseDetails.NameOf(detail));

	/// <summary>Slice 774 part B: the counts of one showing of the grown-ups' gate opened from <paramref name="origin"/>; the gate page keeps it and says what happened, so an end counts once.</summary>
	public static GateCounts GateCountsFor(GateOrigin origin) => new(origin, GatePassed, GateWrongAnswer, GateLeft);

	/// <summary>Slice 774 part B, Slice 826 D6: the gate was opened. The gate counts carry only a <see cref="GateOrigins"/> name and a <see cref="LockDoors"/> name, never the question or what was typed.</summary>
	public static void GatePassed(GateOrigin origin, LockDoor method) => RecordLock(UsageEventName.GatePassed, GateCounts.Detail(origin, method));

	/// <summary>Slice 774 part B: a sum or a passcode was sent and it was wrong.</summary>
	public static void GateWrongAnswer(GateOrigin origin, LockDoor method) => RecordLock(UsageEventName.GateWrongAnswer, GateCounts.Detail(origin, method));

	/// <summary>Slice 826 D6: the counts of a failed face or fingerprint and of "Forgot the passcode?", closed words only.</summary>
	public static LockWayCounts LockWayCounts() => new(next => RecordLock(UsageEventName.GateFaceFailed, next), end => RecordLock(UsageEventName.PasscodeForgot, end));

	/// <summary>Slice 826 E4: <c>lock_method_set</c>, <c>lock_ways_page</c> and the Settings row's <c>settings_row</c>, closed words only (the ways on, the default, where, how the page ended); never the passcode.</summary>
	public static LockWaysEvents LockWaysEvents() => new(RecordLock);

	private static void RecordLock(string name, string detail)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[LockUsage] {name} {detail}"); // for a scripted check: a Debug build never sends the count itself
#endif
		Record(name, detail);
	}

	/// <summary>Slice 774 part B: the gate was left unanswered ("Back to my books", the system's Back or Esc).</summary>
	public static void GateLeft(GateOrigin origin) => Record(UsageEventName.GateLeft, GateOrigins.NameOf(origin));

	/// <summary>Counts that <paramref name="setting"/> now has <paramref name="value"/> (both from <see cref="UiSettings.Values"/>); anything else is dropped here, before it is queued.</summary>
	public static void Setting(string setting, string value)
	{
		if (UiSettings.Values.TryGetValue(setting, out IReadOnlyList<string>? allowed) && allowed.Contains(value))
		{
			Record(UsageEventName.SettingChanged, UiUsageDetail.Setting(setting, value));
		}
	}

	/// <summary>
	/// The one way a button gets a counted press: on every press it reads the button's live <c>IsEnabled</c> and the current screen, counts <paramref name="control"/>, and only then runs <paramref name="handler"/>, so the
	/// handler can change the screen (or disable the button) without the count carrying the wrong screen. The count is never registered apart from its handler.
	/// </summary>
	public static T Press<T>(T button, string control, Action handler)
		where T : Button
	{
		button.Clicked += (_, _) => CountThenRun(button, control, handler);
		return button;
	}

	/// <summary><see cref="Press{T}(T, string, Action)"/> for a <see cref="CoralButton"/> (the app's own pill button, which is not a <see cref="Button"/>).</summary>
	public static CoralButton Press(CoralButton button, string control, Action handler)
	{
		button.Clicked += (_, _) => CountThenRun(button, control, handler);
		return button;
	}

	/// <summary>Counts <paramref name="control"/> on the current screen when <paramref name="view"/> is enabled right now, then runs <paramref name="handler"/> either way.</summary>
	public static void CountThenRun(View view, string control, Action handler)
	{
		if (view.IsEnabled)
		{
			Tap(control);
		}

		handler();
	}

	/// <summary>Slice 828: the one-time message for people who already have the app came on screen, or closed (<see cref="ChangesMessage"/>); about no book, and never the price itself.</summary>
	public static void ChangesMessage(ChangesMessageEnd end, ChangesMessageVersion version, int covers, bool priceShown) =>
		Record(DinoReader.Core.ChangesMessage.EventName, DinoReader.Core.ChangesMessage.UsageDetail(end, version, covers, priceShown));

	/// <summary>Counts the app going to the background, with the screen it was on; called just before the queue is flushed.</summary>
	public static void Backgrounded()
	{
		Lifecycle.Backgrounded();
		Record(UsageEventName.AppBackgrounded, UiScreen.Current);
	}

	/// <summary>Counts the app coming back to the front; not the resume some platforms raise at cold start, which follows no background.</summary>
	public static void Resumed()
	{
		if (Lifecycle.Resumed())
		{
			Record(UsageEventName.AppResumed, UiScreen.Current);
		}
	}

	private static readonly UiLifecycle Lifecycle = new();

	private static bool Record(string name, string detail)
	{
		try
		{
			UsageCounter? counter = IPlatformApplication.Current?.Services.GetService<UsageCounter>();
			return counter?.RecordGeneral(name, UsageEvent.NoLanguage, detail) ?? false;
		}
		catch (Exception)
		{
			// no-fallback: counting is best effort and never reports itself or changes what the control does
			return false;
		}
	}
}
