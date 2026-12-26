namespace DinoReader.Core;

/// <summary>Slice 596: what is known about the internet in this run of the app: nothing yet, fast enough, or too slow (<see cref="FirstBookSwitch.Decide"/> on the first book).</summary>
public enum LinkSpeed
{
    Unjudged,
    Normal,
    Slow,
}

/// <summary>Slice 596: what the plan decides from: the device, the connection now, the one judgement of this run and the grown-up's "Only download high quality".</summary>
public readonly record struct DownloadConditions(PictureDeviceClass Device, PictureNetwork Network, LinkSpeed Speed, bool OnlyHigh)
{
    /// <summary>The tablet plan: a tablet or a Windows PC on an unmetered link. On mobile data a tablet behaves like a phone (owner decision 12).</summary>
    public bool BigScreenOnWifi => Device != PictureDeviceClass.Phone && Network == PictureNetwork.Unmetered;

    /// <summary>"Only download high quality" counts where the tablet plan does.</summary>
    public bool HighOnlyNow => OnlyHigh && BigScreenOnWifi;
}

/// <summary>Slice 596: how one first download is fetched: the size asked for, whether its speed is judged, and whether a slow judgement drops it for the low-quality package.</summary>
public readonly record struct FirstDownload(PictureSize Size, bool Judge, bool MayGoQuick);

/// <summary>What one step of the whole order fetches (<see cref="DownloadPlan.Steps"/>).</summary>
public enum DownloadStepKind
{
    Book,
    Sound,
    BookAgain,
}

/// <summary>One step of the whole order: a book's package with its main-language sound, one other language's sound, or a book that works fetched again in a better quality.</summary>
public sealed record DownloadStep(DownloadStepKind Kind, string BookId, PictureSize Size = PictureSize.Standard, string? Language = null);

/// <summary>
/// Slice 596: the one pure plan of the background downloads, next to <see cref="FirstBookSwitch"/> (how slow is slow) and <see cref="PictureSizeChoice"/> (which device takes which size). It owns the order (books, then the other
/// languages' sound, then better copies of books that already work) and the quality of every first download; the queue (<see cref="BackgroundQueueModel.TakeNext"/>), the store client and the upgrade runner ask it.
/// "Book 1" is the first book fetched in a run of the app: the one whose speed is judged, once.
/// </summary>
public static class DownloadPlan
{
    /// <summary>How the next first download is fetched. The first one of a run is judged; every later one follows that judgement. "Only high quality" asks for the high-res package and judges nothing.</summary>
    public static FirstDownload First(DownloadConditions now, StoreItem item)
    {
        if (now.HighOnlyNow)
        {
            return new FirstDownload(item.HasHighRes ? PictureSize.High : PictureSize.Standard, Judge: false, MayGoQuick: false);
        }

        return now.Speed switch
        {
            LinkSpeed.Unjudged => new FirstDownload(PictureSize.Standard, Judge: true, MayGoQuick: item.HasQuick),
            LinkSpeed.Normal when now.BigScreenOnWifi && item.HasHighRes => new FirstDownload(PictureSize.High, Judge: false, MayGoQuick: false),
            _ => new FirstDownload(PictureSize.Standard, Judge: false, MayGoQuick: false),
        };
    }

    /// <summary>The better copy a book that works is fetched again in, or null when it has the best one for this device and link. With "only high quality" a low copy goes straight to high.</summary>
    public static PictureSize? Again(DownloadConditions now, BookVariant installed, StoreItem item)
    {
        bool high = now.BigScreenOnWifi && item.HasHighRes;
        return installed switch
        {
            BookVariant.Quick => high && now.OnlyHigh ? PictureSize.High : PictureSize.Standard,
            BookVariant.Standard when high => PictureSize.High,
            _ => null,
        };
    }

    /// <summary>Which waiting job runs next: the first book, and only with no book waiting the first sound. -1 when none waits.</summary>
    public static int NextIndex(IReadOnlyList<BackgroundJob> waiting)
    {
        for (int i = 0; i < waiting.Count; i++)
        {
            if (waiting[i].Kind == BackgroundJobKind.Package)
            {
                return i;
            }
        }

        return waiting.Count > 0 ? 0 : -1;
    }

    /// <summary>The jobs one book added from the store puts in the queue: its package (which brings its main-language sound) and the sound of every other story language the store has for it.</summary>
    public static IReadOnlyList<BackgroundJob> JobsFor(StoreItem item, string mainLanguage, IEnumerable<string> storyLanguages) =>
    [
        new BackgroundJob(item.Id, BackgroundJobKind.Package, null),
        .. storyLanguages
            .Where(language => !string.Equals(language, mainLanguage, StringComparison.OrdinalIgnoreCase) && item.AudioIn(language) is not null)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(language => new BackgroundJob(item.Id, BackgroundJobKind.Pack, language)),
    ];

    /// <summary>
    /// The whole order for <paramref name="books"/> when the first one turns out to be <paramref name="speed"/>, built from the same rules the queue, the client and the upgrade runner ask one step at a time:
    /// every book, every other language's sound, then the low copies again in standard, then every copy that a tablet on Wi-Fi takes in high.
    /// </summary>
    public static IReadOnlyList<DownloadStep> Steps(IReadOnlyList<StoreItem> books, string mainLanguage, IReadOnlyList<string> storyLanguages, DownloadConditions atStart, LinkSpeed speed)
    {
        var steps = new List<DownloadStep>();
        var installed = new List<BookVariant>();
        DownloadConditions now = atStart;
        foreach (StoreItem book in books)
        {
            FirstDownload first = First(now, book);
            now = first.Judge ? now with { Speed = speed } : now;
            PictureSize size = first.MayGoQuick && speed == LinkSpeed.Slow ? PictureSize.Quick : first.Size;
            steps.Add(new DownloadStep(DownloadStepKind.Book, book.Id, size));
            installed.Add(VariantOf(size));
        }

        steps.AddRange(books.SelectMany(book => JobsFor(book, mainLanguage, storyLanguages)).Where(job => job.Kind == BackgroundJobKind.Pack)
            .Select(job => new DownloadStep(DownloadStepKind.Sound, job.BookId, Language: job.Language)));
        AddAgain(steps, books, installed, now, BookVariant.Quick);
        AddAgain(steps, books, installed, now, BookVariant.Standard);
        return steps;
    }

    // One round of better copies: every book whose copy is `from` and that has a better one on this device and link.
    private static void AddAgain(List<DownloadStep> steps, IReadOnlyList<StoreItem> books, List<BookVariant> installed, DownloadConditions now, BookVariant from)
    {
        for (int i = 0; i < books.Count; i++)
        {
            if (installed[i] == from && Again(now, from, books[i]) is { } better)
            {
                steps.Add(new DownloadStep(DownloadStepKind.BookAgain, books[i].Id, better));
                installed[i] = VariantOf(better);
            }
        }
    }

    /// <summary>The copy a fetched size leaves on the shelf.</summary>
    public static BookVariant VariantOf(PictureSize size) => size switch
    {
        PictureSize.Quick => BookVariant.Quick,
        PictureSize.High => BookVariant.High,
        _ => BookVariant.Standard,
    };
}

/// <summary>
/// Slice 596: the one judgement of a run, thread-safe: the first verdict stays for the whole run, so a later book never overturns it. A first book that failed before it was judged leaves the run unjudged, and the next book is judged instead.
/// </summary>
public sealed class LinkJudgement
{
    private int _speed;

    public LinkSpeed Speed => (LinkSpeed)Volatile.Read(ref _speed);

    /// <summary>Stores the verdict; true only for the call that made it.</summary>
    public bool Judge(LinkSpeed speed) =>
        speed != LinkSpeed.Unjudged && Interlocked.CompareExchange(ref _speed, (int)speed, (int)LinkSpeed.Unjudged) == (int)LinkSpeed.Unjudged;
}

/// <summary>Slice 596: when the slow-internet pop-up is due: once per install, on a tablet or a PC, after a run was judged slow on Wi-Fi, the first time a grown-up has the shelf in front with nothing over it.</summary>
public static class SlowInternetRule
{
    public static bool ShouldShow(bool shownBefore, bool slowOnBigScreen, bool onlyHigh, bool grownUpShelfInFront, bool freeOfLayers) =>
        !shownBefore && slowOnBigScreen && !onlyHigh && grownUpShelfInFront && freeOfLayers;
}
