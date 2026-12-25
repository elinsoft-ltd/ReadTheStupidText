#if DEBUG
using Sirous.Reading.Mobile.Shared.Testing;

namespace DinoReader.Testing;

/// <summary>
/// Slice 706: <c>text-card mode=no-lines|forget|ok</c> puts the picture page's caption card in a state a flow cannot wait for. <c>no-lines</c>: every read of the label's lines fails and the pitch of earlier pages is forgotten, so
/// the card stays at the height worked out from the font size. <c>forget</c>: only that pitch is forgotten, so the next page is first sized from the font size and then measured, as on the first page after a start.
/// <c>ok</c>: reads work again. It changes the next page drawn (turn a page after it), never the open one. Outcome: <c>HOOK text-card ok &lt;mode&gt;</c> or <c>failed bad mode</c>.
/// </summary>
internal static partial class DinoTestCommands
{
	private const string TextCardName = "text-card";
	private const string TextCardNoLines = "no-lines";
	private const string TextCardForget = "forget";
	private const string TextCardOk = "ok";

	private static string TextCardHook(TestHookCommand command)
	{
		string mode = command.Get(ModeKey, string.Empty);
		if (mode is not (TextCardNoLines or TextCardForget or TextCardOk))
		{
			Log($"{TextCardName} failed bad mode {mode}");
			return StartedOutcome;
		}

		MainThread.BeginInvokeOnMainThread(() =>
		{
			PictureTextPages.FailLineReads = mode == TextCardNoLines;
			if (mode != TextCardOk)
			{
				PictureTextPages.ForgetPitch();
			}

			Log($"{TextCardName} ok {mode}");
		});
		return StartedOutcome;
	}
}
#endif
