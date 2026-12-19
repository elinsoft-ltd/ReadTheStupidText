using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// Slice 647 part B: the file that keeps <see cref="PriceMemory"/> between launches (app data, one small JSON file). It only reads and writes; the rules (24 hours, currency, live over saved) are in <see cref="PriceMemory"/>.
/// A missing, unreadable or broken file is no saved prices and never throws; a write goes to a temp file and is moved over the old one in one step, so a half-written file is never the saved one.
/// </summary>
public sealed class PriceCache(Func<string> path, Func<DateTimeOffset>? clock = null, Action<string>? trace = null)
{
    /// <summary>The most a saved-prices file may hold (a few dozen products take about 3 KB); a bigger one is not read.</summary>
    public const long MaxBytes = 64 * 1024;

    private const string PartExtension = ".part";
    private readonly Func<DateTimeOffset> _now = clock ?? (() => DateTimeOffset.UtcNow);
    private readonly object _writeLock = new();

    /// <summary>The saved prices, or <see cref="PriceMemory.Empty"/> when there is no usable file.</summary>
    public PriceMemory Read()
    {
        try
        {
            string file = path();
            if (!File.Exists(file) || new FileInfo(file).Length > MaxBytes)
            {
                return PriceMemory.Empty;
            }

            return PriceMemory.FromJson(File.ReadAllText(file), _now());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // no-fallback: an unreadable saved-prices file is no saved prices; the next live read writes a new one
            trace?.Invoke($"saved prices not read: {ex.GetType().Name}");
            return PriceMemory.Empty;
        }
    }

    /// <summary>Saves <paramref name="memory"/>; a failure is traced and the prices stay in memory for this launch.</summary>
    public void Write(PriceMemory memory)
    {
        lock (_writeLock)
        {
            string temp = string.Empty;
            try
            {
                string file = path();
                temp = $"{file}.{Guid.NewGuid():N}{PartExtension}";
                File.WriteAllText(temp, memory.ToJson());
                File.Move(temp, file, overwrite: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // no-fallback: the prices stay in memory for this launch; only the next launch loses them
                trace?.Invoke($"saved prices not written: {ex.GetType().Name}");
                Discard(temp);
            }
        }
    }

    private void Discard(string temp)
    {
        try
        {
            if (temp.Length > 0)
            {
                File.Delete(temp);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // no-fallback: a leftover temp file is harmless; the next write uses another name
            trace?.Invoke($"saved prices temp file not removed: {ex.GetType().Name}");
        }
    }
}
