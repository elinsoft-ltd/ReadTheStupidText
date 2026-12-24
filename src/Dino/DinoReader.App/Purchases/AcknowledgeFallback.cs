using Sirous.Reading.Application.Usage;

namespace DinoReader;

/// <summary>Slice 721: the fallback a purchase the store would not confirm is counted as, with the store's code (Google gives the money back after three days when nobody confirms it).</summary>
public static class AcknowledgeFallback
{
    public static void Report(IFallbackSink fallbacks, int storeCode) => fallbacks.ReportCode(FallbackArea.Store, FallbackReason.AcknowledgeFailed, storeCode);
}
