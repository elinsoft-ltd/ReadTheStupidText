namespace DinoReader.Tests;

// Slice 777 part A (review s777a #1): the plans' amounts must reach the snapshot's details, or the Dino Plus page's worked-out lines never show on Android.
public class PlusAndroidWiringTests
{
    [Fact]
    public void AndroidsPlanQuery_HandsItsNumbersToThePage()
    {
        string source = AppSource("Platforms", "Android", "Purchases", "AndroidPurchases.cs");

        Assert.Contains("BillingClient.ProductType.Subs, bookDetails: planDetails)", source);
        Assert.Contains("details = new Dictionary<string, BookPrice>(details ?? new Dictionary<string, BookPrice>()).Concat(planDetails)", source);
        Assert.Contains("currency ??= ReadPlans(details, prices, bookDetails);", source);
    }

    // Phone run 2026-12-31: a cover that loads after the page is drawn must still reach an open Dino Plus page, or its tile stays grey.
    [Fact]
    public void ACoverThatLoadsLate_ReachesTheOpenPlusPage()
    {
        Assert.Matches(@"row\.Cover = ImageSource\.FromFile\(path\);[^\n]*\n\s*PlusCoverArrived\(\);", AppSource("StorePage.xaml.cs"));
        Assert.Matches(@"void PlusCoverArrived\(\)\s*\{\s*if \(_plusOpen\)\s*\{\s*FillPlusCovers\(\);", AppSource("Store", "StorePage.DinoPlus.cs"));
    }

    [Fact]
    public void TheCountAndThePercent_AreWrittenInThePagesDigits()
    {
        string source = AppSource("Store", "StorePage.DinoPlus.cs");

        Assert.Contains("AppResources.Format(AppResources.DinoPlus_Savings, PlusNumber(percent))", source);
        Assert.Contains("AppResources.Format(AppResources.DinoPlus_OneByOne, PlusNumber(count))", source);
    }

    private static string AppSource(params string[] path)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ReadTheStupidText.slnx")))
        {
            dir = dir.Parent;
        }

        return File.ReadAllText(Path.Combine([dir!.FullName, "src", "Dino", "DinoReader.App", .. path]));
    }
}
