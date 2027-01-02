using DinoReader.BookBuilder;

namespace DinoReader.Tests;

/// <summary>Slice 826 part C (item C3): the queue adds no event, and the events of the steps it runs still fire; the rating card asks the queue first.</summary>
public class UnlockQueueWiringTests
{
    private static string App(params string[] parts) => File.ReadAllText(Path.Combine([StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", .. parts]));

    [Fact]
    public void The_notifications_page_still_counts_notify_ask_and_the_tour_still_counts_tour_step()
    {
        Assert.Contains("UsageEventName.NotifyAsk", App("OnboardingNotifyPage.cs"));
        Assert.Contains("UsageEventName.TourStep", App("Tour", "TourSession.cs"));
    }

    [Fact]
    public void The_rating_card_still_shows_its_screen_and_asks_the_queue_before_it_shows()
    {
        Assert.Contains("RatePopupPage => UiScreens.RatePopup", App("UiUsage.cs"));
        string host = App("RateReminder", "RateReminderHost.cs");
        Assert.Contains("UnlockQueueStep.RateCard", host);
        Assert.Contains("Schedule.ShouldShow", host);
    }

    [Fact]
    public void The_gallery_takes_the_notifications_step_from_the_queue_and_each_unlock_begins_it()
    {
        Assert.Contains("UnlockQueueStep.NotifyAsk", App("NewBooks", "GalleryPage.NotifyAsk.cs"));
        Assert.Contains("UnlockQueueHost.Queue.BeginUnlock()", App("GrownUpMode.cs"));
    }

    [Fact]
    public void The_notifications_step_is_ready_only_while_the_gallery_is_on_screen()
    {
        Assert.Contains("GalleryShowing && NewBooksPushRules", App("UnlockQueueHost.cs"));
        Assert.Contains("NavigationStack.LastOrDefault() is GalleryPage", App("UnlockQueueHost.cs"));
    }

    [Fact]
    public void The_queue_adds_no_usage_event()
    {
        string core = File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.Core", "UnlockQueue.cs"));
        Assert.DoesNotContain("UsageEvent", core);
        Assert.DoesNotContain("Count(", core);
    }
}
