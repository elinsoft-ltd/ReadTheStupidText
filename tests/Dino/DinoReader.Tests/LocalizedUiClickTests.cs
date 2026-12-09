using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 235 part B: the Windows window says "click" where a phone says "tap", from separate strings (AppResources.UseClickWording picks them), in every language.
public partial class LocalizedUiTests
{
    // Slice 418: the corner's one-line note (Gallery_CornerLine) went with the corner; the mock's Windows frames (WL1, WL2) keep "Tap to lock", so no string has a click twin now.
    private static readonly string[] ClickWordedKeys = [];

    [Fact]
    public void Every_language_words_each_click_twin_differently_from_its_tap_string()
    {
        foreach (string file in new[] { NeutralFile }.Concat(LanguageFiles()))
        {
            Dictionary<string, string> strings = Load(file);

            foreach (string key in ClickWordedKeys)
            {
                Assert.True(strings.ContainsKey(key + "Click"), $"{file}: {key}Click missing");
                Assert.NotEqual(strings[key], strings[key + "Click"]);
            }
        }
    }

    // Slice 560: the same rule for every feature set (a set's click twin lives in the same set, in all fourteen languages).
    [Fact]
    public void Every_feature_set_words_its_click_twins_in_every_language()
    {
        foreach (string set in FeatureSets())
        {
            Dictionary<string, string> neutral = LoadSet(set);

            foreach (string key in neutral.Keys.Where(k => k.EndsWith("Click", StringComparison.Ordinal)))
            {
                string tapKey = key[..^"Click".Length];
                Assert.True(neutral.ContainsKey(tapKey), $"{set}: {key} has no {tapKey}");
                Assert.Contains("click", neutral[key], StringComparison.OrdinalIgnoreCase);

                foreach (string language in UiLanguage.Supported.Where(c => c != UiLanguage.English))
                {
                    Dictionary<string, string> strings = LoadSet(set, language);
                    Assert.True(strings.ContainsKey(key), $"{set}.{language}: {key} missing");
                    Assert.NotEqual(strings[tapKey], strings[key]);
                }
            }
        }
    }

    [Fact]
    public void The_english_click_twins_say_click_and_never_tap()
    {
        Dictionary<string, string> neutral = Load(NeutralFile);

        foreach (string key in ClickWordedKeys)
        {
            Assert.Contains("click", neutral[key + "Click"], StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("tap", neutral[key + "Click"], StringComparison.OrdinalIgnoreCase);
        }
    }
}
