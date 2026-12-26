using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 698 B1 (boards 1 and 3): the gallery header's one flag button is the shop's on the Store home, and the Store home draws none of its own there.</summary>
public class HeaderLanguageTests
{
    private static readonly string[] Two = ["en", "fa"];
    private static readonly string[] One = ["en"];

    [Theory]
    [InlineData(CornerTab.Books, false, HeaderLanguageButton.Shelf)]
    [InlineData(CornerTab.Books, true, HeaderLanguageButton.Shelf)]
    [InlineData(CornerTab.Settings, false, HeaderLanguageButton.Shelf)]
    [InlineData(CornerTab.Store, false, HeaderLanguageButton.Shop)]
    [InlineData(CornerTab.Store, true, HeaderLanguageButton.Hidden)]
    public void The_role_follows_the_tab_and_whether_the_Store_header_steps_aside(CornerTab tab, bool stepsAside, HeaderLanguageButton expected)
    {
        Assert.Equal(expected, HeaderLanguage.Of(tab, stepsAside));
    }

    [Fact]
    public void The_shop_role_uses_the_shop_rule_over_all_story_languages_not_the_shelf_answer()
    {
        Assert.True(HeaderLanguage.Shown(HeaderLanguageButton.Shop, Two, shelfShown: false));
        Assert.False(HeaderLanguage.Shown(HeaderLanguageButton.Shop, One, shelfShown: true));
    }

    [Fact]
    public void The_shelf_role_keeps_the_shelf_answer_and_a_hidden_role_shows_nothing()
    {
        Assert.True(HeaderLanguage.Shown(HeaderLanguageButton.Shelf, One, shelfShown: true));
        Assert.False(HeaderLanguage.Shown(HeaderLanguageButton.Shelf, Two, shelfShown: false));
        Assert.False(HeaderLanguage.Shown(HeaderLanguageButton.Hidden, Two, shelfShown: true));
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void The_Store_home_draws_its_own_button_only_in_two_panes_with_two_or_more_languages(bool twoPanes, bool many)
    {
        Assert.Equal(twoPanes && many, HeaderLanguage.StoreHomeOwnButton(twoPanes, many ? Two : One));
    }
}
