using System.Text.RegularExpressions;

namespace DinoReader.Tests;

/// <summary>Slice 704 part A: reads a source file of the repo and cuts one method out of it, for the tests that guard page wiring the test project does not build (MAUI and platform types).</summary>
internal static class SourceText
{
    /// <summary>The text of <paramref name="relativePath"/> (forward slashes, from the repo root).</summary>
    public static string Read(string relativePath) => File.ReadAllText(Path.Combine(RepoRoot(), relativePath.Replace('/', Path.DirectorySeparatorChar)));

    /// <summary>The files of <paramref name="relativeFolder"/> (forward slashes, from the repo root) that match <paramref name="pattern"/>, in no fixed order.</summary>
    public static string[] Files(string relativeFolder, string pattern) =>
        Directory.GetFiles(Path.Combine(RepoRoot(), relativeFolder.Replace('/', Path.DirectorySeparatorChar)), pattern);

    /// <summary>The text of the method named <paramref name="name"/>: from its signature to the matching closing brace. Empty when there is none, so a missing method fails a Contains.</summary>
    public static string BodyOf(string source, string name)
    {
        // a declaration: a return type (or `override`/`event`-less modifier word) before the name, so a call of the method earlier in the file is skipped
        Match start = Regex.Match(source, @"\b(?!return\b|new\b|await\b|else\b|case\b)[A-Za-z_][\w<>\[\]?,.]*[ \t]+" + Regex.Escape(name) + @"\s*[(<]");
        if (!start.Success)
        {
            return string.Empty;
        }

        int open = source.IndexOf('{', start.Index);
        if (open < 0)
        {
            return string.Empty;
        }

        int depth = 0;
        for (int i = open; i < source.Length; i++)
        {
            depth += source[i] == '{' ? 1 : source[i] == '}' ? -1 : 0;
            if (depth == 0)
            {
                return source[start.Index..(i + 1)];
            }
        }

        return string.Empty;
    }

    private static string RepoRoot()
    {
        string? dir = AppContext.BaseDirectory;
        while (dir is not null && !Directory.Exists(Path.Combine(dir, "src", "Dino", "DinoReader.App")))
        {
            dir = Path.GetDirectoryName(dir);
        }

        return dir ?? throw new DirectoryNotFoundException("Repo root not found.");
    }
}
