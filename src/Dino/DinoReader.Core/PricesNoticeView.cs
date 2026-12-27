namespace DinoReader.Core;

/// <summary>
/// Slice 633 item 14 (Slice 647 parts B to D, Slice 754 part D): what the Store page shows for its page-wide price notice, decided apart from the page so a test can reach it.
/// <see cref="Failed"/> is the one message block with Try again (the retries ended, or the store says it cannot take payments here, or the device may not pay); each of the three has its own words, chosen by the page from the notice itself.
/// <see cref="Loading"/> is the one "Checking prices…" strip. None of the two shows for <see cref="PriceNotice.None"/>.
/// </summary>
public readonly record struct PricesNoticeView(bool Failed, bool Loading)
{
    public static PricesNoticeView Of(PriceNotice notice) =>
        new(notice is PriceNotice.Failed or PriceNotice.PaymentsBlocked or PriceNotice.PaymentsNotAllowed, notice == PriceNotice.Loading);

    /// <summary>True when a block that now shows <paramref name="shownNow"/> has to be changed to show <paramref name="wanted"/>; the page touches a block only then.</summary>
    public static bool Changes(bool shownNow, bool wanted) => shownNow != wanted;
}
