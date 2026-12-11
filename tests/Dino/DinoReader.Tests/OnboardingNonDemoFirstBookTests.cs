using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 617: a first book that is not one of the four free books still gets the listen and voice steps.</summary>
public class OnboardingNonDemoFirstBookTests
{
    private static RecordSentence Line(int page, string speaker) => new(page, 0, "text", speaker, true);

    [Fact]
    public void A_ticked_free_book_is_fetched_first_even_when_another_book_was_ticked_before_it()
    {
        string[] ticked = ["other-book", OnboardingDemo.LionAndMouseId.ToUpperInvariant()];

        FirstBookPlan plan = FirstBooks.PlanContinue(ticked, new HashSet<string>(), null, PrefetchState.Idle, ["en"], null);

        Assert.Equal(ticked[1], plan.First!.BookId);
        Assert.Equal([new BackgroundJob("other-book", BackgroundJobKind.Package, null)], plan.Background);
    }

    [Fact]
    public void With_no_free_book_ticked_the_first_ticked_book_is_still_first()
    {
        FirstBookPlan plan = FirstBooks.PlanContinue(["b", "a"], new HashSet<string>(), null, PrefetchState.Idle, ["en"], null);

        Assert.Equal("b", plan.First!.BookId);
    }

    [Fact]
    public void A_book_that_is_not_a_demo_book_gets_its_first_page_with_two_speakers_and_the_first_of_them()
    {
        var book = new RecordBook([Line(0, "Ann"), Line(1, "Ann"), Line(1, "Bo"), Line(1, RecordSplit.Storyteller), Line(2, "Cy")], []);

        OnboardingDemoPage? demo = FirstBooksDemo.PageFor("other", book);

        Assert.Equal(new OnboardingDemoPage("other", 2, "Ann"), demo);
        Assert.Equal(1, demo!.PageIndex);
    }

    [Fact]
    public void With_no_page_of_two_speakers_the_first_page_with_one_speaker_is_used()
    {
        var book = new RecordBook([Line(0, RecordSplit.Storyteller), Line(3, "Zed"), Line(4, "Amy")], []);

        Assert.Equal(new OnboardingDemoPage("other", 4, "Zed"), FirstBooksDemo.PageFor("other", book));
    }

    [Fact]
    public void Parts_are_ignored_so_a_second_quote_in_a_sentence_is_not_a_second_speaker()
    {
        RecordPart Quote(int page, int index, string speaker) => new(page, index, speaker, "q", 0, 0, 0, 0);
        RecordSentence Mixed(int page, params string[] speakers) => new(page, 0, "text", speakers[0], true, [.. speakers.Select((s, i) => Quote(page, i, s))]);
        var book = new RecordBook([Line(0, "Ann"), Mixed(1, "Bo", "Cy")], []);

        Assert.Equal(new OnboardingDemoPage("other", 1, "Ann"), FirstBooksDemo.PageFor("other", book));
    }

    [Fact]
    public void A_character_who_only_speaks_inside_the_parts_of_a_narrator_sentence_is_not_chosen_and_a_later_page_is()
    {
        var parts = new RecordPart[]
        {
            new(0, 0, RecordSplit.Storyteller, "n", 0, 0, 0, 0),
            new(0, 1, "Dee", "q", 0, 0, 0, 0),
        };
        var book = new RecordBook([new RecordSentence(0, 0, "text", RecordSplit.Storyteller, true, parts), Line(1, "Eve")], []);

        Assert.Equal(new OnboardingDemoPage("other", 2, "Eve"), FirstBooksDemo.PageFor("other", book));
    }

    [Fact]
    public void A_book_with_only_narration_has_no_demo_page()
    {
        Assert.Null(FirstBooksDemo.PageFor("other", new RecordBook([Line(0, RecordSplit.Storyteller)], [])));
    }
}
