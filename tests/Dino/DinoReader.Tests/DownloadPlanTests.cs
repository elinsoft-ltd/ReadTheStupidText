using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 596 item 4: the order and the quality of the background downloads, the one judgement of the internet, and when the slow-internet pop-up shows.</summary>
public class DownloadPlanTests
{
    private const string A = "a";
    private const string B = "b";
    private const string C = "c";

    private static readonly string[] Languages = ["en", "fa", "de"];

    private static readonly DownloadConditions Phone = new(PictureDeviceClass.Phone, PictureNetwork.Unmetered, LinkSpeed.Unjudged, OnlyHigh: false);
    private static readonly DownloadConditions Tablet = Phone with { Device = PictureDeviceClass.Tablet };

    private static StoreItem Item(string id, bool quick = true, bool high = true) => new(id, id, "en", 1, 1, 5, 3, null, "https://x/" + id,
        Audio: new Dictionary<string, AudioPackInfo> { ["en"] = Pack(), ["fa"] = Pack() },
        HdDownloadUrl: high ? "https://x/hd/" + id : null, QuickDownloadUrl: quick ? "https://x/quick/" + id : null);

    private static AudioPackInfo Pack() => new(1, 10, "u") { Schema = new BookSchema(ReaderSchema.Version, []) }; // one this app reads

    private static string[] Order(DownloadConditions now, LinkSpeed speed, params StoreItem[] books) =>
        [.. DownloadPlan.Steps(books, "en", Languages, now, speed).Select(Short)];

    private static string Short(DownloadStep step) => step.Kind switch
    {
        DownloadStepKind.Sound => $"{step.BookId} sound {step.Language}",
        DownloadStepKind.BookAgain => $"{step.BookId} again {step.Size}",
        _ => $"{step.BookId} {step.Size}",
    };

    [Fact]
    public void Phone_normal() =>
        Assert.Equal(["a Standard", "b Standard", "c Standard", "a sound fa", "b sound fa", "c sound fa"], Order(Phone, LinkSpeed.Normal, Item(A), Item(B), Item(C)));

    [Fact]
    public void Phone_slow_gets_the_first_book_low_and_again_in_standard_at_the_end() =>
        Assert.Equal(["a Quick", "b Standard", "c Standard", "a sound fa", "b sound fa", "c sound fa", "a again Standard"], Order(Phone, LinkSpeed.Slow, Item(A), Item(B), Item(C)));

    [Theory]
    [InlineData(PictureDeviceClass.Tablet)]
    [InlineData(PictureDeviceClass.Desktop)]
    public void Tablet_or_PC_normal_gets_the_first_book_standard_and_the_others_high(PictureDeviceClass device) =>
        Assert.Equal(["a Standard", "b High", "c High", "a sound fa", "b sound fa", "c sound fa", "a again High"], Order(Phone with { Device = device }, LinkSpeed.Normal, Item(A), Item(B), Item(C)));

    [Theory]
    [InlineData(PictureDeviceClass.Tablet)]
    [InlineData(PictureDeviceClass.Desktop)]
    public void Tablet_or_PC_slow_gets_low_then_standard_and_every_book_high_later(PictureDeviceClass device) =>
        Assert.Equal(["a Quick", "b Standard", "a sound fa", "b sound fa", "a again Standard", "a again High", "b again High"], Order(Phone with { Device = device }, LinkSpeed.Slow, Item(A), Item(B)));

    [Fact]
    public void Only_high_quality_fetches_every_book_high_and_judges_nothing()
    {
        DownloadConditions onlyHigh = Tablet with { OnlyHigh = true };

        Assert.Equal(["a High", "b High", "a sound fa", "b sound fa"], Order(onlyHigh, LinkSpeed.Slow, Item(A), Item(B)));
        Assert.False(DownloadPlan.First(onlyHigh, Item(A)).Judge);
        Assert.Equal(PictureSize.Standard, DownloadPlan.First(onlyHigh, Item(A, high: false)).Size); // a book with no high-res package still comes
    }

    [Fact]
    public void A_tablet_on_mobile_data_follows_the_phone_plan_also_with_only_high()
    {
        DownloadConditions mobile = Tablet with { Network = PictureNetwork.Limited, OnlyHigh = true };

        Assert.Equal(["a Quick", "b Standard", "a sound fa", "b sound fa", "a again Standard"], Order(mobile, LinkSpeed.Slow, Item(A), Item(B)));
    }

    [Fact]
    public void A_book_with_no_low_package_is_judged_and_stays_standard()
    {
        FirstDownload first = DownloadPlan.First(Phone, Item(A, quick: false));

        Assert.Equal(new FirstDownload(PictureSize.Standard, Judge: true, MayGoQuick: false), first);
        Assert.Equal(["a Standard", "b Standard", "a sound fa", "b sound fa"], Order(Phone, LinkSpeed.Slow, Item(A, quick: false), Item(B)));
    }

    [Theory]
    [InlineData(LinkSpeed.Normal)]
    [InlineData(LinkSpeed.Slow)]
    public void Only_the_first_book_of_a_run_is_judged(LinkSpeed speed)
    {
        FirstDownload later = DownloadPlan.First(Phone with { Speed = speed }, Item(B));

        Assert.Equal(new FirstDownload(PictureSize.Standard, Judge: false, MayGoQuick: false), later);
    }

    [Fact]
    public void The_first_verdict_stays_for_the_whole_run()
    {
        LinkJudgement link = new();

        Assert.False(link.Judge(LinkSpeed.Unjudged)); // a failed first book judges nothing
        Assert.True(link.Judge(LinkSpeed.Slow));
        Assert.False(link.Judge(LinkSpeed.Normal));
        Assert.Equal(LinkSpeed.Slow, link.Speed);
    }

    [Fact]
    public void A_low_copy_goes_straight_to_high_with_only_high_quality()
    {
        Assert.Equal(PictureSize.Standard, DownloadPlan.Again(Tablet, BookVariant.Quick, Item(A)));
        Assert.Equal(PictureSize.High, DownloadPlan.Again(Tablet with { OnlyHigh = true }, BookVariant.Quick, Item(A)));
        Assert.Null(DownloadPlan.Again(Tablet, BookVariant.High, Item(A)));
        Assert.Null(DownloadPlan.Again(Phone, BookVariant.Standard, Item(A)));
    }

    [Fact]
    public void A_book_queues_its_package_and_only_the_sound_the_store_has()
    {
        Assert.Equal([new BackgroundJob(A, BackgroundJobKind.Package, null), new BackgroundJob(A, BackgroundJobKind.Pack, "fa")], DownloadPlan.JobsFor(Item(A), "en", ["en", "fa", "FA", "de"]));
    }

    [Theory]
    [InlineData(false, true, false, true, true, true)]
    [InlineData(true, true, false, true, true, false)] // once per install
    [InlineData(false, false, false, true, true, false)] // never judged slow on a tablet or PC
    [InlineData(false, true, true, true, true, false)] // the choice was made already
    [InlineData(false, true, false, false, true, false)] // the child's shelf, or another page or tab
    [InlineData(false, true, false, true, false, false)] // something lies over the shelf
    public void The_pop_up_shows_once_on_the_free_shelf_of_a_grown_up(bool shown, bool slow, bool onlyHigh, bool inFront, bool free, bool expected) =>
        Assert.Equal(expected, SlowInternetRule.ShouldShow(shown, slow, onlyHigh, inFront, free));
}
