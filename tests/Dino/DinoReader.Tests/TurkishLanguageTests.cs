using System.Globalization;
using DinoReader.Core;
using DinoReader.Resources.Strings;
using Xunit;

namespace DinoReader.Tests;

[Collection("AppCulture")]
public class TurkishLanguageTests
{
    [Fact]
    public void Turkish_has_link_cue_conjunction_and_preposition_words()
    {
        Assert.Contains("adlı", AnimalGuessWords.Links("tr"));
        Assert.Contains("isimleri", AnimalGuessWords.Cues("tr"));
        Assert.Contains("ile", AnimalGuessWords.Conjunctions("tr"));
        Assert.Contains("yanında", AnimalGuessWords.Prepositions("tr"));
    }

    // Casing without a culture never matches İ to i, so the tables must hold both spellings.
    [Theory]
    [InlineData("inek")]
    [InlineData("İnek")]
    public void Dotted_capital_i_finds_the_same_animal(string name) =>
        Assert.Equal(AnimalKind.Cow, AnimalSounds.KindOf(name, "tr"));

    [Theory]
    [InlineData("Kitaplar ve satın alma", "KİTAPLAR VE SATIN ALMA")]
    [InlineData("Bu bilgisayar", "BU BİLGİSAYAR")]
    public void Headings_are_upper_cased_in_the_app_language_not_the_phone_language(string heading, string expected)
    {
        CultureInfo phone = CultureInfo.CurrentUICulture;
        CultureInfo app = AppResources.Culture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
            AppResources.UseCulture(CultureInfo.GetCultureInfo("tr"));
            Assert.Equal(expected, HeadingText.Upper(heading));
        }
        finally
        {
            CultureInfo.CurrentUICulture = phone;
            AppResources.UseCulture(app);
        }
    }

    [Theory]
    [InlineData("Kitaplar ve satın alma", "KİTAPLAR VE SATIN ALMA")]
    [InlineData("ılık ışık", "ILIK IŞIK")]
    public void Turkish_headings_map_i_explicitly_whatever_the_machine_culture(string heading, string expected)
    {
        CultureInfo phone = CultureInfo.CurrentUICulture;
        CultureInfo app = AppResources.Culture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            AppResources.UseCulture(CultureInfo.GetCultureInfo("tr"));
            Assert.Equal(expected, HeadingText.Upper(heading));
        }
        finally
        {
            CultureInfo.CurrentUICulture = phone;
            AppResources.UseCulture(app);
        }
    }

    // The dotless I came from the device's own casing data: a culture named tr that cases like the invariant one stands in for it.
    private sealed class TurkishWithoutCasingData() : CultureInfo("tr")
    {
        public override TextInfo TextInfo => InvariantCulture.TextInfo;
    }

    [Theory]
    [InlineData("Kitaplar ve satın alma", "KİTAPLAR VE SATIN ALMA")]
    [InlineData("ılık ışık", "ILIK IŞIK")]
    public void Turkish_headings_do_not_depend_on_the_device_casing_data(string heading, string expected)
    {
        CultureInfo app = AppResources.Culture;
        try
        {
            AppResources.UseCulture(new TurkishWithoutCasingData());
            Assert.Equal(expected, HeadingText.Upper(heading));
        }
        finally
        {
            AppResources.UseCulture(app);
        }
    }

    [Theory]
    [InlineData("“Kim o?” diye Pip sordu.")]
    [InlineData("“Kim o?” diye sordu Pip.")]
    [InlineData("“Kim o?” Pip diye sordu.")]
    public void Every_order_of_diye_names_the_speaker(string text) => Assert.Equal("Pip", FirstSpeaker(text));

    // The dative after the apostrophe marks the listener, never the speaker.
    [Theory]
    [InlineData("Pip geldi. “Gel buraya!” dedi Pip'e.")]
    [InlineData("Pip geldi. “Gel buraya!” dedi Pip’e.")]
    [InlineData("Küçük Pip geldi. “Gel buraya!” dedi Küçük Pip'e.")]
    [InlineData("Pip geldi. Sonra Pip'e dedi: “Gel buraya!”")]
    [InlineData("Pip geldi. Annesi Pip’e şöyle dedi: “Gel buraya!”")]
    [InlineData("Ali geldi. “Gel buraya!” dedi Ali amcaya.")]
    [InlineData("Ayşe geldi. Sonra Ayşe teyzeye dedi: “Gel!”")]
    public void The_one_spoken_to_is_not_the_speaker(string text) => Assert.Null(FirstSpeaker(text));

    private static string? FirstSpeaker(string text)
    {
        LanguageRules rules = LanguageRules.For("tr");
        AttributionResult result = new SpeakerAttributor(rules).Attribute(text, new StorySegmenter(rules).Split(text));
        return result.Segments.First(s => s.Kind == SegmentKind.Quote).CharacterId;
    }

    [Fact]
    public void No_two_shipped_books_share_a_title_in_one_language()
    {
        var shared = ShippedTitles.Titles.SelectMany(book => ShippedTitles.AllFor(book))
            .GroupBy(title => (title.Key, title.Value))
            .Where(group => group.Count() > 1)
            .Select(group => $"{group.Key.Key}: {group.Key.Value}");

        Assert.Empty(shared);
    }
}
