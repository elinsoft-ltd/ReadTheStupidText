namespace DinoReader.Tests;

// Slice 777 part A (review s777a #1): the plans' amounts must reach the snapshot's details, or the Dino Plus page's worked-out lines never show on Android.
public class PlusAndroidWiringTests
{
    [Fact]
    public void AndroidsPlanQuery_HandsItsNumbersToThePage()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ReadTheStupidText.slnx")))
        {
            dir = dir.Parent;
        }

        string source = File.ReadAllText(Path.Combine(dir!.FullName, "src", "Dino", "DinoReader.App", "Platforms", "Android", "Purchases", "AndroidPurchases.cs"));

        Assert.Contains("BillingClient.ProductType.Subs, bookDetails: planDetails)", source);
        Assert.Contains("details = new Dictionary<string, BookPrice>(details ?? new Dictionary<string, BookPrice>()).Concat(planDetails)", source);
        Assert.Contains("currency ??= ReadPlans(details, prices, bookDetails);", source);
    }
}
