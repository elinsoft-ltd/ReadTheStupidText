using System.Resources;

namespace DinoReader.Resources.Strings;

// Slice 648b: the Dino Plus page, the member badge and the member sheet (Features/DinoPlus.resx and its language files).
public static partial class AppResources
{
	private static readonly ResourceManager DinoPlusSet = FeatureSet("DinoPlus");

	public static string DinoPlus_Button => GetFrom(DinoPlusSet);
	public static string DinoPlus_Headline => GetFrom(DinoPlusSet);
	public static string DinoPlus_Benefit1 => GetFrom(DinoPlusSet);
	public static string DinoPlus_Benefit2 => GetFrom(DinoPlusSet);
	public static string DinoPlus_Benefit3 => GetFrom(DinoPlusSet);
	public static string DinoPlus_BestValue => GetFrom(DinoPlusSet);
	public static string DinoPlus_Yearly => GetFrom(DinoPlusSet);
	public static string DinoPlus_YearlyBilled => GetFrom(DinoPlusSet);
	public static string DinoPlus_Monthly => GetFrom(DinoPlusSet);
	public static string DinoPlus_MonthlyBilled => GetFrom(DinoPlusSet);
	public static string DinoPlus_Continue => GetFrom(DinoPlusSet);
	public static string DinoPlus_Restore => GetFrom(DinoPlusSet);
	public static string DinoPlus_PricesFailed => GetFrom(DinoPlusSet);
	public static string DinoPlus_TryAgain => GetFrom(DinoPlusSet);
	public static string DinoPlus_Loading => GetFrom(DinoPlusSet);
	public static string DinoPlus_Back => GetFrom(DinoPlusSet);
	public static string DinoPlus_MemberTitle => GetFrom(DinoPlusSet);
	public static string DinoPlus_MemberBody => GetFrom(DinoPlusSet);
	public static string DinoPlus_MemberPlan => GetFrom(DinoPlusSet);
	public static string DinoPlus_MemberRenewsOn => GetFrom(DinoPlusSet);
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
}
