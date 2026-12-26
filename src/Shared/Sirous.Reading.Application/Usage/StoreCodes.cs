namespace Sirous.Reading.Application.Usage;

/// <summary>
/// Slice 565: the number a store's error becomes on the <c>store:billing_error</c> fallback row, and since Slice 721 on <c>store:acknowledge_failed</c> and on a failed <c>purchase</c> count (the event's <c>deviceCount</c>, double4; <see cref="None"/> when the store gave no code).
/// Always a whole number from the store's own code, never text from the device. Per platform (the row's platform column says which):
/// Android is Play's <c>BillingResponseCode</c> (its negative codes are <see cref="PlayNegativeBase"/> minus the code, since -1 is <see cref="None"/> on the wire); iOS is the code after the colon of the StoreKit error
/// (<c>domain:code</c>); Windows is the low 16 bits of the Store's HRESULT (the worker keeps 0 to a million). Pure, so each mapping is unit-tested.
/// </summary>
public static class StoreCodes
{
    /// <summary>The wire value when the store gave no code (a timeout, an exception, an unreadable answer).</summary>
    public const int None = -1;

    /// <summary>A negative Play code (-3 to -1) is sent as this plus its size, so it never reads as <see cref="None"/>: wire 101 is Play -1 (SERVICE_DISCONNECTED); a code from 0 up is sent as it is (wire 3 is BILLING_UNAVAILABLE).</summary>
    public const int PlayNegativeBase = 100;

    private const int HResultLowMask = 0xFFFF;
    private const char ErrorSeparator = ':';

    /// <summary>Play's <c>BillingResponseCode</c> as the wire number; <see cref="None"/> for no result at all.</summary>
    public static int OfPlay(int? responseCode) => responseCode switch
    {
        null => None,
        < 0 => PlayNegativeBase - responseCode.Value,
        _ => responseCode.Value,
    };

    /// <summary>A negative iOS code (a URL error such as -1009 offline or -1001 timed out) is sent as this plus its size, so it never reads as <see cref="None"/>: wire 101009 is -1009. Clear of Play's 100-103 and the HRESULT's 0-65535.</summary>
    public const int NegativeIosBase = 100_000;

    /// <summary>The code of a StoreKit error text <c>domain:code</c> (<c>StoreKit2Answers.Error</c>); <see cref="None"/> for a timeout (null) or a text with no number; a negative code is <see cref="NegativeIosBase"/> plus its size. The domain is not kept.</summary>
    public static int OfStoreKitError(string? error)
    {
        int cut = error?.LastIndexOf(ErrorSeparator) ?? -1;
        if (cut < 0 || !int.TryParse(error![(cut + 1)..], out int code))
        {
            return None;
        }

        return code < 0 ? NegativeIosBase - code : code;
    }

    /// <summary>The once-per-problem key of a failed or incomplete price read: a billing_error includes the store code, so a later read that fails for another reason is reported again.</summary>
    public static string ProblemKey(string? reason, int unpriced, int? storeCode) =>
        reason is null ? string.Empty : reason == FallbackReason.BillingError ? $"{reason}:{unpriced}:{(IsCode(storeCode) ? storeCode : None)}" : $"{reason}:{unpriced}";

    /// <summary>The low 16 bits of a Windows Store HRESULT (0x803F6107 gives 0x6107); <see cref="None"/> for 0 (no error).</summary>
    public static int OfHResult(int hresult) => hresult == 0 ? None : hresult & HResultLowMask;

    /// <summary>The reason for a read the store could not make while the device is online: a store that refused with its own error (<paramref name="pricesFailed"/>, with its code) is a billing_error; any other is <paramref name="otherReason"/>.</summary>
    public static string UnreachableReason(bool pricesFailed, string otherReason) => pricesFailed ? FallbackReason.BillingError : otherReason;

    /// <summary>True for the fallbacks that carry a store code (<c>store:billing_error</c>, <c>store:acknowledge_failed</c>); the Worker keeps the number only for them (<c>FALLBACK_STORE_CODE_DETAILS</c>).</summary>
    public static bool Carries(string area, string reason) => area == FallbackArea.Store && reason is FallbackReason.BillingError or FallbackReason.AcknowledgeFailed;

    // Slice 721: the app's own codes on a failed purchase, for a failure the store gave no code for. Far above every store's own numbers.
    /// <summary>The store said no and gave no code.</summary>
    public const int PurchaseNoCode = 900_000;

    /// <summary>The platform call threw something that has no code of its own.</summary>
    public const int PurchaseThrew = 900_001;

    /// <summary>There was no window, activity or bridge to show the store's sheet on.</summary>
    public const int PurchaseNoWindow = 900_002;

    /// <summary>The store's product was not held when Buy was pressed.</summary>
    public const int PurchaseNoProduct = 900_003;

    /// <summary>The store could not be reached to ask about the product.</summary>
    public const int PurchaseUnreachable = 900_004;

    /// <summary>The store answered that it does not sell the product.</summary>
    public const int PurchaseNotForSale = 900_005;

    /// <summary>The store's answer could not be read.</summary>
    public const int PurchaseUnreadable = 900_006;

    /// <summary>Slice 754: the check before the sheet stopped the press: the phone holds a sign of an earlier purchase and the store did not say what the account owns.</summary>
    public const int PurchaseCheckUnanswered = 900_007;

    /// <summary>Slice 754: the check stopped the press: the store says the product was bought already and waits for approval.</summary>
    public const int PurchaseCheckWaiting = 900_008;

    /// <summary>Slice 754: the person pressed Cancel, left the page or the grown-up lock came back while the check ran (on a cancelled purchase).</summary>
    public const int PurchaseCheckCancelled = 900_009;

    /// <summary>A Windows <c>StorePurchaseStatus</c> with no HRESULT is sent as this plus its number (300003 is NetworkError, 300004 ServerError).</summary>
    public const int WindowsStatusBase = 300_000;

    /// <summary>The largest number the Worker keeps.</summary>
    public const int Max = 1_000_000;

    /// <summary>The code of a failed Windows purchase: the Store's HRESULT when it gave one, else its purchase status.</summary>
    public static int OfWindowsPurchase(int status, int hresult) => hresult != 0 ? OfHResult(hresult) : WindowsStatusBase + status;

    /// <summary>The code a failed purchase carries: <paramref name="code"/> when it is one the Worker keeps, else <see cref="PurchaseNoCode"/>, so a failure is never without a number.</summary>
    public static int OfFailedPurchase(int? code) => code is >= 0 and <= Max ? code.Value : PurchaseNoCode;

    /// <summary>True when <paramref name="code"/> is a number a row may carry.</summary>
    public static bool IsCode(int? code) => code is >= 0;
}

/// <summary>
/// Slice 565: the latest real store code seen per (area, reason, language) in the session, so the session-total row sent at the usage flush carries the code too (not only the first row);
/// a first row with no code and a later one with a real code both end up on the row that counts them.
/// </summary>
public sealed class FallbackCodeMemory
{
    private readonly Dictionary<(string Area, string Reason, string Language), int> _latest = [];

    /// <summary>Remembers <paramref name="code"/> when it is real and the fallback carries a code.</summary>
    public void Note(string area, string reason, string language, int? code)
    {
        if (!StoreCodes.Carries(area, reason))
        {
            return;
        }

        lock (_latest)
        {
            if (code is { } real && StoreCodes.IsCode(real))
            {
                _latest[(area, reason, language)] = real;
            }
            else
            {
                _latest.Remove((area, reason, language)); // a report with no code (a timeout) is the latest one: an older code must not ride on its row
            }
        }
    }

    /// <summary>The latest real code for this fallback, or null.</summary>
    public int? Latest(string area, string reason, string language)
    {
        lock (_latest)
        {
            return _latest.TryGetValue((area, reason, language), out int code) ? code : null;
        }
    }

    /// <summary>The latest real code for this fallback, or null, and forgets it: a later session-total row with no new code of its own never repeats an old one.</summary>
    public int? Take(string area, string reason, string language)
    {
        lock (_latest)
        {
            return _latest.Remove((area, reason, language), out int code) ? code : null;
        }
    }
}

/// <summary>
/// Slice 565: a fallback sink that can carry the store's own error number with a <c>store:billing_error</c> report. A sink that is not one drops the number and reports the reason alone.
/// </summary>
public interface IFallbackCodeSink : IFallbackSink
{
    /// <summary>Reports a fallback with <paramref name="storeCode"/> (a <see cref="StoreCodes"/> value).</summary>
    void ReportCode(string area, string reason, int storeCode);
}

/// <summary>Reports through <see cref="IFallbackCodeSink"/> when the sink is one and the code is real, else as a plain fallback.</summary>
public static class FallbackCodeSinks
{
    public static void ReportCode(this IFallbackSink sink, string area, string reason, int? storeCode)
    {
        if (StoreCodes.IsCode(storeCode) && sink is IFallbackCodeSink withCode)
        {
            withCode.ReportCode(area, reason, storeCode!.Value);
            return;
        }

        sink.Report(area, reason);
    }
}
