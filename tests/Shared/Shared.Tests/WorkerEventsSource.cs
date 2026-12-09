namespace ReadTheStupidText.Tests;

// Slice 559: worker/events.ts is the entry file and its parts live in worker/events/*.ts; the tests that read the Worker's lists as text read all of them.
internal static class WorkerEventsSource
{
    public static string Read(string repoRoot)
    {
        string worker = Path.Combine(repoRoot, "worker");
        var files = new List<string> { Path.Combine(worker, "events.ts") };
        files.AddRange(Directory.GetFiles(Path.Combine(worker, "events"), "*.ts").OrderBy(f => f, StringComparer.Ordinal));
        return string.Join("\n", files.Select(File.ReadAllText));
    }
}
