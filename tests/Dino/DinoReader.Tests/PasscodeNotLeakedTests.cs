using System.Text.RegularExpressions;
using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>
/// Slice 826 part B1: the passcode's numbers are in no backup file, no log line, no exception message, no usage event and no screen-reader text. Pure parts are checked by running them,
/// the MAUI parts (which this project does not build) by reading their source. The class name starts with <c>Passcode</c> and reads source, so it runs with the scanners.
/// </summary>
public sealed class PasscodeNotLeakedTests
{
    private const string Numbers = "7391";
    private static readonly string AppFolder = Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App");
    private static readonly string CoreFolder = Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.Core");

    private static string Read(params string[] parts) => File.ReadAllText(Path.Combine(parts));

    [Fact]
    public void Nothing_the_pure_parts_say_holds_the_numbers()
    {
        var secrets = new MemorySecrets();
        var vault = new PasscodeVault(secrets);
        vault.SaveAsync(Numbers, 1000).GetAwaiter().GetResult();
        var lines = new List<string>();
        var tries = new PasscodeTries(secrets, new FixedClock(), () => lines.Add("passcode_wait"));
        var gate = new PasscodeLock(vault, tries);

        for (int i = 0; i < 5; i++)
        {
            PasscodeCheck check = gate.CheckAsync("0000").Result;
            lines.Add(check.ToString());
        }

        lines.AddRange(secrets.Values.Values);
        lines.Add(new PasscodeEntry().ToString());
        lines.Add(PasscodeUsage.SetDetail(PasscodeHow.Made, PasscodeWhere.Setup));
        Assert.DoesNotContain(lines, line => line.Contains(Numbers));
    }

    [Fact]
    public void A_bad_input_exception_never_carries_the_numbers()
    {
        ArgumentException bad = Assert.Throws<ArgumentException>(() => Passcode.Make("73910", 1000));

        Assert.DoesNotContain("7391", bad.Message);
    }

    [Fact]
    public void The_backup_writer_and_reader_never_touch_the_lock_store()
    {
        string[] backupFiles = ["StoryBackup.cs", "StoryBackupReader.cs", "StoryBackupWriter.cs", "StoryBackupState.cs", "StoryBackupReader.LegacyFiles.cs", "StoryBackupWriter.WithBookFiles.cs"];
        foreach (string name in backupFiles)
        {
            string source = File.ReadAllText(Path.Combine(CoreFolder, name));
            Assert.DoesNotContain("Passcode", source);
            Assert.DoesNotContain("SecureStorage", source);
        }

        Assert.DoesNotContain("PasscodeKeys", Read(AppFolder, "BackupPage.xaml.cs"));
        Assert.False(File.Exists(Path.Combine(AppFolder, "BackupPage.xaml")) && Read(AppFolder, "BackupPage.xaml").Contains("Passcode"));
    }

    [Fact]
    public void Only_the_store_class_touches_the_secret_storage_of_the_lock()
    {
        string[] others = [Path.Combine("Lock", "PasscodeMakePage.cs"), Path.Combine("Lock", "PasscodePad.cs"), Path.Combine("Lock", "PasscodeUsageCounter.cs"), Path.Combine("Lock", "PasscodeEnterView.cs"), Path.Combine("Lock", "LockWayViews.cs"), Path.Combine("Lock", "LockWaysStore.cs"), "GatePage.Ways.cs", Path.Combine("Testing", "DinoTestCommands.LockWays.cs"), "GrownUpGate.cs", "GatePage.xaml.cs", "BackupPage.xaml.cs", "App.xaml.cs", Path.Combine("Testing", "DinoTestCommands.Passcode.cs")];
        foreach (string name in others)
        {
            string source = Read(AppFolder, name);
            Assert.DoesNotContain("PasscodeKeys.", source);
            Assert.DoesNotContain("SecureStorage", source);
        }

        Assert.Contains("SecureStorage", Read(AppFolder, "Lock", "PasscodeStore.cs"));
    }

    [Fact]
    public void The_pages_never_log_write_or_count_the_numbers()
    {
        foreach (string name in new[] { "PasscodeStore.cs", "PasscodeMakePage.cs", "PasscodePad.cs", "PasscodeUsageCounter.cs", "PasscodeEnterView.cs", "LockWayViews.cs" })
        {
            string source = Read(AppFolder, "Lock", name);
            Assert.DoesNotMatch(new Regex(@"(DinoLog|Console\.Write|Debug\.Write|Trace\.Write|TestHookLog\.Write)[^;]*(digits|typed|Value|passcode)", RegexOptions.IgnoreCase), source);
            Assert.DoesNotContain("SemanticProperties.SetDescription(key", source); // a key never says its own number to a screen reader's log
        }
    }

    [Fact]
    public void The_pad_says_how_many_numbers_are_typed_never_which()
    {
        string source = Read(AppFolder, "Lock", "PasscodeMakePage.cs");

        Assert.Matches(new Regex(@"PasscodeTypedSaid\(_entry\.Typed\)"), source); // the count of numbers typed is what it says
        Assert.DoesNotMatch(new Regex(@"SetDescription\([^;]*(Value|digits)"), source);
    }

    private sealed class FixedClock : IPasscodeClock
    {
        public DateTimeOffset UtcNow => new(2027, 1, 2, 0, 0, 0, TimeSpan.Zero);

        public long BootMs => 5000;
    }
}
