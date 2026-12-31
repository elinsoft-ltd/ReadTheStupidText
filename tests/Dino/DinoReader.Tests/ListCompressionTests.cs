using System.Text.RegularExpressions;

namespace DinoReader.Tests;

/// <summary>Slice 789 part E: only the list call asks for a compressed answer; every download keeps the plain client. StoreClient.cs is a MAUI file the test project cannot compile, so these read it as text.</summary>
public class ListCompressionTests
{
    private static string Client => SourceText.Read("src/Dino/DinoReader.App/StoreClient.cs");

    [Fact]
    public void The_download_client_never_decompresses()
    {
        Match http = Regex.Match(Client, @"static readonly HttpClient Http = [^\r\n]*");

        Assert.True(http.Success);
        Assert.DoesNotContain("AutomaticDecompression", http.Value);
    }

    [Fact]
    public void The_list_client_asks_for_gzip_and_brotli_on_windows_only()
    {
        Match list = Regex.Match(Client, @"static readonly HttpClient ListHttp = OperatingSystem\.IsWindows\(\)[^;]*;");

        Assert.True(list.Success);
        Assert.Contains("DecompressionMethods.GZip | System.Net.DecompressionMethods.Brotli", list.Value);
        Assert.Contains("UseCookies = false", list.Value);
        Assert.Contains("AllowAutoRedirect = false", list.Value);
        Assert.Contains("Timeout = Timeout.InfiniteTimeSpan", list.Value);
        Assert.Contains(": Http;", list.Value); // iPhone and Android keep the client that already asks and unpacks by itself
    }

    [Fact]
    public void No_header_is_set_by_hand()
    {
        Assert.DoesNotContain("AcceptEncoding", Client); // Android stops unpacking by itself when the app sets Accept-Encoding
        Assert.DoesNotContain("Accept-Encoding", Client);
    }

    [Fact]
    public void Only_the_list_call_uses_the_list_client()
    {
        MatchCollection uses = Regex.Matches(Client, @"\bListHttp\b");

        Assert.Equal(2, uses.Count); // its declaration and the one list call
        Assert.Contains("RequestFor(ListPath, withProof), timeout.Token, ListHttp)", Client);
        Assert.Matches(@"HttpClient\? client = null\)", Client); // every other call passes none and gets Http
    }
}
