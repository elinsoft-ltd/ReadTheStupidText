using System.Diagnostics;
using System.Text.Json;

namespace DinoReader.BookBuilder;

/// <summary>
/// A book's <c>book.json</c> as it was where this branch left <c>origin/main</c> (the merge base), so <c>check</c> can prove a changed book also got a higher version. Null when
/// there is no git, no <c>origin/main</c> (a shallow clone) or the book is new: the version check is then skipped, the hash check still runs.
/// Slice 675 part D: once the merge base no longer tracks <c>content/dino</c>, the book comes from the private content store at the commit <c>content.lock</c> names at the merge base:
/// from the clone that <c>content/dino</c> is, else from the bucket (<c>content.mjs show</c>, the CI route that has no clone). A failed read of that kind throws; it never skips the check.
/// </summary>
internal static class GitBaseline
{
    private const string MainBranch = "origin/main";

    private const string CiVariable = "GITHUB_ACTIONS";
    private const string EventVariable = "GITHUB_EVENT_NAME";
    private const string PullRequestEvent = "pull_request";
    private const string PullRequestTargetEvent = "pull_request_target";

    private const string LockFile = "content.lock";
    private const string ContentTool = "tools/dino/content/content.mjs";
    private const string PullCommand = "node tools/dino/content/content.mjs pull --dir content/dino";
    private const int CommitLength = 40;
    private const int ExitNotInBase = 4;

    private static readonly Lazy<string?> MergeBase = new(() => Git(Books.RepoRoot(), "merge-base", "HEAD", MainBranch)?.Trim());

    public static BookInfo? Of(string stem)
    {
        if (string.IsNullOrEmpty(MergeBase.Value))
        {
            return IsPullRequestInCi()
                ? throw new InvalidOperationException($"cannot find the merge base with {MainBranch} on a pull request, so the version check cannot run (check out with fetch-depth: 0)")
                : null;
        }

        string? json = BookJsonAt(Books.RepoRoot(), Books.ContentRoot(), MergeBase.Value, stem);
        return json is null ? null : TryParse(json);
    }

    /// <summary>The text of <c>book.json</c> of <paramref name="stem"/> at <paramref name="baseRef"/>: from this repo's git while it tracks the folder there, else from the content store; null for a book the base does not have.</summary>
    internal static string? BookJsonAt(string repoRoot, string contentRoot, string baseRef, string stem)
    {
        string? tree = Git(repoRoot, "ls-tree", baseRef, "--", Books.ContentFolder);
        if (tree is null)
        {
            return null;
        }

        if (tree.Trim().Length > 0)
        {
            return Git(repoRoot, "show", $"{baseRef}:{Books.ContentFolder}/{stem}/{BookFolder.BookFile}");
        }

        string? lockText = Git(repoRoot, "show", $"{baseRef}:{LockFile}");
        if (lockText is null)
        {
            return null;
        }

        string commit = lockText.Split('\n')[0].Trim();
        if (commit.Length != CommitLength || !commit.All(Uri.IsHexDigit))
        {
            throw new InvalidOperationException($"{LockFile} at {baseRef} does not start with a full commit id, so the version of {stem} on {MainBranch} cannot be read");
        }

        string file = $"{stem}/{BookFolder.BookFile}";
        return Directory.Exists(Path.Combine(contentRoot, ".git")) ? FromClone(contentRoot, commit, file) : FromBucket(repoRoot, baseRef, file);
    }

    private static string? FromClone(string clone, string commit, string file)
    {
        if (Git(clone, "cat-file", "-e", $"{commit}^{{commit}}") is null && Git(clone, "fetch", "--quiet", "origin", commit) is null)
        {
            throw new InvalidOperationException($"the content clone has no commit {commit[..9]} (the pin of {MainBranch}) and could not fetch it: run {PullCommand}");
        }

        return Git(clone, "cat-file", "-e", $"{commit}:{file}") is null ? null : Git(clone, "show", $"{commit}:{file}");
    }

    private static string? FromBucket(string repoRoot, string baseRef, string file)
    {
        (int code, string output, string error) = Run("node", repoRoot, ContentTool, "show", "--base", baseRef, "--path", file);
        return code switch
        {
            0 => output,
            ExitNotInBase => null,
            _ => throw new InvalidOperationException($"cannot read {file} as it is on {MainBranch}: content.mjs show exited {code} ({error.Trim()}). Pull the books first: {PullCommand}"),
        };
    }

    /// <summary>The problem when the content changed since <paramref name="baseline"/> (a different hash) but the version did not rise; otherwise null.</summary>
    public static string? VersionProblem(string stem, BookInfo current, BookInfo? baseline) =>
        baseline is not null && !string.IsNullOrEmpty(baseline.ContentHash) && baseline.ContentHash != current.ContentHash && current.Version <= baseline.Version
            ? $"{stem} changed since {MainBranch} (v{baseline.Version}) but its version is still v{current.Version}: it would never reach the store or the installed starters (run: dotnet run --project tools/dino/DinoReader.BookBuilder -- stamp {stem})"
            : null;

    private static bool IsPullRequestInCi() =>
        Environment.GetEnvironmentVariable(CiVariable) == "true" && Environment.GetEnvironmentVariable(EventVariable) is PullRequestEvent or PullRequestTargetEvent;

    private static BookInfo? TryParse(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<BookInfo>(json, Books.JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? Git(string workDir, params string[] arguments)
    {
        (int code, string output, _) = Run("git", workDir, arguments);
        return code == 0 ? output : null;
    }

    /// <summary>Runs a program and waits; one that cannot start gives exit code -1 with the reason as its error text.</summary>
    private static (int Code, string Output, string Error) Run(string program, string workDir, params string[] arguments)
    {
        try
        {
            var start = new ProcessStartInfo(program) { WorkingDirectory = workDir, RedirectStandardOutput = true, RedirectStandardError = true };
            arguments.ToList().ForEach(start.ArgumentList.Add);
            using Process process = Process.Start(start)!;
            Task<string> error = process.StandardError.ReadToEndAsync();
            string output = process.StandardOutput.ReadToEnd();
            string errorText = error.GetAwaiter().GetResult();
            process.WaitForExit();
            return (process.ExitCode, output, errorText);
        }
        catch (Exception e) when (e is IOException or System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return (-1, string.Empty, e.Message);
        }
    }
}
