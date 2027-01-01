using System.Globalization;
using System.Text.Json;

namespace DinoReader.Core;

/// <summary>What the Worker answered about the subscription: its state (<see cref="SubscriptionAccess.WorkerStates"/>) and the end of the paid, trial or grace period. <paramref name="Trial"/> and <paramref name="AutoRenew"/> (Slice 777 part B) are null when it did not say.</summary>
public sealed record WorkerSubscription(string State, DateTimeOffset? ExpiresAt, bool? Trial = null, bool? AutoRenew = null)
{
    /// <summary>Reads <c>{ "state": "...", "expiresAt": "ISO time" | null, "trial"?: true | false, "autoRenew"?: true | false }</c>; null for anything else. A flag that is missing or no plain true or false is "not said".</summary>
    public static WorkerSubscription? Parse(byte[] body)
    {
        using JsonDocument document = JsonDocument.Parse(body);
        JsonElement root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("state", out JsonElement state) || state.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        return new WorkerSubscription(state.GetString() ?? string.Empty, EndOf(root), FlagOf(root, "trial"), FlagOf(root, "autoRenew"));
    }

    private static DateTimeOffset? EndOf(JsonElement root) =>
        root.TryGetProperty("expiresAt", out JsonElement at) && at.ValueKind == JsonValueKind.String
        && DateTimeOffset.TryParse(at.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset parsed) ? parsed : null;

    private static bool? FlagOf(JsonElement root, string name) =>
        root.TryGetProperty(name, out JsonElement flag) && flag.ValueKind is JsonValueKind.True or JsonValueKind.False ? flag.GetBoolean() : null;
}
