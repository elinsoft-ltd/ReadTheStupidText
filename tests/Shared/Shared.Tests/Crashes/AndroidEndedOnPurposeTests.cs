using Sirous.Reading.Application.Crashes;
using Xunit;

namespace ReadTheStupidText.Tests.Crashes;

/// <summary>Slice 840 A: which Android exit reasons are a person or the system ending the app on purpose, so no unclean-exit report is made.</summary>
public sealed class AndroidEndedOnPurposeTests
{
    [Theory]
    [InlineData(8)]  // PermissionChange
    [InlineData(10)] // UserRequested
    [InlineData(11)] // UserStopped (force stop)
    [InlineData(15)] // PackageStateChange
    [InlineData(16)] // PackageUpdated
    public void A_reason_a_person_or_the_system_chose_is_on_purpose(int reason) => Assert.True(CrashReportBuilder.AndroidEndedOnPurpose(reason));

    [Theory]
    [InlineData(0)]  // Unknown
    [InlineData(1)]  // ExitSelf
    [InlineData(2)]  // Signaled
    [InlineData(3)]  // LowMemory
    [InlineData(4)]  // Crash
    [InlineData(5)]  // CrashNative
    [InlineData(6)]  // Anr
    [InlineData(7)]  // InitializationFailure
    [InlineData(9)]  // ExcessiveResourceUsage
    [InlineData(12)] // DependencyDied
    [InlineData(13)] // Other
    [InlineData(14)] // Freezer
    [InlineData(99)] // unknown code
    public void Any_other_reason_is_still_reported(int reason) => Assert.False(CrashReportBuilder.AndroidEndedOnPurpose(reason));
}
