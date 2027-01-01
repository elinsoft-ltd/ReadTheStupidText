namespace DinoReader.Core;

/// <summary>
/// Slice 775 C1c: the saved store list, held once in memory per launch. The file is read and parsed once, on the thread pool, off the thread that asks; every caller (the known listing, the price read at start,
/// the shop's offline list) shares that copy, and a successful save replaces it with the list it already parsed. Pure: the file and its reporting come in as delegates.
/// </summary>
public sealed class SavedListMemory
{
    /// <summary>How long a synchronous caller waits for the load before it gives up for this call (the answer is then empty and is not kept).</summary>
    public static readonly TimeSpan DefaultWait = TimeSpan.FromSeconds(10);

    private static readonly IReadOnlyDictionary<string, StoreItem> NoItems = new Dictionary<string, StoreItem>(StringComparer.OrdinalIgnoreCase);

    private readonly Func<IReadOnlyDictionary<string, StoreItem>> _load;
    private readonly Action<Exception>? _onLoadFailed;
    private readonly TimeSpan _wait;
    private readonly object _gate = new();
    private volatile IReadOnlyDictionary<string, StoreItem>? _current;
    private volatile bool _loadFailed;
    private Task<IReadOnlyDictionary<string, StoreItem>>? _loading;

    /// <param name="load">Reads the saved list (an empty one for a missing file); it runs on the thread pool, never on the caller's thread, so it must not need it. A throw is not kept.</param>
    /// <param name="onLoadFailed">Told of a load that threw (the caller reports it); the next <see cref="Start"/> or <see cref="GetAsync"/> loads again.</param>
    /// <param name="wait">The longest a synchronous <see cref="Current"/> waits; <see cref="DefaultWait"/> when null.</param>
    public SavedListMemory(Func<IReadOnlyDictionary<string, StoreItem>> load, Action<Exception>? onLoadFailed = null, TimeSpan? wait = null)
    {
        _load = load;
        _onLoadFailed = onLoadFailed;
        _wait = wait ?? DefaultWait;
    }

    /// <summary>The items by id in saved order, case-insensitive; a later item with the same id replaces the earlier one in its place, as <see cref="KnownListing.ParseSaved"/> does.</summary>
    public static IReadOnlyDictionary<string, StoreItem> IndexOf(IEnumerable<StoreItem> items)
    {
        var index = new Dictionary<string, StoreItem>(StringComparer.OrdinalIgnoreCase);
        foreach (StoreItem item in items)
        {
            index[item.Id] = item;
        }

        return index;
    }

    /// <summary>The list is in memory.</summary>
    public bool IsLoaded => _current is not null;

    /// <summary>A load has ended, well or by a throw, so <see cref="Current"/> would not wait.</summary>
    public bool IsSettled => _current is not null || _loadFailed;

    /// <summary>Starts the load in the background when nothing is loaded or loading yet; never waits.</summary>
    public void Start() => Begin();

    /// <summary>
    /// The saved list, waiting (at most the wait given) only for the rest of the first load. Never needs the caller's thread, so it cannot deadlock it; after the wait gave up the answer is empty and not kept.
    /// After a load that threw it answers empty at once and reads nothing: only <see cref="Start"/> and <see cref="GetAsync"/> try again.
    /// </summary>
    public IReadOnlyDictionary<string, StoreItem> Current
    {
        get
        {
            if (_current is { } known)
            {
                return known;
            }

            if (_loadFailed)
            {
                return NoItems;
            }

            Task<IReadOnlyDictionary<string, StoreItem>> loading = Begin();
            loading.Wait(_wait);
            return loading.IsCompletedSuccessfully ? loading.Result : _current ?? NoItems;
        }
    }

    /// <summary>The saved list without blocking the caller's thread.</summary>
    public Task<IReadOnlyDictionary<string, StoreItem>> GetAsync() => _current is { } known ? Task.FromResult(known) : Begin();

    /// <summary>
    /// Keeps <paramref name="items"/> as the saved list once <paramref name="persist"/> (the file move) says it worked. The file and the memory change in one order under one lock, so two saves, or a load begun
    /// before a save, never leave an older list in either; a failed save keeps the old copy.
    /// </summary>
    public bool Save(IReadOnlyDictionary<string, StoreItem> items, Func<bool> persist)
    {
        lock (_gate)
        {
            if (!persist())
            {
                return false;
            }

            _current = items;
            return true;
        }
    }

    /// <summary>
    /// Runs <paramref name="action"/> under the same lock as <see cref="Save"/>, only while <paramref name="items"/> is still the list in memory (a save that came meanwhile wins, and the action is dropped).
    /// The action must not wait for the main thread or for a gate. Slice 775 C1e: the shelf index of a list read from the file is written this way, so it never describes an older list than the file.
    /// </summary>
    public bool RunIfCurrent(IReadOnlyDictionary<string, StoreItem> items, Action action)
    {
        lock (_gate)
        {
            if (!ReferenceEquals(_current, items))
            {
                return false;
            }

            action();
            return true;
        }
    }

    private Task<IReadOnlyDictionary<string, StoreItem>> Begin()
    {
        lock (_gate)
        {
            return _current is { } known ? Task.FromResult(known) : _loading ??= Task.Run(LoadOnce);
        }
    }

    private IReadOnlyDictionary<string, StoreItem> LoadOnce()
    {
        IReadOnlyDictionary<string, StoreItem> read;
        try
        {
            read = _load();
        }
        catch (Exception ex)
        {
            // no-fallback: the caller's onLoadFailed reports it; nothing is kept, so the next Start or GetAsync loads again
            lock (_gate)
            {
                _loadFailed = true;
                _loading = null;
            }

            _onLoadFailed?.Invoke(ex);
            return _current ?? NoItems;
        }

        lock (_gate)
        {
            _current ??= read; // a save that finished while this read ran wins: its list is newer than what this read saw
            return _current;
        }
    }
}
