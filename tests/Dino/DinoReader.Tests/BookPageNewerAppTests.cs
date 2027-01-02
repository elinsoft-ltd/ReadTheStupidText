using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 831 item 5: a book only a newer app reads offers no Dino Plus button, and keeps the newer-app flag (the link).
public class BookPageNewerAppTests
{
    private static BookPageInput Input(bool newer)
    {
        StoreItem item = new("b", "b", "en", 1, 1, 10, 5, null, "/dl", Sale: BookSale.Paid);
        StoreCardPlan card = BookAccess.Plan(true, item, false, new HashSet<string>(), new HashSet<string>(), "£0.99", StoreAnswer.Answered);
        return new BookPageInput(card, false, false, false, false, false, false, "£1.99", BookPagePrices.Loaded, NeedsNewerApp: newer);
    }

    [Fact]
    public void NewerAppBook_HidesDinoPlus_AndKeepsTheLink()
    {
        BookPagePlan plan = BookPagePlan.Choose(Input(true));
        Assert.False(plan.DinoPlusButton);
        Assert.True(plan.NeedsNewerApp);
    }

    [Fact]
    public void ReadableBook_StillOffersDinoPlus() => Assert.True(BookPagePlan.Choose(Input(false)).DinoPlusButton);
}
