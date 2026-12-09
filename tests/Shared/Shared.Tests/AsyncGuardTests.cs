using System.Text;

namespace ReadTheStupidText.Tests;

/// <summary>
/// Slice 554: a ratchet over the background work started by hand in src/Dino and src/Shared (<c>async void</c>, discarded tasks). New background work goes through
/// <c>BackgroundWork.Run</c>. Files that still hold the old kind are listed in AsyncGuardBaseline.txt with their count; a count may only go down.
/// Regenerate the baseline with ASYNC_GUARD_WRITE_BASELINE=1 (only after lowering counts, never to hide new work).
/// </summary>
public class AsyncGuardTests
{
    private const string BaselineRelativePath = "tests/Shared/Shared.Tests/AsyncGuardBaseline.txt";
    private const string WriteBaselineVariable = "ASYNC_GUARD_WRITE_BASELINE";
    private static readonly string[] ScannedFolders = ["src/Dino/", "src/Shared/"];
    private static readonly string[] SkippedDirectories = ["obj", "bin", "node_modules"];
    private static readonly string[] GeneratedSuffixes = [".g.cs", ".g.i.cs", ".designer.cs", ".generated.cs"];

    [Fact]
    public void BackgroundWorkInSrc_GoesThroughBackgroundWorkOrIsWithinItsBaseline()
    {
        var root = RepoRoot();
        var current = CountsByFile(root);
        if (Environment.GetEnvironmentVariable(WriteBaselineVariable) == "1")
        {
            WriteBaseline(root, current);
        }

        var problems = Compare(current, ReadBaseline(root));

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void AsyncVoid_IsCounted()
    {
        Assert.Equal(1, Count("class C { async void OnTapped() { await X(); } }"));
    }

    [Fact]
    public void AsyncVoid_WithEventHandlerMarker_IsNotCounted()
    {
        Assert.Equal(0, Count("class C {\n // event-handler: a button click\n async void OnTapped() { await X(); } }"));
        Assert.Equal(0, Count("class C { async void OnTapped() { await X(); } // event-handler: a button click\n}"));
        Assert.Equal(1, Count("class C {\n // event-handler:   \n async void OnTapped() { await X(); } }"));
    }

    [Fact]
    public void AsyncVoid_ThatOnlyAwaitsRun_IsNotCounted()
    {
        Assert.Equal(0, Count("class C { async void OnTapped() { await BackgroundWork.Run(FallbackArea.Ui, () => X(), FallbackReason.TapFailed); } }"));
        Assert.Equal(0, Count("class C { async void M() {\n await BackgroundWork.Run(a, () => { Y(); return Z(); }, r);\n await BackgroundWork.Run(b, () => X(), r);\n} }"));
        Assert.Equal(1, Count("class C { async void M() { await BackgroundWork.Run(a, () => X(), r); Other(); } }"));
        Assert.Equal(1, Count("class C { async void M() { Other(); await BackgroundWork.Run(a, () => X(), r); } }"));
        Assert.Equal(1, Count("class C { async void M() { } }"));
    }

    [Theory]
    [InlineData("_ = Task.Run(() => X());")]
    [InlineData("_ = FlushAsync();")]
    [InlineData("_ = _services.GetRequiredService<Usage>().FlushAsync();")]
    [InlineData("window.Resumed += (_, _) => _ = _config.RefreshAsync();")]
    [InlineData("_ = Task.Delay(10);")]
    public void DiscardedTask_IsCounted(string statement)
    {
        Assert.Equal(1, Count("class C { void M() { " + statement + " } }"));
    }

    [Theory]
    [InlineData("_ = services.GetRequiredService<ShelfAudioPacks>();")]
    [InlineData("_ = allowed;")]
    [InlineData("var ok = x_ == 1; var t = Task.Run(() => X());")]
    [InlineData("recorded = Task.Run(() => X());")]
    [InlineData("window.Resumed += (_, _) => Go();")]
    [InlineData("await BackgroundWork.Run(a, () => Task.Run(() => X()), r);")]
    [InlineData("_ = BackgroundWork.Run(a, () => X.FlushAsync(), r);")]
    [InlineData("var t = await Foo(_ => _client.BuyAsync(plan));")]
    [InlineData("Foo(_ => PrepareAsync());")]
    public void NotATaskDiscard_IsNotCounted(string statement)
    {
        Assert.Equal(0, Count("class C { void M() { " + statement + " } }"));
    }

    [Fact]
    public void WordsInCommentsAndStrings_AreIgnored()
    {
        Assert.Equal(0, Count("class C { string s = \"async void _ = Task.Run(x)\"; // async void\n /* _ = Task.Run(x); */ }"));
    }

    [Fact]
    public void ReportedLine_IsTheLineOfTheWork()
    {
        var findings = AsyncGuardScanner.Scan("class C {\nvoid M() {\n_ = Task.Run(() => X());\n}\nasync void N() { await Y(); }\n}");

        Assert.Equal([3, 5], findings.Select(f => f.Line).ToArray());
    }

    private static int Count(string source) => AsyncGuardScanner.Count(source);

    private static List<string> Compare(Dictionary<string, List<AsyncFinding>> current, Dictionary<string, int> baseline)
    {
        var problems = new List<string>();
        foreach (var (file, findings) in current)
        {
            var allowed = baseline.GetValueOrDefault(file);
            if (findings.Count > allowed)
            {
                problems.Add($"{file}: {findings.Count} hand-started background task(s) (async void or discarded task), baseline is {allowed}. "
                    + $"Lines {string.Join(", ", findings.Select(f => f.Line))}. Start it with BackgroundWork.Run (Slice 554), or mark an event handler '// event-handler: <reason>'.");
            }
        }

        foreach (var (file, allowed) in baseline)
        {
            var count = current.TryGetValue(file, out var findings) ? findings.Count : 0;
            if (count < allowed)
            {
                problems.Add($"{file}: {count} hand-started background task(s), baseline says {allowed}. Lower only this file's number in {BaselineRelativePath} "
                    + $"to '{file} {count}' (remove the line when it is 0). Never regenerate the whole file: that would hide new work elsewhere.");
            }
        }

        return problems;
    }

    private static Dictionary<string, List<AsyncFinding>> CountsByFile(string root)
    {
        var result = new Dictionary<string, List<AsyncFinding>>(StringComparer.Ordinal);
        var srcRoot = Path.Combine(root, "src");
        var files = FallbackGuardTests.TrackedSourceFiles(srcRoot) ?? Directory.EnumerateFiles(srcRoot, "*.cs", new EnumerationOptions { RecurseSubdirectories = true }).ToList();
        foreach (var path in files.OrderBy(p => p, StringComparer.Ordinal))
        {
            var relative = Path.GetRelativePath(root, path).Replace('\\', '/');
            if (!ScannedFolders.Any(f => relative.StartsWith(f, StringComparison.Ordinal)) || IsSkipped(srcRoot, path))
            {
                continue;
            }

            var findings = AsyncGuardScanner.Scan(File.ReadAllText(path));
            if (findings.Count > 0)
            {
                result[relative] = findings.ToList();
            }
        }

        return result;
    }

    private static bool IsSkipped(string srcRoot, string path)
    {
        var parts = Path.GetRelativePath(srcRoot, path).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return parts.Take(parts.Length - 1).Any(p => SkippedDirectories.Contains(p, StringComparer.OrdinalIgnoreCase))
            || GeneratedSuffixes.Any(s => path.EndsWith(s, StringComparison.OrdinalIgnoreCase));
    }

    private static Dictionary<string, int> ReadBaseline(string root)
    {
        var result = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var line in File.ReadAllLines(Path.Combine(root, BaselineRelativePath)))
        {
            var text = line.Trim();
            if (text.Length == 0 || text.StartsWith('#'))
            {
                continue;
            }

            var space = text.LastIndexOf(' ');
            result[text[..space]] = int.Parse(text[(space + 1)..]);
        }

        return result;
    }

    private static void WriteBaseline(string root, Dictionary<string, List<AsyncFinding>> current)
    {
        var sb = new StringBuilder();
        sb.Append("# Slice 554: hand-started background work (async void, discarded tasks) per file in src/Dino and src/Shared. The count may only go down.\n");
        sb.Append("# Format: <repo-relative path> <count>. Regenerate with ASYNC_GUARD_WRITE_BASELINE=1.\n");
        foreach (var (file, findings) in current.OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            sb.Append(file).Append(' ').Append(findings.Count).Append('\n');
        }

        File.WriteAllText(Path.Combine(root, BaselineRelativePath), sb.ToString());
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
