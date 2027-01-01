using System.Collections.Concurrent;
using Sirous.Reading.Application.Usage;

// Slice 788: what the linked UsageQueueSender.cs takes from MAUI, so UsageQueueSenderTests runs the real sender. The namespaces are the ones it resolves them in.
namespace Sirous.Reading.Mobile.Shared
{
    /// <summary>In-memory stand-in for MAUI's Preferences.</summary>
    internal static class Preferences
    {
        public static PreferencesStub Default { get; } = new();
    }

    internal sealed class PreferencesStub
    {
        private readonly ConcurrentDictionary<string, object> _values = new();

        public T Get<T>(string key, T defaultValue) => _values.TryGetValue(key, out object? value) ? (T)value : defaultValue;

        public void Set<T>(string key, T value) => _values[key] = value!;
    }
}

namespace Sirous.Reading.Mobile.Shared.Usage
{
    /// <summary>Each test registers its own store under its own queue key.</summary>
    internal static class UsageQueueStores
    {
        public static ConcurrentDictionary<string, IUsageQueueStore> Stores { get; } = new();

        public static IUsageQueueStore For(string queueKey) => Stores[queueKey];
    }

    /// <summary>No channel, so nothing is ever posted: a built batch counts as delivered.</summary>
    internal static class UsageGate
    {
        public static UsageSkipReason Reason => UsageSkipReason.DebugBuild;

        public static UsageChannel Channel => UsageChannel.None;
    }

    public sealed record ClientLabelSource
    {
        public static void ApplyTo(ClientLabelSource? source, HttpRequestMessage request)
        {
        }
    }
}
