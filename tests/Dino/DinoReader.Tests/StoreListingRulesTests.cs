using DinoReader.Core;
using Sirous.Reading.Application.Usage;

namespace DinoReader.Tests;

/// <summary>Slice 555: the listing's retry policy and the reason a failed store call reports, every branch.</summary>
public class StoreListingRulesTests
{
    [Theory]
    [InlineData(false, true, true, true)] // unreachable and retryable: waited through
    [InlineData(true, true, true, false)] // the Worker's own refusal fails the same way every time
    [InlineData(false, false, true, false)] // the store answered (a bad body, a full disk)
    [InlineData(false, true, false, false)] // a 4xx
    [InlineData(true, false, false, false)]
    public void IsTransient_NeedsUnreachableAndRetryableAndNoRefusal(bool refusal, bool unreachable, bool retryable, bool expected) =>
        Assert.Equal(expected, StoreListingRules.IsTransient(refusal, unreachable, retryable));

    [Theory]
    [InlineData(true, true, true, true)]
    [InlineData(false, true, true, false)] // the list loaded
    [InlineData(true, false, false, false)] // offline with no exception to blame
    [InlineData(true, true, false, false)] // a failure that will not pass
    public void ShouldRetry_OnlyAnOfflineAttemptWithATransientFailure(bool offline, bool hasFailure, bool transient, bool expected) =>
        Assert.Equal(expected, StoreListingRules.ShouldRetry(offline, hasFailure, transient));

    [Fact]
    public void ReportReason_ARefusalReportsItsOwnReason()
    {
        Assert.Equal(FallbackReason.PurchaseNotValid, StoreListingRules.ReportReason(true, true, true, StoreCause.Timeout));
        Assert.Equal(FallbackReason.DownloadRefused, StoreListingRules.ReportReason(true, false, false, StoreCause.Other));
    }

    [Fact]
    public void ReportReason_AnUnreachableStoreReportsItsCause()
    {
        Assert.Equal(FallbackReason.StoreTimeout, StoreListingRules.ReportReason(false, false, true, StoreCause.Timeout));
        Assert.Equal(FallbackReason.StoreDns, StoreListingRules.ReportReason(false, false, true, StoreCause.Dns));
    }

    [Fact]
    public void ReportReason_AnythingElseIsStoreFailed() =>
        Assert.Equal(FallbackReason.StoreFailed, StoreListingRules.ReportReason(false, false, false, StoreCause.Timeout));

    [Fact]
    public void FirstRunFailure_PrefetchIsSilent_PickerReportsOncePerSession()
    {
        Assert.Equal(FirstRunFailureOutcome.Silent, StoreListingRules.FirstRunFailure(false, true));
        Assert.Equal(FirstRunFailureOutcome.Silent, StoreListingRules.FirstRunFailure(false, false));
        Assert.Equal(FirstRunFailureOutcome.Reported, StoreListingRules.FirstRunFailure(true, true));
        Assert.Equal(FirstRunFailureOutcome.Suppressed, StoreListingRules.FirstRunFailure(true, false));
    }

    [Fact]
    public void OutcomeWord_IsTheLogWordADeviceCheckReads()
    {
        Assert.Equal("silent", StoreListingRules.OutcomeWord(FirstRunFailureOutcome.Silent));
        Assert.Equal("reported", StoreListingRules.OutcomeWord(FirstRunFailureOutcome.Reported));
        Assert.Equal("suppressed", StoreListingRules.OutcomeWord(FirstRunFailureOutcome.Suppressed));
    }

    [Fact]
    public void WantedPacks_AreTheListingsPacksForTheFamilyLanguagesOnly()
    {
        StoreItem item = new("a", "A", "en", 1, 1, 5, 3, null, "https://x/a", Audio: new Dictionary<string, AudioPackInfo> { ["en"] = CurrentReader.Pack(1, 10, "u"), ["fr"] = CurrentReader.Pack(1, 10, "u"), ["fa"] = CurrentReader.Pack(1, 10, "u") });

        Assert.Equal(["fr"], AudioPackDue.For(item, ["fr", "de"]).Select(d => d.Language)); // the same call StoreClient.WantedPacks makes (Slice 267 owns its cases)
    }
}
