using Sirous.Reading.Application.Reading;
using Xunit;

namespace ReadTheStupidText.Tests;

/// <summary>The shown language list is the enum order; apps up to 1.149.8 show these twenty first, so a new language goes last (Slice 717c).</summary>
public class AppLanguageOrderTests
{
    private static readonly string[] Original =
    [
        "en", "fa", "fr", "es", "pt", "zh", "ar", "ru", "ja", "da",
        "fi", "sv", "nb", "nl", "de", "it", "pl", "uk", "ro", "tr",
    ];

    private static List<string> Shown() => Enum.GetValues<AppLanguage>().Select(AppLanguages.Code).ToList();

    [Fact]
    public void TheFirstTwentyLanguagesKeepTheirOrder()
    {
        Assert.Equal(Original, Shown().Take(Original.Length));
    }

    [Fact]
    public void EveryLaterLanguageComesAfterThem()
    {
        Assert.Equal(["ko", "hi"], Shown().Skip(Original.Length));
    }
}
