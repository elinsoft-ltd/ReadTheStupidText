using Sirous.Reading.Application.Usage;

namespace DinoReader.Core;

/// <summary>What the retried first-run listing does with its last failure (Slice 460).</summary>
public enum FirstRunFailureOutcome
{
    /// <summary>The prefetch runs behind no UI: its failure is never reported.</summary>
    Silent,

    /// <summary>The picker's failure, the first of this session: one fallback row.</summary>
    Reported,

    /// <summary>The picker's failure again in the same session: no second row.</summary>
    Suppressed,
}

/// <summary>
/// Slice 555: the store listing's retry policy and the reason a failed store call reports, as data in and data out. The client turns an exception into the facts (a Worker refusal, unreachable,
/// retryable by <see cref="StoreCauses.IsRetryable"/>); the backoff and the clock are <see cref="StoreRetry"/>; the parse is <see cref="StoreCatalog.Parse"/>.
/// </summary>
public static class StoreListingRules
{
    /// <summary>
    /// Whether a failed attempt may pass by itself: only a failure that is not the Worker's own refusal, that left the app unable to reach the server (a timeout, no network, DNS, TLS or a 5xx)
    /// and that <see cref="StoreCauses.IsRetryable"/> accepts. A 4xx, a refusal or a body that is not the listing fails the same way every time.
    /// </summary>
    public static bool IsTransient(bool workerRefusal, bool unreachable, bool retryable) => !workerRefusal && unreachable && retryable;

    /// <summary>An attempt is tried again only when it ended offline with a failure that is transient; a list that loaded, or an offline with no exception to blame, is final.</summary>
    public static bool ShouldRetry(bool offline, bool hasFailure, bool failureIsTransient) => offline && hasFailure && failureIsTransient;

    /// <summary>The fallback reason for a failed store call: a Worker refusal reports its own (403 purchase not valid, any other download refused), an unreachable store its cause, anything else store_failed.</summary>
    public static string ReportReason(bool workerRefusal, bool purchaseNotValid, bool unreachable, StoreCause cause)
    {
        if (workerRefusal)
        {
            return purchaseNotValid ? FallbackReason.PurchaseNotValid : FallbackReason.DownloadRefused;
        }

        return unreachable ? StoreCauses.Reason(cause) : FallbackReason.StoreFailed;
    }

    /// <summary>What the last failure of a retried list does: only the picker's reports, and only once per session (<paramref name="firstThisSession"/>).</summary>
    public static FirstRunFailureOutcome FirstRunFailure(bool picker, bool firstThisSession)
    {
        if (!picker)
        {
            return FirstRunFailureOutcome.Silent;
        }

        return firstThisSession ? FirstRunFailureOutcome.Reported : FirstRunFailureOutcome.Suppressed;
    }

    /// <summary>The debug-log word for <paramref name="outcome"/> ("silent", "reported", "suppressed"), what a device check reads.</summary>
    public static string OutcomeWord(FirstRunFailureOutcome outcome) => outcome.ToString().ToLowerInvariant();
}
