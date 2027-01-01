using DinoReader.Core;
using DinoReader.Testing;

namespace DinoReader.Tests;

/// <summary>Slice 648 F1 (W12): the text of the Windows store-fake request file (paid books, member state, price) reads as the desktop check writes it.</summary>
public sealed class StoreFakeRequestPlanTests
{
    [Fact]
    public void An_empty_request_sells_nothing_and_has_no_member()
    {
        var plan = StoreFakeRequestPlan.Parse(string.Empty);

        Assert.False(plan.PaidAll);
        Assert.Empty(plan.Paid);
        Assert.Equal("none", plan.State);
        Assert.Equal("$0.99", plan.Price);
        Assert.Null(plan.Status(DateTimeOffset.UnixEpoch));
    }

    [Fact]
    public void Paid_all_with_an_active_member_and_a_price()
    {
        var plan = StoreFakeRequestPlan.Parse("paid=all state=ACTIVE price=£2.99\r\n");

        Assert.True(plan.PaidAll);
        Assert.Equal("£2.99", plan.Price);
        SubscriptionStatus status = plan.Status(DateTimeOffset.UnixEpoch)!;
        Assert.Equal(SubscriptionState.Active, status.State);
        Assert.Equal(SubscriptionProducts.Monthly, status.ProductId);
        Assert.Equal(DateTimeOffset.UnixEpoch.AddDays(30), status.EndsAt);
    }

    [Fact]
    public void Named_books_are_listed_and_a_trial_is_a_trial()
    {
        var plan = StoreFakeRequestPlan.Parse("paid=good-enough,gingerbread-man state=trial");

        Assert.False(plan.PaidAll);
        Assert.Equal(["good-enough", "gingerbread-man"], plan.Paid);
        Assert.Equal(SubscriptionState.Trial, plan.Status(DateTimeOffset.UnixEpoch)!.State);
    }

    [Theory]
    [InlineData("paid=all state=none", "ok")]
    [InlineData("paid=all downloads=STALL", "stall")]
    [InlineData("downloads=retrywait paid=all", "retrywait")]
    public void Downloads_names_how_a_book_download_answers_and_is_ok_when_left_out(string text, string downloads)
    {
        Assert.Equal(downloads, StoreFakeRequestPlan.Parse(text).Downloads);
    }

    [Theory]
    [InlineData("paid=all state=none", "plain")]
    [InlineData("paid=all state=none price=$2.99 books=RICH", "rich")]
    public void Books_names_how_much_the_list_says_about_a_book_and_is_plain_when_left_out(string text, string books)
    {
        Assert.Equal(books, StoreFakeRequestPlan.Parse(text).Books);
    }

    [Fact]
    public void Offer_puts_named_books_on_offer_and_a_word_it_cannot_read_is_not_no_offer()
    {
        Assert.Empty(StoreFakeRequestPlan.Parse("paid=all").Offers()!);
        Assert.Equal([("three-little-pigs", 1m)], StoreFakeRequestPlan.Parse("paid=all offer=three-little-pigs:1").Offers()!);
        Assert.Null(StoreFakeRequestPlan.Parse("paid=all offer=three-little-pigs").Offers());
    }
}
