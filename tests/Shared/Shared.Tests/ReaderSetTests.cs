using System.Diagnostics;

namespace ReadTheStupidText.Tests;

/// <summary>
/// Slice 641: every file of the reader set in .github/scripts/check-reader-schema.mjs exists, so a moved or renamed reader
/// file cannot leave the schema guard silently. The list is asked from the script itself, so there is one copy of it.
/// </summary>
public class ReaderSetTests
{
    private const string PrintList = "import { READER_SET } from './.github/scripts/check-reader-schema.mjs'; console.log(READER_SET.join('\\n'));";
    private const int TimeoutMilliseconds = 60_000;

    [Fact]
    public void EveryReaderSetFile_Exists()
    {
        var root = RepoRoot();

        var files = ReaderSet(root);

        Assert.NotEmpty(files);
        Assert.All(files, file => Assert.True(File.Exists(Path.Combine(root, file)), $"{file} is in the reader set of check-reader-schema.mjs but does not exist"));
    }

    private static string[] ReaderSet(string root)
    {
        var start = new ProcessStartInfo("node")
        {
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        start.ArgumentList.Add("--input-type=module");
        start.ArgumentList.Add("--eval");
        start.ArgumentList.Add(PrintList);
        using var process = Process.Start(start) ?? throw new InvalidOperationException("node did not start");
        var error = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEndAsync();
        if (!process.WaitForExit(TimeoutMilliseconds))
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException("node did not finish");
        }

        Assert.True(process.ExitCode == 0, error.Result);
        return output.Result.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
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
