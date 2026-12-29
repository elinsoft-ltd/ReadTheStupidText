using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 459: the saved background queue (the first book's prefetch it began with went with the book picker, Slice 701). An install that updated with books waiting in the queue still gets them.</summary>
public class FirstBookPrefetchTests
{
    private const string Pigs = "pigs";
    private const string Lion = "lion";
    private const string Fox = "fox";

    private static HashSet<string> Ids(params string[] ids) => new(ids, StringComparer.OrdinalIgnoreCase);

    [Fact]
    public void Background_jobs_survive_a_save_and_a_damaged_save_is_empty()
    {
        BackgroundJob[] jobs = [new(Lion, BackgroundJobKind.Package, null), new(Pigs, BackgroundJobKind.Pack, "fa")];

        Assert.Equal(jobs, BackgroundJobStore.Parse(BackgroundJobStore.Serialize(jobs)));
        Assert.Equal(string.Empty, BackgroundJobStore.Serialize([]));
        Assert.Empty(BackgroundJobStore.Parse("{not json"));
        Assert.Empty(BackgroundJobStore.Parse(null));
        Assert.Empty(BackgroundJobStore.Parse("[{\"BookId\":\"\",\"Kind\":0,\"Language\":null}]"));
    }

    [Fact]
    public void Resume_skips_books_already_on_the_shelf_and_queues_a_missing_main_pack_first_without_doubles()
    {
        BackgroundJob[] saved = [new(Lion, BackgroundJobKind.Package, null), new(Fox, BackgroundJobKind.Package, null), new(Pigs, BackgroundJobKind.Pack, "en"), new(Fox, BackgroundJobKind.Pack, "fa")];

        IReadOnlyList<BackgroundJob> jobs = BackgroundJobStore.ResumeJobs(saved, Ids(Lion, Pigs), [Pigs, "ghost"], "en");

        Assert.Equal([new BackgroundJob(Pigs, BackgroundJobKind.Pack, "en"), new BackgroundJob(Fox, BackgroundJobKind.Package, null), new BackgroundJob(Fox, BackgroundJobKind.Pack, "fa")], jobs);
    }
}
