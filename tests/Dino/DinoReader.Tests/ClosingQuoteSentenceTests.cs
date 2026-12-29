using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 750 T1: a closing quote that follows the end of a sentence belongs to that sentence, where the language has case (en, fr, de). In an uncased script (Hindi, Farsi, Japanese, Chinese) a quote followed by words stays in one box on purpose (StorySentences summary: an attribution cannot be told from a new sentence), and changing that would move how shipped books split.</summary>
public class ClosingQuoteSentenceTests
{
    [Theory]
    [InlineData("en", "He ran home. \u201CI am here.\u201D Then he slept.", "\u201CI am here.\u201D")]
    [InlineData("en", "He ran home. \"I am here!\" Then he slept.", "\"I am here!\"")]
    [InlineData("fr", "Il courut. \u00ABJe suis l\u00E0.\u00BB Puis il dormit.", "\u00ABJe suis l\u00E0.\u00BB")]
    [InlineData("de", "Er lief. \u201EIch bin hier.\u201C Dann schlief er.", "\u201EIch bin hier.\u201C")]
    public void TheClosingQuoteStaysWithItsSentence(string code, string text, string quoted)
    {
        IReadOnlyList<SentenceSpan> sentences = StorySentences.Build(text, LanguageRules.For(code));
        Assert.Contains(sentences, s => text[s.Start..s.End] == quoted);
    }
}
