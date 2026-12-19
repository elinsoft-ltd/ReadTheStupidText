using System.Diagnostics;
using DinoReader.BookBuilder;

namespace DinoReader.Tests;

/// <summary>
/// Slice 675 part D (D-prep): the tools that read a book as it is on main work whether this repo tracks <c>content/dino</c> or the folder is a pull of the private content store.
/// Temp repositories only; nothing here touches the real folder, the real bucket or the private repo.
/// </summary>
public sealed class ContentStoreRouteTests : IDisposable
{
    private const string BookJson = "{\n  \"version\": 7\n}\n";
    private readonly string _root = Path.Combine(Path.GetTempPath(), "s675d-" + Guid.NewGuid().ToString("N"));

    public ContentStoreRouteTests() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        foreach (string file in Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void ABookIsReadFromThisReposGit_WhileTheBaseStillTracksTheFolder()
    {
        string repo = NewRepo("tracked");
        WriteFile(repo, "content/dino/a/book.json", BookJson);
        Commit(repo);

        Assert.Equal(BookJson, GitBaseline.BookJsonAt(repo, Path.Combine(repo, "content", "dino"), "HEAD", "a"));
        Assert.Null(GitBaseline.BookJsonAt(repo, Path.Combine(repo, "content", "dino"), "HEAD", "new-book"));
    }

    [Fact]
    public void ABookIsReadFromTheCloneAtThePin_WhenTheBaseNoLongerTracksTheFolder()
    {
        string clone = NewRepo(Path.Combine("pub", "content", "dino"));
        WriteFile(clone, "a/book.json", BookJson);
        string pin = Commit(clone);
        WriteFile(clone, "a/book.json", "{\n  \"version\": 9\n}\n"); // an edit after the pin does not count
        string repo = Path.Combine(_root, "pub");
        Git(repo, "init", "-q");
        WriteFile(repo, "content.lock", pin + "\n" + new string('0', 64) + "\n");
        WriteFile(repo, ".gitignore", "content/dino/\n");
        Commit(repo);

        Assert.Equal(BookJson, GitBaseline.BookJsonAt(repo, clone, "HEAD", "a"));
        Assert.Null(GitBaseline.BookJsonAt(repo, clone, "HEAD", "new-book"));
    }

    [Fact]
    public void WithNeitherTheFolderNorALockAtTheBase_NoBookHasABaseline()
    {
        string repo = NewRepo("empty");
        WriteFile(repo, "README.md", "x\n");
        Commit(repo);

        Assert.Null(GitBaseline.BookJsonAt(repo, Path.Combine(repo, "content", "dino"), "HEAD", "a"));
    }

    [Fact]
    public void ALockThatDoesNotStartWithAFullCommit_IsAnErrorNotASkippedCheck()
    {
        string repo = NewRepo("badlock");
        WriteFile(repo, "content.lock", "not-a-commit\n");
        Commit(repo);

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => GitBaseline.BookJsonAt(repo, Path.Combine(repo, "content", "dino"), "HEAD", "a"));
        Assert.Contains("full commit id", error.Message);
    }

    [Fact]
    public void WithNoCloneAndNoWayToReadTheBucket_TheErrorNamesThePullCommand_NeverASkippedCheck()
    {
        string repo = NewRepo("noclone");
        WriteFile(repo, "content.lock", new string('a', 40) + "\n" + new string('b', 64) + "\n");
        Commit(repo); // no tools/dino/content here, so `node content.mjs show` cannot run

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => GitBaseline.BookJsonAt(repo, Path.Combine(repo, "content", "dino"), "HEAD", "a"));
        Assert.Contains(ContentHints.PullCommand, error.Message);
    }

    [Fact]
    public void EveryHintNamesTheOneSentence_NotGitLfs()
    {
        string hint = ContentHints.Pull("content/dino/some-book/audio/**");

        Assert.Equal("node tools/dino/content/content.mjs pull --dir content/dino --include \"content/dino/some-book/audio/**\"", hint);
        Assert.DoesNotContain("lfs", ContentHints.PullManifests, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("*/audio/*/manifest.json", ContentHints.PullManifests);
    }

    private string NewRepo(string name)
    {
        string path = Path.Combine(_root, name);
        Directory.CreateDirectory(path);
        Git(path, "init", "-q");
        return path;
    }

    private static void WriteFile(string root, string relative, string text)
    {
        string path = Path.Combine(root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text.Replace("\r\n", "\n"));
    }

    private static string Commit(string repo)
    {
        Git(repo, "add", "-A");
        Git(repo, "-c", "user.name=t", "-c", "user.email=t@example.invalid", "-c", "commit.gpgsign=false", "commit", "-q", "--no-verify", "-m", "c");
        return Git(repo, "rev-parse", "HEAD").Trim();
    }

    private static string Git(string workDir, params string[] arguments)
    {
        var start = new ProcessStartInfo("git") { WorkingDirectory = workDir, RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add("-c");
        start.ArgumentList.Add("core.autocrlf=false");
        arguments.ToList().ForEach(start.ArgumentList.Add);
        using Process process = Process.Start(start)!;
        Task<string> error = process.StandardError.ReadToEndAsync();
        string output = process.StandardOutput.ReadToEnd();
        string errorText = error.GetAwaiter().GetResult();
        process.WaitForExit();
        Assert.True(process.ExitCode == 0, $"git {string.Join(' ', arguments)} failed: {errorText}");
        return output;
    }
}
