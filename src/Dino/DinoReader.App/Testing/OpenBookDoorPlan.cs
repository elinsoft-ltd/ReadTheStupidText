#if DEBUG || DINO_TEST_BOOKS // Debug app builds, the Windows VM's test package and the DinoReader.Tests link (it defines DINO_TEST_BOOKS); never in a Release app
using System.Globalization;
using DinoReader.Core;

namespace DinoReader.Testing;

/// <summary>
/// Slice 801: what the <c>open-book</c> hook does at a closed door (<see cref="BookDoor"/>). Most flows and checks send the command right after the first run, when the book list or the book's sound is still on its way,
/// so the hook asks for the sound and waits for the door, as a person who taps again would. It never opens a closed book: the open itself goes through <c>StoryActions.ReadAsync</c>, which asks the same door.
/// A flow that staged a closed book on purpose adds <c>door=check</c> and gets the answer at once.
/// </summary>
internal static class OpenBookDoorPlan
{
	internal const string DoorKey = "door";
	internal const string DoorCheck = "check";

	/// <summary>Under the 30 s most flows wait for the reading page and the phone checks wait for the hook's answer (<c>HookAnswerSeconds</c>), with a few seconds left for the page itself; the VM checks wait 40 s.</summary>
	internal const int LimitMilliseconds = 25000;
	internal const int RetryMilliseconds = 250;

	/// <summary>
	/// Waits until the door is open. Returns null when it is, else the failure text that follows <c>HOOK open-book</c>: at once for a reason that cannot clear or when <paramref name="checkOnly"/>, else at the limit.
	/// The sound is asked for at the first closed look and again when the reason changes (a list that came in turns "offline" into "coming").
	/// </summary>
	internal static async Task<string?> WaitAsync(Func<BookDoorAnswer> look, Action ask, bool checkOnly, Func<int, Task> pause, Action<string> log)
	{
		BookDoorReason? asked = null;
		for (int waited = 0; ; waited += RetryMilliseconds)
		{
			BookDoorAnswer door = look();
			if (door.Reason is not { } reason)
			{
				LogOpened(asked, waited, log);
				return null;
			}

			if (reason != asked)
			{
				ask();
				asked = reason;
				log($"[OpenBook] door closed reason={BookDoor.Word(reason)} after {Seconds(waited)} s");
			}

			if (checkOnly || !door.CanArrive || waited >= LimitMilliseconds)
			{
				return Closed(reason, waited);
			}

			await pause(RetryMilliseconds);
		}
	}

	internal static string Closed(BookDoorReason reason, int waited) => $"failed closed reason={BookDoor.Word(reason)} after {Seconds(waited)} s";

	private static void LogOpened(BookDoorReason? asked, int waited, Action<string> log)
	{
		if (asked is not null)
		{
			log($"[OpenBook] door opened after {Seconds(waited)} s");
		}
	}

	private static string Seconds(int milliseconds) => (milliseconds / 1000).ToString(CultureInfo.InvariantCulture);
}
#endif
