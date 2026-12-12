using DeviceContext = Sirous.Reading.Application.Usage.DeviceContext;

namespace DinoReader.Core;

/// <summary>Slice 502: what is known about a count's purchase beyond its outcome. <see cref="Test"/>: the store says it was a test buy (Play license tester, Apple sandbox). <see cref="Unverified"/>: the store check gave no answer. Either goes to the beta dataset, never the sales one.</summary>
public enum PurchaseMark
{
    None,
    Test,
    Unverified,
}

/// <summary>
/// Slice 502 (medium review finding 2): what one ask of the Worker's purchase-test route came to. <paramref name="Test"/> is the answer (null when there was none); <paramref name="Retry"/> says whether asking again could
/// change that (a network error, a timeout or a 5xx), never for a definitive refusal (404 switch off, 402, 403, 429), which a second try cannot change and only costs a slot of the per-client store-call limit.
/// </summary>
public readonly record struct TestCheckAsk(bool? Test, bool Retry)
{
    /// <summary>An answer that came.</summary>
    public static TestCheckAsk Answered(bool test) => new(test, false);

    /// <summary>No answer; <paramref name="status"/> is the HTTP status that came, or null when none did (network error, timeout, unreadable body).</summary>
    public static TestCheckAsk NoAnswer(int? status) => new(null, RetriesAfter(status));

    /// <summary>True when no status came at all or the Worker failed (5xx); false for any other status.</summary>
    public static bool RetriesAfter(int? status) => status is null || status >= 500;

    /// <summary>The mark a Bought count gets from the Worker's answer: a test buy is Test, a real one None, no answer Unverified (an unknown never counts as a sale).</summary>
    public static PurchaseMark MarkOf(bool? test) => test switch { true => PurchaseMark.Test, false => PurchaseMark.None, _ => PurchaseMark.Unverified };

    /// <summary>Slice 523 (review finding 1): true when the answered mark must be queued as a new count with the same id: the answer is final (not Unverified) but the unverified row was no longer queued to replace (already flushed). The Worker dedupes by id and dataset, so the sale is not counted twice.</summary>
    public static bool NeedsRequeue(PurchaseMark mark, bool firstQueued, bool replaced) => mark != PurchaseMark.Unverified && firstQueued && !replaced;
}

/// <summary>Slice 623: the rule for the tester-install flag. Once a store test check answers Test, every later batch from the install goes to the beta dataset.</summary>
public static class TesterInstall
{
    /// <summary>The preference that remembers it; never cleared by the app (a reinstall clears it).</summary>
    public const string PreferenceKey = "dino.usage.testerInstall";

    /// <summary>True when a buy marked <paramref name="mark"/> makes the install a tester install: only a Test answer does (None and Unverified never).</summary>
    public static bool Sets(PurchaseMark mark) => mark == PurchaseMark.Test;
}

/// <summary>Slice 623 (review findings 1, 2): the tester-install flag over an injected store, so it is testable. <see cref="Note"/> sets it from a store test answer whether or not the buy was counted; <see cref="BatchJson"/> carries it into the batch.</summary>
public sealed class TesterInstallFlag(Func<bool> read, Action write)
{
    /// <summary>True once a Test answer was noted.</summary>
    public bool IsSet => read();

    /// <summary>Sets the flag when <paramref name="mark"/> is a Test answer; None and Unverified leave it as it was.</summary>
    public void Note(PurchaseMark mark)
    {
        if (TesterInstall.Sets(mark))
        {
            write();
        }
    }

    /// <summary>The batch body for <paramref name="events"/>, with the tester flag when set.</summary>
    public string BatchJson(IReadOnlyList<UsageEvent> events, DeviceContext? device) => UsageBatch.ToJson(events, device, IsSet);
}
