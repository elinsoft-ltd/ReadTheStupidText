using System.Text.RegularExpressions;
using System.Xml.Linq;
using DinoReader.BookBuilder;

namespace DinoReader.Tests;

/// <summary>Slice 838 part A: the app picks no plural forms, so a counted number is never followed by a noun that fits only some counts ("{0} أسطر"); these lines read "Noun: {0}" as the Record lines do.</summary>
public class LocalizedUiCountWordsTests
{
    // Key -> the placeholder that holds the count. A count placeholder is never directly followed by a word (an abbreviation of up to two letters, or ending in a dot, is fine: "{0} د", "{0} стр.").
    private static readonly Dictionary<string, Dictionary<string, int>> Fixed = new()
    {
        ["ar"] = Keys(0, "Record_Lines", "Record_LinesRecorded", "Record_PagesRecorded", "Rec_UseVoiceHint", "Gallery_PagesRead_Other",
            "Gallery_CharactersFound_Other", "Sub_EndedBody_Other", "Sub_BannerBody_Other", "PaidShelf_BannerBody_Other", "NewBooks_HeadingMany",
            "NewBooks_MoreLabel", "Store_Restored_Other", "Backup_Restored_Other", "Playlists_BookCount", "StoreHome_ShowBooks", "StoreHome_CountBooks",
            "StoreSearch_BooksMany", "Music_WholePlaylist", "Music_Full", "BookPage_Pages", "Store_LengthMinutes"),
        ["pl"] = Keys(0, "BookPage_Pages", "Record_LinesRecorded", "Record_PagesRecorded", "Rec_UseVoiceHint"),
        ["ru"] = Keys(0, "Music_WholePlaylist", "Record_LinesRecorded", "Record_PagesRecorded", "Rec_UseVoiceHint"),
        ["uk"] = Keys(0, "Record_LinesRecorded", "Record_PagesRecorded", "Rec_UseVoiceHint"),
        ["ro"] = Keys(0, "StoreSearch_BooksMany", "SonosPlus_DaysLeft", "Record_LinesRecorded", "Record_PagesRecorded", "Rec_UseVoiceHint"),
    };

    static LocalizedUiCountWordsTests()
    {
        Fixed["ar"]["ShelfAudio_NoneMany"] = 2;
    }

    // A count followed by a word of three or more letters that does not end in a dot.
    private static readonly Regex NounAfter = new(@"\{(\d)\}\s+(?!\p{L}{1,2}(?!\p{L}))(?!din(?!\p{L}))(?!\p{L}+\.)\p{L}", RegexOptions.Compiled); // "din" is Romanian "of" ({0} din {1})

    // The feature string sets (Features/<set>.<lang>.resx), named here and not listed from the folder.
    internal static readonly string[] FeatureSets =
    [
        "BackgroundDownloads", "BookPage", "ChangesMessage", "DinoPlus", "Gate", "LockWays", "Music", "NewBooksPush", "OnboardingWide", "PaidShelf",
        "Playlists", "Preview", "RateReminder", "RecordLines", "SonosPlus", "StoreHome", "StoreSearch", "Tour", "TourWide", "TrialReminder",
    ];

    private static Dictionary<string, int> Keys(int placeholder, params string[] keys) => keys.ToDictionary(k => k, _ => placeholder);

    [Fact]
    public void A_fixed_line_has_no_noun_right_after_its_count()
    {
        foreach ((string language, Dictionary<string, int> keys) in Fixed)
        {
            Dictionary<string, string> strings = LoadLanguage(language);
            foreach ((string key, int placeholder) in keys)
            {
                Assert.True(strings.TryGetValue(key, out string? value), $"{language}: {key} is missing");
                Assert.Contains("{" + placeholder + "}", value);
                foreach (Match m in NounAfter.Matches(value!))
                    Assert.False(m.Groups[1].Value == placeholder.ToString(), $"{language}: {key} has a noun after the count: {value}");
            }
        }
    }

    [Fact]
    public void Arabic_minutes_are_the_short_letter_as_the_playlist_line_has_it()
    {
        Dictionary<string, string> ar = LoadLanguage("ar");
        Assert.Equal("{0} د", ar["Store_LengthMinutes"]);
        Assert.Equal("{0} د", ar["Playlists_Minutes"]);
    }

    private static Dictionary<string, string> LoadLanguage(string language)
    {
        string folder = Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "Resources", "Strings");
        var files = new List<string> { Path.Combine(folder, $"AppResources.{language}.resx") };
        files.AddRange(FeatureSets.Select(set => Path.Combine(folder, "Features", $"{set}.{language}.resx")).Where(File.Exists));
        var all = new Dictionary<string, string>();
        foreach (string file in files)
            foreach (XElement data in XDocument.Load(file).Descendants("data"))
                all[(string)data.Attribute("name")!] = data.Element("value")!.Value;
        return all;
    }
}
