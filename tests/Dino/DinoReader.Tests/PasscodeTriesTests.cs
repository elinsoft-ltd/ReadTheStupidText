using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 826 part B1/B2: 5 wrong tries start a 30-second wait that a restart keeps and a hand-set clock cannot stretch or end early within a run.</summary>
public sealed class PasscodeTriesTests
{
    private const int FastIterations = 1000;

    private sealed class FakeClock : IPasscodeClock
    {
        public DateTimeOffset UtcNow { get; set; } = new(2027, 1, 2, 12, 0, 0, TimeSpan.Zero);

        public long BootMs { get; set; } = 100_000;

        public void Pass(int seconds)
        {
            UtcNow += TimeSpan.FromSeconds(seconds);
            BootMs += seconds * 1000L;
        }
    }

    private static (PasscodeLock Lock, MemorySecrets Secrets, FakeClock Clock, List<string> Waits) Make(string passcode = "1357")
    {
        var secrets = new MemorySecrets();
        var clock = new FakeClock();
        var waits = new List<string>();
        var vault = new PasscodeVault(secrets);
        vault.SaveAsync(passcode, FastIterations).GetAwaiter().GetResult();
        return (new PasscodeLock(vault, new PasscodeTries(secrets, clock, () => waits.Add("wait"))), secrets, clock, waits);
    }

    private static PasscodeCheck Try(PasscodeLock gate, string digits) => gate.CheckAsync(digits).Result;

    [Fact]
    public void A_right_passcode_opens_and_resets_the_count()
    {
        (PasscodeLock gate, _, _, _) = Make();

        Try(gate, "0000");
        Try(gate, "0000");
        Assert.Equal(PasscodeOutcome.Right, Try(gate, "1357").Outcome);

        for (int i = 0; i < 4; i++)
        {
            Assert.Equal(PasscodeOutcome.Wrong, Try(gate, "0000").Outcome); // a fresh run of 5: the earlier two are forgotten
        }
    }

    [Fact]
    public void Four_wrong_tries_are_only_wrong_and_the_fifth_starts_the_wait_once()
    {
        (PasscodeLock gate, _, _, List<string> waits) = Make();

        for (int i = 1; i <= 4; i++)
        {
            PasscodeCheck wrong = Try(gate, "0000");
            Assert.Equal(PasscodeOutcome.Wrong, wrong.Outcome);
            Assert.Equal(5 - i, wrong.TriesLeft);
        }

        Assert.Empty(waits);
        PasscodeCheck fifth = Try(gate, "0000");
        Assert.Equal(PasscodeOutcome.WaitStarted, fifth.Outcome);
        Assert.Equal(30, fifth.SecondsLeft);
        Assert.Single(waits);

        Assert.Equal(PasscodeOutcome.Waiting, Try(gate, "0000").Outcome);
        Assert.Equal(PasscodeOutcome.Waiting, Try(gate, "1357").Outcome); // even the right numbers wait
        Assert.Single(waits);
    }

    [Fact]
    public void The_wait_counts_down_and_then_gives_five_fresh_tries()
    {
        (PasscodeLock gate, _, FakeClock clock, _) = Make();
        for (int i = 0; i < 5; i++)
        {
            Try(gate, "0000");
        }

        clock.Pass(10);
        Assert.Equal(20, Try(gate, "1357").SecondsLeft);
        clock.Pass(20);

        Assert.Equal(PasscodeOutcome.Right, Try(gate, "1357").Outcome);
        for (int i = 0; i < 5; i++)
        {
            Try(gate, "0000");
        }

        Assert.Equal(PasscodeOutcome.Waiting, Try(gate, "1357").Outcome);
    }

    [Fact]
    public void The_wait_is_still_running_after_a_restart()
    {
        (PasscodeLock gate, MemorySecrets secrets, FakeClock clock, _) = Make();
        for (int i = 0; i < 5; i++)
        {
            Try(gate, "0000");
        }

        clock.Pass(12);
        var restarted = new PasscodeLock(new PasscodeVault(secrets), new PasscodeTries(secrets, clock));

        PasscodeCheck check = Try(restarted, "1357");
        Assert.Equal(PasscodeOutcome.Waiting, check.Outcome);
        Assert.Equal(18, check.SecondsLeft);
    }

    [Fact]
    public void Four_wrong_tries_before_a_restart_still_count_after_it()
    {
        (PasscodeLock gate, MemorySecrets secrets, FakeClock clock, _) = Make();
        for (int i = 0; i < 4; i++)
        {
            Try(gate, "0000");
        }

        var restarted = new PasscodeLock(new PasscodeVault(secrets), new PasscodeTries(secrets, clock));

        Assert.Equal(PasscodeOutcome.WaitStarted, Try(restarted, "0000").Outcome);
    }

    [Fact]
    public void A_clock_set_back_by_hand_cannot_end_or_stretch_the_wait_while_the_phone_stays_on()
    {
        (PasscodeLock gate, _, FakeClock clock, _) = Make();
        for (int i = 0; i < 5; i++)
        {
            Try(gate, "0000");
        }

        clock.UtcNow -= TimeSpan.FromDays(365); // the running count (time since start) is what the wait follows
        clock.BootMs += 5000;

        Assert.Equal(25, Try(gate, "1357").SecondsLeft);
    }

    [Fact]
    public void A_clock_set_forward_by_hand_cannot_end_the_wait_while_the_phone_stays_on()
    {
        (PasscodeLock gate, _, FakeClock clock, _) = Make();
        for (int i = 0; i < 5; i++)
        {
            Try(gate, "0000");
        }

        clock.UtcNow += TimeSpan.FromDays(1);
        clock.BootMs += 5000;

        Assert.Equal(25, Try(gate, "1357").SecondsLeft);
    }

    [Fact]
    public void After_a_reboot_with_the_clock_set_a_year_back_the_wait_is_at_most_thirty_seconds_more()
    {
        (PasscodeLock gate, MemorySecrets secrets, FakeClock clock, _) = Make();
        for (int i = 0; i < 5; i++)
        {
            Try(gate, "0000");
        }

        clock.BootMs = 2000; // a reboot: the running count starts again
        clock.UtcNow -= TimeSpan.FromDays(365);
        var restarted = new PasscodeLock(new PasscodeVault(secrets), new PasscodeTries(secrets, clock));

        Assert.Equal(30, Try(restarted, "1357").SecondsLeft);
        clock.Pass(30);
        Assert.Equal(PasscodeOutcome.Right, Try(restarted, "1357").Outcome);
    }

    [Fact]
    public void After_a_reboot_the_wall_clock_tells_the_time_that_passed()
    {
        (PasscodeLock gate, MemorySecrets secrets, FakeClock clock, _) = Make();
        for (int i = 0; i < 5; i++)
        {
            Try(gate, "0000");
        }

        clock.BootMs = 2000;
        clock.UtcNow += TimeSpan.FromSeconds(10);
        var restarted = new PasscodeLock(new PasscodeVault(secrets), new PasscodeTries(secrets, clock));

        Assert.Equal(20, Try(restarted, "1357").SecondsLeft);
    }

    [Fact]
    public void A_wait_can_never_be_longer_than_thirty_seconds()
    {
        (PasscodeLock gate, MemorySecrets secrets, _, _) = Make();
        secrets.Values[PasscodeKeys.Tries] = PasscodeTriesState.Write(new PasscodeTriesState(5, true, long.MaxValue, long.MaxValue));

        Assert.True(Try(gate, "1357").SecondsLeft <= PasscodeTries.WaitSeconds);
    }

    [Fact]
    public void A_damaged_try_record_counts_as_no_wrong_tries()
    {
        (PasscodeLock gate, MemorySecrets secrets, _, _) = Make();
        secrets.Values[PasscodeKeys.Tries] = "garbage|||";

        Assert.Equal(PasscodeOutcome.Right, Try(gate, "1357").Outcome);
    }

    // Slice 826 part D: a damaged passcode is no way to open the lock, so nobody is asked for numbers that can never be right.
    [Theory]
    [InlineData("rubbish")]
    [InlineData("v1$sha256$1000$***$***")]
    [InlineData("v1$sha256$0$AAAA$AAAA")]
    public void A_damaged_passcode_is_no_passcode(string stored)
    {
        (PasscodeLock gate, MemorySecrets secrets, _, _) = Make();
        secrets.Values[PasscodeKeys.Hash] = stored;

        Assert.False(new PasscodeVault(secrets).ExistsAsync().Result);
        Assert.Equal(PasscodeOutcome.NoPasscode, Try(gate, "1357").Outcome);
    }

    [Fact]
    public async Task Tries_made_at_the_same_time_are_counted_one_by_one()
    {
        var secrets = new SlowSecrets();
        var waits = new List<string>();
        var vault = new PasscodeVault(secrets);
        await vault.SaveAsync("1357", FastIterations);
        var gate = new PasscodeLock(vault, new PasscodeTries(secrets, new FakeClock(), () => waits.Add("wait")));

        PasscodeCheck[] checks = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => gate.CheckAsync("0000")));

        Assert.Equal([4, 3, 2, 1, 0, 0], checks.Select(check => check.TriesLeft));
        Assert.Equal(PasscodeOutcome.Waiting, checks[5].Outcome);
        Assert.Single(waits);
    }

    [Fact]
    public void The_wait_left_is_read_without_a_try()
    {
        (PasscodeLock gate, _, FakeClock clock, _) = Make();
        Assert.Equal(0, gate.WaitLeftAsync().Result);

        for (int i = 0; i < PasscodeTries.MaxWrong; i++)
        {
            Try(gate, "0000");
        }

        clock.Pass(10);
        Assert.Equal(20, gate.WaitLeftAsync().Result);
    }

    [Fact]
    public void A_store_that_cannot_write_still_answers_and_still_counts()
    {
        (PasscodeLock gate, MemorySecrets secrets, FakeClock clock, List<string> waits) = Make();
        secrets.ThrowOnWrite = true;

        for (int i = 0; i < PasscodeTries.MaxWrong; i++)
        {
            Try(gate, "0000");
        }

        Assert.Single(waits);
        Assert.Equal(PasscodeOutcome.Waiting, Try(gate, "1357").Outcome);
        clock.Pass(31);
        Assert.Equal(PasscodeOutcome.Right, Try(gate, "1357").Outcome);
    }

    private sealed class SlowSecrets : IPasscodeSecrets
    {
        private readonly MemorySecrets _inner = new();

        public async Task<string?> GetAsync(string key)
        {
            await Task.Delay(2);
            return await _inner.GetAsync(key);
        }

        public async Task SetAsync(string key, string value)
        {
            await Task.Delay(2);
            await _inner.SetAsync(key, value);
        }

        public void Remove(string key) => _inner.Remove(key);
    }

    [Fact]
    public void Without_a_passcode_there_is_nothing_to_try()
    {
        var secrets = new MemorySecrets();
        var gate = new PasscodeLock(new PasscodeVault(secrets), new PasscodeTries(secrets, new FakeClock()));

        Assert.Equal(PasscodeOutcome.NoPasscode, Try(gate, "1357").Outcome);
    }

    [Fact]
    public void The_try_record_holds_only_counts_and_times()
    {
        (PasscodeLock gate, MemorySecrets secrets, _, _) = Make("1357");
        Try(gate, "2468");

        string record = secrets.Values[PasscodeKeys.Tries];
        Assert.DoesNotContain("1357", record);
        Assert.DoesNotContain("2468", record);
    }
}
