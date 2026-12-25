#if DEBUG
using DinoReader.Resources.Strings;
using Sirous.Reading.Mobile.Shared.Testing;
using Sirous.Reading.Mobile.Shared.Waiting;

namespace DinoReader.Testing;

/// <summary>
/// Slice 498: <c>dino-wait [mode=show|off]</c> holds the hopping-dino wait overlay of the page on screen (the Backup page in the Settings tab, or the first-books page), so a flow can
/// screenshot the new <c>dino_wait.png</c>; a real wait there needs a long backup or a slow store. <c>mode=off</c> takes it away. Outcome: <c>HOOK dino-wait ok</c> or <c>failed &lt;reason&gt;</c>.
/// </summary>
internal static partial class DinoTestCommands
{
	private static string DinoWaitHook(TestHookCommand command)
	{
		string mode = command.Get(ModeKey, string.Empty);
		if (DinoWaitHookPlan.ActionOf(mode) is not { } action)
		{
			return $"{TestHookDispatcher.Failed} bad mode {mode}";
		}

		if (PageWaitOverlay() is not { } overlay)
		{
			return $"{TestHookDispatcher.Failed} no backup or first-books page on screen";
		}

		overlay.CancelTapped -= HideHeldWait;
		if (action == DinoWaitAction.Hide)
		{
			overlay.Hide();
		}
		else
		{
			overlay.CancelTapped += HideHeldWait;
			overlay.Show(AppResources.Wait_GettingBook, null, canCancel: true);
		}

		return TestHookDispatcher.Ok;
	}

	// Slice 719: no real work stands behind the held wait, so its Cancel button takes it away itself instead of going dead.
	private static void HideHeldWait(object? sender, EventArgs e)
	{
		if (sender is WaitOverlay overlay)
		{
			overlay.CancelTapped -= HideHeldWait;
			overlay.Hide();
		}
	}

	// The first-books page is a page of its own; the Backup page is never pushed, the Settings tab hosts its grid, which is known by its header's title.
	private static WaitOverlay? PageWaitOverlay()
	{
		if (Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault()?.Page is not NavigationPage { CurrentPage: { } page })
		{
			return null;
		}

		IEnumerable<WaitOverlay> overlays = ((IVisualTreeElement)page).GetVisualTreeDescendants().OfType<WaitOverlay>();
		return page is FirstBooksPage
			? overlays.FirstOrDefault()
			: overlays.FirstOrDefault(overlay => overlay.Parent is Grid host && IsOnShownBranch(host) && IsBackupGrid(host));
	}

	private static bool IsBackupGrid(Grid grid) => grid.Children.OfType<GrownUpHeader>().Any(header => header.Title == AppResources.Backup_Title);
}
#endif
