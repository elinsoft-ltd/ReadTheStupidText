using System.Text.Json;
using System.Text.Json.Serialization;

namespace DinoReader.Core;

/// <summary>Slice 647 part B: one saved price: the store's own display text, its currency code and when it was read (UTC).</summary>
public sealed record SavedPrice(string Price, string Currency, DateTimeOffset SavedAt);

/// <summary>
/// Slice 647 part B: the last good prices, kept for <see cref="ValidFor"/> so a store page whose price read failed can still show what a book costs. Pure rules only; <c>PriceCache</c> reads and writes the file.
/// Slice 775 part A: a card reads only the saved price of its own book's product (<see cref="BookAccess.BuyProductOf"/>); an entry an older version saved under a price group's product is therefore never shown for another book, and it ages out after <see cref="ValidFor"/>.
/// A saved price is display only (Buy asks the store for the book's own product). Nothing about a purchase or an account is held here. Immutable: every change returns a new memory.
/// </summary>
public sealed class PriceMemory
{
    /// <summary>How long a saved price may be shown.</summary>
    public static readonly TimeSpan ValidFor = TimeSpan.FromHours(24);

    // A clock a little behind the one that wrote the file is not a "future" file.
    private static readonly TimeSpan ClockSkew = TimeSpan.FromMinutes(2);
    private const int FileVersion = 1;

    private PriceMemory(IReadOnlyDictionary<string, SavedPrice> entries) => Entries = entries;

    public static PriceMemory Empty { get; } = new(new Dictionary<string, SavedPrice>());

    /// <summary>The saved prices by store product id.</summary>
    public IReadOnlyDictionary<string, SavedPrice> Entries { get; }

    /// <summary>The memory a file's text holds. Missing, empty, broken, another version, an entry with no price or currency, or any entry dated after <paramref name="now"/> gives <see cref="Empty"/>; never throws.</summary>
    public static PriceMemory FromJson(string? json, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Empty;
        }

        try
        {
            FileShape? file = JsonSerializer.Deserialize<FileShape>(json);
            if (file is not { Version: FileVersion, Prices: { } prices })
            {
                return Empty;
            }

            var entries = new Dictionary<string, SavedPrice>(StringComparer.Ordinal);
            foreach ((string product, EntryShape? entry) in prices)
            {
                if (entry is null || product.Length == 0 || string.IsNullOrWhiteSpace(entry.Price) || string.IsNullOrWhiteSpace(entry.Currency) || entry.SavedAt is not { } at || at > now + ClockSkew)
                {
                    return Empty; // one entry that cannot be trusted makes the whole file untrusted
                }

                entries[product] = new SavedPrice(entry.Price, entry.Currency, at);
            }

            return new PriceMemory(entries);
        }
        catch (JsonException)
        {
            // no-fallback: a broken saved-prices file is no saved prices; the next good read writes a new one
            return Empty;
        }
    }

    /// <summary>The file's text.</summary>
    public string ToJson() => JsonSerializer.Serialize(new FileShape
    {
        Version = FileVersion,
        Prices = Entries.OrderBy(e => e.Key, StringComparer.Ordinal).ToDictionary(e => e.Key, EntryShape? (e) => new EntryShape { Price = e.Value.Price, Currency = e.Value.Currency, SavedAt = e.Value.SavedAt }),
    });

    /// <summary>
    /// The memory after a live read: every non-blank price of the read is saved with <paramref name="currency"/> and <paramref name="now"/>, replacing a saved one. A read in another currency drops every saved price first
    /// (the store country changed). A read with no currency code, or with no price, saves nothing and changes nothing.
    /// </summary>
    public PriceMemory Save(IReadOnlyDictionary<string, string> live, string? currency, DateTimeOffset now)
    {
        var fresh = live.Where(p => BookAccess.HasPrice(p.Value)).ToList();
        if (string.IsNullOrWhiteSpace(currency) || fresh.Count == 0)
        {
            return this;
        }

        bool sameCurrency = Entries.Values.All(e => string.Equals(e.Currency, currency, StringComparison.OrdinalIgnoreCase));
        var next = new Dictionary<string, SavedPrice>(StringComparer.Ordinal);
        if (sameCurrency)
        {
            foreach ((string product, SavedPrice kept) in Entries.Where(e => IsValid(e.Value, now)))
            {
                next[product] = kept;
            }
        }

        foreach ((string product, string price) in fresh)
        {
            next[product] = new SavedPrice(price, currency, now);
        }

        return new PriceMemory(next);
    }

    /// <summary>The saved prices younger than <see cref="ValidFor"/> (and not dated in the future), by product id.</summary>
    public IReadOnlyDictionary<string, string> Usable(DateTimeOffset now) =>
        Entries.Where(e => IsValid(e.Value, now)).ToDictionary(e => e.Key, e => e.Value.Price, StringComparer.Ordinal);

    /// <summary>What a page shows after a read: the live prices of this session, and a usable saved price only for a product the live read has none for.</summary>
    public IReadOnlyDictionary<string, string> Show(IReadOnlyDictionary<string, string> live, DateTimeOffset now, string? liveCurrency = null)
    {
        // Review 647bcd 4: a saved price in another currency than this session's live read is never shown next to it (the store country changed).
        var shown = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach ((string product, SavedPrice saved) in Entries.Where(e => IsValid(e.Value, now) && (string.IsNullOrWhiteSpace(liveCurrency) || string.Equals(e.Value.Currency, liveCurrency, StringComparison.OrdinalIgnoreCase))))
        {
            shown[product] = saved.Price;
        }

        foreach ((string product, string price) in live.Where(p => BookAccess.HasPrice(p.Value)))
        {
            shown[product] = price;
        }

        return shown;
    }

    private static bool IsValid(SavedPrice price, DateTimeOffset now)
    {
        TimeSpan age = now - price.SavedAt;
        return age >= -ClockSkew && age < ValidFor;
    }

    private sealed class FileShape
    {
        [JsonPropertyName("v")]
        public int Version { get; set; }

        [JsonPropertyName("prices")]
        public Dictionary<string, EntryShape?>? Prices { get; set; }
    }

    private sealed class EntryShape
    {
        [JsonPropertyName("p")]
        public string? Price { get; set; }

        [JsonPropertyName("c")]
        public string? Currency { get; set; }

        [JsonPropertyName("t")]
        public DateTimeOffset? SavedAt { get; set; }
    }
}
