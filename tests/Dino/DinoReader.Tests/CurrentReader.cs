using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 695: what a fixture pack built for this app's own reader says, so a ReaderSchema bump does not turn every
// listed pack into one the app refuses. A fixture that tests an old or newer reader says so itself.
internal static class CurrentReader
{
    public static BookSchema Schema { get; } = new(ReaderSchema.Version, []);

    /// <summary>The two reader fields of a pack in listing JSON, to follow another field.</summary>
    public static string Fields { get; } = $",\"{ReaderSchema.VersionField}\":{ReaderSchema.Version},\"{ReaderSchema.CompatibilityField}\":[]";

    public static AudioPackInfo Pack(int version, long? bytes, string url) => new(version, bytes, url) { Schema = Schema };
}
