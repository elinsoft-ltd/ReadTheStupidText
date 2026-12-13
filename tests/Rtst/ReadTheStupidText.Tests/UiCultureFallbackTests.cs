using System.Globalization;
using ReadTheStupidText.Mobile;

namespace ReadTheStupidText.Tests;

/// <summary>
/// Slice 273 part C, moved here by Slice 616: RTST's own <see cref="UiCulture"/> (the Android-only Mobile project's pure helper; Dino has a
/// different, MAUI-bound one) was compiled into Shared.Tests only for these two tests, so they now live with the RTST tests.
/// </summary>
public sealed class UiCultureFallbackTests
{
    [Fact]
    public void An_unsupported_stored_and_device_language_falls_back_to_english_and_Resolve_stays_pure()
    {
        var swahili = CultureInfo.GetCultureInfo("sw");

        Assert.True(UiCulture.FallsBackToEnglish(null, swahili));
        Assert.Equal("en", UiCulture.Resolve(null, swahili).TwoLetterISOLanguageName);
    }

    [Fact]
    public void A_supported_stored_or_device_language_is_not_a_fallback()
    {
        Assert.False(UiCulture.FallsBackToEnglish("fa", CultureInfo.GetCultureInfo("sw")));
        Assert.False(UiCulture.FallsBackToEnglish(null, CultureInfo.GetCultureInfo("fr")));
        Assert.False(UiCulture.FallsBackToEnglish(null, CultureInfo.GetCultureInfo("pt-BR")));
    }
}
