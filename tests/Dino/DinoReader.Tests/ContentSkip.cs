using System.Runtime.CompilerServices;
using DinoReader.BookBuilder;
using Xunit;

namespace DinoReader.Tests;

/// <summary>
/// Slice 769 A4: a test that needs the private <c>content/dino</c> books skips, saying why, in a checkout that has none (a cloud session, a fresh worktree), instead of failing about 296 times.
/// It never skips in a run that is expected to have the content: the <c>dino-content</c> action (<c>.github/actions/dino-content/action.yml</c>) writes
/// <see cref="ExpectedVariable"/>=1 into the job's environment, so a job that fetched the books and still finds none fails normally. With the books present nothing here runs.
/// </summary>
internal static class ContentSkip
{
    public const string ExpectedVariable = "DINO_CONTENT_EXPECTED";

    /// <summary>True when a missing <c>content/dino</c> may skip the test: the run did not say it fetched the content.</summary>
    public static bool MaySkip(string? expectedValue) => expectedValue != "1";

    /// <summary>
    /// For test data built at discovery (a <c>MemberData</c> source), where a thrown skip would be a discovery failure: the reason to give the data row as its <c>Skip</c>, or null when the books are
    /// there or the run is expected to have them (the source then reads them and fails normally, as before).
    /// </summary>
    public static string? MissingReason()
    {
        if (!MaySkip(Environment.GetEnvironmentVariable(ExpectedVariable)))
        {
            return null;
        }

        try
        {
            Books.RequireContentRoot(Books.ContentRoot());
            return null;
        }
        catch (DirectoryNotFoundException missing)
        {
            return missing.Message;
        }
    }

    [ModuleInitializer]
    internal static void Install() => Books.MissingContentHook = Skip;

    private static void Skip(string message)
    {
        if (MaySkip(Environment.GetEnvironmentVariable(ExpectedVariable)))
        {
            Assert.Skip(message);
        }
    }
}
