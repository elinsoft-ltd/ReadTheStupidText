using System.Text.Json;

namespace DinoReader.Core;

/// <summary>
/// Slice 641: the readers a staged book update's sound packs were listed with, kept in a file next to the package, so the gate runs again when the package is applied.
/// The app may have been updated, or a sound pack downloaded, since it was staged. No file (a package staged by an older app) reads like a listing with no fields.
/// </summary>
public static class StagedReaders
{
    private const string Suffix = ".readers";

    /// <summary>Writes the listed fields of every language's pack next to <paramref name="packagePath"/>.</summary>
    public static void Write(string packagePath, IReadOnlyDictionary<string, AudioPackInfo>? audio) =>
        File.WriteAllText(packagePath + Suffix, JsonSerializer.Serialize(audio?.ToDictionary(pack => pack.Key, pack => pack.Value.Schema) ?? []));

    /// <summary>Removes the file of a package that is gone.</summary>
    public static void Delete(string packagePath) => File.Delete(packagePath + Suffix);

    /// <summary>Like <see cref="ReaderGate.Blocking"/>, by what was written when the package was staged: null when the reader <paramref name="app"/> supports every installed sound language.</summary>
    public static BookSchema? Blocking(string packagePath, IEnumerable<string> soundLanguages, int app = ReaderSchema.Version)
    {
        IReadOnlyDictionary<string, BookSchema> listed = Read(packagePath + Suffix);
        return soundLanguages.Select(language => listed.GetValueOrDefault(BundledTranslations.Key(language)) ?? BookSchema.Original).FirstOrDefault(schema => !schema.Supports(app));
    }

    private static Dictionary<string, BookSchema> Read(string path)
    {
        if (!File.Exists(path))
        {
            return [];
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
            return document.RootElement.ValueKind == JsonValueKind.Object
                ? document.RootElement.EnumerateObject().ToDictionary(entry => entry.Name, entry => BookSchema.Read(entry.Value))
                : [];
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            // no-fallback: an unreadable file counts as no fields, the same as a listing without them
            return [];
        }
    }
}
