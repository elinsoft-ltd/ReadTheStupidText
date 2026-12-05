using Xunit;

namespace DinoReader.Tests;

/// <summary>When the rate reminder may show (Slice 503): 14 days and 10 opens, Not now restarts both, Rate and Don't ask stop it for good.</summary>
public class RateReminderScheduleTests
{
    private static readonly DateTimeOffset Install = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private sealed class MemoryStore : IRateReminderStore
    {
        private readonly Dictionary<string, string> _values = [];

        public string? Get(string key) => _values.GetValueOrDefault(key);

        public void Set(string key, string value) => _values[key] = value;
    }

    private static RateReminderSchedule After(int opens, IRateReminderStore? store = null)
    {
        var schedule = new RateReminderSchedule(store ?? new MemoryStore());
        for (int i = 0; i < opens; i++)
        {
            schedule.CountOpen(Install);
        }

        return schedule;
    }

    [Fact]
    public void DismissedCard_ChangesNothingAndStaysDue()
    {
        var store = new MemoryStore();
        RateReminderSchedule schedule = After(10, store);
        string before = schedule.Describe();

        schedule.Apply(RateChoice.Dismissed, Install.AddDays(14));

        Assert.Equal(before, schedule.Describe());
        Assert.True(schedule.ShouldShow(Install.AddDays(14)));
    }

    [Fact]
    public void NotNowChoice_RestartsTheWaits()
    {
        RateReminderSchedule schedule = After(10);
        schedule.Apply(RateChoice.NotNow, Install.AddDays(14));
        Assert.False(schedule.ShouldShow(Install.AddDays(15)));
    }

    [Fact]
    public void FourteenDaysWithNineOpens_DoesNotShow() =>
        Assert.False(After(9).ShouldShow(Install.AddDays(14)));

    [Fact]
    public void ThirteenDaysWithTenOpens_DoesNotShow() =>
        Assert.False(After(10).ShouldShow(Install.AddDays(13)));

    [Fact]
    public void FourteenDaysWithTenOpens_Shows() =>
        Assert.True(After(10).ShouldShow(Install.AddDays(14)));

    [Fact]
    public void NothingCounted_NeverShows() =>
        Assert.False(new RateReminderSchedule(new MemoryStore()).ShouldShow(Install.AddDays(400)));

    [Fact]
    public void FirstDay_IsSetAtTheFirstOpenAndNeverBackdated()
    {
        var store = new MemoryStore();
        var schedule = new RateReminderSchedule(store);
        schedule.CountOpen(Install);
        schedule.CountOpen(Install.AddDays(20));

        Assert.Equal(Install.ToString("O"), store.Get(RateReminderSchedule.FirstDayKey));
    }

    [Fact]
    public void NotNow_RestartsBothWaits()
    {
        RateReminderSchedule schedule = After(10);
        DateTimeOffset day15 = Install.AddDays(15);
        Assert.True(schedule.ShouldShow(day15));

        schedule.OnNotNow(day15);

        Assert.False(schedule.ShouldShow(day15.AddDays(14)));
        for (int i = 0; i < 10; i++)
        {
            schedule.CountOpen(day15.AddDays(1));
        }

        Assert.False(schedule.ShouldShow(day15.AddDays(13)));
        Assert.True(schedule.ShouldShow(day15.AddDays(14)));
    }

    [Fact]
    public void Rate_StopsForGood()
    {
        RateReminderSchedule schedule = After(10);
        schedule.OnRate();

        Assert.False(schedule.ShouldShow(Install.AddDays(500)));
    }

    [Fact]
    public void NeverAsk_StopsForGoodEvenAfterMoreOpens()
    {
        RateReminderSchedule schedule = After(10);
        schedule.OnNeverAsk();
        for (int i = 0; i < 50; i++)
        {
            schedule.CountOpen(Install.AddDays(100));
        }

        Assert.False(schedule.ShouldShow(Install.AddDays(500)));
    }

    [Fact]
    public void ValuesSurviveANewScheduleOverTheSameStore()
    {
        var store = new MemoryStore();
        After(10, store);

        Assert.True(new RateReminderSchedule(store).ShouldShow(Install.AddDays(14)));
    }

    [Fact]
    public void Reset_ForgetsEverything()
    {
        RateReminderSchedule schedule = After(10);
        schedule.OnNeverAsk();
        schedule.Reset();

        Assert.False(schedule.ShouldShow(Install.AddDays(500)));
        schedule.CountOpen(Install);
        Assert.Contains("opens=1", schedule.Describe());
    }

    [Fact]
    public void IosRateLink_IsTheWriteReviewPage() =>
        Assert.Equal("https://apps.apple.com/app/id6825053435?action=write-review", IosUpdateTarget.WriteReviewPage);
}
