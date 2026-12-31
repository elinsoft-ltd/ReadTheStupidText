using System.Text.RegularExpressions;
using Sirous.Reading.Application.Usage;

namespace DinoReader.Core;

/// <summary>
/// The one label every request to our own server carries (Slice 786 part F): <c>platform/version/kind</c>, for example <c>android/1.4.2/release</c>.
/// The kind is <c>test</c> for every <see cref="UsageSkipReason"/> except <see cref="UsageSkipReason.None"/> (<see cref="UsageSkipReason.Unreadable"/> too), so
/// <c>UsageGate.Reason</c> stays the one rule for "not a real customer". Nothing about the person or the device is in it: no model, system version, id, language or country.
/// Pure and total: an odd platform or version gives a fixed word, never a throw.
/// </summary>
public static class ClientLabel
{
    /// <summary>The request header that carries the label.</summary>
    public const string HeaderName = "X-Dino-Client";

    /// <summary>The kind of a real customer's build.</summary>
    public const string ReleaseKind = "release";

    /// <summary>The kind of every build that is not a real customer's.</summary>
    public const string TestKind = "test";

    /// <summary>What stands for a platform or version that cannot be read or is not safe to send.</summary>
    public const string UnknownPart = "unknown";

    private const char Separator = '/';
    private const int MaxVersionLength = 32;

    private static readonly string[] Platforms = ["ios", "android", "windows"];

    private static readonly Regex VersionShape = new($@"^[0-9A-Za-z][0-9A-Za-z.+-]{{0,{MaxVersionLength - 1}}}\z", RegexOptions.CultureInvariant);

    /// <summary>The label for this build: <paramref name="platform"/> is "ios", "android" or "windows", <paramref name="version"/> the app's own version, <paramref name="reason"/> the usage gate's answer.</summary>
    public static string Build(string? platform, string? version, UsageSkipReason reason) =>
        string.Join(Separator, PlatformPart(platform), VersionPart(version), KindOf(reason));

    /// <summary><c>release</c> only when the build counts as a real customer's, else <c>test</c>.</summary>
    public static string KindOf(UsageSkipReason reason) => reason == UsageSkipReason.None ? ReleaseKind : TestKind;

    private static string PlatformPart(string? platform) =>
        Array.Find(Platforms, known => string.Equals(known, platform, StringComparison.Ordinal)) ?? UnknownPart;

    private static string VersionPart(string? version) =>
        version is not null && VersionShape.IsMatch(version) ? version : UnknownPart;
}
