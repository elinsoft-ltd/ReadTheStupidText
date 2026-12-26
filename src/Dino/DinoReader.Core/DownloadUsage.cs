namespace DinoReader.Core;

/// <summary>
/// Slice 596: the closed details of the four background-download counts (<c>shelf_arrived</c>, <c>download_plan</c>, <c>first_download</c>, <c>quality_upgrade</c>). All are about no book: no title, no id. The Worker keeps the same lists
/// (worker/events/lists.ts); <c>DownloadUsageTests</c> compares them. The quality words are <see cref="FirstBookSwitch.VariantName"/>.
/// </summary>
public static class DownloadUsage
{
    public const string ReadyNone = "none";
    public const string ReadySome = "some";
    public const string ReadyAll = "all";

    public const string DevicePhone = "phone";
    public const string DeviceTablet = "tablet"; // every tablet and a Windows PC: the devices with the tablet plan

    public const string PlanNormal = "normal";
    public const string PlanSlow = "slow";
    public const string PlanHighOnly = "high_only";

    public const string Done = "done";
    public const string Failed = "failed";
    public const string Retried = "retried"; // on the shelf after at least one failed try

    private const char Separator = ':';

    public static IReadOnlyList<string> Ready { get; } = [ReadyNone, ReadySome, ReadyAll];

    public static IReadOnlyList<string> Qualities { get; } = [.. new[] { BookVariant.Quick, BookVariant.Standard, BookVariant.High }.Select(FirstBookSwitch.VariantName)];

    public static IReadOnlyList<string> Devices { get; } = [DevicePhone, DeviceTablet];

    public static IReadOnlyList<string> Plans { get; } = [PlanNormal, PlanSlow, PlanHighOnly];

    public static IReadOnlyList<string> FirstResults { get; } = [Done, Failed, Retried];

    /// <summary>The better copies a book is fetched in again: from quick or standard, to standard or high.</summary>
    public static IReadOnlyList<string> UpgradeFrom { get; } = [.. new[] { BookVariant.Quick, BookVariant.Standard }.Select(FirstBookSwitch.VariantName)];

    public static IReadOnlyList<string> UpgradeTo { get; } = [.. new[] { BookVariant.Standard, BookVariant.High }.Select(FirstBookSwitch.VariantName)];

    public static IReadOnlyList<string> UpgradeResults { get; } = [Done, Failed];

    /// <summary>How many of the books added so far open when the count is taken (<see cref="ShelfArrivalTimer"/>), and the quality of the first of them; null with no book added (nothing is counted yet).</summary>
    public static string? ShelfArrived(int ready, int added, BookVariant first)
    {
        if (added <= 0)
        {
            return null;
        }

        string share = ready <= 0 ? ReadyNone : ready < added ? ReadySome : ReadyAll;
        return string.Concat(share, Separator, FirstBookSwitch.VariantName(first));
    }

    public static string Plan(PictureDeviceClass device, LinkSpeed speed, bool onlyHigh) =>
        string.Concat(device == PictureDeviceClass.Phone ? DevicePhone : DeviceTablet, Separator, onlyHigh ? PlanHighOnly : speed == LinkSpeed.Slow ? PlanSlow : PlanNormal);

    /// <summary>One try of a book's first download: failed, on the shelf at the first try, or on the shelf after earlier tries failed.</summary>
    public static string First(BookVariant quality, bool done, int earlierFailures) =>
        string.Concat(FirstBookSwitch.VariantName(quality), Separator, !done ? Failed : earlierFailures > 0 ? Retried : Done);

    public static string Upgrade(BookVariant from, BookVariant to, bool done) =>
        string.Concat(FirstBookSwitch.VariantName(from), Separator, FirstBookSwitch.VariantName(to), Separator, done ? Done : Failed);
}
