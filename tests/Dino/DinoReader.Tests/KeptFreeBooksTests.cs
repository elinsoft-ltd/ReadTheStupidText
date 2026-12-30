using System.Text.RegularExpressions;
using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 773 part A (Decision 181): the 4 books that were free stay open to the phones that hold them once they are paid.
public class KeptFreeBooksTests
{
    private static readonly string Kept = KeptFreeBooks.Ids[0];
    private const string Other = "0123456789abcdef0123456789abcdef";
    private static readonly HashSet<string> None = [];

    private static StoreItem Paid(string id) =>
        new(id, "Book", "en", 1, 1, 5, 3, null, "/d", Sale: BookSale.Paid, ProductId: "uk.sirous.dinoreader.book.x", UnlockedBy: ["uk.sirous.dinoreader.book.x"]);

    [Theory]
    [InlineData(BookUnlock.Free, false, true)]
    [InlineData(null, true, true)]
    [InlineData(null, false, false)]
    [InlineData(BookUnlock.Subscription, true, false)]
    [InlineData(BookUnlock.FromBefore, true, false)]
    public void TheRule_IsAFreeRecord_OrAShelfCopyWithNone(BookUnlock? record, bool onShelf, bool kept) =>
        Assert.Equal(kept, KeptFreeBooks.IsKept(Kept, record, onShelf));

    [Fact]
    public void NoOtherBook_IsEverKept()
    {
        Assert.False(KeptFreeBooks.IsKept(Other, BookUnlock.Free, true)); // Decision 177: any other book with a Free record stays locked
        Assert.Equal(ShelfAccess.LockedUnbought, BookAccess.ShelfAccessOf(true, true, BookUnlock.Free, false, false, true, kept: KeptFreeBooks.IsKept(Other, BookUnlock.Free, true)));
    }

    [Theory]
    [InlineData(BookUnlock.Free)]
    [InlineData(null)]
    public void AKeptBook_OpensWhileSold_ForARecordedOrUnrecordedCopy(BookUnlock? record) =>
        Assert.Equal(ShelfAccess.Readable, BookAccess.ShelfAccessOf(true, true, record, false, false, true, kept: KeptFreeBooks.IsKept(Kept, record, true)));

    [Fact]
    public void ACopyOfAKeptBookWithAFromBeforeRecord_StillLocks() =>
        Assert.Equal(ShelfAccess.LockedUnbought, BookAccess.ShelfAccessOf(true, true, BookUnlock.FromBefore, false, false, true, kept: KeptFreeBooks.IsKept(Kept, BookUnlock.FromBefore, true)));

    [Fact]
    public void BeforeTheFirstCompletedRead_NothingLocks() =>
        Assert.Equal(ShelfAccess.Readable, BookAccess.ShelfAccessOf(true, true, null, false, false, readCompleted: false));

    [Fact]
    public void AKeptBook_IsNotOfferedForSale_AndGetsUpdates()
    {
        StoreItem item = Paid(Kept);
        Assert.Equal(StoreAction.OnShelf, BookAccess.Plan(true && !KeptFreeBooks.IsKept(Kept, BookUnlock.Free, true), item, true, None, None, "$1").Action);
        Assert.Equal(StoreAction.Get, BookAccess.Plan(true && !KeptFreeBooks.IsKept(Kept, BookUnlock.Free, false), item, false, None, None, "$1").Action); // removed: Get again
        Assert.Equal(StoreAction.Buy, BookAccess.Plan(true && !KeptFreeBooks.IsKept(Kept, null, false), item, false, None, None, "$1").Action); // a phone with neither sees a book to buy
        Assert.True(BookAccess.MayUpdate(true, item, None, kept: true));
        Assert.False(BookAccess.MayUpdate(true, Paid(Other), None, kept: KeptFreeBooks.IsKept(Other, BookUnlock.Free, true)));
    }

    [Fact]
    public void TheFirstReadAfterTheSale_StampsAKeptCopyWithNoRecordFree_NeverFromBefore()
    {
        var held = new Dictionary<string, BookUnlock>();
        Dictionary<string, BookUnlock> changes = BookUnlockRecords.Stamp(held, [Kept, Other], None, readCompleted: true);
        Assert.Equal(BookUnlock.Free, changes[Kept]);
        Assert.Equal(BookUnlock.FromBefore, changes[Other]); // every other book is stamped as before
        Assert.Equal(BookUnlock.Bought, BookUnlockRecords.Stamp(held, [Kept], new HashSet<string> { Kept }, true)[Kept]); // its own product still makes it Bought
    }

    [Fact]
    public void RemovingAKeptBook_KeepsItsRecord_AndAnyOtherBookLosesIt()
    {
        Assert.Equal(BookUnlock.Free, KeptFreeBooks.RecordAfterRemoval(Kept, BookUnlock.Free));
        Assert.Equal(BookUnlock.Free, KeptFreeBooks.RecordAfterRemoval(Kept, null)); // removed before any stamp
        Assert.Null(KeptFreeBooks.RecordAfterRemoval(Kept, BookUnlock.Subscription));
        Assert.Null(KeptFreeBooks.RecordAfterRemoval(Other, BookUnlock.Free));
    }

    [Fact]
    public void ADownloadAgain_KeepsFree_EvenWithASubscription() =>
        Assert.Equal(BookUnlock.Free, BookUnlockRecords.Merge(BookUnlock.Free, BookAccess.UnlockAtDownload(true, Paid(Kept), new HashSet<string> { SubscriptionProducts.Subscription, "uk.sirous.dinoreader.book.x" }.Where(p => SubscriptionProducts.Is(p)).ToHashSet())));

    [Fact]
    public void ARequestForAKeptBooksFiles_CarriesTheHeader_ButNeverAPrintFile()
    {
        var host = $"https://dinoreader.sirous.uk/api/stories/{Kept}";
        Assert.True(StoreFileProof.IsKeptRequest(new Uri(host + "/download"), _ => true));
        Assert.True(StoreFileProof.IsKeptRequest(new Uri(host + "/audio"), _ => true));
        Assert.True(StoreFileProof.IsKeptRequest(new Uri(host + "/listen"), _ => true));
        Assert.False(StoreFileProof.IsKeptRequest(new Uri(host + "/print-access"), _ => true));
        Assert.False(StoreFileProof.IsKeptRequest(new Uri(host + "/download"), _ => false));
        Assert.False(StoreFileProof.IsKeptRequest(new Uri($"https://dinoreader.sirous.uk/api/stories/{Other}/download"), _ => true));
    }

    [Fact]
    public async Task ABackup_CarriesTheKeptIds_AndDropsAnythingOffTheList()
    {
        var records = new Dictionary<string, BookUnlock> { [Kept] = BookUnlock.Free, [KeptFreeBooks.Ids[1]] = BookUnlock.FromBefore, [Other] = BookUnlock.Free };
        string value = KeptFreeBooks.BackupValue(records);
        Assert.Equal(Kept, value);

        var settings = new Dictionary<string, string> { [BackupSettings.KeptFreeKey] = $"{value},{Other},junk" };
        using var stream = new MemoryStream();
        await StoryBackupWriter.WriteAsync([], new FileStoryLibrary(Path.Combine(Path.GetTempPath(), "kept-free-" + Guid.NewGuid().ToString("N"))), stream, BackupFormat.StateOnly, settings);
        IReadOnlyDictionary<string, string> back = await StoryBackupReader.ReadSettingsAsync(new MemoryStream(stream.ToArray()));

        Assert.Equal([Kept], KeptFreeBooks.FromBackupValue(back[BackupSettings.KeptFreeKey]));
        Assert.Empty(BackupSettings.Sanitize(new Dictionary<string, string> { [BackupSettings.KeptFreeKey] = Other })); // only off-list ids: no key
        Assert.Empty(BackupSettings.Sanitize(new Dictionary<string, string>())); // an older backup restores as today
    }

    [Fact]
    public void ARestoredKeptBook_CountsAsOwned_SoARestoreFetchesItFromTheStore()
    {
        bool owned = KeptFreeBooks.IsKept(Kept, BookUnlock.Free, onShelf: false); // the record the restore wrote, the book not on the shelf yet
        Assert.Equal(LegacyBookSource.Store, BookAccess.LegacyBookChoice(BookSale.Paid, owned, storeCanSupply: true));
        Assert.Equal(LegacyBookSource.ListOnly, BookAccess.LegacyBookChoice(BookSale.Paid, KeptFreeBooks.IsKept(Other, BookUnlock.Free, false), storeCanSupply: true));
    }

    [Fact]
    public void TheAppsFourIds_AreTheWorkers()
    {
        string source = File.ReadAllText(Path.Combine(RepoRoot(), "worker", "kept-free.ts"));
        Match list = Regex.Match(source, @"KEPT_FREE_BOOK_IDS: readonly string\[\] = \[(?<ids>[^\]]*)\]");
        Assert.True(list.Success);
        string[] worker = [.. Regex.Matches(list.Groups["ids"].Value, "\"([0-9a-f]{32})\"").Select(m => m.Groups[1].Value)];
        Assert.Equal(KeptFreeBooks.Ids.Order(), worker.Order());
    }

    [Fact]
    public void TheDetails_AreExactlyTheWorkers()
    {
        string source = WorkerEventsSource.Read(RepoRoot());
        Match list = Regex.Match(source, @"export const KEPT_FREE_DETAILS = \[(?<names>[^\]]*)\]");
        Assert.True(list.Success);
        string[] worker = [.. Regex.Matches(list.Groups["names"].Value, "\"([a-z]+)\"").Select(m => m.Groups[1].Value)];
        Assert.Equal(Enum.GetValues<KeptFreeDetail>().Select(KeptFreeBooks.Wire).Order(), worker.Order());
        Assert.Equal("kept_free", UsageEventName.KeptFree);
        Assert.Contains("`kept_free`", File.ReadAllText(Path.Combine(RepoRoot(), "PRIVACY.md")));
    }

    [Fact]
    public void EachDetail_MakesAShelfBookCount()
    {
        foreach (KeptFreeDetail detail in Enum.GetValues<KeptFreeDetail>())
        {
            UsageEvent? counted = UsageEvent.ForShelfBook(UsageEventName.KeptFree, Kept, "en", KeptFreeBooks.Wire(detail), 1.0, "1.0.0", AppPlatform.Android, DateTimeOffset.UtcNow);
            Assert.NotNull(counted);
            Assert.Equal(KeptFreeBooks.Wire(detail), counted!.Detail);
        }
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ReadTheStupidText.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new DirectoryNotFoundException("Repo root (ReadTheStupidText.slnx) not found.");
    }
}
