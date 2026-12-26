namespace DinoReader.Core;

/// <summary>
/// Slice 754 E3: <c>purchase_finishing</c>: once when a bought product is first shown as being finished, and once at its end (listed by the store, or ruled out). A purchase listed while its page still waited was never shown as being
/// finished and counts nothing. Which products were counted as shown is kept on the phone, so a restart never counts one twice and its end still counts. It only watches <see cref="OwnershipLedger"/>, which decides what is being finished.
/// </summary>
/// <param name="load">The kept products, as <paramref name="save"/> got them.</param>
/// <param name="count">Sends the count's detail; it never waits.</param>
public sealed class FinishingCounts(Func<string> load, Action<string> save, Action<string> count)
{
    private const char Separator = ';';
    private readonly object _lock = new();
    private readonly HashSet<string> _thisRun = [];
    private readonly Dictionary<string, bool> _endedUntold = []; // ended before its page said it was being finished: true when the store listed it
    private HashSet<string>? _shown;

    /// <summary>The store said the product was bought, in this run of the app: a new purchase, with its own counts.</summary>
    public void Bought(string product)
    {
        lock (_lock)
        {
            _thisRun.Add(product);
            _endedUntold.Remove(product);
            if (Kept().Remove(product))
            {
                Save();
            }
        }
    }

    /// <summary>The page went on and says the purchase is being finished.</summary>
    public void Shown(string product)
    {
        lock (_lock)
        {
            CountShown(product);
            if (_endedUntold.Remove(product, out bool listed))
            {
                CountEnd(product, listed); // a read ended it just before its page said so
            }
        }
    }

    /// <summary>A store read is over. <paramref name="before"/> and <paramref name="after"/> are what was being finished around it, <paramref name="listed"/> what it listed.</summary>
    public void Read(IReadOnlySet<string> before, IReadOnlySet<string> after, ListedPurchases listed)
    {
        lock (_lock)
        {
            foreach (string product in before)
            {
                if (!_thisRun.Contains(product))
                {
                    CountShown(product); // kept from an earlier run: no page waits for it, so the cards say it
                }

                if (after.Contains(product))
                {
                    continue;
                }

                if (Kept().Contains(product))
                {
                    CountEnd(product, listed.Holds(product));
                }
                else
                {
                    _endedUntold[product] = listed.Holds(product);
                }
            }
        }
    }

    private void CountShown(string product)
    {
        if (Kept().Add(product))
        {
            Save(); // before the count: an app ended in between loses one, never counts it twice
            count(ShopUsage.FinishingDetail(ShopUsage.FinishingShown, product));
        }
    }

    private void CountEnd(string product, bool listed)
    {
        if (Kept().Remove(product))
        {
            Save();
            count(ShopUsage.FinishingDetail(listed ? ShopUsage.FinishingListed : ShopUsage.FinishingRuledOut, product));
        }
    }

    private HashSet<string> Kept()
    {
        try
        {
            return _shown ??= [.. load().Split(Separator, StringSplitOptions.RemoveEmptyEntries)];
        }
        catch (Exception)
        {
            // no-fallback: a note that cannot be read only counts a purchase as shown once more; the purchase itself is not touched
            return _shown = [];
        }
    }

    private void Save()
    {
        try
        {
            save(string.Join(Separator, Kept()));
        }
        catch (Exception)
        {
            // no-fallback: the note holds for this run; only a restart would count the same purchase as shown again
        }
    }
}
