using System.Globalization;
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

    // Slice 771 G1: "Reauthorize account" gives no state; the result is still returned, without one.
    [Theory]
    [InlineData("sonos-2://x-callback-url/reauth?code=abc")]
    [InlineData("sonos-2://x-callback-url/reauth?state=&code=abc")]
    [InlineData("sonos-2://x-callback-url/reauth?code=abc&state=")]
    public void HandBackOf_ACallbackWithNoStateIsHandedBackWithoutOne(string callback) =>
        Assert.Equal(new SonosHandBack("/reauth", "abc", null), SonosLink.HandBackOf(new Uri(callback)));

    [Theory]
    [InlineData("sonos-2://x-callback-url/addAccount?state=S")]
    [InlineData("sonos-2://x-callback-url/addAccount?state=S&code=")]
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

        SonosTimeLeft left = SonosPlus.TimeLeftOf(new DateTimeOffset(2027, 1, 22, 10, 0, 0, TimeSpan.Zero), now, plus13); // 22 January 23:00 in +13
        Assert.Equal(SonosTimeLeftKind.Days, left.Kind);
        Assert.Equal(20, left.Days);

        SonosTimeLeft utc = SonosPlus.TimeLeftOf(new DateTimeOffset(2027, 1, 22, 10, 0, 0, TimeSpan.Zero), now, TimeZoneInfo.Utc);
        Assert.Equal(21, utc.Days);
    }

    [Fact]
    public void TimeLeftOf_JustAfterMidnightTheNextDayIsOneDay_AndAPlanEndingLaterTodayIsEndsToday_NeverZeroDays()
    {
        DateTimeOffset beforeMidnight = new(2027, 1, 1, 23, 50, 0, TimeSpan.Zero);
        Assert.Equal(1, SonosPlus.TimeLeftOf(new DateTimeOffset(2027, 1, 2, 0, 30, 0, TimeSpan.Zero), beforeMidnight, TimeZoneInfo.Utc).Days);

        SonosTimeLeft today = SonosPlus.TimeLeftOf(new DateTimeOffset(2027, 1, 1, 23, 59, 0, TimeSpan.Zero), new DateTimeOffset(2027, 1, 1, 9, 0, 0, TimeSpan.Zero), TimeZoneInfo.Utc);
        Assert.Equal(SonosTimeLeftKind.EndsToday, today.Kind);
        Assert.Equal(0, today.Days);
    }

    [Fact]
    public void TimeLeftOf_NoEndOrAnEndAlreadyPastShowsNothing()
    {
        DateTimeOffset now = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);
        Assert.Equal(SonosTimeLeft.None, SonosPlus.TimeLeftOf(null, now, TimeZoneInfo.Utc));
        Assert.Equal(SonosTimeLeft.None, SonosPlus.TimeLeftOf(now, now, TimeZoneInfo.Utc));
        Assert.Equal(SonosTimeLeft.None, SonosPlus.TimeLeftOf(now.AddMinutes(-5), now, TimeZoneInfo.Utc));
    }

    [Fact]
    public void UnknownPlanRead_IsNotKnownAndHasNoEnd()
    {
        Assert.Equal(SonosPlanAnswer.NotKnown, SonosPlanRead.Unknown.Answer);
        Assert.Null(SonosPlanRead.Unknown.Ends);
    }

    // Slice 771c: the app holds no auto-renew flag, so the time left depends on the end alone: an iPhone plan (monthly or yearly product), an Android plan and a trial read the same on the last day and before it.
    [Theory]
    [InlineData(SubscriptionState.Active, SubscriptionProducts.Monthly)]
    [InlineData(SubscriptionState.Active, SubscriptionProducts.Yearly)]
    [InlineData(SubscriptionState.Active, SubscriptionProducts.Subscription)]
    [InlineData(SubscriptionState.Trial, SubscriptionProducts.Monthly)]
    public void TheTimeLeft_IsTheSameForEveryKindOfPlan(SubscriptionState state, string product)
    {
        DateTimeOffset now = new(2027, 1, 1, 9, 0, 0, TimeSpan.Zero);

        Assert.Equal(new SonosTimeLeft(SonosTimeLeftKind.EndsToday, 0, now.AddHours(5)), TimeLeftFor(state, product, now.AddHours(5), now));
        Assert.Equal(new SonosTimeLeft(SonosTimeLeftKind.Days, 3, now.AddDays(3)), TimeLeftFor(state, product, now.AddDays(3), now));
    }

    private static SonosTimeLeft TimeLeftFor(SubscriptionState state, string product, DateTimeOffset ends, DateTimeOffset now)
    {
        SubscriptionRecord record = new(state, ends, now, product, Confirmed: true, ReadNumber: 1);
        return SonosPlus.TimeLeftOf(EndShown(record, now), now, TimeZoneInfo.Utc);
    }

    // Slice 771c: a plan ending within a day. The Worker confirmed the end, then the page's own device read (no end of its own, as on Android) left it unconfirmed, and the card shows no date for an unconfirmed end that near.
    [Fact]
    public void AnEndConfirmedBeforeTheReadStillShowsOnItsLastDay()
    {
        DateTimeOffset now = new(2027, 1, 1, 9, 0, 0, TimeSpan.Zero);
        DateTimeOffset ends = now.AddHours(5);
        SubscriptionRecord held = new(SubscriptionState.Active, ends, now.AddMinutes(-1), SubscriptionProducts.Monthly, Confirmed: true, ReadNumber: 1);
        SubscriptionRecord? read = DeviceRead(held, null, now);

        Assert.Null(EndShown(read, now));
        Assert.Equal(ends, EndShown(SonosPlus.WithConfirmedEnd(held, read), now));
    }

    // An end the read changed is never carried: a passed one becomes "now", which must not be shown as a date.
    [Fact]
    public void AnEndTheReadChangedIsNotConfirmedByTheEarlierAnswer()
    {
        DateTimeOffset now = new(2027, 1, 1, 9, 0, 0, TimeSpan.Zero);
        SubscriptionRecord passed = new(SubscriptionState.Active, now.AddHours(-1), now.AddHours(-2), SubscriptionProducts.Monthly, Confirmed: true, ReadNumber: 1);
        SubscriptionRecord unconfirmed = passed with { EndsAt = now.AddHours(5), Confirmed = false };

        Assert.False(SonosPlus.WithConfirmedEnd(passed, DeviceRead(passed, null, now))!.Confirmed);
        Assert.False(SonosPlus.WithConfirmedEnd(unconfirmed, DeviceRead(unconfirmed, null, now))!.Confirmed);
        Assert.Null(SonosPlus.WithConfirmedEnd(passed, null));
    }

    // Slice 771c D4: a device read never shortens a known end; only the Worker's answer does, which a real store sends and the pretend one does not.
    [Fact]
    public void AShorterDeviceEndKeepsTheLaterOneUntilTheWorkerAnswers()
    {
        DateTimeOffset now = new(2027, 1, 1, 9, 0, 0, TimeSpan.Zero);
        SubscriptionRecord held = new(SubscriptionState.Active, now.AddDays(30), now, SubscriptionProducts.Monthly, Confirmed: true, ReadNumber: 1);
        SubscriptionRecord read = DeviceRead(held, now.AddDays(23), now)!;

        Assert.Equal(now.AddDays(30), read.EndsAt);
        SubscriptionRecord? answered = SubscriptionAccess.Merge(read, new SubscriptionAnswer.Worker(read.ReadNumber, SubscriptionAccess.WorkerStates.Active, now.AddDays(23)), now);
        Assert.Equal(now.AddDays(23), answered!.EndsAt);
    }

    // Slice 771c D5: minutes= ends the pretend period that soon, else days= (30 when not given), and iOS passes the argument on.
    [Theory]
    [InlineData("23", "", 23 * 24 * 60)]
    [InlineData("", "", 30 * 24 * 60)]
    [InlineData("-1", "", -24 * 60)]
    [InlineData("23", "10", 10)]
    [InlineData("", "-5", -5)]
    public void PretendPeriod_TakesMinutesBeforeDays(string days, string minutes, int expectedMinutes)
    {
        Assert.Equal(TimeSpan.FromMinutes(expectedMinutes), DinoReader.Testing.PurchasesHookPlan.PeriodOf(days, minutes));
        Assert.Contains("minutes", DinoReader.Testing.PurchasesHookPlan.LaunchKeys);
    }

    // Slice 771c D9, D12: dates and counts follow the app language whatever the device's culture is; every date is Gregorian, also where the culture's own calendar is Persian or Hijri. Farsi numbers take the digits of the app's other Farsi lines.
    [Theory]
    [InlineData("en", "22 Jan 2027", "23")]
    [InlineData("ar", "22 يناير 2027", "23")]
    [InlineData("ar-SA", "22 يناير 2027", "23")]
    [InlineData("ja", "2027年1月22日", "23")]
    [InlineData("ko", "2027년 1월 22일", "23")]
    [InlineData("th", "22 ม.ค. 2027", "23")]
    [InlineData("fa", "۲۲ ژانویه ۲۰۲۷", "۲۳")]
    public void DatesAndCounts_AreWrittenInTheAppLanguage(string language, string date, string count)
    {
        CultureInfo device = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("th-TH"); // a Buddhist-calendar device: nothing may come from it
        try
        {
            CultureInfo app = CultureInfo.GetCultureInfo(language);

            Assert.Equal(date, SonosPlus.ShownDate(new DateTimeOffset(2027, 1, 22, 12, 0, 0, TimeSpan.Zero), app, TimeZoneInfo.Utc));
            Assert.Equal(count, SonosPlus.ShownCount(23, app));
        }
        finally
        {
            CultureInfo.CurrentCulture = device;
        }
    }

    private static SubscriptionRecord? DeviceRead(SubscriptionRecord? held, DateTimeOffset? ends, DateTimeOffset now) =>
        SubscriptionAccess.Merge(held, new SubscriptionAnswer.DeviceRead(new SubscriptionStatus(SubscriptionState.Active, ends, SubscriptionProducts.Monthly)), now);

    private static DateTimeOffset? EndShown(SubscriptionRecord? record, DateTimeOffset now) => SubscriptionCard.Choose(true, record, true, null, null, null, 0, now).EndsAt;
}
