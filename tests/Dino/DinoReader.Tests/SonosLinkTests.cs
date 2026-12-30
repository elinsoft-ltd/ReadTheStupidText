using System.Text.Json;
using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

// Slice 438: the pure part of linking a Sonos home to Dino.
public class SonosLinkTests
{
    private const string Code = "0123456789abcdef0123456789abcdef";

    [Theory]
    [InlineData("dinoreader://sonos-link?code=0123456789abcdef0123456789abcdef")]
    [InlineData("dinoreader://sonos-link?x=1&code=0123456789abcdef0123456789abcdef")]
    [InlineData("https://dinoreader.sirous.uk/dino/sonos-link.html?code=0123456789abcdef0123456789abcdef")]
    [InlineData("https://dino.elinsoft.co.uk/dino/sonos-link.html?code=0123456789abcdef0123456789abcdef")] // Slice 479 A4: the Elinsoft host Sonos gets now
    public void CodeOf_ReadsTheCodeFromAnAppLinkOrTheSitePage(string link) => Assert.Equal(Code, SonosLink.CodeOf(link));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not a link")]
    [InlineData("dinoreader://sonos-link")]
    [InlineData("dinoreader://sonos-link?code=SHORT")]
    [InlineData("dinoreader://sonos-link?code=0123456789ABCDEF0123456789ABCDEF")]
    [InlineData("dinoreader://sonos-link?code=0123456789abcdef0123456789abcdeg")]
    [InlineData("dinoreader://open-book?code=0123456789abcdef0123456789abcdef")]
    [InlineData("other://sonos-link?code=0123456789abcdef0123456789abcdef")]
    [InlineData("https://evil.example/dino/sonos-link.html?code=0123456789abcdef0123456789abcdef")]
    [InlineData("https://evil.example/sonos-link?code=0123456789abcdef0123456789abcdef")]
    [InlineData("http://dinoreader.sirous.uk/dino/sonos-link.html?code=0123456789abcdef0123456789abcdef")]
    [InlineData("http://dino.elinsoft.co.uk/dino/sonos-link.html?code=0123456789abcdef0123456789abcdef")]
    [InlineData("https://dino.elinsoft.co.uk.evil.example/dino/sonos-link.html?code=0123456789abcdef0123456789abcdef")]
    public void CodeOf_RefusesAnythingElse(string? link) => Assert.Null(SonosLink.CodeOf(link));

    [Theory]
    [InlineData("fa", "fa")]
    [InlineData("fa-IR", "fa")]
    [InlineData("pt-BR", "pt")]
    [InlineData("xx", "en")]
    [InlineData(null, "en")]
    public void LanguagesFor_PutsTheReadingLanguageFirstAndKeepsEveryLanguageOnce(string? reading, string expectedFirst)
    {
        IReadOnlyList<string> languages = SonosLink.LanguagesFor(reading);
        Assert.Equal(expectedFirst, languages[0]);
        Assert.Equal(UiLanguage.Supported.Count, languages.Count);
        Assert.Equal(UiLanguage.Supported.OrderBy(c => c), languages.OrderBy(c => c));
    }

    [Theory]
    [InlineData("{\"callback\":\"sonos://x\",\"proofStored\":true}", true)]
    [InlineData("{\"callback\":\"sonos://x\",\"proofStored\":false}", false)]
    [InlineData("{\"callback\":\"sonos://x\"}", false)]
    [InlineData("{\"proofStored\":\"true\"}", false)]
    [InlineData("not json", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void ProofStoredOf_IsTrueOnlyWhenTheWorkerSaysItKeptTheProof(string? json, bool expected) => Assert.Equal(expected, SonosLink.ProofStoredOf(json));

    [Theory]
    [InlineData("{\"callback\":\"sonos://x\",\"claimStored\":true}", true)]
    [InlineData("{\"callback\":\"sonos://x\",\"claimStored\":false}", false)]
    [InlineData("{\"callback\":\"sonos://x\"}", false)]
    [InlineData("not json", false)]
    [InlineData(null, false)]
    public void ClaimStoredOf_IsTrueOnlyWhenTheWorkerSaysItKeptTheClaim(string? json, bool expected) => Assert.Equal(expected, SonosLink.ClaimStoredOf(json));

    [Fact]
    public void ConfirmBody_CarriesTheOperationCodeAndLanguage_AndTheProofOnlyWhenThereIsOne()
    {
        using JsonDocument plain = JsonDocument.Parse(SonosLink.ConfirmBody(Code, "fa"));
        Assert.Equal("confirm", plain.RootElement.GetProperty("op").GetString());
        Assert.Equal(Code, plain.RootElement.GetProperty("code").GetString());
        Assert.Equal("fa", plain.RootElement.GetProperty("language").GetString());
        Assert.False(plain.RootElement.TryGetProperty("proof", out _));

        using JsonDocument proved = JsonDocument.Parse(SonosLink.ConfirmBody(Code, "fa", "proof-123456"));
        Assert.Equal("proof-123456", proved.RootElement.GetProperty("proof").GetString());
    }

    [Fact]
    public void ConfirmBody_CarriesTheAppVersionOnlyWhenThereIsOne()
    {
        using JsonDocument with = JsonDocument.Parse(SonosLink.ConfirmBody(Code, "en", null, null, "1.2.3"));
        Assert.Equal("1.2.3", with.RootElement.GetProperty("version").GetString());
        using JsonDocument without = JsonDocument.Parse(SonosLink.ConfirmBody(Code, "en"));
        Assert.False(without.RootElement.TryGetProperty("version", out _));
    }

    [Theory]
    [InlineData("{\"callback\":\"sonos://sonos.com/applink?state=S&code=abc\"}", "sonos://sonos.com/applink?state=S&code=abc")]
    [InlineData("{\"callback\":\"sonos-app://x?state=S\"}", "sonos-app://x?state=S")]
    [InlineData("{\"callback\":\"https://play.sonos.com/cb?state=S\"}", "https://play.sonos.com/cb?state=S")]
    public void CallbackOf_ReturnsSonosAddresses(string json, string expected) => Assert.Equal(new Uri(expected), SonosLink.CallbackOf(json));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("{\"callback\":5}")]
    [InlineData("{\"callback\":\"https://evil.example/?state=S\"}")]
    [InlineData("{\"callback\":\"https://sonos.com.evil.example/\"}")]
    [InlineData("{\"callback\":\"http://sonos.com/x\"}")]
    [InlineData("{\"callback\":\"javascript:alert(1)\"}")]
    [InlineData("{\"callback\":\"file:///etc/passwd\"}")]
    [InlineData("{\"callback\":\"relative/path\"}")]
    public void CallbackOf_RefusesAnythingThatIsNotSonos(string? json) => Assert.Null(SonosLink.CallbackOf(json));

    // Slice 766 item 4: made-up ids. The state is decoded exactly once: an encoded plus is a plus, a plain plus stays one, and a part Sonos encoded twice keeps its inner encoding.
    [Theory]
    [InlineData("sid%3D1%26hhid%3Dabc%26callbackPath%3D%2FaddAccount", "sid=1&hhid=abc&callbackPath=/addAccount")]
    [InlineData("a%2Bb", "a+b")]
    [InlineData("a+b", "a+b")]
    [InlineData("a%252Bb%2526c%253D", "a%2Bb%26c%3D")]
    [InlineData("a=b", "a=b")]
    public void HandBackOf_SplitsTheCallbackAndDecodesTheStateOnce(string sent, string state)
    {
        var expected = new SonosHandBack("/addAccount", Code, state);
        Assert.Equal(expected, SonosLink.HandBackOf(new Uri($"sonos-2://x-callback-url/addAccount?state={sent}&code={Code}")));
        Assert.Equal(expected, SonosLink.HandBackOf(new Uri($"sonos-2://x-callback-url/addAccount?code={Code}&x=1&state={sent}")));
    }

    // Slice 766 item 6: the address the Worker's confirm returns is the callback's own address with exactly code and state (state decoded once, encoded once).
    [Theory]
    [InlineData("sonos-2://x-callback-url/addAccount?code=00000000000000000000000000000000&state=sid%3D1%26hhid%3Dh1%26callbackPath%3D%2FaddAccount", "/addAccount", "sid=1&hhid=h1&callbackPath=/addAccount")] // iOS
    [InlineData("sonos://sonos.com/applink?code=00000000000000000000000000000000&state=sid%3D2%26callbackPath%3D%2FaddAccount%26x%3Da", "/applink", "sid=2&callbackPath=/addAccount&x=a")] // Android
    [InlineData("sonos-2://x-callback-url/addAccount?code=00000000000000000000000000000000&state=sid%3D1%26hhid%3Dh%2B1%2525x%2520y%3D%3D", "/addAccount", "sid=1&hhid=h+1%25x%20y==")] // encoded separators, percent, plus, space
    public void HandBackOf_ReadsTheAddressTheWorkerReturns(string address, string path, string state)
    {
        Assert.Equal(new SonosHandBack(path, "00000000000000000000000000000000", state), SonosLink.HandBackOf(new Uri(address)));
    }

    [Theory]
    [InlineData("sonos-2://x-callback-url/addAccount?code=00000000000000000000000000000000&state=sid%3D1%26hhid%3Dh1")]
    [InlineData("sonos-2://x-callback-url/addAccount?code=00000000000000000000000000000000&state=sid%3D1%26hhid%3Dh%2B1%2525x%2520y%3D%3D")]
    public void CallbackOf_KeepsTheAddressTheWorkerReturnsAsItIs(string address)
    {
        Uri? callback = SonosLink.CallbackOf($"{{\"callback\":\"{address}\",\"proofStored\":false}}");

        Assert.Equal(address, callback?.OriginalString);
    }

    [Theory]
    [InlineData("sonos-2://x-callback-url/addAccount?state=S")]
    [InlineData("sonos-2://x-callback-url/addAccount?state=S&code=")]
    [InlineData("sonos-2://x-callback-url/addAccount?code=abc")]
    [InlineData("sonos-2://x-callback-url/addAccount?state=&code=abc")]
    [InlineData("sonos-2://x-callback-url/addAccount")]
    [InlineData("sonos-2://x-callback-url?state=S&code=abc")]
    [InlineData("sonos-2://x-callback-url/?state=S&code=abc")]
    public void HandBackOf_IsNothingWhenAValueIsMissing(string callback) => Assert.Null(SonosLink.HandBackOf(new Uri(callback)));

    [Theory]
    [InlineData("com.sonos.acr2", true)]
    [InlineData("com.sonos.dinotest", true)]
    [InlineData("com.sonosfake.app", false)]
    [InlineData("com.android.chrome", false)]
    [InlineData(null, false)]
    public void IsSonosApp_IsTrueOnlyForASonosPackage(string? package, bool expected) => Assert.Equal(expected, SonosLink.IsSonosApp(package));

    // Slice 771 part C: the three store answers kept apart.
    [Theory]
    [InlineData(true, SubscriptionState.Active, true, SonosPlanAnswer.Plus)]
    [InlineData(true, SubscriptionState.Trial, true, SonosPlanAnswer.Plus)]
    [InlineData(true, SubscriptionState.InGrace, true, SonosPlanAnswer.Plus)]
    [InlineData(true, SubscriptionState.Active, false, SonosPlanAnswer.NotKnown)] // a running plan whose proof is not in yet is never sent without it, and never "no Plus"
    [InlineData(true, SubscriptionState.Expired, false, SonosPlanAnswer.NoPlus)]
    [InlineData(true, SubscriptionState.Unknown, false, SonosPlanAnswer.NoPlus)] // iOS: nothing at all is an answer inside a reached read
    [InlineData(false, SubscriptionState.Expired, false, SonosPlanAnswer.NotKnown)] // not reached: a stale "ended" is not an answer
    [InlineData(false, SubscriptionState.Active, true, SonosPlanAnswer.NotKnown)]
    public void PlanAnswerOf_KeepsRunningNoPlanAndNotKnownApart(bool reached, SubscriptionState state, bool hasProof, SonosPlanAnswer expected) =>
        Assert.Equal(expected, SonosPlus.AnswerOf(reached, state, hasProof));

    [Fact]
    public void PlanAnswerOf_ARead_ThatEndedWithPricesBeforeOwnershipWasKnown_IsNotKnown_NeverNoPlus() =>
        Assert.Equal(SonosPlanAnswer.NotKnown, SonosPlus.AnswerOf(reached: true, state: null, hasProof: false));

    [Theory]
    [InlineData(true, SonosPlanAnswer.Plus, SonosConnectStep.Send)]
    [InlineData(true, SonosPlanAnswer.NoPlus, SonosConnectStep.OfferPlus)]
    [InlineData(true, SonosPlanAnswer.NotKnown, SonosConnectStep.TryAgain)]
    [InlineData(false, SonosPlanAnswer.NoPlus, SonosConnectStep.Send)] // paid books off: everything is free, as today
    [InlineData(false, SonosPlanAnswer.NotKnown, SonosConnectStep.Send)]
    public void StepFor_OnlyAKnownRunningPlanSendsWhilePaidBooksAreOn(bool paidBooksOn, SonosPlanAnswer answer, SonosConnectStep expected) =>
        Assert.Equal(expected, SonosPlus.StepFor(paidBooksOn, answer));

    [Theory]
    [InlineData(false, false, true)] // the config is not read yet: counts as on
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    public void PaidBooksOn_IsOffOnlyWhenTheConfigIsKnownAndSaysOff(bool known, bool enabled, bool expected) => Assert.Equal(expected, SonosPlus.PaidBooksOn(known, enabled));

    private const string Callback = "sonos-2://x-callback-url/addAccount?state=S&code=abc";

    [Theory]
    [InlineData(200, "{\"callback\":\"" + Callback + "\"}", SonosConnectAnswer.Linked)]
    [InlineData(200, "{}", SonosConnectAnswer.Failed)]
    [InlineData(200, "{\"callback\":\"https://evil.example/x\"}", SonosConnectAnswer.Failed)]
    [InlineData(404, "{\"error\":\"unknown_link\"}", SonosConnectAnswer.Expired)]
    [InlineData(403, "{\"error\":\"plus_needed\"}", SonosConnectAnswer.PlusNeeded)]
    [InlineData(403, "{\"error\":\"subscription_inactive\"}", SonosConnectAnswer.PlusNeeded)]
    [InlineData(429, "", SonosConnectAnswer.StoreBusy)]
    [InlineData(503, "", SonosConnectAnswer.StoreBusy)]
    [InlineData(400, "{\"error\":\"bad_request\"}", SonosConnectAnswer.Failed)] // no resend without the proof any more: a refused proof is shown, never linked around
    [InlineData(500, "", SonosConnectAnswer.Failed)]
    [InlineData(null, "HttpRequestException", SonosConnectAnswer.Failed)]
    public void ConnectAnswerOf_MapsTheWorkersAnswer(int? status, string body, SonosConnectAnswer expected) => Assert.Equal(expected, SonosPlus.AnswerOf(status, body));

    [Fact]
    public void DatesOf_ReadsBothDates_AnOldWorkerAnswerHasNone_AndJunkIsNoDate()
    {
        SonosConnectDates both = SonosPlus.DatesOf("{\"callback\":\"x\",\"planEndsAt\":\"2027-01-22T10:00:00.000Z\",\"nextReconnectAt\":\"2027-03-30T08:00:00.000Z\"}");
        Assert.Equal(new DateTimeOffset(2027, 1, 22, 10, 0, 0, TimeSpan.Zero), both.PlanEndsAt);
        Assert.Equal(new DateTimeOffset(2027, 3, 30, 8, 0, 0, TimeSpan.Zero), both.NextReconnectAt);

        Assert.Equal(new SonosConnectDates(null, null), SonosPlus.DatesOf("{\"callback\":\"x\"}"));
        Assert.Equal(new SonosConnectDates(null, null), SonosPlus.DatesOf("{\"planEndsAt\":5,\"nextReconnectAt\":\"soon\"}"));
        Assert.Equal(new SonosConnectDates(null, null), SonosPlus.DatesOf("not json"));
        Assert.Equal(new SonosConnectDates(null, null), SonosPlus.DatesOf(null));
        Assert.Null(SonosPlus.DatesOf("{\"nextReconnectAt\":\"2027-03-30T08:00:00Z\"}").PlanEndsAt); // the Worker leaves the plan's end out when the store gave none
    }

    [Fact]
    public void ReconnectToKeep_NeverMakesUpADate()
    {
        DateTimeOffset old = new(2027, 2, 1, 0, 0, 0, TimeSpan.Zero);
        DateTimeOffset fresh = new(2027, 5, 1, 0, 0, 0, TimeSpan.Zero);
        Assert.Equal(fresh, SonosPlus.ReconnectToKeep(new SonosConnectDates(null, fresh), old));
        Assert.Equal(old, SonosPlus.ReconnectToKeep(new SonosConnectDates(null, null), old));
        Assert.Null(SonosPlus.ReconnectToKeep(new SonosConnectDates(null, null), null));
        Assert.Equal(fresh, SonosPlus.ParseDate(SonosPlus.DateText(fresh)));
        Assert.True(SonosPlus.ReconnectDue(old, fresh));
        Assert.False(SonosPlus.ReconnectDue(fresh, old));
        Assert.False(SonosPlus.ReconnectDue(null, fresh));
    }

    // Days left are calendar days of the device's own zone: across midnight, in a zone ahead of UTC and on the last day.
    [Fact]
    public void TimeLeftOf_CountsCalendarDaysInTheDevicesZone()
    {
        TimeZoneInfo plus13 = TimeZoneInfo.CreateCustomTimeZone("plus13", TimeSpan.FromHours(13), "plus13", "plus13");
        DateTimeOffset now = new(2027, 1, 1, 23, 50, 0, TimeSpan.Zero); // already 2 January 12:50 in +13

        SonosTimeLeft left = SonosPlus.TimeLeftOf(new DateTimeOffset(2027, 1, 22, 10, 0, 0, TimeSpan.Zero), true, now, plus13); // 22 January 23:00 in +13
        Assert.Equal(SonosTimeLeftKind.Days, left.Kind);
        Assert.Equal(20, left.Days);
        Assert.True(left.Renews);

        SonosTimeLeft utc = SonosPlus.TimeLeftOf(new DateTimeOffset(2027, 1, 22, 10, 0, 0, TimeSpan.Zero), false, now, TimeZoneInfo.Utc);
        Assert.Equal(21, utc.Days);
        Assert.False(utc.Renews);
    }

    [Fact]
    public void TimeLeftOf_JustAfterMidnightTheNextDayIsOneDay_AndAPlanEndingLaterTodayIsEndsToday_NeverZeroDays()
    {
        DateTimeOffset beforeMidnight = new(2027, 1, 1, 23, 50, 0, TimeSpan.Zero);
        Assert.Equal(1, SonosPlus.TimeLeftOf(new DateTimeOffset(2027, 1, 2, 0, 30, 0, TimeSpan.Zero), false, beforeMidnight, TimeZoneInfo.Utc).Days);

        SonosTimeLeft today = SonosPlus.TimeLeftOf(new DateTimeOffset(2027, 1, 1, 23, 59, 0, TimeSpan.Zero), true, new DateTimeOffset(2027, 1, 1, 9, 0, 0, TimeSpan.Zero), TimeZoneInfo.Utc);
        Assert.Equal(SonosTimeLeftKind.EndsToday, today.Kind);
        Assert.Equal(0, today.Days);
    }

    [Fact]
    public void TimeLeftOf_NoEndOrAnEndAlreadyPastShowsNothing()
    {
        DateTimeOffset now = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);
        Assert.Equal(SonosTimeLeft.None, SonosPlus.TimeLeftOf(null, true, now, TimeZoneInfo.Utc));
        Assert.Equal(SonosTimeLeft.None, SonosPlus.TimeLeftOf(now, true, now, TimeZoneInfo.Utc));
        Assert.Equal(SonosTimeLeft.None, SonosPlus.TimeLeftOf(now.AddMinutes(-5), true, now, TimeZoneInfo.Utc));
    }

    [Fact]
    public void PlanRead_RenewsOnlyWhenTheStoreCardSaysSo()
    {
        Assert.True(new SonosPlanRead(SonosPlanAnswer.Plus, "p", DateTimeOffset.UtcNow, SubscriptionStateLine.RenewsYearly).Renews);
        Assert.True(new SonosPlanRead(SonosPlanAnswer.Plus, "p", DateTimeOffset.UtcNow, SubscriptionStateLine.RenewsMonthly).Renews);
        Assert.False(new SonosPlanRead(SonosPlanAnswer.Plus, "p", DateTimeOffset.UtcNow, SubscriptionStateLine.Trial).Renews);
        Assert.False(SonosPlanRead.Unknown.Renews);
        Assert.Equal(SonosPlanAnswer.NotKnown, SonosPlanRead.Unknown.Answer);
    }
}
