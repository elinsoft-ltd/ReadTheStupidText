namespace DinoReader.BookBuilder;

/// <summary>
/// Slice 675 part D: the one sentence every "the files are not here" message gives. The book files come from the private content store
/// (<c>content.mjs pull</c>); a working copy of an old branch that still tracks <c>content/dino</c> is refused by <c>pull</c>, whose own message names <c>git lfs pull</c> for that case.
/// </summary>
internal static class ContentHints
{
    public const string PullCommand = "node tools/dino/content/content.mjs pull --dir content/dino";

    /// <summary>The command that fetches the files matching <paramref name="include"/> (a path such as <c>content/dino/&lt;book&gt;/audio/**</c>).</summary>
    public static string Pull(string include) => $"{PullCommand} --include \"{include}\"";

    /// <summary>The manifests of every book, the smallest fetch that lets the audio checks run.</summary>
    public static string PullManifests => Pull("content/dino/*/audio/*/manifest.json");
}
