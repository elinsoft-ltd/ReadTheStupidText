using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace DinoReader.BookBuilder;

/// <summary>
/// Slice 641: the reader as it was at a commit. Its sources come out of git into <c>artifacts/reader-schema/&lt;commit&gt;/</c> (no reader source is copied into the repo) and are built there once;
/// today's book is then split by that build's own <c>dump-sentences</c> in its own process, and each piece is looked up with that build's <c>PremadeAudio.ClipAt</c>, the call the app makes.
/// </summary>
internal static class FrozenReader
{
    private const string SourceFolder = "source";
    private const string BinFolder = ".reader-bin"; // inside the sources, so the old builder's repository search stops at the frozen tree, not at today's
    private const string BuilderProject = "tools/dino/DinoReader.BookBuilder";
    private const string BuilderAssembly = "DinoReader.BookBuilder.dll";

    private static readonly string[] SourcePaths =
    [
        "ReadTheStupidText.slnx",
        "Directory.Build.props",
        "global.json",
        BuilderProject,
        "src/Dino/DinoReader.Core",
        "src/Shared/Sirous.Reading.Application",
        "src/Shared/Sirous.Reading.Domain",
        "src/Dino/DinoReader.App/ShippedTitles.cs",
    ];

    private static readonly string[] NotCopied = [AudioPacks.ClipsFolderName, "high-res", "characters"];

    /// <summary>What the reader of <paramref name="commit"/> (a sha or a tag) finds of today's <paramref name="stem"/> in <paramref name="language"/> against the clips folder's manifest.</summary>
    public static ProbeResult Probe(string commit, string stem, string language, string clipsFolder)
    {
        string manifest = Path.Combine(clipsFolder, AudioPacks.ManifestFile);
        if (!File.Exists(manifest) || AudioPacks.IsLfsPointer(manifest))
        {
            throw new InvalidOperationException($"{manifest} is not pulled: run {ContentHints.Pull($"content/dino/{stem}/audio/**")} first.");
        }

        string source = Build(commit);
        string bin = Path.Combine(source, BinFolder);
        HashSet<string> newer = LanguagesNewerThan(bin);
        if (newer.Contains(language))
        {
            return NothingFound(File.ReadAllText(manifest));
        }

        string listing = ListBook(source, bin, stem, language, newer);
        return Match(bin, listing, File.ReadAllText(manifest), clipsFolder);
    }

    // Slice 750: the book's copy and its listing live in the commit's shared source folder, so two builders on the same book and commit take turns (the other one's copy was deleted under the first before).
    private static string ListBook(string source, string bin, string stem, string language, IReadOnlySet<string> newer)
    {
        using FileStream held = WaitForLock(LockFileFor(Path.GetDirectoryName(source)!, "book", stem), LockWait, LockRetry);
        CopyBook(Path.Combine(Books.ContentRoot(), stem), Path.Combine(source, Books.ContentFolder, stem), bin, newer);
        string listing = Path.Combine(source, $"sentences-{stem}-{language}.json");
        Run("dotnet", source, Path.Combine(bin, BuilderAssembly), "dump-sentences", stem, "--lang", language, "--out", listing);
        return File.ReadAllText(listing);
    }

    /// <summary>
    /// Slice 750: one of 16 lock files in one folder beside the cache folders, picked from the commit folder's name (and a book's stem), never one file per commit: a lock file that is deleted
    /// while another process has it open lets two processes hold locks on different files of the same name, so these files stay and cannot pile up. Two keys that share a file only take turns.
    /// </summary>
    internal static string LockFileFor(string cache, string kind, string key = "")
    {
        byte first = SHA256.HashData(Encoding.UTF8.GetBytes(Path.GetFileName(cache) + "/" + key))[0];
        return Path.Combine(Path.GetDirectoryName(cache)!, "locks", $"{kind}-{first & 0xF:x}{LockExtension}");
    }

    private const string BuiltMarker = "built";
    private const string LockExtension = ".lock";
    private static readonly TimeSpan LockWait = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan LockRetry = TimeSpan.FromMilliseconds(500);

    // Builds the frozen builder once per commit and returns its source folder. A half-built folder is started again.
    private static string Build(string commit)
    {
        string root = Books.RepoRoot();
        string sha = Run("git", root, "rev-parse", "--verify", commit + "^{commit}").Trim();
        string cache = Path.Combine(root, "artifacts", "reader-schema", sha);
        return EnsureBuilt(cache, () => BuildInto(root, sha, commit, cache));
    }

    /// <summary>
    /// Slice 718: the cache folder is checked, deleted and built by one process at a time (several builder processes ran at once and deleted each other's folder).
    /// Whoever gets the lock looks at the <c>built</c> marker again, so a caller that waited finds the folder done and builds nothing.
    /// </summary>
    internal static string EnsureBuilt(string cache, Action build)
    {
        string source = Path.Combine(cache, SourceFolder);
        string built = Path.Combine(cache, BuiltMarker);
        using FileStream held = WaitForLock(LockFileFor(cache, "build"), LockWait, LockRetry);
        if (File.Exists(built))
        {
            return source;
        }

        if (Directory.Exists(cache))
        {
            Directory.Delete(cache, recursive: true);
        }

        Directory.CreateDirectory(source);
        build();
        File.WriteAllText(built, Path.GetFileName(cache));
        return source;
    }

    /// <summary>A lock file beside (never inside) the cache folder, opened with <see cref="FileShare.None"/>: the operating system frees it when its process dies, so a leftover file never blocks.</summary>
    internal static FileStream WaitForLock(string lockFile, TimeSpan limit, TimeSpan retry)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(lockFile)!);
        DateTime until = DateTime.UtcNow + limit;
        bool told = false;
        while (true)
        {
            try
            {
                return new FileStream(lockFile, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException error) when (IsHeldByAnotherProcess(error) && DateTime.UtcNow < until)
            {
                // no-fallback: another process holds the lock; wait and try again until the time limit. Any other IOException goes out at once.
                if (!told)
                {
                    Console.WriteLine($"waiting for another builder process to finish {Path.GetFileName(lockFile)}");
                    told = true;
                }

                Thread.Sleep(retry);
            }
        }
    }

    private const int WindowsSharingViolation = 32;
    private const int WindowsLockViolation = 33;
    private const int LinuxWouldBlock = 11; // measured on Linux with .NET 11: a FileShare.None open that finds the file locked has HResult 11 (EAGAIN)
    private const int MacWouldBlock = 35;

    /// <summary>True when the open failed because another process holds the file: a sharing or lock violation on Windows, EAGAIN (the flock refusal) on Linux and macOS.</summary>
    internal static bool IsHeldByAnotherProcess(IOException error) =>
        OperatingSystem.IsWindows() ? (error.HResult & 0xFFFF) is WindowsSharingViolation or WindowsLockViolation : error.HResult is LinuxWouldBlock or MacWouldBlock;

    private static void BuildInto(string root, string sha, string commit, string cache)
    {
        string source = Path.Combine(cache, SourceFolder);
        string zip = Path.Combine(cache, "source.zip");
        Run("git", root, ["archive", "--format=zip", "-o", zip, sha, .. SourcePaths]);
        ZipFile.ExtractToDirectory(zip, source);
        Console.WriteLine($"building the frozen reader {commit} ({sha[..9]})");
        Run("dotnet", source, "build", BuilderProject, "-c", "Release", "--disable-build-servers", "-o", Path.Combine(source, BinFolder));
    }

    // Today's languages that the frozen reader does not offer: it cannot read them, and its book checks refuse a file that names one.
    private static HashSet<string> LanguagesNewerThan(string bin)
    {
        IReadOnlyList<string> offered = InFrozen(bin, "DinoReader.Core.dll", "DinoReader.Core.UiLanguage", ui => (IReadOnlyList<string>)ui.GetProperty("Supported")!.GetValue(null)!);
        return [.. AudioCoverage.OfferedLanguages.Except(offered, StringComparer.Ordinal)];
    }

    // A reader without the language finds none of the clips.
    private static ProbeResult NothingFound(string manifest)
    {
        using JsonDocument document = JsonDocument.Parse(manifest);
        int total = document.RootElement.GetProperty("entries").GetArrayLength();
        return new ProbeResult(total, [.. Enumerable.Range(0, total)]);
    }

    /// <summary>Removes every member named by one of <paramref name="languages"/>, at any depth (<c>creditsByLanguage</c>, <c>titles.json</c>, <c>audioPacks</c>).</summary>
    internal static void Strip(JsonNode? node, IReadOnlySet<string> languages)
    {
        if (node is JsonObject map)
        {
            foreach (string key in map.Select(p => p.Key).Where(languages.Contains).ToList())
            {
                map.Remove(key);
            }

            foreach (JsonNode? child in map.Select(p => p.Value).ToList())
            {
                Strip(child, languages);
            }
        }
        else if (node is JsonArray list)
        {
            foreach (JsonNode? child in list)
            {
                Strip(child, languages);
            }
        }
    }

    // Today's text, pictures and translations for the old builder; its book.json reader refuses a key it does not know, so those are left out.
    private static void CopyBook(string from, string to, string bin, IReadOnlySet<string> newer)
    {
        if (Directory.Exists(to))
        {
            Directory.Delete(to, recursive: true);
        }

        CopyFolder(from, to);
        string bookFile = Path.Combine(to, BookFolder.BookFile);
        JsonObject book = JsonNode.Parse(File.ReadAllText(bookFile))!.AsObject();
        HashSet<string> known = BookKeys(bin);
        foreach (string key in book.Select(p => p.Key).Where(k => !known.Contains(k)).ToList())
        {
            book.Remove(key);
        }

        File.WriteAllText(bookFile, book.ToJsonString(Books.JsonOptions));
        foreach (string file in Directory.GetFiles(to, "*.json"))
        {
            JsonNode? json = JsonNode.Parse(File.ReadAllText(file));
            Strip(json, newer);
            File.WriteAllText(file, json!.ToJsonString(Books.JsonOptions));
        }

        foreach (string language in newer)
        {
            File.Delete(Path.Combine(to, "translations", language + ".json"));
        }
    }

    private static void CopyFolder(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (string file in Directory.GetFiles(from))
        {
            File.Copy(file, Path.Combine(to, Path.GetFileName(file)));
        }

        foreach (string folder in Directory.GetDirectories(from).Where(f => !NotCopied.Contains(Path.GetFileName(f))))
        {
            CopyFolder(folder, Path.Combine(to, Path.GetFileName(folder)));
        }
    }

    private static HashSet<string> BookKeys(string bin) => InFrozen(bin, BuilderAssembly, "DinoReader.BookBuilder.BookInfo", info =>
        info.GetProperties().Select(p => JsonNamingPolicy.CamelCase.ConvertName(p.Name)).ToHashSet(StringComparer.OrdinalIgnoreCase));

    private static ProbeResult Match(string bin, string listing, string manifest, string clipsFolder) => InFrozen(bin, "DinoReader.Core.dll", "DinoReader.Core.PremadeAudio", audio =>
    {
        object parsed = audio.GetMethod("Parse", [typeof(string)])!.Invoke(null, [manifest])!;
        MethodInfo clipAt = audio.GetMethod("ClipAt", [typeof(int), typeof(string)])!;
        return Count(Pieces(listing), (index, text) => clipAt.Invoke(parsed, [index, text]) is string clip && File.Exists(Path.Combine(clipsFolder, clip)) ? clip : null);
    });

    /// <summary>The pieces of a <c>dump-sentences</c> listing: the position and the spoken text of each.</summary>
    internal static IReadOnlyList<(int Index, string Text)> Pieces(string listing)
    {
        using JsonDocument document = JsonDocument.Parse(listing);
        return [.. document.RootElement.GetProperty("sentences").EnumerateArray().Select(s => (s.GetProperty("index").GetInt32(), s.GetProperty("text").GetString()!))];
    }

    internal static ProbeResult Count(IReadOnlyList<(int Index, string Text)> pieces, Func<int, string, string?> clipAt) =>
        new(pieces.Count, [.. pieces.Where(p => clipAt(p.Index, p.Text) is null).Select(p => p.Index)]);

    // The frozen assemblies have today's names, so they are loaded apart from today's.
    private static T InFrozen<T>(string bin, string assembly, string type, Func<Type, T> use)
    {
        var context = new FrozenContext(bin);
        try
        {
            return use(context.LoadFromAssemblyPath(Path.Combine(bin, assembly)).GetType(type, throwOnError: true)!);
        }
        finally
        {
            context.Unload();
        }
    }

    // Its dependencies come from the frozen folder too; without this the default context would hand it today's.
    private sealed class FrozenContext(string bin) : AssemblyLoadContext("frozen-reader", isCollectible: true)
    {
        protected override Assembly? Load(AssemblyName name)
        {
            string file = Path.Combine(bin, name.Name + ".dll");
            return File.Exists(file) ? LoadFromAssemblyPath(file) : null;
        }
    }

    private static string Run(string program, string folder, params string[] arguments)
    {
        var start = new ProcessStartInfo(program) { WorkingDirectory = folder, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (string argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using Process process = Process.Start(start) ?? throw new InvalidOperationException($"{program} did not start.");
        Task<string> errors = process.StandardError.ReadToEndAsync();
        string output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return process.ExitCode == 0 ? output : throw new InvalidOperationException($"{program} {string.Join(' ', arguments)} failed:\n{output}{errors.GetAwaiter().GetResult()}");
    }
}
