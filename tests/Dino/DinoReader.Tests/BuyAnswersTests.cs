using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 721: a store's answer reaches the Buy it belongs to, also after the page was told that nothing was said.</summary>
public class BuyAnswersTests
{
    private const string Book = "uk.sirous.dinoreader.book.goldilocks";
    private const string Other = "uk.sirous.dinoreader.book.other";

    private static string[] NoProduct => [];

    private static BuyAttempt GivenUp(BuyAnswers buys, string product)
    {
        BuyAttempt attempt = buys.Next(product);
        buys.GiveUp(attempt);
        return attempt;
    }

    [Theory]
    [InlineData(BuyOutcome.Bought, null)]
    [InlineData(BuyOutcome.Failed, 6)]
    [InlineData(BuyOutcome.Cancelled, 1)]
    public async Task A_late_answer_reaches_its_buy_after_the_page_was_told(BuyOutcome outcome, int? code)
    {
        var buys = new BuyAnswers();
        BuyAttempt attempt = GivenUp(buys, Book);
        Assert.True((await attempt.Answer).Unanswered);
        Assert.False(attempt.Late.IsCompleted);

        Assert.True(buys.Take(outcome == BuyOutcome.Bought ? [Book] : NoProduct, new BuyAnswer(outcome, StoreCode: code)));

        Assert.Equal(new BuyAnswer(outcome, StoreCode: code), await attempt.Late);
        Assert.False(buys.Take(NoProduct, new BuyAnswer(outcome))); // heard once
    }

    [Fact]
    public async Task A_new_buy_of_another_product_does_not_take_the_old_ones_late_answer()
    {
        var buys = new BuyAnswers();
        BuyAttempt old = GivenUp(buys, Book);
        BuyAttempt current = buys.Next(Other);

        Assert.True(buys.Take([Book], new BuyAnswer(BuyOutcome.Bought)));

        Assert.False(current.Answer.IsCompleted);
        Assert.Equal(BuyOutcome.Bought, (await old.Late).Outcome);
        Assert.True(buys.Take(NoProduct, new BuyAnswer(BuyOutcome.Cancelled))); // the sheet on screen
        Assert.Equal(BuyOutcome.Cancelled, (await current.Answer).Outcome);
    }

    // Play cannot tell two tries of one product apart: the sheet on screen takes the answer (OpenPurchases then counts the one sale once).
    [Fact]
    public async Task A_retry_of_the_same_product_takes_the_answer_while_its_sheet_is_up()
    {
        var buys = new BuyAnswers();
        BuyAttempt old = GivenUp(buys, Book);
        BuyAttempt retry = buys.Next(Book);

        Assert.True(buys.Take([Book], new BuyAnswer(BuyOutcome.Bought)));

        Assert.Equal(BuyOutcome.Bought, (await retry.Answer).Outcome);
        Assert.False(old.Late.IsCompleted);
    }

    [Fact]
    public async Task With_no_sheet_up_an_answer_that_names_no_product_is_not_guessed_between_two()
    {
        var buys = new BuyAnswers();
        BuyAttempt first = GivenUp(buys, Book);
        BuyAttempt second = GivenUp(buys, Other);

        Assert.False(buys.Take(NoProduct, new BuyAnswer(BuyOutcome.Cancelled)));
        Assert.True(buys.Take([Other], new BuyAnswer(BuyOutcome.Bought)));

        Assert.False(first.Late.IsCompleted);
        Assert.Equal(BuyOutcome.Bought, (await second.Late).Outcome);
    }

    [Fact]
    public async Task Giving_up_after_the_answer_came_changes_nothing()
    {
        var buys = new BuyAnswers();
        BuyAttempt attempt = buys.Next(Book);
        buys.Take([Book], new BuyAnswer(BuyOutcome.Bought));

        buys.GiveUp(attempt);

        Assert.Equal(new BuyAnswer(BuyOutcome.Bought), await attempt.Answer);
    }

    [Fact]
    public void A_sheet_that_never_opened_takes_no_answer()
    {
        var buys = new BuyAnswers();
        buys.Abandon(buys.Next(Book));

        Assert.False(buys.Take([Book], new BuyAnswer(BuyOutcome.Bought)));
    }

    // A cash purchase that ended pending is approved while another product's sheet is up.
    [Fact]
    public async Task An_answer_naming_a_product_no_buy_waits_for_settles_none()
    {
        var buys = new BuyAnswers();
        buys.Next(Book);
        Assert.True(buys.Take([Book], new BuyAnswer(BuyOutcome.Pending)));
        BuyAttempt current = buys.Next(Other);

        Assert.False(buys.Take([Book], new BuyAnswer(BuyOutcome.Bought)));

        Assert.False(current.Answer.IsCompleted);
        Assert.True(buys.Take([Other], new BuyAnswer(BuyOutcome.Bought))); // its own answer still reaches it
        Assert.Equal(BuyOutcome.Bought, (await current.Answer).Outcome);
    }

    // A monthly and a yearly Buy both wait under Play's one subscription (AndroidPurchases), which is what Play names.
    [Fact]
    public async Task A_plan_buy_gets_the_answer_that_names_plays_one_subscription()
    {
        var buys = new BuyAnswers();
        BuyAttempt plan = buys.Next(SubscriptionProducts.Subscription);

        Assert.False(buys.Take([Book], new BuyAnswer(BuyOutcome.Bought)));
        Assert.False(plan.Answer.IsCompleted);
        Assert.True(buys.Take([SubscriptionProducts.Subscription], new BuyAnswer(BuyOutcome.Bought)));

        Assert.Equal(BuyOutcome.Bought, (await plan.Answer).Outcome);
    }

    // A second Buy starts while the first still waits: the first ends as unanswered at once and keeps its late answer.
    [Fact]
    public async Task A_second_buy_ends_the_waiting_one_as_unanswered_and_keeps_its_late_answer()
    {
        var buys = new BuyAnswers();
        BuyAttempt first = buys.Next(Book);
        BuyAttempt second = buys.Next(Other);

        Assert.True((await first.Answer).Unanswered);
        buys.GiveUp(first); // nothing more: it was given up already
        Assert.False(second.Answer.IsCompleted);
        Assert.True(buys.Take([Book], new BuyAnswer(BuyOutcome.Failed, StoreCode: 6)));
        Assert.Equal(6, (await first.Late).StoreCode);
        Assert.False(second.Answer.IsCompleted);
    }
}
