using System.Globalization;
using System.Text.Json;
using System.Xml.Linq;
using DinoReader.Core;
using DinoReader.Resources.Strings;

namespace DinoReader.Tests;

/// <summary>
/// The gate's question in words (Slice 774b): every language's number words equal ICU's (GateNumberWords.json), or the exception
/// written there with its reason, and the sentence holds both words.
/// </summary>
public class GateWordsTests
{
    private const string NumberWordsFile = "GateNumberWords.json";
    private const string QuestionKey = "Gate_Question";
    private static readonly string[] SentenceKeys = [QuestionKey, "Gate_NotQuite", "Gate_BackToMyBooks"];

    private static readonly JsonElement Expected = JsonDocument.Parse(File.ReadAllText(Path.Combine(RepoRoot(), "tests", "Dino", "DinoReader.Tests", NumberWordsFile))).RootElement;

    public static TheoryData<string> Languages() => [.. UiLanguage.Supported];

    [Fact]
    public void The_fifteen_numbers_are_the_ones_a_question_can_hold()
    {
        Assert.Equal([3, 4, 5, 6, 7, 8, 9, 12, 13, 14, 15, 16, 17, 18, 19], GateWords.Numbers);

        var gate = new GateChallenge(new Random(11));
        for (int i = 0; i < 1000; i++)
        {
            Assert.Contains(gate.Left, GateWords.Numbers);
            Assert.Contains(gate.Right, GateWords.Numbers);
            gate.Submit(-1);
        }
    }

    [Fact]
    public void The_expected_words_cover_every_app_language_and_name_their_source()
    {
        Assert.Equal(UiLanguage.Supported.Order(), Expected.GetProperty("languages").EnumerateObject().Select(l => l.Name).Order());
        Assert.False(string.IsNullOrWhiteSpace(Expected.GetProperty("icuVersion").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(Expected.GetProperty("source").GetString()));
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void Every_number_word_is_ICUs_or_a_listed_exception(string language)
    {
        Dictionary<string, string> texts = Load(language);

        foreach (int number in GateWords.Numbers)
        {
            string word = texts[GateWords.KeyOf(number)];
            Assert.False(string.IsNullOrWhiteSpace(word), $"{language} {number} is empty");
            Assert.True(word == ExpectedWord(language, number), $"{language} {number}: \"{word}\", expected \"{ExpectedWord(language, number)}\"");
        }
    }

    [Fact]
    public void Every_exception_differs_from_ICU_and_says_why()
    {
        foreach (JsonElement exception in Expected.GetProperty("exceptions").EnumerateArray())
        {
            string language = exception.GetProperty("lang").GetString()!;
            int number = exception.GetProperty("number").GetInt32();

            Assert.Contains(number, GateWords.Numbers);
            Assert.NotEqual(IcuWord(language, number), exception.GetProperty("word").GetString());
            Assert.False(string.IsNullOrWhiteSpace(exception.GetProperty("reason").GetString()), $"{language} {number} has no reason");
        }
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void Every_question_holds_both_words_and_no_digit(string language)
    {
        Dictionary<string, string> texts = Load(language);

        for (int left = GateChallenge.MinLeft; left <= GateChallenge.MaxLeft; left++)
        {
            for (int right = GateChallenge.MinRight; right <= GateChallenge.MaxRight; right++)
            {
                (string leftWord, string rightWord) = (texts[GateWords.KeyOf(left)], texts[GateWords.KeyOf(right)]);
                string question = string.Format(CultureInfo.InvariantCulture, texts[QuestionKey], leftWord, rightWord);

                int leftAt = question.IndexOf(leftWord, StringComparison.Ordinal);
                Assert.True(leftAt >= 0, $"{language}: {question} lacks {leftWord}");
                Assert.True(question.IndexOf(rightWord, leftAt + leftWord.Length, StringComparison.Ordinal) >= 0, $"{language}: {question} lacks {rightWord}");
                Assert.DoesNotContain(question, char.IsDigit);
            }
        }
    }

    [Fact]
    public void The_sentences_are_translated_in_every_language()
    {
        Dictionary<string, string> english = Load(UiLanguage.English);

        foreach (string language in UiLanguage.Supported.Where(l => l != UiLanguage.English))
        {
            Dictionary<string, string> texts = Load(language);
            Assert.All(SentenceKeys, key => Assert.NotEqual(english[key], texts[key]));
        }
    }

    // Through the app's own code: the embedded English set, as the mock words it.
    [Fact]
    public void The_app_builds_the_question_as_the_mock_words_it()
    {
        Assert.Equal("What is fourteen times six?", AppResources.GateQuestion(14, 6));
        Assert.Equal("Not quite. Try this one.", AppResources.Gate_NotQuite);
        Assert.Equal("Back to my books", AppResources.Gate_BackToMyBooks);
    }

    private static string ExpectedWord(string language, int number) =>
        Expected.GetProperty("exceptions").EnumerateArray()
            .Where(e => e.GetProperty("lang").GetString() == language && e.GetProperty("number").GetInt32() == number)
            .Select(e => e.GetProperty("word").GetString()!)
            .SingleOrDefault() ?? IcuWord(language, number);

    private static string IcuWord(string language, int number) =>
        Expected.GetProperty("languages").GetProperty(language).GetProperty(number.ToString(CultureInfo.InvariantCulture)).GetString()!;

    private static Dictionary<string, string> Load(string language)
    {
        string file = language == UiLanguage.English ? "Gate.resx" : $"Gate.{language}.resx";
        return XDocument.Load(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Resources", "Strings", "Features", file)).Root!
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
