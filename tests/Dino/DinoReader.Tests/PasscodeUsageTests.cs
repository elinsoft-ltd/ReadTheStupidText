using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 826 part B5: <c>passcode_set</c> (how, where) and <c>passcode_wait</c> fire, carry only closed words and never the numbers.</summary>
public sealed class PasscodeUsageTests
{
    [Theory]
    [InlineData(PasscodeHow.Made, PasscodeWhere.Setup, "made:setup")]
    [InlineData(PasscodeHow.Skipped, PasscodeWhere.Update, "skipped:update")]
    [InlineData(PasscodeHow.Changed, PasscodeWhere.Settings, "changed:settings")]
    [InlineData(PasscodeHow.Reset, PasscodeWhere.Settings, "reset:settings")]
    public void Passcode_set_is_sent_with_how_and_where(PasscodeHow how, PasscodeWhere where, string detail)
    {
        var sent = new List<(string Name, string Detail)>();
        var events = new PasscodeEvents((name, text) => sent.Add((name, text)));

        events.Set(how, where);

        Assert.Equal([("passcode_set", detail)], sent);
    }

    [Fact]
    public void Passcode_wait_is_sent_once_when_the_fifth_wrong_try_starts_it()
    {
        var sent = new List<(string Name, string Detail)>();
        var events = new PasscodeEvents((name, text) => sent.Add((name, text)));
        var secrets = new MemorySecrets();
        var vault = new PasscodeVault(secrets);
        vault.SaveAsync("1357", 1000).GetAwaiter().GetResult();
        var gate = new PasscodeLock(vault, new PasscodeTries(secrets, new StillClock(), events.Wait));

        for (int i = 0; i < 7; i++)
        {
            gate.CheckAsync("0000").GetAwaiter().GetResult();
        }

        Assert.Equal([("passcode_wait", string.Empty)], sent);
    }

    [Fact]
    public void The_closed_words_are_the_ones_the_worker_is_told()
    {
        Assert.Equal(["made", "skipped", "changed", "reset"], PasscodeUsage.Hows);
        Assert.Equal(["setup", "update", "settings"], PasscodeUsage.Wheres);
        Assert.Equal("passcode_set", PasscodeUsage.SetEvent);
        Assert.Equal("passcode_wait", PasscodeUsage.WaitEvent);
    }

    [Fact]
    public void The_app_sends_them_through_the_usage_counter_from_one_place()
    {
        string source = File.ReadAllText(Path.Combine(DinoReader.BookBuilder.StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "Lock", "PasscodeUsageCounter.cs"));

        Assert.Contains("RecordGeneral", source);
        Assert.Contains("new(Record)", source);
        string app = Path.Combine(DinoReader.BookBuilder.StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "Lock");
        string page = File.ReadAllText(Path.Combine(app, "PasscodeMakePage.cs"));
        Assert.Contains("Events.Set(_how, _where)", page); // made, changed or reset, on Continue
        Assert.Contains("Events.Set(PasscodeHow.Skipped, _where)", page); // skipped, on "Skip the passcode"
        Assert.Contains("Events.Wait", File.ReadAllText(Path.Combine(app, "PasscodeStore.cs"))); // the wait count is wired to the tries
    }

    private sealed class StillClock : IPasscodeClock
    {
        public DateTimeOffset UtcNow => new(2027, 1, 2, 0, 0, 0, TimeSpan.Zero);

        public long BootMs => 5000;
    }
}
