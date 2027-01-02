using System.Globalization;
using System.Xml.Linq;
using DinoReader.Core;
using DinoReader.Resources.Strings;

namespace DinoReader.Tests;

/// <summary>
/// The gate's question (Slice 803): the sum shown in the language's digits, left to right and on one line, and the sentence a screen reader says instead, in every language.
/// </summary>
public class GateQuestionTests
{
    private const string QuestionKey = "Gate_Question";
    private const string DigitsKey = "BackCover_Digits";
    private const string NumberWordKeyPrefix = "Gate_Number";
    private const char LeftToRightOverride = '\u202D';
    private const char PopDirection = '\u202C';
    private static readonly string[] SentenceKeys = [QuestionKey, "Gate_NotQuite", "Gate_BackToMyBooks"];

    public static TheoryData<string> Languages() => [.. UiLanguage.Supported];

    [Theory]
    [InlineData(UiLanguage.English, 17, 26, "17 + 26 = ?")]
    [InlineData(UiLanguage.English, 36, 9, "36 + 9 = ?")]
    [InlineData("hi", 17, 26, "17 + 26 = ?")]
    [InlineData("fa", 17, 26, "۱۷ + ۲۶ = ?")]
    [InlineData("fa", 36, 9, "۳۶ + ۹ = ?")]
    [InlineData("ar", 17, 26, "١٧ + ٢٦ = ?")]
    public void The_sum_is_shown_in_the_languages_digits(string language, int left, int right, string shown)
    {
        string sum = GateChallenge.SumText(left, right, Digits(language));

        Assert.Equal(shown, sum.Trim(LeftToRightOverride, PopDirection).Replace('\u00A0', ' '));
    }

    // Arabic's digits are bidi class AN: in a plain left-to-right line the two numbers would swap places. Only an override keeps the order; a mark or an isolate does not.
    [Theory]
    [MemberData(nameof(Languages))]
    public void The_sum_is_forced_left_to_right_and_has_no_place_to_break(string language)
    {
        string sum = GateChallenge.SumText(27, 48, Digits(language));

        Assert.Equal(LeftToRightOverride, sum[0]);
        Assert.Equal(PopDirection, sum[^1]);
        Assert.DoesNotContain(' ', sum);
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void The_sentence_holds_both_numbers_in_their_order(string language)
    {
        string template = Load("Features/Gate", language)[QuestionKey];
        (string left, string right) = (NativeDigits.Shown("27", Digits(language)), NativeDigits.Shown("48", Digits(language)));
        string question = string.Format(CultureInfo.InvariantCulture, template, left, right);

        int leftAt = question.IndexOf(left, StringComparison.Ordinal);
        Assert.True(leftAt >= 0, $"{language}: {question} lacks {left}");
        Assert.True(question.IndexOf(right, leftAt + left.Length, StringComparison.Ordinal) >= 0, $"{language}: {question} lacks {right}");
    }

    [Fact]
    public void The_sentences_are_translated_in_every_language()
    {
        Dictionary<string, string> english = Load("Features/Gate", UiLanguage.English);

        foreach (string language in UiLanguage.Supported.Where(l => l != UiLanguage.English))
        {
            Dictionary<string, string> texts = Load("Features/Gate", language);
            Assert.All(SentenceKeys, key => Assert.NotEqual(english[key], texts[key]));
        }
    }

    // Slice 803 took the number words (Gate_Number3 and so on) out of this set. None comes back, and no language has a key more or less than English, the lock's words of Slice 826 included.
    [Theory]
    [MemberData(nameof(Languages))]
    public void No_number_word_is_left_in_any_language(string language)
    {
        string[] keys = [.. Load("Features/Gate", language).Keys.Order()];

        Assert.Equal(Load("Features/Gate", UiLanguage.English).Keys.Order(), keys);
        Assert.DoesNotContain(keys, key => key.StartsWith(NumberWordKeyPrefix, StringComparison.Ordinal));
    }

    // Through the app's own code: the embedded English set.
    [Fact]
    public void The_app_builds_the_sum_and_the_sentence()
    {
        Assert.Equal("What is 27 plus 48?", AppResources.GateQuestion(27, 48));
        Assert.Equal(GateChallenge.SumText(27, 48, "0123456789"), AppResources.GateSum(27, 48));
        Assert.Equal("Not quite. Try this one.", AppResources.Gate_NotQuite);
        Assert.Equal("Back to my books", AppResources.Gate_BackToMyBooks);
    }

    private static string Digits(string language) => Load("AppResources", language)[DigitsKey];

    private static Dictionary<string, string> Load(string set, string language)
    {
        string file = language == UiLanguage.English ? $"{set}.resx" : $"{set}.{language}.resx";
        return XDocument.Load(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Resources", "Strings", file)).Root!
            .Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string)d.Element("value")!);
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ReadTheStupidText.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new DirectoryNotFoundException("Repo root (ReadTheStupidText.slnx) not found.");
    }
}
