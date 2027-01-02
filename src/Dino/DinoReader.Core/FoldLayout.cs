namespace DinoReader.Core;

/// <summary>The foldables the mocks draw (Slice 403). <see cref="None"/> is every other device: phones, tablets, Windows windows.</summary>
public enum FoldDevice
{
    None,
    Duo,
    Fold8,
    Fold8Ultra,
}

/// <summary>Phone layouts (under 600 wide) or the wide layouts (rail and two panes, from 600).</summary>
public enum FoldWidthClass
{
    Phone,
    Wide,
}

/// <summary>Which screen of a foldable a window is on. A device of <see cref="FoldDevice.None"/> has no fold screens, so every rule keeps its existing answer.</summary>
public readonly record struct FoldScreen(FoldDevice Device, bool Inner)
{
    public static readonly FoldScreen None = new(FoldDevice.None, false);

    public bool IsFoldable => Device != FoldDevice.None;

    public bool IsInner => IsFoldable && Inner;

    public bool IsUltra => Device == FoldDevice.Fold8Ultra;
}

/// <summary>A vertical fold: the gutter's centre x and its width, in dp.</summary>
public readonly record struct FoldGutter(double X, double Width);

/// <summary>A rectangle in dp.</summary>
public readonly record struct PageRect(double X, double Y, double Width, double Height);

/// <summary>The two pages of an open book: the left and right sides of the gutter.</summary>
public readonly record struct BookPages(PageRect Left, PageRect Right);

/// <summary>
/// Foldable rules (Slice 403, mocks iPhone Duo, Galaxy Z Fold8 and Fold8 Ultra), pure: the 600 split, the open book's two pages, and the column counts and rail widths drawn
/// for the foldable screens. Every rule takes a <see cref="FoldScreen"/>; with <see cref="FoldScreen.None"/> (a plain phone, tablet, Windows, a split-screen half) the existing
/// rules of <see cref="LandscapeLayout"/>, <see cref="CornerLayout"/> and <see cref="SettingsLayout"/> answer unchanged. Sizes are in dp.
/// </summary>
public static class FoldLayout
{
    /// <summary>From this width the layout is the wide one (the existing 600 rule).</summary>
    public const double WideFromWidth = LandscapeLayout.TabletShortSide;

    public const double InnerCornerRail = 230;
    public const double InnerCornerTabHeight = 44;
    public const double InnerShelfRail = 220;

    public const int OuterShelfColumns = 3;
    public const int OuterShelfColumnsUltra = 2;
    public const int OuterCornerBooks = 4;
    public const int OuterCornerBooksUltra = 3;
    public const int InnerCornerBooks = 5;
    public const int InnerCornerBooksUltra = 4;
    public const int InnerShelfColumns = 4;
    public const int InnerShelfColumnsUltra = 3;
    public const int InnerSettingsColumns = 2;
    public const int InnerSettingsColumnsUltra = 1;

    public const double InnerCornerGapDuo = 14;
    public const double InnerCornerGapFold = 12;

    public static FoldWidthClass ClassOf(double width) => width < WideFromWidth ? FoldWidthClass.Phone : FoldWidthClass.Wide;

    /// <summary>
    /// The screen the rules apply to for a window this wide (Decision 3): the 600 split comes first, so an inner screen's window under 600 (a half-width split) gets the outer / phone result.
    /// Every fold overload goes through this, so no caller has to derive <see cref="FoldScreen.Inner"/> from the width itself.
    /// </summary>
    public static FoldScreen EffectiveScreen(FoldScreen screen, double width) =>
        screen.IsInner && ClassOf(width) == FoldWidthClass.Phone ? screen with { Inner = false } : screen;

    /// <summary>
    /// The grid column and span of the controls under an open book's front cover (Slice 814), column 0 being the left page with the gutter and column 1 the right page:
    /// centred across both, and on the right page where a hinge would hide one of them. A gap no wider than the preview's pane line (<see cref="StoreLayout.PaneLine"/>, there even on a flat fold) is no hinge.
    /// </summary>
    public static (int Column, int Span) CoverControlsOf(BookPages pages) => pages.Right.X - pages.Left.Width > StoreLayout.PaneLine + LineRounding ? (1, 1) : (0, 2);

    private const double LineRounding = 0.5; // the panes' edges are sums of halves, never exactly the line apart

    /// <summary>
    /// The two pages when a fold lies inside the window, else null (no fold, or a gutter that does not sit strictly inside the window: the rules do not change). The pages meet the gutter's edges and run the window's full height.
    /// </summary>
    public static BookPages? PagesOf(double width, double height, FoldGutter? fold)
    {
        if (fold is null || !IsPositiveFinite(width) || !IsPositiveFinite(height) || !double.IsFinite(fold.Value.X) || !double.IsFinite(fold.Value.Width))
        {
            return null;
        }

        double half = Math.Max(0, fold.Value.Width) / 2;
        double left = fold.Value.X - half;
        double right = fold.Value.X + half;
        if (left <= 0 || right >= width)
        {
            return null;
        }

        return new BookPages(new PageRect(0, 0, left, height), new PageRect(right, 0, width - right, height));
    }

    private static bool IsPositiveFinite(double value) => double.IsFinite(value) && value > 0;

    /// <summary>The shelf's columns on a foldable's screen (mock DO1, DI4 and siblings); null off a foldable, so the caller keeps its own rule.</summary>
    public static int? ShelfColumns(FoldScreen screen)
    {
        if (!screen.IsFoldable)
        {
            return null;
        }

        return (screen.IsInner, screen.IsUltra) switch
        {
            (false, false) => OuterShelfColumns,
            (false, true) => OuterShelfColumnsUltra,
            (true, false) => InnerShelfColumns,
            (true, true) => InnerShelfColumnsUltra,
        };
    }

    /// <summary>The corner's Books columns on a foldable's screen (DO2, DI1 and siblings); null off a foldable.</summary>
    public static int? CornerBookColumns(FoldScreen screen)
    {
        if (!screen.IsFoldable)
        {
            return null;
        }

        return (screen.IsInner, screen.IsUltra) switch
        {
            (false, false) => OuterCornerBooks,
            (false, true) => OuterCornerBooksUltra,
            (true, false) => InnerCornerBooks,
            (true, true) => InnerCornerBooksUltra,
        };
    }

    /// <summary>The Settings groups' columns on a foldable's inner screen (DI3): two (Duo, Fold8), one on the Ultra; null elsewhere, so the caller keeps its own rule.</summary>
    public static int? SettingsColumns(FoldScreen screen)
    {
        if (!screen.IsInner)
        {
            return null;
        }

        return screen.IsUltra ? InnerSettingsColumnsUltra : InnerSettingsColumns;
    }

    /// <summary>The inner corner's Books gap: 14 on the Duo, 12 on the Folds (frame notes); null off the inner screen.</summary>
    public static double? CornerBookGap(FoldScreen screen)
    {
        if (!screen.IsInner)
        {
            return null;
        }

        return screen.Device == FoldDevice.Duo ? InnerCornerGapDuo : InnerCornerGapFold;
    }

    /// <summary>
    /// The two screens of an unfolded Duo (Slice 698 part C, boards D1 to D8), or null on every other window: there the menu is the 84 rail on every tab, locked and unlocked, and each screen holds its own part of the page.
    /// The Folds, the closed Duo, a split and a Duo held upright (under <see cref="StoreLayout.TwoPaneFromWidth"/>) keep their own menu and shelf.
    /// </summary>
    public static BookPages? DuoPagesOf(FoldScreen screen, double width, double height, FoldGutter? fold) =>
        screen.Device == FoldDevice.Duo ? TourWideLayout.PagesOf(screen, width, height, fold) : null;

    /// <summary>The kids' shelf's cream rail on a foldable's inner screen: 220; null elsewhere.</summary>
    public static double? ShelfRailWidth(double width, FoldScreen screen) =>
        EffectiveScreen(screen, width).IsInner ? InnerShelfRail : null;

    /// <summary>
    /// Slice 821 item 1: the side menu's width is its content (<see cref="InnerShelfRail"/>) plus the strip the system keeps free at the left (the camera cutout, <paramref name="leftInset"/>), so the words keep the same room in
    /// both landscape turns. The shelf, the reorder mode and the tour take the rail's width from this one rule and so agree on where the shelf starts. Null off an inner screen; a negative inset counts as 0.
    /// </summary>
    public static double? ShelfRailWidth(double width, FoldScreen screen, double leftInset) =>
        ShelfRailWidth(width, screen) is { } rail ? rail + Math.Max(0, leftInset) : null;

    /// <summary>The shelf grid's columns on a foldable's screen (DO1, DI4), the same locked and unlocked: Slice 418 made one shelf, so unlocking never reflows it (review 1 #1, review 2 #1). The corner's own counts (DO2, DI1) are <see cref="CornerBookColumns"/>, used by <see cref="CornerLayout"/>'s Books-tab rules. Null off a foldable.</summary>
    public static int? GalleryColumns(FoldScreen screen, bool grownUp) => ShelfColumns(screen); // grownUp is accepted so the page's call states the lock state it is the same for

    /// <summary>True when WindowManager's layout must be re-read before the screen is known: a window 600 wide or more with no fold in the cached layout is a stale answer for a screen that just unfolded (review 2 #3); the reverse is stale too: a fold in the cached layout and a window under 600 wide is a screen that just folded to its cover (review 2 #5).</summary>
    public static bool AndroidLayoutIsStale(double width, bool hasFold) => hasFold != (ClassOf(width) == FoldWidthClass.Wide);

    /// <summary>The foldable an Android window is on, from its size in dp and whether Jetpack WindowManager reported a fold in it (Item 2): the Ultra's inner screen is square (about 800 x 800), its cover a tall phone (about 411 x 960).</summary>
    public static FoldScreen AndroidScreenOf(double width, double height, bool inner)
    {
        if (!IsPositiveFinite(width) || !IsPositiveFinite(height))
        {
            return FoldScreen.None;
        }

        if (!inner && ClassOf(width) == FoldWidthClass.Wide)
        {
            return FoldScreen.None; // review 2 #4: a wide window with no fold in it (free-form, away from the hinge) is no cover; the tablet rules answer
        }

        return new FoldScreen(NearerUltra(width, height, inner) ? FoldDevice.Fold8Ultra : FoldDevice.Fold8, inner);
    }

    // Review 1 #5: the class is the nearer of the two drawn sizes for that screen (tools/emulator/fold-profiles.json, pinned by a test), never the aspect alone.
    private static bool NearerUltra(double width, double height, bool inner)
    {
        (double Width, double Height) fold8 = inner ? (Fold8InnerWidth, Fold8InnerHeight) : (Fold8OuterWidth, Fold8OuterHeight);
        (double Width, double Height) ultra = inner ? (UltraInnerWidth, UltraInnerHeight) : (UltraOuterWidth, UltraOuterHeight);
        return Math.Abs(width - ultra.Width) + Math.Abs(height - ultra.Height) < Math.Abs(width - fold8.Width) + Math.Abs(height - fold8.Height);
    }

    public const double Fold8OuterWidth = 411;
    public const double Fold8OuterHeight = 658;
    public const double Fold8InnerWidth = 857;
    public const double Fold8InnerHeight = 643;
    public const double UltraOuterWidth = 411;
    public const double UltraOuterHeight = 960;
    public const double UltraInnerWidth = 800;
    public const double UltraInnerHeight = 800;

    /// <summary>
    /// The iPhone Duo from a scene's size in points, until Apple publishes its geometry (Decision 1): both Duo screens have one aspect ratio, the inner the outer doubled (width / height about 1.41 inner,
    /// 0.71 outer). A phone held sideways (about 2.1) and every plain phone upright (about 0.46) are not the Duo.
    /// </summary>
    public static FoldScreen IosScreenOf(double width, double height)
    {
        if (!IsPositiveFinite(width) || !IsPositiveFinite(height))
        {
            return FoldScreen.None;
        }

        double aspect = width / height;
        if (width >= WideFromWidth && aspect is >= DuoInnerAspectMin and <= DuoInnerAspectMax)
        {
            return new FoldScreen(FoldDevice.Duo, true);
        }

        return width >= DuoOuterMinWidth && aspect is >= DuoOuterAspectMin and <= DuoOuterAspectMax ? new FoldScreen(FoldDevice.Duo, false) : FoldScreen.None;
    }

    /// <summary>The gutter the iOS adapter places in an inner-screen window: the middle, two equal pages (every drawn inner screen); none off the inner screen.</summary>
    public static FoldGutter? IosGutterOf(FoldScreen screen, double width) =>
        screen.IsInner && IsPositiveFinite(width) ? new FoldGutter(width / 2, 0) : null;

    /// <summary>
    /// The sentences a page holds, from its first sentence, the next page's first (or -1 for the last page or a back cover) and the story's sentence count; null for a page with none.
    /// The right page of the open book shows exactly these.
    /// </summary>
    public static (int First, int Last)? SentencesOfPage(int first, int nextFirst, int count)
    {
        if (first < 0 || first >= count)
        {
            return null;
        }

        int last = nextFirst > first && nextFirst <= count ? nextFirst - 1 : count - 1;
        return (first, last);
    }

    /// <summary>The two pages of one spread of the text-only open book: the index of the page in the left column and in the right, null for an empty column.</summary>
    public readonly record struct SpreadPair(int? Left, int? Right);

    /// <summary>How many spreads (two pages each, the last perhaps one) a pagination of <paramref name="pageCount"/> pages makes.</summary>
    public static int SpreadCount(int pageCount) => pageCount <= 0 ? 0 : (pageCount + 1) / 2;

    /// <summary>The spread holding a page (-1 stays -1).</summary>
    public static int SpreadOfPage(int page) => page < 0 ? -1 : page / 2;

    /// <summary>
    /// The page number the wander pill prints for the page being read (Slice 542 item 2): the text-only open book counts spreads, so spread k starts at page 2k + 1; every other view counts pages.
    /// <paramref name="readingPage"/> is the follower's zero-based index; <paramref name="spreadCount"/> is the book's text spreads (the back cover is not one), so the pill never names a page past the last.
    /// </summary>
    public static int PageNumberShown(int readingPage, ReadingMode mode, int spreadCount = int.MaxValue) =>
        ViewOf(mode) == OpenBookView.WordsAcross ? 2 * Math.Clamp(readingPage, 0, Math.Max(0, spreadCount - 1)) + 1 : readingPage + 1;

    /// <summary>
    /// The page of the spread a fold or unfold keeps (Slice 542 item 5): the page holding the sentence being read when it is one of the spread's two pages, else the spread's first page.
    /// <paramref name="sentencePage"/> is the page holding that sentence (-1 when none).
    /// </summary>
    public static int ShownPageOfSpread(int spread, int sentencePage) =>
        sentencePage >= 0 && SpreadOfPage(sentencePage) == spread ? sentencePage : 2 * spread;

    /// <summary>
    /// The pages of a spread of the text-only open book (item 2): spread k holds pages 2k and 2k+1. A left-to-right book shows 2k on the left and 2k+1 on the right; a right-to-left book the other
    /// way round, so the first page is on the right. A last odd page is shown alone (its partner column is null). Nothing for a spread outside the book.
    /// </summary>
    public static SpreadPair SpreadPagesOf(int spread, int pageCount, bool rightToLeft)
    {
        int first = 2 * spread;
        if (spread < 0 || first >= pageCount)
        {
            return new SpreadPair(null, null);
        }

        int? second = first + 1 < pageCount ? first + 1 : null;
        return rightToLeft ? new SpreadPair(second, first) : new SpreadPair(first, second);
    }

    /// <summary>The spread a swipe turns to: one spread forward or back, never outside 0 .. spreadCount - 1.</summary>
    public static int SpreadAfterTurn(int spread, bool toNext, int spreadCount) =>
        Math.Clamp(spread + (toNext ? 1 : -1), 0, Math.Max(0, spreadCount - 1));

    /// <summary>Where the two text columns of the open book's reading surface lie: each <see cref="Width"/> wide, the left at 0 and the right at <see cref="RightX"/>, from the surface's own left edge.</summary>
    public readonly record struct SpreadColumns(double Width, double RightX);

    /// <summary>
    /// The text columns of the text-only open book: one column per page, as wide as the narrower page (less the Duo's island strip on the left page, <paramref name="leftInset"/>), so one pagination fits both.
    /// The surface spans both pages from the inset, so the right column starts where the right page does. Null when a page has no width.
    /// </summary>
    public static SpreadColumns? SpreadColumnsOf(BookPages pages, double leftInset)
    {
        double inset = double.IsFinite(leftInset) ? Math.Max(0, leftInset) : 0;
        double width = Math.Min(pages.Left.Width - inset, pages.Right.Width);
        return IsPositiveFinite(width) ? new SpreadColumns(width, pages.Right.X - inset) : null;
    }

    /// <summary>
    /// The Debug <c>fold-state</c> hook's names (Maestro flows on an emulator without a hinge sensor): <c>none</c>, <c>fold8-outer</c>, <c>fold8-inner</c>, <c>ultra-outer</c>, <c>ultra-inner</c>, <c>duo-outer</c>, <c>duo-inner</c>.
    /// An inner screen's gutter is the middle of the window of this width. False for any other name.
    /// </summary>
    public static bool TryParseHook(string name, double windowWidth, out FoldScreen screen, out FoldGutter? gutter)
    {
        FoldDevice device = name.Split('-')[0] switch
        {
            "fold8" => FoldDevice.Fold8,
            "ultra" => FoldDevice.Fold8Ultra,
            "duo" => FoldDevice.Duo,
            _ => FoldDevice.None,
        };
        bool inner = name.EndsWith("-inner", StringComparison.Ordinal);
        screen = name == "none" ? FoldScreen.None : new FoldScreen(device, inner);
        gutter = IosGutterOf(screen, windowWidth);
        return name == "none" || (device != FoldDevice.None && (inner || name.EndsWith("-outer", StringComparison.Ordinal)));
    }

    public const double DuoInnerAspectMin = 1.25;
    public const double DuoInnerAspectMax = 1.6;
    /// <summary>The width a split onboarding's right host gives its cards on the open book (Slice 542 review 3 #1): the host starts at the left page's end and keeps <paramref name="sidePad"/> on each side, but a wide gutter reaches further, so the cards start no earlier than the right page and stop <paramref name="sidePad"/> short of the window's edge.</summary>
    public static double OpenBookCardsRoom(BookPages pages, double windowWidth, double sidePad) =>
        Math.Max(0, windowWidth - sidePad - Math.Max(pages.Left.X + pages.Left.Width + sidePad, pages.Right.X));

    public const double DuoOuterMinWidth = 400;
    public const double DuoOuterAspectMin = 0.6;
    public const double DuoOuterAspectMax = 0.8;

    /// <summary>The open book needs a foldable's inner screen with a fold inside the window (item 2); everywhere else the page keeps its own layout.</summary>
    public static BookPages? OpenBookOf(FoldScreen screen, double width, double height, FoldGutter? fold) =>
        EffectiveScreen(screen, width).IsInner ? PagesOf(width, height, fold) : null;

    /// <summary>What each page of the open book holds in each reading view (item 2): picture only spans both pages; text only is a two-page spread (<see cref="SpreadPagesOf"/>); picture and words is the book proper.</summary>
    public static OpenBookView ViewOf(ReadingMode mode) => mode switch
    {
        ReadingMode.PictureOnly => OpenBookView.PictureAcross,
        ReadingMode.Text => OpenBookView.WordsAcross,
        _ => OpenBookView.PictureLeftWordsRight,
    };

    /// <summary>The words' size on the right page, Andika 24 (DI5).</summary>
    public const double OpenBookWordsSize = 24;

    /// <summary>The right page's inset for the words and the header, so nothing touches the crease or the screen edge.</summary>
    public const double OpenBookPageInset = 24;

    /// <summary>The line spacing the right page's words are drawn at (a multiple of the font size).</summary>
    public const double OpenBookLineSpacing = 1.4;

    /// <summary>A rectangle shrunk by an inset on every side (never below zero).</summary>
    public static PageRect Inset(PageRect page, double inset) =>
        new(page.X + inset, page.Y + inset, Math.Max(0, page.Width - (2 * inset)), Math.Max(0, page.Height - (2 * inset)));

    /// <summary>
    /// Back cover on the open book (DI7): the drawn cover and its credits on the right page, "The end" with the title, Read again and the arrows on the left (item 5).
    /// </summary>
    public static (PageRect Cover, PageRect Words) BackCoverPages(BookPages pages) => (pages.Right, pages.Left);

    /// <summary>How far apart, in points, a window's side and its display's side may be while the window still fills it.</summary>
    public const double FillsDisplayTolerance = 1;

    /// <summary>
    /// Whether a window of this size fills its display. iOS tells the fold screen from the window's shape alone, so a Split View half of the inner Duo is reported as the outer screen too (<see cref="IosScreenOf"/>),
    /// and it can be wider than the closed screen: no width tells the two apart, only the display does.
    /// </summary>
    public static bool FillsDisplay(double windowWidth, double windowHeight, double displayWidth, double displayHeight) =>
        Math.Abs(windowWidth - displayWidth) <= FillsDisplayTolerance && Math.Abs(windowHeight - displayHeight) <= FillsDisplayTolerance;

    /// <summary>
    /// Slice 750 S2: whether the iOS adapter publishes what it read. Always while the window is a foldable shape; a plain shape only the first time and when the last thing published was a foldable one (a window that turned into
    /// a plain shape must not keep the old <see cref="FoldState.FillsDisplay"/>). Otherwise a later activate never overwrites what the Debug fold-state hook set on a plain simulator.
    /// </summary>
    public static bool IosPublishes(bool isFoldable, bool reported, bool lastPublishedFoldable) => isFoldable || !reported || lastPublishedFoldable;

    /// <summary>
    /// Whether the shelf's covers and the menu bar run the window's full width (Slice 714 decision 5): only on the closed (outer) iPhone Duo under a bar, where the system keeps 84 pt free on the right for the full height
    /// but draws only the clock and the camera ring there. Everywhere else, a split of the inner screen included (its window does not fill the display), they keep the system's side insets.
    /// </summary>
    public static bool ShelfIsFullWidth(FoldScreen screen, bool rail, bool fillsDisplay) =>
        screen is { Device: FoldDevice.Duo, Inner: false } && !rail && fillsDisplay;

    /// <summary>
    /// How far down the outer Duo's header area reaches, from the window's top (Slice 714 decision 6): just below the clock and the camera ring, so covers scroll out of sight before they pass under them.
    /// iOS has no public value for the ring's bottom, so this is measured: draft release store-shots-dino-iphone-duo-outer-51641105745-1, shots 5 and 6, 466 x 678 pt, right safe inset 84 pt for the full height,
    /// clock and ring 397.7 to 438.7 across and 86.7 to 151.0 down. 153 (Slice 750 A1, was 160): 2 pt under the ring's bottom, so nothing is under the ring, and the second row of covers ends at the tab bar's top
    /// (about 581 pt) instead of about 7 pt below it.
    /// </summary>
    public const double OuterDuoHeaderReach = 153;

    /// <summary>The least height of the shelf's header under a bar: <see cref="OuterDuoHeaderReach"/> over the outer Duo's covers; 0 (the header's own height) on every other tab and screen.</summary>
    public static double ShelfHeaderReach(FoldScreen screen, bool rail, bool fillsDisplay, CornerTab shownTab) =>
        ShelfIsFullWidth(screen, rail, fillsDisplay) && shownTab == CornerTab.Books ? OuterDuoHeaderReach : 0;

    public const double DuoHomeBarInset = 20;
    public const double AndroidGestureInset = 24;

    /// <summary>The bottom inset under the tab bar: 20 pt home bar on the Duo, 24 dp gesture handle on the Folds; null off a foldable, so the platform's own inset stays.</summary>
    public static double? BottomInset(FoldScreen screen) => screen.Device switch
    {
        FoldDevice.Duo => DuoHomeBarInset,
        FoldDevice.Fold8 or FoldDevice.Fold8Ultra => AndroidGestureInset,
        _ => null,
    };

    /// <summary>
    /// The left edge of a block that must stay off the crease (the grown-ups' gate's ring and buttons, item 9): when [left, left + width] crosses the gutter the block moves to the nearer side; with no fold it stays.
    /// </summary>
    public static double ClearOfCrease(double left, double width, FoldGutter? fold, double margin = 8)
    {
        if (fold is null || !double.IsFinite(left) || !double.IsFinite(width))
        {
            return left;
        }

        double crease = fold.Value.Width / 2;
        double from = fold.Value.X - crease - margin;
        double to = fold.Value.X + crease + margin;
        if (left + width <= from || left >= to)
        {
            return left;
        }

        return left + (width / 2) < fold.Value.X ? from - width : to;
    }

    /// <summary>A centred block this wide or wider is not moved off the crease: it would leave its card.</summary>
    public const double CreaseMovableMax = 260;

    public const int GateKeyColumnsOnBook = 2;
    public const double CreaseMargin = 8;

    /// <summary>How far a block centred in the window moves to clear the crease (0 when it already clears it, has no width yet, is too wide to move or no fold is given).</summary>
    public static double CentredShift(double windowWidth, double elementWidth, FoldGutter? fold)
    {
        if (!IsPositiveFinite(windowWidth) || !IsPositiveFinite(elementWidth) || elementWidth >= CreaseMovableMax)
        {
            return 0;
        }

        double left = (windowWidth - elementWidth) / 2;
        return ClearOfCrease(left, elementWidth, fold) - left;
    }

    /// <summary>Where the grown-ups' gate puts its crease-sensitive parts (items 2 and 3 of review 1, items 9): the hold ring, Cancel and Continue shifts, and the answer keys' grid.</summary>
    public readonly record struct GatePlacement(double RingShift, double BackShift, double ContinueShift, int KeyColumns, double KeyGap, double KeyShift);

    /// <summary>
    /// The gate's parts off the crease, for both steps (hold: ring, Cancel, Continue; sum: the answer keys). On an open book the keys go into two columns, so the crease falls in the one gap between them (widened
    /// to the crease and its margins), and the grid moves with the gutter when it is not in the window's middle. Off the open book nothing moves and the keys keep <paramref name="keyColumns"/> and <paramref name="keyGap"/>.
    /// Pure and re-run on every fold, size, step or measure change, so an unmeasured width (0) just gives no shift until it is measured.
    /// </summary>
    public static GatePlacement GatePlacementOf(FoldScreen screen, double windowWidth, double windowHeight, FoldGutter? fold, double ringWidth, double backWidth, double continueWidth, int keyColumns, double keyGap)
    {
        if (OpenBookOf(screen, windowWidth, windowHeight, fold) is null || fold is not { } gutter)
        {
            return new GatePlacement(0, 0, 0, keyColumns, keyGap, 0);
        }

        double gap = Math.Max(keyGap, gutter.Width + (2 * CreaseMargin));
        return new GatePlacement(
            CentredShift(windowWidth, ringWidth, gutter),
            CentredShift(windowWidth, backWidth, gutter),
            CentredShift(windowWidth, continueWidth, gutter),
            GateKeyColumnsOnBook,
            gap,
            gutter.X - (windowWidth / 2));
    }

    /// <summary>
    /// Which pane of the wide onboarding a step puts on which page (item 8; Slice 701 part E, boards duo_O1-O6): the logo or the picture on the left page (<c>Heading</c>), the whole step with everything that is tapped on the right one
    /// (<c>Choices</c>). Null with no open book.
    /// </summary>
    public static (PageRect Heading, PageRect Choices)? OnboardingPages(BookPages? pages) =>
        pages is { } book ? (book.Left, book.Right) : null;
}

/// <summary>The reading views on an open book (item 2).</summary>
public enum OpenBookView
{
    /// <summary>The picture fills the left page, the words and controls the right page.</summary>
    PictureLeftWordsRight,

    /// <summary>Picture only: the picture spans both pages.</summary>
    PictureAcross,

    /// <summary>Text only: a two-page spread, one column of text per page.</summary>
    WordsAcross,
}

/// <summary>
/// The app-wide fold state the platform adapters keep current (Android: Jetpack WindowManager; iOS: the scene's size) and the pages read. <see cref="FoldScreen.None"/> and no gutter until an adapter says otherwise, so every
/// other device keeps its layouts. <see cref="FillsDisplay"/> is true unless the iOS adapter saw a window smaller than its display (a Split View).
/// </summary>
public static class FoldState
{
    private static FoldScreen _screen = FoldScreen.None;
    private static FoldGutter? _gutter;
    private static bool _fillsDisplay = true;

    public static FoldScreen Screen => _screen;

    public static FoldGutter? Gutter => _gutter;

    /// <summary>Whether the app's window fills its display (<see cref="FoldLayout.FillsDisplay"/>).</summary>
    public static bool FillsDisplay => _fillsDisplay;

    /// <summary>Raised when the screen, the gutter or <see cref="FillsDisplay"/> changed (a fold or unfold, a Split View change); pages re-lay themselves out, keeping their page.</summary>
    public static event Action? Changed;

    public static void Set(FoldScreen screen, FoldGutter? gutter, bool fillsDisplay = true)
    {
        if (screen == _screen && gutter == _gutter && fillsDisplay == _fillsDisplay)
        {
            return;
        }

        _screen = screen;
        _gutter = gutter;
        _fillsDisplay = fillsDisplay;
        Changed?.Invoke();
    }
}
