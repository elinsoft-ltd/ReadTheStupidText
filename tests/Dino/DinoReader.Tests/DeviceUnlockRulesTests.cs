using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 826 part A: the phone's own box. The rules are pure; the boxes themselves are platform code checked on devices.</summary>
public sealed class DeviceUnlockRulesTests
{
    [Theory]
    [InlineData(28, DeviceUnlockRules.AndroidCodeCall.ConfirmCredentialScreen)]
    [InlineData(29, DeviceUnlockRules.AndroidCodeCall.ConfirmCredentialScreen)]
    [InlineData(30, DeviceUnlockRules.AndroidCodeCall.PromptDeviceCredential)]
    [InlineData(36, DeviceUnlockRules.AndroidCodeCall.PromptDeviceCredential)]
    public void The_phone_code_call_follows_the_android_version(int api, DeviceUnlockRules.AndroidCodeCall expected) =>
        Assert.Equal(expected, DeviceUnlockRules.CodeCallFor(api));

    [Theory]
    [InlineData(28, true, 11, true)]   // 28 asks the fingerprint manager, canAuthenticate is ignored
    [InlineData(28, false, 0, false)]
    [InlineData(29, false, 0, true)]   // 29 and newer read canAuthenticate(BIOMETRIC_WEAK)
    [InlineData(29, true, 11, false)]
    [InlineData(35, false, 11, false)]
    public void Saved_face_or_finger_on_android(int api, bool fingers, int canAuthenticate, bool expected) =>
        Assert.Equal(expected, DeviceUnlockRules.AndroidBiometricSaved(api, fingers, canAuthenticate));

    [Fact]
    public void No_saved_face_or_finger_has_no_name()
    {
        foreach (DeviceUnlockPlatform platform in Enum.GetValues<DeviceUnlockPlatform>())
        {
            Assert.Equal(BiometricName.None, DeviceUnlockRules.NameFor(platform, saved: false, BiometricName.FaceId));
        }
    }

    [Theory]
    [InlineData(DeviceUnlockPlatform.Android, BiometricName.None, BiometricName.FaceOrFingerprint)]
    [InlineData(DeviceUnlockPlatform.Windows, BiometricName.None, BiometricName.WindowsHello)]
    [InlineData(DeviceUnlockPlatform.Ios, BiometricName.FaceId, BiometricName.FaceId)]
    [InlineData(DeviceUnlockPlatform.Ios, BiometricName.TouchId, BiometricName.TouchId)]
    [InlineData(DeviceUnlockPlatform.Ios, BiometricName.OpticId, BiometricName.OpticId)]
    [InlineData(DeviceUnlockPlatform.Ios, BiometricName.None, BiometricName.FaceId)]
    public void The_card_uses_the_phones_own_name(DeviceUnlockPlatform platform, BiometricName apple, BiometricName expected) =>
        Assert.Equal(expected, DeviceUnlockRules.NameFor(platform, saved: true, apple));

    [Theory]
    [InlineData(10, DeviceUnlockResult.Cancelled)]
    [InlineData(13, DeviceUnlockResult.Cancelled)]
    [InlineData(7, DeviceUnlockResult.LockedOut)]
    [InlineData(9, DeviceUnlockResult.LockedOut)]
    [InlineData(11, DeviceUnlockResult.NotAvailable)]
    [InlineData(14, DeviceUnlockResult.NotAvailable)]
    [InlineData(3, DeviceUnlockResult.Cancelled)] // timed out
    [InlineData(5, DeviceUnlockResult.Cancelled)] // taken away: the screen locked, another ask pending
    [InlineData(8, DeviceUnlockResult.Error)]
    public void Android_prompt_errors_map_to_results(int code, DeviceUnlockResult expected) =>
        Assert.Equal(expected, DeviceUnlockRules.FromAndroidError(code));

    [Fact]
    public void The_android_confirm_screen_matches_on_ok_only()
    {
        Assert.Equal(DeviceUnlockResult.Matched, DeviceUnlockRules.FromAndroidConfirmScreen(-1));
        Assert.Equal(DeviceUnlockResult.Cancelled, DeviceUnlockRules.FromAndroidConfirmScreen(0));
    }

    [Theory]
    [InlineData(-2, DeviceUnlockResult.Cancelled)]
    [InlineData(-1, DeviceUnlockResult.NotMatched)]
    [InlineData(-8, DeviceUnlockResult.LockedOut)]
    [InlineData(-7, DeviceUnlockResult.NotAvailable)]
    [InlineData(-5, DeviceUnlockResult.NotAvailable)]
    [InlineData(-1000, DeviceUnlockResult.Error)]
    [InlineData(-1003, DeviceUnlockResult.Cancelled)] // the box left alone
    public void Apple_errors_map_to_results(int code, DeviceUnlockResult expected) =>
        Assert.Equal(expected, DeviceUnlockRules.FromAppleError(code));

    [Theory]
    [InlineData("Verified", DeviceUnlockResult.Matched)]
    [InlineData("Canceled", DeviceUnlockResult.Cancelled)]
    [InlineData("RetriesExhausted", DeviceUnlockResult.LockedOut)]
    [InlineData("DeviceNotPresent", DeviceUnlockResult.NotAvailable)]
    [InlineData("NotConfiguredForUser", DeviceUnlockResult.NotAvailable)]
    [InlineData("Other", DeviceUnlockResult.Error)]
    public void Windows_answers_map_to_results(string answer, DeviceUnlockResult expected) =>
        Assert.Equal(expected, DeviceUnlockRules.FromWindowsVerification(answer));

    [Fact]
    public void Windows_hello_available_means_saved_and_a_code_and_nothing_else_does()
    {
        DeviceUnlockState on = DeviceUnlockRules.WindowsState("Available");
        Assert.True(on.BiometricSaved);
        Assert.True(on.PhoneHasCode);
        Assert.Equal(BiometricName.WindowsHello, on.Name);
        Assert.Equal(DeviceUnlockState.Nothing, DeviceUnlockRules.WindowsState("DeviceNotPresent"));
    }

    [Theory]
    [InlineData(true, null, "", true)]                       // nobody has the front
    [InlineData(true, "CredentialUIBroker", "Credential Dialog Xaml Host", true)] // the box is still closing
    [InlineData(true, "explorer", "Progman", true)]          // where the VM run saw it go: the desktop
    [InlineData(true, "explorer", "WorkerW", true)]
    [InlineData(true, "explorer", "CabinetWClass", false)]   // a folder window the parent opened
    [InlineData(true, "msedge", "Chrome_WidgetWin_1", false)] // another app the parent went to
    [InlineData(false, "explorer", "Progman", false)]        // the app was not in front before the box
    public void The_front_is_taken_back_only_from_what_the_hello_box_left(bool hadFront, string? process, string windowClass, bool expected) =>
        Assert.Equal(expected, DeviceUnlockRules.WindowsTakesFrontBack(hadFront, process, windowClass));

    [Theory]
    [InlineData(null, "a", false)]   // nothing trusted yet: trusted, never a lock-out
    [InlineData("a", null, false)]   // the phone cannot tell (no key, weak face): trusted
    [InlineData("a", "a", false)]
    [InlineData("a", "b", true)]
    public void A_changed_face_or_finger_is_told_only_when_both_sides_are_known(string? trusted, string? current, bool expected) =>
        Assert.Equal(expected, DeviceUnlockRules.Changed(trusted, current));

    [Fact]
    public void An_invalidated_android_key_means_changed() => Assert.True(DeviceUnlockRules.Changed(null, null, invalidated: true));

    [Fact]
    public async Task A_box_inside_the_guard_never_counts_as_leaving_the_app()
    {
        var visit = new LockVisit();
        visit.Open();
        bool closedDuring = true;

        DeviceUnlockResult result = await DeviceUnlockRunner.RunAsync(GuardOf(visit), () =>
        {
            closedDuring = visit.Background(); // the window stops while the phone's box is open
            return Task.FromResult(DeviceUnlockResult.Matched);
        });

        Assert.Equal(DeviceUnlockResult.Matched, result);
        Assert.False(closedDuring);
        Assert.True(visit.IsOpen);
        Assert.False(visit.IsGuarded);
    }

    [Fact]
    public async Task The_guard_ends_when_the_box_throws_and_the_caller_gets_an_error_result()
    {
        var visit = new LockVisit();
        visit.Open();

        DeviceUnlockResult result = await DeviceUnlockRunner.RunAsync(GuardOf(visit), () => throw new InvalidOperationException("box failed"));

        Assert.Equal(DeviceUnlockResult.Error, result);
        Assert.False(visit.IsGuarded);
        Assert.True(visit.Background()); // after the box, leaving the app locks again
    }

    [Fact]
    public async Task A_box_that_threw_hands_its_exception_to_the_log()
    {
        var thrown = new InvalidOperationException("box failed");
        List<Exception> logged = [];

        DeviceUnlockResult result = await DeviceUnlockRunner.RunAsync(GuardOf(new LockVisit()), () => throw thrown, logged.Add);

        Assert.Equal(DeviceUnlockResult.Error, result);
        Assert.Same(thrown, Assert.Single(logged));
    }

    [Fact]
    public async Task A_cancelled_box_ends_the_guard_too()
    {
        var visit = new LockVisit();

        DeviceUnlockResult result = await DeviceUnlockRunner.RunAsync(GuardOf(visit), () => throw new OperationCanceledException());

        Assert.Equal(DeviceUnlockResult.Cancelled, result);
        Assert.False(visit.IsGuarded);
    }

    [Theory]
    [InlineData("matched", FakeUnlockMode.Matched)]
    [InlineData("notmatched", FakeUnlockMode.NotMatched)]
    [InlineData("cancelled", FakeUnlockMode.Cancelled)]
    [InlineData("none", FakeUnlockMode.NoneSaved)]
    [InlineData("changed", FakeUnlockMode.Changed)]
    [InlineData("nocode", FakeUnlockMode.NoPhoneCode)]
    [InlineData("waits", FakeUnlockMode.Waits)]
    [InlineData("off", FakeUnlockMode.Off)]
    public void The_hook_words_parse(string word, FakeUnlockMode expected) => Assert.Equal(expected, FakeUnlockModes.Parse(word));

    [Fact]
    public void An_unknown_hook_word_is_refused() => Assert.Null(FakeUnlockModes.Parse("face"));

    [Fact]
    public async Task The_fake_answers_each_case_the_flows_need()
    {
        Assert.Equal(DeviceUnlockResult.Matched, await new FakeDeviceUnlock(FakeUnlockMode.Matched).AskBiometricAsync());
        Assert.Equal(DeviceUnlockResult.NotMatched, await new FakeDeviceUnlock(FakeUnlockMode.NotMatched).AskBiometricAsync());
        Assert.Equal(DeviceUnlockResult.Matched, await new FakeDeviceUnlock(FakeUnlockMode.NotMatched).AskPhoneCodeAsync());
        Assert.Equal(DeviceUnlockResult.Cancelled, await new FakeDeviceUnlock(FakeUnlockMode.Cancelled).AskBiometricAsync());
        Assert.False((await new FakeDeviceUnlock(FakeUnlockMode.NoneSaved).GetStateAsync()).BiometricSaved);
        Assert.True(await new FakeDeviceUnlock(FakeUnlockMode.Changed).ChangedSinceTrustedAsync());
        Assert.False(await new FakeDeviceUnlock(FakeUnlockMode.Matched).ChangedSinceTrustedAsync());
        DeviceUnlockState noCode = await new FakeDeviceUnlock(FakeUnlockMode.NoPhoneCode).GetStateAsync();
        Assert.False(noCode.PhoneHasCode);
        Assert.Equal(DeviceUnlockResult.NotAvailable, await new FakeDeviceUnlock(FakeUnlockMode.NoPhoneCode).AskPhoneCodeAsync());
    }

    [Fact]
    public void Info_plist_and_every_language_file_carry_the_face_id_reason()
    {
        string ios = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "..", "src", "Dino", "DinoReader.App", "Platforms", "iOS");
        Assert.Matches(@"<key>NSFaceIDUsageDescription</key>\s*<string>[^<]+</string>", File.ReadAllText(Path.Combine(ios, "Info.plist")));
        string[] languages = ["ar", "da", "de", "en", "es", "fa", "fi", "fr", "hi", "it", "ja", "ko", "nb", "nl", "pl", "pt", "ro", "ru", "sv", "tr", "uk", "zh-Hans"];
        foreach (string code in languages)
        {
            string path = Path.Combine(ios, "Resources", $"{code}.lproj", "InfoPlist.strings");
            Assert.Matches(@"(?m)^""NSFaceIDUsageDescription"" = ""(?:[^""\\]|\\.)+"";\s*$", File.ReadAllText(path));
        }
    }

    private static Func<Func<Task<DeviceUnlockResult>>, Task<DeviceUnlockResult>> GuardOf(LockVisit visit) => async work =>
    {
        int token = visit.BeginGuard();
        try
        {
            return await work();
        }
        finally
        {
            visit.EndGuard(token, DateTimeOffset.UtcNow);
        }
    };
}
