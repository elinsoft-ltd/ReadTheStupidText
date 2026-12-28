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

    // A listed first name in the dative is the listener; the name before it is the speaker.
    [Theory]
    [InlineData("Sonra Pip geldi. “Gel buraya!” dedi Pip Ayşe'ye.", "Pip")]
    [InlineData("Sonra Pip geldi. “Gel buraya!” dedi Pip Ali’ye.", "Pip")]
    [InlineData("Ayşe geldi. “Gel buraya!” dedi Ayşe İrem'e.", "Ayşe")]
    public void The_name_before_a_listener_is_the_speaker(string text, string speaker) => Assert.Equal(speaker, FirstSpeaker(text));

    // Review 664e-medium2 #2: a name that reads like a title plus a or e ("Baya" is "bay" plus a) keeps its line.
    [Fact]
    public void A_name_that_reads_like_a_title_with_an_ending_still_speaks() =>
        Assert.Equal("Baya", FirstSpeaker("Sonra Baya geldi. “Hayır!” dedi Baya."));

    // A title or an unlisted word after the first one leaves the pair as one listener.
    [Theory]
    [InlineData("Ali geldi. “Gel buraya!” dedi Kral Ali'ye.")]
    [InlineData("Ali geldi. “Gel buraya!” dedi Ali Amca'ya.")]
    [InlineData("Tavuk geldi. “Gel buraya!” dedi Kırmızı Tavuk'a.")]
    public void A_two_word_listener_names_no_speaker(string text) => Assert.Null(FirstSpeaker(text));

    // "Pip'se" is "as for Pip": still the speaker. Other endings (of, with, from) are not.
    [Theory]
    [InlineData("Sonra Pip geldi. Pip'se şöyle dedi: “Hayır!”")]
    [InlineData("Pip geldi. “Hayır!” dedi Pip’se.")]
    [InlineData("Ada geldi. “Hayır!” dedi Ada'ysa.")]
    public void As_for_a_name_still_speaks(string text) => Assert.NotNull(FirstSpeaker(text));

    [Theory]
    [InlineData("Pip geldi. “Gel!” dedi Pip'in annesine.")]
    [InlineData("Pip geldi. “Gel!” dedi Pip'le Ali.")]
    [InlineData("Pip geldi. “Gel!” dedi Pip'ten sonra.")]
    public void Of_with_and_from_a_name_do_not_speak(string text) => Assert.Null(FirstSpeaker(text));

    // Azerbaijani and Crimean Tatar share the i/ı pairs.
    // Slice 750 T2: built on "en", which every machine has, and told to answer as <language>: "crh" is not a defined culture on every Windows version and would throw.
    private sealed class WithoutCasingData(string language) : CultureInfo("en")
    {
        public override string TwoLetterISOLanguageName => language;

        public override TextInfo TextInfo => InvariantCulture.TextInfo;
    }

    private sealed class WithTurkishCasingData(string name) : CultureInfo(name)
    {
        public override TextInfo TextInfo => new CultureInfo("tr-TR").TextInfo;
    }

    // Slice 633 item 20: every other language upper-cases without the device's culture data, so a phone whose casing data is Turkish never dots an English or German i.
    [Theory]
    [InlineData("en", "Bu bilgisayar", "BU BILGISAYAR")]
    [InlineData("de", "Bücher und Kinder", "BÜCHER UND KINDER")]
    [InlineData("fr", "école et île", "ÉCOLE ET ÎLE")]
    public void Other_languages_upper_case_the_same_whatever_the_device_casing_data(string language, string heading, string expected)
    {
        CultureInfo app = AppResources.Culture;
        try
        {
            AppResources.UseCulture(new WithTurkishCasingData(language));
            Assert.Equal(expected, HeadingText.Upper(heading));
        }
        finally
        {
            AppResources.UseCulture(app);
        }
    }

    [Theory]
    [InlineData("az")]
    [InlineData("crh")]
    public void Other_dotted_i_languages_map_i_by_hand(string language)
    {
        CultureInfo app = AppResources.Culture;
        try
        {
            AppResources.UseCulture(new WithoutCasingData(language));
            Assert.Equal("İKİ ILIK", HeadingText.Upper("iki ılık"));
        }
        finally
        {
            AppResources.UseCulture(app);
        }
    }

    // Slice 750 T2: the date is written in the culture the caller passes (the app language's), never the device's.
    [Fact]
    public void The_lock_date_is_written_in_the_culture_it_is_given()
    {
        var lockDate = new DateTimeOffset(2026, 3, 5, 12, 0, 0, TimeSpan.Zero);
        var turkish = (CultureInfo)new CultureInfo("tr-TR").Clone();
        turkish.DateTimeFormat.ShortDatePattern = "dd.MM.yyyy";
        var english = (CultureInfo)new CultureInfo("en-US").Clone();
        english.DateTimeFormat.ShortDatePattern = "M/d/yyyy";
        DateTime local = lockDate.ToLocalTime().DateTime;

        Assert.Equal(local.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture), SubscriptionAccess.FormatLockDate(lockDate, turkish));
        Assert.Equal(local.ToString("M/d/yyyy", CultureInfo.InvariantCulture), SubscriptionAccess.FormatLockDate(lockDate, english));
    }

    // The page builds its offline body through this helper, so the banner date is written in the chosen app language.
    [Fact]
    public void The_offline_body_names_the_lock_date_in_the_app_language()
    {
        var lockDate = new DateTimeOffset(2026, 3, 5, 12, 0, 0, TimeSpan.Zero);
        var turkish = (CultureInfo)new CultureInfo("tr-TR").Clone();
        turkish.DateTimeFormat.ShortDatePattern = "dd.MM.yyyy";
        var english = (CultureInfo)new CultureInfo("en-US").Clone();
        english.DateTimeFormat.ShortDatePattern = "M/d/yyyy";
        DateTime local = lockDate.ToLocalTime().DateTime;

        Assert.Equal("Çevrimdışı. Kitaplar " + local.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture) + " tarihine kadar açık.", SubscriptionAccess.OfflineBody("Çevrimdışı. Kitaplar {0} tarihine kadar açık.", lockDate, turkish));
        Assert.Equal("Offline until " + local.ToString("M/d/yyyy", CultureInfo.InvariantCulture), SubscriptionAccess.OfflineBody("Offline until {0}", lockDate, english));
    }

    [Fact]
    public void The_gallery_page_builds_the_offline_body_through_the_helper()
    {
        string page = File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "Dino", "DinoReader.App", "GalleryPage.xaml.cs"));
        Assert.Contains("SubscriptionAccess.OfflineBody(AppResources.Sub_OfflineBody, lockDate, AppResources.Culture)", page);
    }

    private static string RepositoryRoot()
    {
        DirectoryInfo? folder = new(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "ReadTheStupidText.slnx"))) folder = folder.Parent;
        return folder!.FullName;
    }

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
