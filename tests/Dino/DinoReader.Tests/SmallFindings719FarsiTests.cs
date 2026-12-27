using System.Text.Json;
using DinoReader.BookBuilder;

namespace DinoReader.Tests;

/// <summary>Slice 719: the forbidden Farsi words (Slice 687) in the forms and letters the first check missed, and the other words it must leave alone.</summary>
public class SmallFindings719FarsiTests
{
    private static string Table(params string[] values) =>
        JsonSerializer.Serialize(values.Select((v, i) => (Key: $"line {i}", Value: v)).ToDictionary(p => p.Key, p => p.Value));

    private static string[] Problems(IReadOnlyList<ForbiddenWord> words, params string[] lines) =>
        BookCommands.GlossaryProblems("demo", [("fa.json", Table(lines))], words).ToArray();

    [Theory]
    [InlineData("شُرشُره‌ی رنگی.")] // a streamer
    [InlineData("بحریه")] // the navy
    [InlineData("رفتن بحرین.")]
    [InlineData("یه قاقالی‌لی خورد.")] // a snack
    [InlineData("سگ پارس کنار در بود.")]
    public void A_longer_word_that_only_holds_the_letters_passes(string line) =>
        Assert.Empty(Problems(BookCommands.ForbiddenWords(), line));

    [Theory]
    [InlineData("بحریم!", "ملوان")]
    [InlineData("بحریها رفتن.", "ملوان")]
    [InlineData("بحریا رفتن.", "ملوان")]
    [InlineData("شرشرِ آب.", "شششش")]
    [InlineData("قاق‌قاق!", "اِسکواک")]
    [InlineData("قاققاق!", "اِسکواک")]
    [InlineData("سگ پارس می‌کرد.", "هاپ‌هاپ کرد")]
    [InlineData("سگ پارس میکنه.", "هاپ‌هاپ کرد")]
    [InlineData("سگ پارس نکرد.", "هاپ‌هاپ کرد")]
    [InlineData("رویِ نوک پا رفت.", "پاورچین پاورچین")]
    [InlineData("شرررشرررر آب.", "شششش")] // a letter stretched for effect (Slice 750 part F)
    [InlineData("بحرییی اومد.", "ملوان")]
    [InlineData("آب شرشرکنان رفت.", "شششش")] // a compound
    [InlineData("قاق‌کنان رفت.", "اِسکواک")]
    [InlineData("بحری‌ها رفتن.", "ملوان")]
    [InlineData("سگ پارس کنم.", "هاپ‌هاپ کرد")] // the five forms the entry left out
    [InlineData("سگ پارس کنی.", "هاپ‌هاپ کرد")]
    [InlineData("ما پارس کنیم.", "هاپ‌هاپ کرد")]
    [InlineData("شما پارس کنید.", "هاپ‌هاپ کرد")]
    [InlineData("سگ پارس خواهد کرد.", "هاپ‌هاپ کرد")]
    public void Another_form_of_a_forbidden_word_fails(string line, string use) =>
        Assert.Contains($"in 1 line(s); write {use} instead", Assert.Single(Problems(BookCommands.ForbiddenWords(), line)));

    [Theory]
    [InlineData("بحر\u064A اومد.", "ملوان")] // the Arabic yeh
    [InlineData("بحر\u0649 اومد.", "ملوان")] // the alef maksura
    [InlineData("سگ پارس \u0643رد.", "هاپ‌هاپ کرد")] // the Arabic kaf
    public void A_word_typed_with_Arabic_letters_fails_too(string line, string use) =>
        Assert.Contains($"write {use} instead", Assert.Single(Problems(BookCommands.ForbiddenWords(), line)));

    [Fact]
    public void An_entry_typed_with_Arabic_letters_finds_the_Farsi_word() =>
        Assert.Single(Problems([new("بحر\u064A", "ملوان", "q", "2026-11-30", [])], "یه بحری اومد."));

    [Fact]
    public void A_line_with_the_word_in_two_forms_counts_once() =>
        Assert.Contains("in 1 line(s)", Assert.Single(Problems(BookCommands.ForbiddenWords(), "سگ پارس کرد و پارس می‌کرد.")));

    [Theory]
    [InlineData("[{ \"use\": \"x\", \"allowedIn\": [] }]", "word")]
    [InlineData("[{ \"word\": \"\", \"use\": \"x\", \"allowedIn\": [] }]", "word")]
    [InlineData("[{ \"word\": \" \u064E \", \"use\": \"x\", \"allowedIn\": [] }]", "word")]
    [InlineData("[{ \"word\": \"شلپ\", \"allowedIn\": [] }]", "use")]
    [InlineData("[{ \"word\": \"شلپ\", \"use\": \"شالاپ\" }]", "allowedIn")]
    [InlineData("[null]", "word")]
    public void A_half_written_entry_is_one_problem_line_and_matches_nothing(string list, string missing)
    {
        ForbiddenWord[] words = JsonSerializer.Deserialize<ForbiddenWord[]>(list, Books.JsonOptions)!;

        string problem = Assert.Single(Problems(words, "سلام.", "شلپ!"));

        Assert.Contains($"entry 1 of fa-forbidden.json has no {missing}", problem);
    }

    [Fact]
    public void A_blank_form_matches_nothing() =>
        Assert.Empty(Problems([new("شلپ", "شالاپ", "q", "2026-12-17", [], ["", " "])], "سلام."));
}
