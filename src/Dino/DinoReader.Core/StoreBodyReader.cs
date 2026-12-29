namespace DinoReader.Core;

/// <summary>
/// Slice 577: the store's body-read loops, pure over a <see cref="Stream"/> so a test feeds a stalling or an oversized stream without a network.
/// The caller opens the body and passes how a chunk is stored and how the stall timer restarts; the loop owns the cap and the restart after every chunk.
/// </summary>
public static class StoreBodyReader
{
    /// <summary>
    /// Copies <paramref name="body"/> through <paramref name="write"/>, failing with <see cref="StoreDownloadRun.TooLargeMessage"/> once more than <paramref name="cap"/> bytes arrived.
    /// After every chunk it calls <paramref name="chunkDone"/> with the bytes so far, which is where the caller restarts its stall timer and reports progress.
    /// </summary>
    public static async Task CopyAsync(Stream body, long cap, int bufferBytes, Func<ReadOnlyMemory<byte>, CancellationToken, Task> write, Action<long> chunkDone, CancellationToken cancel)
    {
        byte[] buffer = new byte[bufferBytes];
        long done = 0;
        int read;
        while ((read = await body.ReadAsync(buffer, cancel).ConfigureAwait(false)) > 0)
        {
            done += read;
            StoreDownloadRun.ThrowIfOverCap(done, cap);

            await write(buffer.AsMemory(0, read), cancel).ConfigureAwait(false);
            chunkDone(done);
        }
    }

    /// <summary>Reads <paramref name="body"/> as UTF-8 text, failing with <paramref name="tooLargeMessage"/> once more than <paramref name="cap"/> bytes arrived.</summary>
    public static async Task<string> ReadTextAsync(Stream body, long cap, int bufferBytes, string tooLargeMessage, CancellationToken cancel)
    {
        using var copy = new MemoryStream();
        byte[] buffer = new byte[bufferBytes];
        int read;
        while ((read = await body.ReadAsync(buffer, cancel).ConfigureAwait(false)) > 0)
        {
            StoreDownloadRun.ThrowIfOverCap(copy.Length + read, cap, tooLargeMessage);
            copy.Write(buffer, 0, read);
        }

        return System.Text.Encoding.UTF8.GetString(copy.GetBuffer(), 0, (int)copy.Length);
    }
}
