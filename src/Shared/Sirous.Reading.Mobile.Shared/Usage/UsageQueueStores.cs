namespace Sirous.Reading.Mobile.Shared.Usage;

/// <summary>Slice 788: picks where this platform keeps the counts not sent yet. Windows uses a file, because one preference value there holds at most 8 KB; Android and iOS keep the preference.</summary>
internal static class UsageQueueStores
{
    public static IUsageQueueStore For(string queueKey)
    {
        var preference = new UsageQueuePreference(queueKey);
#if WINDOWS
        return new UsageQueueFile(Path.Combine(FileSystem.AppDataDirectory, queueKey + ".json"), preference.Read, preference.Remove);
#else
        return preference;
#endif
    }
}

/// <summary>The queue as one preference value.</summary>
internal sealed class UsageQueuePreference(string key) : IUsageQueueStore
{
    public string? Read() => Preferences.Default.Get(key, (string?)null);

    public void Write(string json) => Preferences.Default.Set(key, json);

    public void Remove() => Preferences.Default.Remove(key);
}
