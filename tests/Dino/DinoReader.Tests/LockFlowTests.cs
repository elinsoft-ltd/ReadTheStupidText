using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 826 D1, D3, D4: what the grown-up lock asks, which buttons it offers, and that nobody is ever locked out.</summary>
public sealed class LockFlowTests
{
    private static readonly LockWays OnlyFace = LockWays.Of(true, false, false, LockWay.Face);
    private static readonly LockWays OnlyPasscode = LockWays.Of(false, true, false, LockWay.Passcode);

    public static TheoryData<DeviceUnlockResult> EveryNo() =>
        new(Enum.GetValues<DeviceUnlockResult>().Where(result => result != DeviceUnlockResult.Matched).ToArray());

    public static TheoryData<DeviceUnlockResult> EveryBrokenBox() =>
        new(DeviceUnlockResult.NotAvailable, DeviceUnlockResult.Error);

    [Fact]
    public void Nothing_saved_is_the_hold_and_the_sum_with_no_other_way()
    {
        var flow = new LockFlow(null, Phone());

        Assert.Equal(LockDoor.Sum, flow.Door);
        Assert.Empty(flow.Others);
    }

    [Theory]
    [InlineData(LockWay.Face, LockDoor.Face)]
    [InlineData(LockWay.Passcode, LockDoor.Passcode)]
    [InlineData(LockWay.Sum, LockDoor.Sum)]
    public void It_opens_on_the_default_way_and_offers_the_other_two(LockWay standard, LockDoor door)
    {
        var flow = new LockFlow(LockWays.AllOn.MakeDefault(standard), Phone());

        Assert.Equal(door, flow.Door);
        Assert.Equal(new[] { LockDoor.Face, LockDoor.Passcode, LockDoor.Sum }.Where(other => other != door), flow.Others);
    }

    [Fact]
    public void Only_ways_that_are_on_are_offered()
    {
        var flow = new LockFlow(LockWays.AllOn.Turn(LockWay.Passcode, false), Phone());

        Assert.Equal([LockDoor.Sum], flow.Others);
        flow.Open(LockDoor.Sum);
        Assert.Equal([LockDoor.Face], flow.Others);
    }

    [Fact]
    public void A_matching_face_opens_the_lock()
    {
        Assert.True(new LockFlow(LockWays.AllOn, Phone()).FaceAnswered(DeviceUnlockResult.Matched));
    }

    [Theory]
    [MemberData(nameof(EveryNo))]
    public void A_face_that_is_cancelled_or_fails_says_so_and_keeps_the_other_ways(DeviceUnlockResult result)
    {
        var flow = new LockFlow(LockWays.AllOn, Phone());

        Assert.False(flow.FaceAnswered(result));
        Assert.True(flow.FaceFailed);
        Assert.Equal(LockDoor.Face, flow.Door);
        Assert.Equal([LockDoor.Passcode, LockDoor.Sum], flow.Others);
    }

    [Fact]
    public void Trying_the_face_again_starts_a_new_ask()
    {
        var flow = new LockFlow(LockWays.AllOn, Phone());
        flow.FaceAnswered(DeviceUnlockResult.NotMatched);

        flow.Open(LockDoor.Face);

        Assert.False(flow.FaceFailed);
    }

    [Theory]
    [MemberData(nameof(EveryNo))]
    public void Only_face_on_and_failing_offers_the_phones_own_code(DeviceUnlockResult result)
    {
        var flow = new LockFlow(OnlyFace, Phone());
        Assert.Empty(flow.Others);

        flow.FaceAnswered(result);

        Assert.Equal([LockDoor.PhoneCode], flow.Others);
        flow.Open(LockDoor.PhoneCode);
        Assert.Equal([LockDoor.Face], flow.Others);
        Assert.True(flow.PhoneCodeAnswered(DeviceUnlockResult.Matched));
    }

    [Theory]
    [MemberData(nameof(EveryNo))]
    public void Only_face_on_and_failing_with_no_phone_code_offers_the_sum(DeviceUnlockResult result)
    {
        var flow = new LockFlow(OnlyFace, Phone(hasCode: false));

        flow.FaceAnswered(result);

        Assert.Equal([LockDoor.Sum], flow.Others);
    }

    [Theory]
    [InlineData(true, LockDoor.PhoneCode)]
    [InlineData(false, LockDoor.Sum)]
    public void Only_face_on_and_removed_from_the_phone_later(bool hasCode, LockDoor door)
    {
        Assert.Equal(door, new LockFlow(OnlyFace, Phone(saved: false, hasCode: hasCode)).Door);
    }

    [Fact]
    public void A_removed_face_is_not_offered_and_the_next_way_is_asked()
    {
        var flow = new LockFlow(LockWays.AllOn, Phone(saved: false));

        Assert.Equal(LockDoor.Passcode, flow.Door);
        Assert.Equal([LockDoor.Sum], flow.Others);
    }

    [Fact]
    public void A_face_added_or_changed_waits_until_another_way_opened_the_lock()
    {
        var flow = new LockFlow(LockWays.AllOn, Phone(changed: true));

        Assert.True(flow.FaceWaitsForAnotherWay);
        Assert.Equal(LockDoor.Passcode, flow.Door);
        Assert.Equal([LockDoor.Sum], flow.Others);
    }

    [Theory]
    [InlineData(true, LockDoor.PhoneCode)]
    [InlineData(false, LockDoor.Sum)]
    public void A_changed_face_that_is_the_only_way_asks_the_phones_code_or_the_sum(bool hasCode, LockDoor door)
    {
        var flow = new LockFlow(OnlyFace, Phone(changed: true, hasCode: hasCode));

        Assert.Equal(door, flow.Door);
        Assert.Empty(flow.Others);
    }

    [Fact]
    public void A_change_means_nothing_when_face_is_off()
    {
        Assert.False(new LockFlow(OnlyPasscode, Phone(changed: true)).FaceWaitsForAnotherWay);
    }

    [Theory]
    [InlineData(true, LockDoor.PhoneCode)]
    [InlineData(false, LockDoor.Sum)]
    public void Only_passcode_on_and_missing_or_damaged(bool hasCode, LockDoor door)
    {
        Assert.Equal(door, new LockFlow(OnlyPasscode, Phone(passcode: false, hasCode: hasCode)).Door);
    }

    [Fact]
    public void A_passcode_that_cannot_be_read_is_never_offered()
    {
        var flow = new LockFlow(LockWays.AllOn.MakeDefault(LockWay.Passcode), Phone(passcode: false));

        Assert.Equal(LockDoor.Face, flow.Door);
        Assert.Equal([LockDoor.Sum], flow.Others);
    }

    [Theory]
    [InlineData(true, LockDoor.PhoneCode)]
    [InlineData(false, LockDoor.Sum)]
    public void A_passcode_lost_while_the_lock_is_open_leaves_another_way(bool hasCode, LockDoor door)
    {
        var flow = new LockFlow(OnlyPasscode, Phone(hasCode: hasCode));

        flow.PasscodeGone();

        Assert.Equal(door, flow.Door);
    }

    [Fact]
    public void Only_passcode_on_and_forgotten_asks_the_phones_code_over_the_passcode_screen()
    {
        var flow = new LockFlow(OnlyPasscode, Phone());

        Assert.Equal(LockDoor.PhoneCode, flow.ForgotPasscode());
        Assert.Equal(LockDoor.Passcode, flow.Door);
        Assert.True(flow.PhoneCodeAnswered(DeviceUnlockResult.Matched));
        Assert.True(flow.Forgot);
    }

    [Fact]
    public void Only_passcode_on_and_forgotten_with_no_phone_code_asks_the_sum()
    {
        var flow = new LockFlow(OnlyPasscode, Phone(hasCode: false));

        Assert.Equal(LockDoor.Sum, flow.ForgotPasscode());
        Assert.Equal(LockDoor.Sum, flow.Door);
        Assert.True(flow.Forgot);
        Assert.Equal([LockDoor.Passcode], flow.Others);
    }

    [Theory]
    [InlineData(DeviceUnlockResult.Cancelled)]
    [InlineData(DeviceUnlockResult.NotMatched)]
    public void Giving_up_the_phones_code_goes_back_to_the_passcode(DeviceUnlockResult result)
    {
        var flow = new LockFlow(OnlyPasscode, Phone());
        flow.ForgotPasscode();

        Assert.False(flow.PhoneCodeAnswered(result));
        Assert.Equal(LockDoor.Passcode, flow.Door);
        Assert.False(flow.Forgot);
    }

    [Theory]
    [MemberData(nameof(EveryBrokenBox))]
    public void A_broken_box_for_the_phones_code_falls_back_to_the_sum(DeviceUnlockResult result)
    {
        var forgotten = new LockFlow(OnlyPasscode, Phone());
        forgotten.ForgotPasscode();
        var onlyFace = new LockFlow(OnlyFace, Phone(saved: false));

        Assert.False(forgotten.PhoneCodeAnswered(result));
        Assert.False(onlyFace.PhoneCodeAnswered(result));

        Assert.Equal(LockDoor.Sum, forgotten.Door);
        Assert.True(forgotten.Forgot); // the sum then leads to a new passcode, as with no phone code
        Assert.Equal(LockDoor.Sum, onlyFace.Door);
    }

    [Theory]
    [InlineData(DeviceUnlockPlatform.Android, 3)] // timed out
    [InlineData(DeviceUnlockPlatform.Android, 5)] // the screen locked, or another ask was pending
    [InlineData(DeviceUnlockPlatform.Ios, -1003)] // the box left alone
    public void An_interrupted_code_box_keeps_the_passcode_screen(DeviceUnlockPlatform platform, int code)
    {
        DeviceUnlockResult result = platform == DeviceUnlockPlatform.Android ? DeviceUnlockRules.FromAndroidError(code) : DeviceUnlockRules.FromAppleError(code);
        var flow = new LockFlow(OnlyPasscode, Phone());
        flow.ForgotPasscode();

        Assert.False(flow.PhoneCodeAnswered(result));
        Assert.Equal(LockDoor.Passcode, flow.Door);
        Assert.False(flow.Forgot);
    }

    [Fact]
    public void A_locked_out_code_box_does_not_offer_the_sum_while_the_phone_has_a_code()
    {
        var forgotten = new LockFlow(OnlyPasscode, Phone());
        forgotten.ForgotPasscode();
        var onlyFace = new LockFlow(OnlyFace, Phone(saved: false));

        Assert.False(forgotten.PhoneCodeAnswered(DeviceUnlockResult.LockedOut));
        Assert.False(onlyFace.PhoneCodeAnswered(DeviceUnlockResult.LockedOut));

        Assert.Equal(LockDoor.Passcode, forgotten.Door);
        Assert.False(forgotten.Forgot); // a right sum must not lead to a new passcode
        Assert.Equal(LockDoor.PhoneCode, onlyFace.Door);
    }

    [Fact]
    public void A_lockout_with_no_phone_code_offers_the_sum()
    {
        var flow = new LockFlow(OnlyPasscode, Phone(hasCode: false));

        flow.PhoneCodeAnswered(DeviceUnlockResult.LockedOut);

        Assert.Equal(LockDoor.Sum, flow.Door);
    }

    [Fact]
    public void Giving_up_the_phones_code_as_the_last_way_can_be_asked_again()
    {
        var flow = new LockFlow(OnlyFace, Phone(saved: false));

        flow.PhoneCodeAnswered(DeviceUnlockResult.Cancelled);

        Assert.Equal(LockDoor.PhoneCode, flow.Door);
    }

    [Fact]
    public void Choosing_another_way_ends_a_forgotten_passcode_that_was_not_finished()
    {
        var flow = new LockFlow(LockWays.AllOn, Phone(hasCode: false));
        flow.ForgotPasscode();

        flow.Open(LockDoor.Passcode);

        Assert.False(flow.Forgot);
    }

    [Theory]
    [InlineData(DeviceUnlockResult.Cancelled, false)]
    [InlineData(DeviceUnlockResult.NotMatched, false)]
    [InlineData(DeviceUnlockResult.LockedOut, false)] // the box takes the PIN, and a lockout ends by itself
    [InlineData(DeviceUnlockResult.NotAvailable, true)]
    [InlineData(DeviceUnlockResult.Error, true)]
    public void Windows_hello_takes_the_pin_in_its_own_box_so_only_a_broken_box_offers_the_sum(DeviceUnlockResult result, bool sum)
    {
        var hello = new LockPhone(new DeviceUnlockState(true, BiometricName.WindowsHello, true), true, false);
        var flow = new LockFlow(OnlyFace, hello);

        flow.FaceAnswered(result);

        Assert.Equal(sum ? [LockDoor.Sum] : [], flow.Others);
    }

    [Fact]
    public void Skipping_the_new_passcode_turns_it_off_and_leaves_the_sum_if_it_was_the_only_way()
    {
        Assert.Equal(LockWays.SumOnly, LockFlow.AfterReset(OnlyPasscode, made: false));
        Assert.Equal([LockWay.Face, LockWay.Sum], LockFlow.AfterReset(LockWays.AllOn, made: false).On);
        Assert.Equal(OnlyPasscode, LockFlow.AfterReset(OnlyPasscode, made: true));
    }

    // Every mix of ways, every state of the phone and every way a box can end: whatever is pressed, the lock always shows something a grown-up can use.
    [Fact]
    public void Nobody_is_ever_locked_out()
    {
        foreach (LockWays? ways in EveryWays())
        {
            foreach (LockPhone phone in EveryPhone())
            {
                foreach (DeviceUnlockResult result in Enum.GetValues<DeviceUnlockResult>())
                {
                    Assert.True(EndsAtAnOpenDoor(new LockFlow(ways, phone), phone, result), $"{ways} {phone} {result}");
                }
            }
        }
    }

    [Fact]
    public async Task A_phone_that_throws_at_every_question_leaves_the_hold_and_the_sum()
    {
        LockPhone phone = await LockPhoneReader.ReadAsync(LockWays.AllOn, new ThrowingUnlock(), () => throw new InvalidOperationException("store"), LockPhoneReader.Limit);

        var flow = new LockFlow(OnlyPasscode, phone);

        Assert.Equal(DeviceUnlockState.Nothing, phone.State);
        Assert.False(phone.PasscodeWorks);
        Assert.Equal(LockDoor.Sum, flow.Door);
    }

    [Fact]
    public async Task A_phone_that_never_answers_leaves_the_hold_and_the_sum()
    {
        LockPhone phone = await LockPhoneReader.ReadAsync(LockWays.AllOn, new SilentUnlock(), () => new TaskCompletionSource<bool>().Task, TimeSpan.FromMilliseconds(20));

        Assert.Equal(LockDoor.Sum, new LockFlow(LockWays.AllOn, phone).Door);
    }

    [Fact]
    public async Task A_change_that_cannot_be_read_is_not_trusted()
    {
        LockPhone phone = await LockPhoneReader.ReadAsync(LockWays.AllOn, new ThrowingUnlock(), () => Task.FromResult(true), LockPhoneReader.Limit);

        Assert.True(phone.FaceChanged);
    }

    [Fact]
    public async Task Ways_that_are_off_are_not_read()
    {
        LockPhone phone = await LockPhoneReader.ReadAsync(LockWays.SumOnly, new ThrowingUnlock(), () => throw new InvalidOperationException("must not be asked"), LockPhoneReader.Limit);

        Assert.False(phone.FaceChanged);
    }

    [Fact]
    public async Task A_box_that_throws_is_an_error()
    {
        Assert.Equal(DeviceUnlockResult.Error, await LockPhoneReader.AskAsync(new ThrowingUnlock().AskBiometricAsync));
        Assert.Equal(DeviceUnlockResult.Error, await LockPhoneReader.AskAsync(() => new ThrowingUnlock().AskPhoneCodeAsync()));
    }

    [Fact]
    public void Every_way_has_its_word_for_the_counts()
    {
        Assert.Equal(["face", "passcode", "sum", "phone_code"], Enum.GetValues<LockDoor>().Select(LockDoors.NameOf));
    }

    private static bool EndsAtAnOpenDoor(LockFlow flow, LockPhone phone, DeviceUnlockResult result)
    {
        for (int step = 0; step < 4; step++)
        {
            switch (flow.Door)
            {
                case LockDoor.Sum:
                    return true;
                case LockDoor.Passcode when !phone.PasscodeWorks:
                    return false;
                case LockDoor.Passcode:
                    LockDoor proof = flow.ForgotPasscode(); // the hardest case: the grown-up does not know it
                    if (proof == LockDoor.PhoneCode && (flow.PhoneCodeAnswered(result) || IsAskedAgain(result, phone)))
                    {
                        return true; // right, or asked again
                    }

                    break;
                case LockDoor.Face when flow.FaceAnswered(result):
                    return true;
                case LockDoor.Face:
                    if (flow.Others.Count == 0)
                    {
                        return phone.State.Name == BiometricName.WindowsHello && IsAskedAgain(result, phone); // its box takes the PIN and can be asked again
                    }

                    flow.Open(flow.Others[0]);
                    break;
                default:
                    if (flow.PhoneCodeAnswered(result) || IsAskedAgain(result, phone))
                    {
                        return phone.State.PhoneHasCode;
                    }

                    break;
            }
        }

        return false;
    }

    // Given up, or locked out for a while on a phone with a code: the same box is asked again.
    private static bool IsAskedAgain(DeviceUnlockResult result, LockPhone phone) =>
        result is DeviceUnlockResult.Cancelled or DeviceUnlockResult.NotMatched || (result == DeviceUnlockResult.LockedOut && phone.State.PhoneHasCode);

    private static IEnumerable<LockWays?> EveryWays()
    {
        yield return null;
        for (int mix = 0; mix < 8; mix++)
        {
            foreach (LockWay standard in Enum.GetValues<LockWay>())
            {
                yield return LockWays.Of((mix & 1) != 0, (mix & 2) != 0, (mix & 4) != 0, standard);
            }
        }
    }

    private static IEnumerable<LockPhone> EveryPhone()
    {
        foreach (BiometricName name in new[] { BiometricName.FaceId, BiometricName.FaceOrFingerprint, BiometricName.WindowsHello })
        {
            for (int mix = 0; mix < 16; mix++)
            {
                bool saved = (mix & 1) != 0;
                yield return new LockPhone(new DeviceUnlockState(saved, saved ? name : BiometricName.None, (mix & 2) != 0), (mix & 4) != 0, (mix & 8) != 0);
            }
        }
    }

    private static LockPhone Phone(bool saved = true, bool hasCode = true, bool passcode = true, bool changed = false) =>
        new(new DeviceUnlockState(saved, saved ? BiometricName.FaceId : BiometricName.None, hasCode), passcode, changed);

    private sealed class ThrowingUnlock : IDeviceUnlock
    {
        public Task<DeviceUnlockState> GetStateAsync() => throw new InvalidOperationException("phone");

        public Task<DeviceUnlockResult> AskBiometricAsync() => throw new InvalidOperationException("phone");

        public Task<DeviceUnlockResult> AskPhoneCodeAsync(bool newPasscode = false) => throw new InvalidOperationException("phone");

        public Task<bool> ChangedSinceTrustedAsync() => throw new InvalidOperationException("phone");

        public Task TrustCurrentAsync() => throw new InvalidOperationException("phone");
    }

    private sealed class SilentUnlock : IDeviceUnlock
    {
        public Task<DeviceUnlockState> GetStateAsync() => new TaskCompletionSource<DeviceUnlockState>().Task;

        public Task<DeviceUnlockResult> AskBiometricAsync() => new TaskCompletionSource<DeviceUnlockResult>().Task;

        public Task<DeviceUnlockResult> AskPhoneCodeAsync(bool newPasscode = false) => new TaskCompletionSource<DeviceUnlockResult>().Task;

        public Task<bool> ChangedSinceTrustedAsync() => new TaskCompletionSource<bool>().Task;

        public Task TrustCurrentAsync() => new TaskCompletionSource().Task;
    }
}
