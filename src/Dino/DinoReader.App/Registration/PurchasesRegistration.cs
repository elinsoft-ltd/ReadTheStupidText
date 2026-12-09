using Microsoft.Extensions.DependencyInjection;

namespace DinoReader.Registration;

public static class PurchasesRegistration
{
	/// <summary>Buying books: the platform store behind a switch, the purchase and sales services.</summary>
	public static IServiceCollection AddPurchases(this IServiceCollection services)
	{
		services.AddSingleton(_ => new SwitchablePurchases(PlatformPurchases.Create())); // Slice 346: the platform store (Play Billing, StoreKit, Windows Store); the Debug hook swaps a fake in
		services.AddSingleton<IBookPurchases>(provider => provider.GetRequiredService<SwitchablePurchases>());
		services.AddSingleton<BookPurchases>();
		services.AddSingleton<BookSales>(); // the one place that knows whether books are sold (remote switch) and holds the store's proofs
		return services;
	}
}
