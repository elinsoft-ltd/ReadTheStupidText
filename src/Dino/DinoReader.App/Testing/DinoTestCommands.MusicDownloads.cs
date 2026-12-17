#if DEBUG
using System.Globalization;
using Sirous.Reading.Mobile.Shared.Testing;

namespace DinoReader.Testing;

/// <summary>
/// Slice 656d: <c>music-queue mode=hold|release</c> holds the music download queue (a book-download scope stays open, so every track keeps its state) until <c>release</c>;
/// <c>music-percent id=&lt;track&gt; percent=&lt;0-100|off&gt;</c> shows one listed track as Downloading at that percent on the music page. Outcome <c>HOOK music-queue ok hold|release</c>
/// or <c>HOOK music-percent ok &lt;id&gt; &lt;percent|off&gt;</c>; the page writes <c>[Music] rows ...</c> after each render.
/// </summary>
internal static partial class DinoTestCommands
{
	private const string MusicQueueName = "music-queue";
	private const string MusicPercentName = "music-percent";
	private const string MusicHold = "hold";
	private const string MusicRelease = "release";
	private const string MusicPercentOff = "off";

	internal static void ChainMusicDownloadHooks()
	{
		Func<TestHookCommand, string?>? previous = TestHookDispatcher.AppCommands;
		TestHookDispatcher.AppCommands = command => MusicDownloadCommand(command) ?? previous?.Invoke(command);
	}

	private static string? MusicDownloadCommand(TestHookCommand command) => command.Name switch
	{
		MusicQueueName => MusicQueueHook(command.Get(ModeKey, string.Empty)),
		MusicPercentName => MusicPercentHook(command.Get(IdKey, string.Empty), command.Get(SoundPillHookPlan.PercentKey, string.Empty)),
		_ => null,
	};

	private static string MusicQueueHook(string mode)
	{
		switch (mode)
		{
			case MusicHold:
				MusicDownloadTestHold.Hold();
				break;
			case MusicRelease:
				MusicDownloadTestHold.Release();
				break;
			default:
				return $"{TestHookDispatcher.Failed} bad mode {mode}";
		}

		Log($"{MusicQueueName} ok {mode}");
		return $"{TestHookDispatcher.Ok} {mode}";
	}

	private static string MusicPercentHook(string id, string percentText)
	{
		bool off = percentText == MusicPercentOff;
		if (id.Length == 0 || (!off && !int.TryParse(percentText, NumberStyles.None, CultureInfo.InvariantCulture, out _)))
		{
			return $"{TestHookDispatcher.Failed} bad id or percent";
		}

		MusicDownloadTestHold.SetPercent(id, off ? null : int.Parse(percentText, CultureInfo.InvariantCulture));
		Log($"{MusicPercentName} ok {id} {percentText}");
		return $"{TestHookDispatcher.Ok} {id} {percentText}";
	}
}
#endif
