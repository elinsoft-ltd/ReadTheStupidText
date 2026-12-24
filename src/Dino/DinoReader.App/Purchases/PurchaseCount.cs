using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// Slice 455: one buy, restore or code outcome (the <c>purchase</c> usage count), recorded by <see cref="BookPurchases"/>. <paramref name="BookId"/> and <paramref name="Language"/> are the store book's package id and language
/// for a book count and null for everything else. <paramref name="StoreCode"/> (Slice 721) is the number of a <c>failed</c> buy (<see cref="Sirous.Reading.Application.Usage.StoreCodes"/>) and <paramref name="Seconds"/> the whole seconds
/// from the press on Buy to the outcome; both null for every other count. Never a price, an account, a transaction or a receipt.
/// </summary>
public sealed record PurchaseCount(string What, string Outcome, string? Offer = null, string? BookId = null, string? Language = null, PurchaseMark Mark = PurchaseMark.None, string? Id = null, int? StoreCode = null, int? Seconds = null)
{
    public string Detail => PurchaseDetail.Of(What, Outcome, Offer);
}
