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
}
