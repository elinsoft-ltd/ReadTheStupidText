namespace DinoReader.Core;

/// <summary>The keys Dino Reader's Windows window reacts to (Slice 235 part B). Mapped from the platform's own key type in the Windows head only.</summary>
public enum DinoKey
{
	Other,
	Space,
	Left,
	Right,
	Escape,
	Enter,
	Backspace,
	Digit0,
	Digit1,
	Digit2,
	Digit3,
	Digit4,
	Digit5,
	Digit6,
	Digit7,
	Digit8,
	Digit9,

	/// <summary>The vertical arrows: Settings (Slice 235 part C) and the reorder mode (Slice 264) use them.</summary>
	Up,
	Down,

	/// <summary>The context-menu keys, the Menu key and Shift+F10 (Slice 420): on the shelf they open the focused book's options sheet.</summary>
	ContextMenu,
}

/// <summary>Which kind of screen has the keyboard: the shelf, a book being read (or its silent back cover), the grown-up gate, a book's options sheet, or any other page.</summary>
public enum DinoScreen
{
	Other,
	Shelf,
	Reading,
	ReadingBackCover,
	Gate,
	Sheet,
	Reorder, // Slice 264: the shelf's reorder mode

	/// <summary>The Settings list (Slice 235 part C, frame 157): Right opens the focused row in the right pane.</summary>
	Settings,

	/// <summary>The setup steps (the name is from the book picker they had until Slice 701): Space ticks the focused language or plays the page, Enter is Continue.</summary>
	FirstBooks,

	/// <summary>The intro wizard (Slice 325 part E, frame OW6): Enter is Next, Esc is Skip all, the arrows step back and forward.</summary>
	Intro,

	/// <summary>The grown-ups' corner on any tab (Slice 325 part A, frame W1): Ctrl+1/2/3 switch tabs, Esc goes back to the child's shelf.</summary>
	Corner,

	/// <summary>The free preview on Windows with the corner's rail beside it (Slice 648 F1, W3): the reading keys as on <see cref="Reading"/>, plus Ctrl+1..4 and Ctrl+L as a press on that rail row.</summary>
	ReadingPreview,

	/// <summary>The same preview on its last page, the back cover (review 1 item 4): the back cover's keys (Space reads again) and the rail's Ctrl+1..4.</summary>
	ReadingPreviewBackCover,
}

/// <summary>What a key press asks the screen to do.</summary>
public enum DinoKeyAction
{
	None,
	PlayPause,
	PreviousPage,
	NextPage,
	Back,
	CloseSheet,
	ReadAgain,
	GateHoldStart,
	GateHoldEnd,
	GateDigit,
	GateErase,
	GateSubmit,
	SheetActivate,
	OpenRow,
	ReorderCancel,
	ReorderDone,
	ReorderToggle,

	/// <summary>Space let go on the reorder screen (Slice 665): a hold shorter than half a second picks nothing up.</summary>
	ReorderHoldEnd,
	ReorderLeft,
	ReorderRight,
	ReorderUp,
	ReorderDown,
	PickToggle,
	PickContinue,
	IntroNext,
	IntroSkipAll,
	IntroPrevious,
	IntroForward,

	/// <summary>Esc on the corner (any tab): the same way back as the coral button (Slice 325 part A).</summary>
	LeaveCorner,
	CornerBooks,
	CornerPlaylists,
	CornerStore,
	CornerSettings,

	/// <summary>Esc on the kids' shelf: "Close Dino: Kids Books &amp; Stories?", as Android's Back (Slice 325 part C).</summary>
	AskToClose,

	/// <summary>The Menu key or Shift+F10 on the shelf: open the options sheet of the book that has the keyboard (Slice 420; Enter reads the book since Slice 418).</summary>
	OpenBookMenu,

	/// <summary>The Up and Down arrows on the corner (Slice 420): the Settings tab moves the focus one row up or down itself; every other tab lets the arrow through to the native shelf navigation.</summary>
	FocusRowUp,
	FocusRowDown,
}

/// <summary>
/// The keyboard map of Dino Reader's Windows window (mock Batch 46 frame 160): Space plays or pauses (on the back cover it reads again), Left and Right go to the previous and next page, Esc goes back or
/// closes a sheet (on the shelf it asks "Close Dino: Kids Books &amp; Stories?", in the corner it returns to the shelf). On the gate Space held starts and ends the 1 second hold, digits type the sum, Backspace erases and Enter checks. Space and the arrows do nothing while a text field
/// has focus. Keys never mirror, in any language: Left is always previous (Slice 96).
/// </summary>
public static class DinoKeyMap
{
	/// <summary>The action for <paramref name="key"/> going down or up on <paramref name="screen"/>.</summary>
	public static DinoKeyAction Resolve(DinoKey key, DinoScreen screen, bool textFieldFocused, bool keyDown)
	{
		if (!keyDown)
		{
			return OnKeyUp(key, screen);
		}

		if (key == DinoKey.Escape)
		{
			return OnEscape(screen);
		}

		if (textFieldFocused)
		{
			return DinoKeyAction.None;
		}

		return screen switch
		{
			DinoScreen.Reading or DinoScreen.ReadingPreview => OnReading(key, backCover: false),
			DinoScreen.ReadingBackCover or DinoScreen.ReadingPreviewBackCover => OnReading(key, backCover: true),
			DinoScreen.Gate => OnGate(key),
			DinoScreen.Sheet => key is DinoKey.Enter or DinoKey.Space ? DinoKeyAction.SheetActivate : DinoKeyAction.None,
			DinoScreen.Settings or DinoScreen.Corner => OnCorner(key, screen), // Slice 325 part B: the Settings tab is part of the corner, so Right opens its focused row there
			DinoScreen.Reorder => OnReorder(key),
			DinoScreen.FirstBooks => OnFirstBooks(key),
			DinoScreen.Intro => OnIntro(key),
			_ => DinoKeyAction.None,
		};
	}

	// Right opens the focused Settings row; the context-menu keys open the focused book's sheet (Slice 420), on the corner only (the page decides whether a book has the keyboard).
	private static DinoKeyAction OnCorner(DinoKey key, DinoScreen screen) => key switch
	{
		DinoKey.Right => DinoKeyAction.OpenRow,
		DinoKey.ContextMenu when screen == DinoScreen.Corner => DinoKeyAction.OpenBookMenu,
		DinoKey.Up when screen == DinoScreen.Corner => DinoKeyAction.FocusRowUp,
		DinoKey.Down when screen == DinoScreen.Corner => DinoKeyAction.FocusRowDown,
		_ => DinoKeyAction.None,
	};

	// The setup steps (Slice 325 part D, Slice 701): Space ticks what has the focus and Enter is Continue.
	private static DinoKeyAction OnFirstBooks(DinoKey key) => key switch
	{
		DinoKey.Space => DinoKeyAction.PickToggle,
		DinoKey.Enter => DinoKeyAction.PickContinue,
		_ => DinoKeyAction.None,
	};

	// Slice 325 part E (frame OW6): Enter is Next, Left and Right step back and forward; Esc (see OnEscape) is Skip all.
	private static DinoKeyAction OnIntro(DinoKey key) => key switch
	{
		DinoKey.Enter => DinoKeyAction.IntroNext,
		DinoKey.Left => DinoKeyAction.IntroPrevious,
		DinoKey.Right => DinoKeyAction.IntroForward,
		_ => DinoKeyAction.None,
	};

	// A key let go: the gate's Space hold ends, and the reorder screen's Space hold (Slice 665) ends too.
	private static DinoKeyAction OnKeyUp(DinoKey key, DinoScreen screen) => (key, screen) switch
	{
		(DinoKey.Space, DinoScreen.Gate) => DinoKeyAction.GateHoldEnd,
		(DinoKey.Space, DinoScreen.Reorder) => DinoKeyAction.ReorderHoldEnd,
		_ => DinoKeyAction.None,
	};

	// Slice 264: Space lifts the focused cover and drops it again, the arrows move the focus (or the lifted cover), Enter is Done and Esc is Cancel.
	private static DinoKeyAction OnReorder(DinoKey key) => key switch
	{
		DinoKey.Enter => DinoKeyAction.ReorderDone,
		DinoKey.Space => DinoKeyAction.ReorderToggle,
		DinoKey.Left => DinoKeyAction.ReorderLeft,
		DinoKey.Right => DinoKeyAction.ReorderRight,
		DinoKey.Up => DinoKeyAction.ReorderUp,
		DinoKey.Down => DinoKeyAction.ReorderDown,
		_ => DinoKeyAction.None,
	};

	/// <summary>The screen a reading page reports: the preview's rail is the first fact (shown only while the corner is unlocked), the back cover the second.</summary>
	public static DinoScreen ReadingScreenOf(bool previewRailShown, bool onBackCover) =>
		previewRailShown ? (onBackCover ? DinoScreen.ReadingPreviewBackCover : DinoScreen.ReadingPreview) : (onBackCover ? DinoScreen.ReadingBackCover : DinoScreen.Reading);

	/// <summary>The preview's rail (the corner's menu) shows only while it was built and the corner is unlocked; when the corner locks the menu goes and its shortcuts stop (review 1 item 2).</summary>
	public static bool PreviewRailShown(bool built, bool grownUp) => built && grownUp;

	/// <summary>The digit 0 to 9 a key types, or null for any other key.</summary>
	public static int? DigitOf(DinoKey key) =>
		key is >= DinoKey.Digit0 and <= DinoKey.Digit9 ? key - DinoKey.Digit0 : null;

	/// <summary>The digit key behind a typed character (Slice 774 part B): 7, ٧ and ۷ are all the 7, so a keyboard types on the gate in the app language's own digits and in 0-9; any other character is <see cref="DinoKey.Other"/>.</summary>
	public static DinoKey DigitKeyOf(char typed) =>
		NativeDigits.ValueOf(typed) is { } digit ? DinoKey.Digit0 + digit : DinoKey.Other;

	/// <summary>
	/// A Ctrl+digit shortcut (Slice 325 part A, frame W1): Ctrl+1, Ctrl+2 and Ctrl+3 pick the corner's Books, Store and Settings tab. Only the corner has any; the keyboard hook asks this before it
	/// lets a Ctrl key combination pass to the focused control.
	/// </summary>
	public static DinoKeyAction ResolveShortcut(DinoKey key, DinoScreen screen) => screen is DinoScreen.Corner or DinoScreen.ReadingPreview or DinoScreen.ReadingPreviewBackCover // Slice 648 F1 (W3): the Windows preview's rail answers the same four keys, on its back cover too
		? key switch
		{
			DinoKey.Digit1 => DinoKeyAction.CornerBooks,
			DinoKey.Digit2 => DinoKeyAction.CornerPlaylists,
			DinoKey.Digit3 => DinoKeyAction.CornerStore,
			DinoKey.Digit4 => DinoKeyAction.CornerSettings,
			_ => DinoKeyAction.None,
		}
		: DinoKeyAction.None;

	private static DinoKeyAction OnEscape(DinoScreen screen) => screen switch
	{
		DinoScreen.Shelf => DinoKeyAction.AskToClose,
		DinoScreen.Corner => DinoKeyAction.LeaveCorner,
		DinoScreen.Sheet => DinoKeyAction.CloseSheet,
		DinoScreen.Reorder => DinoKeyAction.ReorderCancel,
		DinoScreen.Intro => DinoKeyAction.IntroSkipAll,
		_ => DinoKeyAction.Back,
	};

	private static DinoKeyAction OnReading(DinoKey key, bool backCover) => key switch
	{
		DinoKey.Space => backCover ? DinoKeyAction.ReadAgain : DinoKeyAction.PlayPause,
		DinoKey.Left => DinoKeyAction.PreviousPage,
		DinoKey.Right => DinoKeyAction.NextPage,
		_ => DinoKeyAction.None,
	};

	private static DinoKeyAction OnGate(DinoKey key)
	{
		if (DigitOf(key) is not null)
		{
			return DinoKeyAction.GateDigit;
		}

		return key switch
		{
			DinoKey.Space => DinoKeyAction.GateHoldStart,
			DinoKey.Backspace => DinoKeyAction.GateErase,
			DinoKey.Enter => DinoKeyAction.GateSubmit,
			_ => DinoKeyAction.None,
		};
	}
}
