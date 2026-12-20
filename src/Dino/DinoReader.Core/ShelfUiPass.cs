namespace DinoReader.Core;

/// <summary>
/// One pass of the gallery's UI work queue (Slice 556, moved out of <c>GalleryPage.RunUiPassAsync</c>): the shelf first (when the page has a handler), then the chrome, the tabs and the tab view as one piece.
/// A part that cannot run now stays pending for the page's replay. The result is false when the requested shelf work is still pending after the pass.
/// </summary>
public sealed class ShelfUiPass(PendingUiWork pending, Func<bool> hasHandler, Func<UiWork> runnable, Func<UiWork, Task> runShelf, Func<UiWork, Task> applyUi)
{
    public async Task<bool> RunAsync(UiWork request)
    {
        if (hasHandler() && pending.TryTake(UiWorkRules.ShelfMask, out UiWork shelf))
        {
            await runShelf(shelf);
        }

        if (pending.TryTake(runnable(), out UiWork ui))
        {
            await applyUi(ui);
        }

        return (request & UiWork.Shelf) == UiWork.None || !pending.Has(UiWork.Shelf);
    }
}

/// <summary>
/// The shelf rebuild half of a pass (Slice 556, from <c>GalleryPage.RunShelfPassAsync</c>): a check-only request is skipped when the languages the tiles were built in are still current; a rebuild that
/// did not apply (or threw) gives its shelf bits back through <see cref="UiWorkRules.ShelfUnfinished"/>, so the next pass tries once more. A failure is handed to <c>report</c>, never thrown.
/// </summary>
public sealed class ShelfRebuildPass(PendingUiWork pending, Func<bool> pageAlive, Func<bool> languagesChanged, Func<Task<bool>> rebuild, Action<Exception> report)
{
    public async Task RunAsync(UiWork taken)
    {
        bool force = (taken & UiWork.ShelfForce) != UiWork.None;
        if (!force && !languagesChanged())
        {
            return;
        }

        bool applied = false;
        try
        {
            applied = await rebuild();
        }
        catch (OperationCanceledException ex) when (!pageAlive() && ex.InnerException is not TimeoutException)
        {
            // no-fallback: the page was torn down while the pass ran, so a cancel here is the teardown, not a failure; the shelf stays pending.
        }
        catch (Exception ex)
        {
            // no-fallback: handed to the page's report callback, which counts the FallbackArea.Library fallback (Core has no usage sink); never thrown
            report(ex);
        }
        finally
        {
            pending.Restore(UiWorkRules.ShelfUnfinished(taken, applied));
        }
    }
}

/// <summary>What the shelf's content header names (Slice 556): the page picks the string for it.</summary>
public enum ContentHeaderTitle
{
    Books,
    Playlists,
    Store,
    Settings,
}

/// <summary>Small pure choices of the shelf page (Slice 556).</summary>
public static class ShelfPageRules
{
    /// <summary>The open tab's name is the header's title.</summary>
    public static ContentHeaderTitle HeaderTitleOf(CornerTab tab) => tab switch
    {
        CornerTab.Playlists => ContentHeaderTitle.Playlists,
        CornerTab.Store => ContentHeaderTitle.Store,
        CornerTab.Settings => ContentHeaderTitle.Settings,
        _ => ContentHeaderTitle.Books,
    };

    /// <summary>
    /// Slice 313: a book is swapped (deleted and imported again under a new id) only while the shelf really is the page in front with nothing open over it: no book opening, no sheet, no modal,
    /// no other page pushed. <paramref name="sheetVisible"/> is whether the book sheet is really on screen (never "a book was shown once": a dismissed sheet leaves its book behind).
    /// <paramref name="topPageIsShelf"/> is true when no page is pushed, or the top one is the shelf. Slice 601: the one rule for "the shelf may be rebuilt or swapped now"; <paramref name="listVisible"/> is false while the Store or Settings tab hides the book list,
    /// and <paramref name="sheetActionRunning"/> is true from the tap on a sheet row (the sheet may already be hidden) until its action ended.
    /// </summary>
    public static bool FreeForSwap(bool busy, bool sheetVisible, bool reorderVisible, int modalCount, bool topPageIsShelf, bool listVisible, bool sheetActionRunning) =>
        !busy && !sheetVisible && !reorderVisible && modalCount == 0 && topPageIsShelf && listVisible && !sheetActionRunning;

    /// <summary>
    /// Slice 648 D (the Store boards' sub pages start at the top with their own Back): under a bar the header row (icon, title, chip, flag) steps aside while the Store tab shows All books, a book page or the Dino Plus page
    /// (<paramref name="storeSubPageOpen"/>; the filter sheet and the member sheet are not sub pages). Beside a rail the name row is the rail's and stays. Settings and Playlists keep their header under a bar.
    /// </summary>
    public static bool BarHeaderShown(bool rail, CornerTab shownTab, bool storeSubPageOpen) =>
        rail || shownTab != CornerTab.Store || !storeSubPageOpen;

    /// <summary>Slice 648 D: the content's own top edge keeps clear of the status bar and the notch beside a rail, and under a bar once the header row (which carried that inset) is gone.</summary>
    public static bool ContentKeepsTopInset(bool rail, bool barHeaderShown) => rail || !barHeaderShown;

    /// <summary>Slice 648 D: the colour behind the system bars and the content host. Books is cream; Store and Settings are sand, except while a Store sub page (cream itself) fills the top, so no sand band shows above it.</summary>
    public static bool ContentIsCream(CornerTab shownTab, bool storeSubPageOpen) =>
        shownTab == CornerTab.Books || (shownTab == CornerTab.Store && storeSubPageOpen);

    /// <summary>Slice 648 D: a sub page of any tab hides the content title row beside a rail (the page has its own header).</summary>
    public static bool RailTitleRowShown(bool rail, bool settingsSubPage, bool playlistsSubPage, bool storeSubPage) =>
        rail && !settingsSubPage && !playlistsSubPage && !storeSubPage;

    /// <summary>Slice 313: a text staged since the last apply is swapped in whenever the shelf shows and nothing is open over it.</summary>
    public static bool ShouldApplyPendingStaged(bool hasPending, bool freeForSwap) => hasPending && freeForSwap;
}

/// <summary>What a key does in the reorder layer (Slice 556): Esc cancels, Enter is Done, anything else goes to the layer.</summary>
public enum ReorderKeyRoute
{
    Cancel,
    Done,
    Layer,
}

/// <summary>The shape of the reorder layer (Slice 556): which of the three frames it takes.</summary>
public enum ReorderShapeKind
{
    Desktop,
    Shelf,
    Phone,
}

/// <summary>The reorder mode's pure choices (Slice 556, from <c>GalleryPage</c>).</summary>
public static class ShelfReorderRules
{
    public static ReorderKeyRoute RouteOf(DinoKeyAction action) => action switch
    {
        DinoKeyAction.ReorderCancel => ReorderKeyRoute.Cancel,
        DinoKeyAction.ReorderDone => ReorderKeyRoute.Done,
        _ => ReorderKeyRoute.Layer,
    };

    /// <summary>The Windows head takes the mock's frame over the whole page; a tablet or a phone held sideways the shelf's geometry; a phone upright frames 173/174.</summary>
    public static ReorderShapeKind ShapeOf(bool usesDesktopGeometry, bool usesShelfGeometry) =>
        usesDesktopGeometry ? ReorderShapeKind.Desktop : usesShelfGeometry ? ReorderShapeKind.Shelf : ReorderShapeKind.Phone;
}
