using System.Xml.Linq;
using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 838 part B: a Farsi or Arabic text that starts with a Latin letter runs left to right unless it is shown through <c>UiFlow.Directed</c>; every such value is either in the list of directed keys or is only a name.</summary>
public class LocalizedUiLatinStartTests
{
    // Shown through UiFlow.Directed (CloseQuestionPage) or the Sonos page's DirectTexts (which uses it).
    private static readonly HashSet<string> Directed =
    [
        "Close_Question", "SonosLink_Body", "SonosPlus_Offer", "SonosPlus_DaysLeft", "SonosPlus_DayLeft", "SonosPlus_Reconnect",
        "Language_Subtitle", // no code reads it (checked below); whoever shows it directs it
    ];

    // A bare name or key label (a single run, no sentence) or a data map: nothing to reorder.
    private static readonly HashSet<string> NameOnly =
    [
        "Key_Enter", "Key_Esc", "StoryLanguages_NameMap", "Sub_Title", "BookPage_PlusName",
        "RateReminder_StoreGooglePlay", "RateReminder_StoreAppStore", "RateReminder_StoreMicrosoft",
    ];

    [Fact]
    public void Every_arabic_and_farsi_value_that_starts_with_a_latin_letter_is_listed()
    {
        foreach (string language in new[] { "ar", "fa" })
            foreach ((string key, string value) in LoadLanguage(language))
            {
                string shown = value.TrimStart('\u200e', '\u200f', '\u2066', '\u2067', '\u2068', ' ');
                if (shown.Length > 0 && shown[0] is >= 'A' and <= 'Z' or >= 'a' and <= 'z')
                    Assert.True(Directed.Contains(key) || NameOnly.Contains(key), $"{language}: {key} starts with a Latin letter and is in no list: {value}");
            }
    }

    [Fact]
    public void The_directed_texts_are_shown_through_the_shared_helper()
    {
        Assert.Contains("UiFlow.Directed(AppResources.Close_Question)", App("CloseQuestionPage.cs"));
        Assert.Contains("FlowDirection = UiFlow.ForAppLanguage", App("CloseQuestionPage.cs"));
        string sonos = App("SonosLinkPage.xaml.cs");
        Assert.Contains("UiFlow.Directed(text)", sonos);
        foreach (string key in new[] { "SonosLink_Body", "SonosPlus_Offer", "SonosPlus_DayLeft", "SonosPlus_Reconnect" })
            Assert.Matches($@"{key}\b", sonos + App("SonosLinkPage.xaml"));
    }

    [Fact]
    public void No_code_reads_the_unused_language_subtitle()
    {
        string folder = Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App");
        var readers = Directory.EnumerateFiles(folder, "*.*", SearchOption.AllDirectories)
            .Where(f => (f.EndsWith(".cs") || f.EndsWith(".xaml")) && !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar) && !f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar))
            .Where(f => !Path.GetFileName(f).Equals("AppResources.cs") && File.ReadAllText(f).Contains("Language_Subtitle"));
        Assert.Empty(readers);
    }

    private static string App(params string[] path) =>
        File.ReadAllText(Path.Combine([StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", .. path])).ReplaceLineEndings("\n");

    private static Dictionary<string, string> LoadLanguage(string language)
    {
        string folder = Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "Resources", "Strings");
        var files = new List<string> { Path.Combine(folder, $"AppResources.{language}.resx") };
        files.AddRange(Directory.GetFiles(Path.Combine(folder, "Features"), $"*.{language}.resx"));
        var all = new Dictionary<string, string>();
        foreach (string file in files)
            foreach (XElement data in XDocument.Load(file).Descendants("data"))
                all[(string)data.Attribute("name")!] = data.Element("value")!.Value;
        return all;
    }
}
