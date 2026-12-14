using System.Text.Json;
using System.Text.Json.Serialization;

namespace DinoReader.Core;

/// <summary>
/// The number of the way this app reads a book (Slice 641): how a story is split into pieces, how a piece finds its sound clip and how the package and manifests are read.
/// Raise it with any such change (see <c>.claude/skills/reader-schema-bump/SKILL.md</c>; <c>check-reader-schema.mjs</c> fails a pull request that does not).
/// </summary>
public static class ReaderSchema
{
    public const int Version = 1;

    /// <summary>The field of a book or sound pack that says which reader it was built by. Written literally (the owner's name).</summary>
    public const string VersionField = "Schema-version";

    /// <summary>The field that lists the older readers that were proven to read it too.</summary>
    public const string CompatibilityField = "Compatibility-Schema-Versions";
}

/// <summary>What one language of a book or sound pack says about the readers it supports. A file with no such fields is <see cref="Original"/>: version 1, no older reader.</summary>
public sealed record BookSchema(
    [property: JsonPropertyName(ReaderSchema.VersionField)] int SchemaVersion,
    [property: JsonPropertyName(ReaderSchema.CompatibilityField)] IReadOnlyList<int> CompatibleVersions)
{
    private const int FirstVersion = 1;
    private const int MaxListed = 10;

    public static BookSchema Original { get; } = new(FirstVersion, []);

    /// <summary>By what the two lists say (a record would compare its list by reference).</summary>
    public bool Equals(BookSchema? other) =>
        other is not null && SchemaVersion == other.SchemaVersion && CompatibleVersions.SequenceEqual(other.CompatibleVersions);

    public override int GetHashCode() => HashCode.Combine(SchemaVersion, CompatibleVersions.Count);

    /// <summary>Whether this says what a file with no fields says.</summary>
    [JsonIgnore]
    public bool IsOriginal => SchemaVersion == FirstVersion && CompatibleVersions.Count == 0;

    /// <summary>Whether the reader numbered <paramref name="app"/> reads this: its own number, or one of the listed older ones.</summary>
    public bool Supports(int app = ReaderSchema.Version) => app == SchemaVersion || CompatibleVersions.Contains(app);

    /// <summary>The two fields of <paramref name="entry"/>; a missing or unreadable one counts as absent.</summary>
    public static BookSchema Read(JsonElement entry)
    {
        if (entry.ValueKind != JsonValueKind.Object)
        {
            return Original;
        }

        int version = entry.TryGetProperty(ReaderSchema.VersionField, out JsonElement found) && NumberOf(found) is { } number ? number : FirstVersion;
        IReadOnlyList<int> compatible = entry.TryGetProperty(ReaderSchema.CompatibilityField, out JsonElement list) && list.ValueKind == JsonValueKind.Array
            ? [.. list.EnumerateArray().Select(NumberOf).OfType<int>().Distinct().Take(MaxListed)]
            : [];
        return new BookSchema(version, compatible);
    }

    private static int? NumberOf(JsonElement value) =>
        value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int number) && number >= FirstVersion ? number : null;
}

/// <summary>Slice 641: whether a newer book may replace the copy on the phone, so its text and the sound the phone has never part (the Slice 313 rule).</summary>
public static class ReaderGate
{
    /// <summary>
    /// What blocks an update of <paramref name="item"/>: the listed fields of the first language the phone has a sound pack for that the reader <paramref name="app"/> does not support,
    /// or null when every one is supported (a book with no sound on the phone is never blocked).
    /// </summary>
    public static BookSchema? Blocking(StoreItem item, IEnumerable<string> soundLanguages, int app = ReaderSchema.Version) =>
        soundLanguages.Select(language => item.ListedAudioIn(language)?.Schema ?? BookSchema.Original).FirstOrDefault(schema => !schema.Supports(app));
}
