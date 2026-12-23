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

    /// <summary>Slice 687: the books that held a forbidden word on the day the check was built, with that word. The list only shrinks.</summary>
    private static readonly (string Word, string Stem)[] AllowedOnBuildDay = [("رو نوک پا", "ali-baba")];

    private static string[] Forbidden(string stem, string file, string json) =>
        BookCommands.GlossaryProblems(stem, [(file, json)], BookCommands.ForbiddenWords()).ToArray();

    [Theory]
    [InlineData("شَلَپ!", "شالاپ")]
    [InlineData("شلپ!", "شالاپ")]
    [InlineData("شِلِپ‌شُلُپ.", "شالاپ")]
    [InlineData("شَلپْ‌شَلَپ رفتن.", "شالاپ")]
    [InlineData("یه بَحْری اومد.", "ملوان")]
    [InlineData("بحری‌ها رفتن.", "ملوان")]
    [InlineData("شرشر، شرشر!", "شششش")]
    [InlineData("شُرشُر.", "شششش")]
    [InlineData("شُر‌شُر.", "شششش")]
    [InlineData("شُر شُر.", "شششش")]
    [InlineData("شرشـــر!", "شششش")]
    [InlineData("شـــلپ!", "شالاپ")]
    [InlineData("قاق!", "اِسکواک")]
    [InlineData("سَگ پارْس کرد.", "هاپ‌هاپ کرد")]
    [InlineData("رو نوکِ پا رفت.", "پاورچین پاورچین")]
    [InlineData("ظرف‌ها رو سابید.", "کف، حُباب، شالاپ")]
    [InlineData("داره می‌سابه.", "کف، حُباب، شالاپ")]
    [InlineData("زیادی زود بود.", "خیلی زود")]
    // Other forms of the verbs that are forbidden in any form.
    [InlineData("دارم می‌سابم.", "کف، حُباب، شالاپ")]
    [InlineData("می‌سابن.", "کف، حُباب، شالاپ")]
    [InlineData("خوب بساب!", "کف، حُباب، شالاپ")]
    // A space, a zero-width non-joiner and nothing at all are the same gap between the parts of a phrase.
    [InlineData("رو نوک‌پا رفت.", "پاورچین پاورچین")]
    [InlineData("زیادی‌زود بود.", "خیلی زود")]
    [InlineData("سگ پارس‌کرد.", "هاپ‌هاپ کرد")]
    [InlineData("داره می سابه.", "کف، حُباب، شالاپ")]
    [InlineData("داره میسابه.", "کف، حُباب، شالاپ")]
    public void A_forbidden_word_fails_and_names_the_book_the_file_and_the_word_to_use(string line, string use)
    {
        string problem = Assert.Single(Forbidden("demo", "fa.json", Table(line)));

        Assert.Contains("demo/translations/fa.json", problem);
        Assert.Contains("1 line(s)", problem);
        Assert.Contains($"write {use} instead", problem);
    }

    /// <summary>«دید زدن» stays prose: a text match cannot tell it from «دید» (saw) before another word.</summary>
    [Theory]
    [InlineData("گرگ دید میز خالیه.")]
    [InlineData("تا اونو دید زد زیر خنده.")]
    public void The_ordinary_word_saw_passes(string line) =>
        Assert.Empty(Forbidden("demo", "fa.json", Table(line)));

    [Theory]
    [InlineData("fa.speak.json", "{ \"Splash!\": \"شَلَپ!\" }")]
    [InlineData("fa.speak.json", "{ \"شلپ\": \"x\" }")]
    [InlineData("fa.marks.json", "{ \"marks\": { \"شلپ\": \"x\" } }")]
    [InlineData("fa.marks.json", "{ \"marks\": { \"x\": \"شَلَپْ\" } }")]
    public void A_forbidden_word_fails_in_a_key_or_a_value_of_every_Farsi_file(string file, string json) =>
        Assert.Contains($"demo/translations/{file}", Assert.Single(Forbidden("demo", file, json)));

    [Fact]
    public void The_words_to_use_pass() =>
        Assert.Empty(Forbidden("demo", "fa.json", Table(BookCommands.ForbiddenWords().Select(w => w.Use).ToArray())));

    [Fact]
    public void A_book_in_allowedIn_is_skipped_for_that_entry_only()
    {
        ForbiddenWord[] words = [new("شلپ", "شالاپ", "q", "2026-12-17", ["demo"]), new("بحری", "ملوان", "q", "2026-11-30", [])];

        string problem = Assert.Single(BookCommands.GlossaryProblems("demo", [("fa.json", Table("شلپ", "بحری"))], words));

        Assert.Contains("بحری", problem);
    }

    [Fact]
    public void A_Farsi_file_that_is_not_json_is_a_problem_line_not_an_exception() =>
        Assert.Contains("is not JSON", Assert.Single(Forbidden("demo", "fa.speak.json", "not json")));

    [Fact]
    public void Every_shipped_book_passes() =>
        Assert.Empty(Books.All.SelectMany(BookCommands.GlossaryProblems));

    [Fact]
    public void Each_allowedIn_book_still_holds_its_word_and_no_book_was_added()
    {
        foreach (ForbiddenWord word in BookCommands.ForbiddenWords())
        {
            foreach (string stem in word.AllowedIn)
            {
                Assert.Contains((word.Word, stem), AllowedOnBuildDay);
                Assert.True(BookCommands.Holds(Books.Folder(stem), word), $"{stem} no longer holds {word.Word}: remove it from allowedIn");
            }
        }
    }

    [Fact]
    public void Every_forbidden_word_is_in_a_Never_cell_of_the_glossary()
    {
        string never = BookCommands.WithoutVowelMarks(string.Join("\n",
            File.ReadLines(Path.Combine(Books.RepoRoot(), ".claude", "skills", "create-dino-story", "fa-glossary.md"))
                .SkipWhile(line => line != "## Words")
                .Where(line => line.StartsWith('|'))
                .Select(line => line.Split('|')[3])));

        foreach (ForbiddenWord word in BookCommands.ForbiddenWords())
        {
            Assert.Contains(BookCommands.WithoutVowelMarks(word.Word), never);
            Assert.False(string.IsNullOrWhiteSpace(word.Use) || string.IsNullOrWhiteSpace(word.Quote) || string.IsNullOrWhiteSpace(word.Date));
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
