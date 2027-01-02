using System.Resources;

namespace DinoReader.Resources.Strings;

// Slice 648b: the Dino Plus page, the member badge and the member sheet (Features/DinoPlus.resx and its language files).
public static partial class AppResources
{
	private static readonly ResourceManager DinoPlusSet = FeatureSet("DinoPlus");

	public static string DinoPlus_Button => GetFrom(DinoPlusSet);
	public static string DinoPlus_Headline => GetFrom(DinoPlusSet);
	public static string DinoPlus_AllBooksLine => GetFrom(DinoPlusSet);
	public static string DinoPlus_BooksStayYours => GetFrom(DinoPlusSet);
	public static string DinoPlus_Yearly => GetFrom(DinoPlusSet);
	public static string DinoPlus_PeriodYear => GetFrom(DinoPlusSet);
	public static string DinoPlus_Monthly => GetFrom(DinoPlusSet);
	public static string DinoPlus_PeriodMonth => GetFrom(DinoPlusSet);
	public static string DinoPlus_MonthlyBilled => GetFrom(DinoPlusSet);
	public static string DinoPlus_PricesFailed => GetFrom(DinoPlusSet);
	public static string DinoPlus_TryAgain => GetFrom(DinoPlusSet);
	public static string DinoPlus_Loading => GetFrom(DinoPlusSet);
	public static string DinoPlus_Back => GetFrom(DinoPlusSet);
	public static string DinoPlus_MemberTitle => GetFrom(DinoPlusSet);
	public static string DinoPlus_MemberBody => GetFrom(DinoPlusSet);
	public static string DinoPlus_MemberPlan => GetFrom(DinoPlusSet);
	public static string DinoPlus_MemberRenewsOn => GetFrom(DinoPlusSet);
	public static string DinoPlus_MemberEndsOn => GetFrom(DinoPlusSet); // Slice 829 A2
	public static string DinoPlus_StateEnds => GetFrom(DinoPlusSet); // Slice 829 A2
	public static string DinoPlus_MemberBooks => GetFrom(DinoPlusSet);
	public static string DinoPlus_MemberBooksAll => GetFrom(DinoPlusSet);
	public static string DinoPlus_ManageApple => GetFrom(DinoPlusSet);
	public static string DinoPlus_ManageGoogle => GetFrom(DinoPlusSet);
	public static string DinoPlus_ManageMicrosoft => GetFrom(DinoPlusSet);
	public static string DinoPlus_Close => GetFrom(DinoPlusSet);
	public static string DinoPlus_PaymentsBlocked => GetFrom(DinoPlusSet);
	public static string DinoPlus_PaymentsNotAllowed => GetFrom(DinoPlusSet);
	public static string DinoPlus_PaymentNotAccepted => GetFrom(DinoPlusSet);
	public static string DinoPlus_PurchaseFinishing => GetFrom(DinoPlusSet);

	// Slice 777 part A: the growing-library page's worked-out lines, the first payment and renewal words, the cancel lines in each store's own words and the two button words.
	public static string DinoPlus_Savings => GetFrom(DinoPlusSet);
	public static string DinoPlus_PerMonthAbout => GetFrom(DinoPlusSet);
	public static string DinoPlus_OneByOne => GetFrom(DinoPlusSet);
	public static string DinoPlus_EveryBookYear => GetFrom(DinoPlusSet);
	public static string DinoPlus_Today => GetFrom(DinoPlusSet);
	public static string DinoPlus_TodayFree => GetFrom(DinoPlusSet);
	public static string DinoPlus_TodayPay => GetFrom(DinoPlusSet);
	public static string DinoPlus_InSevenDays => GetFrom(DinoPlusSet);
	public static string DinoPlus_FirstPayment => GetFrom(DinoPlusSet);
	public static string DinoPlus_ForYear => GetFrom(DinoPlusSet);
	public static string DinoPlus_ForMonth => GetFrom(DinoPlusSet);
	public static string DinoPlus_TrialThen => GetFrom(DinoPlusSet);
	public static string DinoPlus_PriceWithPeriod => GetFrom(DinoPlusSet);
	public static string DinoPlus_RenewsYear => GetFrom(DinoPlusSet);
	public static string DinoPlus_RenewsMonth => GetFrom(DinoPlusSet);
	public static string DinoPlus_CancelTrialApple => GetFrom(DinoPlusSet);
	public static string DinoPlus_CancelTrialGoogle => GetFrom(DinoPlusSet);
	public static string DinoPlus_CancelTrialMicrosoft => GetFrom(DinoPlusSet);
	public static string DinoPlus_CancelApple => GetFrom(DinoPlusSet);
	public static string DinoPlus_CancelGoogle => GetFrom(DinoPlusSet);
	public static string DinoPlus_CancelMicrosoft => GetFrom(DinoPlusSet);
	public static string DinoPlus_StartPlus => GetFrom(DinoPlusSet);
	public static string DinoPlus_StartTrial => GetFrom(DinoPlusSet);
}
