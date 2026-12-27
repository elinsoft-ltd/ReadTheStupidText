using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Sirous.Reading.Application.Reading;

namespace DinoReader.Tests;

/// <summary>
/// Slice 701 part C: the notifications page shows the alert the push script (<c>tools/dino/new-books-push</c>) really sends and names the day it is sent on, in every app language, and still counts its answer.
/// The page is MAUI code no test can load and the script is Node, so the sources are read.
/// </summary>
public class NewBooksPushTextTests
{
    private const string BodyKey = "NewBooksPush_OfferBody";
    private const string WideLeadKey = "OnboardingWide_NotifyLead";
    private const string PushSet = "NewBooksPush";
    private const string WideSet = "OnboardingWide";
    private const string CardKey = "NewBooksPush_AskCard";
    private const string AppKey = "NewBooksPush_AskApp";
    private static readonly DateOnly Sunday = new(2026, 11, 1);
    private static readonly string[] InflectedLastLetter = ["pl", "ru", "uk"]; // "sobota" is "w sobotę" in a sentence

    public static TheoryData<string> Languages() => new(Enum.GetValues<AppLanguage>().Select(AppLanguages.Code));

    [Theory]
    [MemberData(nameof(Languages))]
    public void The_example_card_reads_exactly_as_the_alert_the_script_sends(string language)
    {
        Match message = Regex.Match(Source("tools", "dino", "new-books-push", "strings.mjs"), $"^  {language}: \\{{ title: \"([^\"]+)\", one: \"([^\"]+)\"", RegexOptions.Multiline);

        Assert.True(message.Success, $"strings.mjs has no message for {language}");
        Assert.Equal(message.Groups[1].Value, Text(language, AppKey));
        Assert.Equal(message.Groups[2].Value, Text(language, CardKey));
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void The_page_names_the_day_the_alert_goes_out(string language)
    {
        int sendDay = int.Parse(Regex.Match(Source("tools", "dino", "new-books-push", "send.mjs"), @"^export const SATURDAY = (\d);", RegexOptions.Multiline).Groups[1].Value, CultureInfo.InvariantCulture);

        Assert.Equal((DayOfWeek)sendDay, DayNamed(language, Text(language, BodyKey)));
        Assert.Equal((DayOfWeek)sendDay, DayNamed(language, Text(language, WideLeadKey, WideSet))); // Slice 701 part E: the same page on an open foldable
    }

    [Fact]
    public void The_page_counts_a_yes_and_a_not_now_and_setup_counts_its_step()
    {
        string page = Source("src", "Dino", "DinoReader.App", "OnboardingNotifyPage.cs");
        string route = Source("src", "Dino", "DinoReader.App", "OnboardingSteps.Route.cs");

        Assert.Single(Regex.Matches(page, Regex.Escape("CountAnswer(UsageDetail.NotifyYesAnswer(state));")));
        Assert.Single(Regex.Matches(page, Regex.Escape("CountAnswer(UsageDetail.NotifyNotNow);")));
        Assert.Contains("RecordGeneral(DinoReader.Core.UsageEventName.NotifyAsk, LanguageChoice.Current(), UsageDetail.NotifyAsk(_onboarding, answer))", page);
        Assert.Contains("OnboardingUsage.StepDone(services.GetRequiredService<UsageCounter>(), OnboardingStep.Notifications)", route);
    }

    // The longest name found is the one the text means: some names hold another (Turkish Cumartesi holds Cuma, Persian یکشنبه holds شنبه).
    private static DayOfWeek? DayNamed(string language, string text)
    {
        CultureInfo culture = CultureInfo.GetCultureInfo(language);
        return Enumerable.Range(0, 7)
            .Select(day => (Day: (DayOfWeek)day, Name: DayName(culture, day)))
            .Where(d => text.Contains(d.Name, StringComparison.InvariantCultureIgnoreCase))
            .OrderByDescending(d => d.Name.Length)
            .Select(d => (DayOfWeek?)d.Day)
            .FirstOrDefault();
    }

    private static string DayName(CultureInfo culture, int day)
    {
        string name = Sunday.AddDays(day).ToString("dddd", culture);
        return InflectedLastLetter.Contains(culture.Name) ? name[..^1] : name;
    }

    private static string Text(string language, string key, string set = PushSet)
    {
        string file = language == "en" ? $"{set}.resx" : $"{set}.{language}.resx";
        XDocument strings = XDocument.Load(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Resources", "Strings", "Features", file));
        return strings.Root!.Elements("data").Single(d => d.Attribute("name")!.Value == key).Element("value")!.Value;
    }

    private static string Source(params string[] path) => File.ReadAllText(Path.Combine([RepoRoot(), .. path])).ReplaceLineEndings("\n");

    private static string RepoRoot()
    {
        string? dir = AppContext.BaseDirectory;
        while (dir is not null && !File.Exists(Path.Combine(dir, "ReadTheStupidText.slnx")))
        {
            dir = Path.GetDirectoryName(dir);
        }

        return dir ?? throw new DirectoryNotFoundException("Repo root not found.");
    }
}
