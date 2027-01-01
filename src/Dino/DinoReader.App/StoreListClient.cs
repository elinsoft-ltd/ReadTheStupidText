using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// Slice 789 part E: the one client that asks for a compressed store list, and the capped read of its body. Pure .NET (no MAUI), so the tests compile this file and run the real settings against a local server.
/// Only the list call uses it; downloads keep the plain client. The header is never set by hand: Android's handler stops unpacking by itself when the app sets it.
/// </summary>
internal static class StoreListClient
{
    internal const string TooLargeMessage = "The story list is larger than allowed.";
    internal const int BufferBytes = 81920;

    /// <summary>The Windows settings: the same cookie, redirect and timeout values as the download client, plus gzip and Brotli unpacking (the built-in unpacking also sends the header).</summary>
    internal static HttpClient CreateCompressed() =>
        new(new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false, AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Brotli }) { Timeout = Timeout.InfiniteTimeSpan };

    /// <summary>Windows gets its own compressed client; iPhone and Android keep the download client, whose handler already asks and unpacks by itself (and a setting there could throw or turn that off).</summary>
    internal static HttpClient For(bool isWindows, HttpClient download) => isWindows ? CreateCompressed() : download;

    /// <summary>
    /// Reads the answer as text. The cap counts the unpacked text: a length header, when there is one (none after unpacking), is checked first, then the bytes read are counted.
    /// </summary>
    internal static async Task<string> ReadCappedTextAsync(long? contentLength, Stream body, long cap, CancellationToken cancel)
    {
        StoreDownloadRun.ThrowIfOverCap(contentLength, cap, TooLargeMessage);
        return await StoreBodyReader.ReadTextAsync(body, cap, BufferBytes, TooLargeMessage, cancel);
    }
}
