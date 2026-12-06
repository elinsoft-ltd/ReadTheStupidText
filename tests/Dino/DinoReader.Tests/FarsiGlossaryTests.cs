using System.Text.Json;
using DinoReader.BookBuilder;

namespace DinoReader.Tests;

/// <summary>Slice 490: a Farsi book writes the glossary words with their short-vowel mark, so the voice cannot misread them (<c>.claude/skills/dino-storytelling/farsi-vowel-glossary.md</c>).</summary>
public class FarsiGlossaryTests
{
    private static string Table(params string[] values) =>
        JsonSerializer.Serialize(values.Select((v, i) => (Key: $"line {i}", Value: v)).ToDictionary(p => p.Key, p => p.Value));

    [Fact]
    public void A_plain_glossary_word_fails_and_names_the_book_the_word_and_its_written_form()
    {
        string[] problems = BookCommands.GlossaryProblems("demo", Table("یه کشتی بزرگ.", "یه گرگ گنده.")).ToArray();

        Assert.Equal(2, problems.Length);
        Assert.Contains(problems, p => p.Contains("demo/translations/fa.json") && p.Contains("کشتی") && p.Contains("کَشتی"));
        Assert.Contains(problems, p => p.Contains("گنده") && p.Contains("گُنده"));
    }

    [Theory]
    [InlineData("کشتی‌ها رفتن.")]
    [InlineData("اون گنده‌تر بود.")]
    [InlineData("کشتیش.")]
    public void A_plain_glossary_word_inside_a_compound_fails(string line) =>
        Assert.Single(BookCommands.GlossaryProblems("demo", Table(line)));

    [Fact]
    public void The_marked_forms_pass_also_inside_compounds()
    {
        Assert.Empty(BookCommands.GlossaryProblems("demo", Table("یه کَشتی بزرگ.", "کَشتی‌ها رفتن.", "اون گُنده‌تر بود.", "گُنده‌ی خاکستری.")));
    }

    [Fact]
    public void The_count_is_the_number_of_lines_holding_the_plain_word()
    {
        string problem = Assert.Single(BookCommands.GlossaryProblems("demo", Table("گنده", "گنده‌ای", "گُنده")));

        Assert.Contains("2 line(s)", problem);
    }

    [Fact]
    public void Every_shipped_book_writes_the_glossary_words_marked()
    {
        var problems = Books.All
            .Select(b => (b.Stem, Path: Path.Combine(b.TranslationsPath, "fa.json")))
            .Where(f => File.Exists(f.Path))
            .SelectMany(f => BookCommands.GlossaryProblems(f.Stem, File.ReadAllText(f.Path)))
            .ToList();

        Assert.Empty(problems);
    }

    [Theory]
    [InlineData("{ \"a\": null, \"b\": 1 }")]
    [InlineData("{ \"a\": null, \"b\": \"کشتی\" }")]
    [InlineData("{ \"a\": {\"x\": \"y\"} }")]
    [InlineData("not json")]
    public void A_malformed_table_is_one_problem_line_not_an_exception(string faJson)
    {
        string problem = Assert.Single(BookCommands.GlossaryProblems("demo", faJson));

        Assert.StartsWith("demo/translations/fa.json", problem);
    }

    [Fact]
    public void The_sound_word_tool_unmarks_the_same_glossary_words_before_matching_its_keys()
    {
        string tool = File.ReadAllText(Path.Combine(Books.RepoRoot(), "tools", "dino", "sound-words-test", "apply_marks.py"));

        foreach ((string plain, string written) in BookCommands.FarsiGlossary)
        {
            Assert.Contains($"(\"{plain}\", \"{written}\")", tool);
        }
    }

    [Fact]
    public void The_code_table_matches_the_glossary_file_row_for_row()
    {
        string file = File.ReadAllText(Path.Combine(Books.RepoRoot(), ".claude", "skills", "dino-storytelling", "farsi-vowel-glossary.md"));

        foreach ((string plain, string written) in BookCommands.FarsiGlossary)
        {
            Assert.Contains($"| {plain} | {written} |", file);
        }
    }
}
