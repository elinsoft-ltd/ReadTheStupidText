namespace DinoReader.Core;

/// <summary>Slice 698 B1 (board 1): which language button the gallery header's one flag button is right now.</summary>
public enum HeaderLanguageButton
{
    /// <summary>The shelf's own button, look, rule and list (every tab but the Store).</summary>
    Shelf,

    /// <summary>The shop's button (flag and chevron, the shop's rule over every story language and its list): the header heads the Store home.</summary>
    Shop,

    /// <summary>No header button: the Store page shows a sub page (All books, a book page, Dino Plus) or two panes, and draws its own button.</summary>
    Hidden,
}

/// <summary>Slice 698 B1: the decision for the header button of the Store tab, so the home never draws a second button under the header's.</summary>
public static class HeaderLanguage
{
    /// <summary>The header button's role: the shop's on the Store home, none while the Store's header steps aside, the shelf's on every other tab.</summary>
    public static HeaderLanguageButton Of(CornerTab shownTab, bool storeHeaderStepsAside) =>
        shownTab != CornerTab.Store ? HeaderLanguageButton.Shelf : storeHeaderStepsAside ? HeaderLanguageButton.Hidden : HeaderLanguageButton.Shop;

    /// <summary>Whether the header button shows: the shop's rule (every story language) for the shop, the shelf's own answer for the shelf, never when hidden.</summary>
    public static bool Shown(HeaderLanguageButton role, IReadOnlyList<string> storyLanguages, bool shelfShown) => role switch
    {
        HeaderLanguageButton.Shop => LanguagePick.ShopButtonShown(storyLanguages),
        HeaderLanguageButton.Shelf => shelfShown,
        _ => false,
    };

    /// <summary>The Store home draws its own button only where the header steps aside for the home itself (two panes) and the shop's rule shows it.</summary>
    public static bool StoreHomeOwnButton(bool twoPanes, IReadOnlyList<string> storyLanguages) => twoPanes && LanguagePick.ShopButtonShown(storyLanguages);
}
