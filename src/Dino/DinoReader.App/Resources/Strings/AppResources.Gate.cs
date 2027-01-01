using System.Globalization;
using System.Resources;
using DinoReader.Core;

namespace DinoReader.Resources.Strings;

// The grown-up gate's question (Slices 774b, 803; Features/Gate.resx and its language files).
public static partial class AppResources
{
	private static readonly ResourceManager GateSet = FeatureSet("Gate");

	public static string Gate_Question => GetFrom(GateSet);
	public static string Gate_NotQuite => GetFrom(GateSet);
	public static string Gate_BackToMyBooks => GetFrom(GateSet);

	/// <summary>The gate's question as a sentence ("What is 27 plus 48?"): what a screen reader says.</summary>
	public static string GateQuestion(int left, int right) => Format(Gate_Question, GateNumber(left), GateNumber(right));

	/// <summary>The gate's question as it is shown ("27 + 48 = ?"), in the language's digits.</summary>
	public static string GateSum(int left, int right) => GateChallenge.SumText(left, right, BackCover_Digits);

	private static string GateNumber(int number) => NativeDigits.Shown(number.ToString(CultureInfo.InvariantCulture), BackCover_Digits);
}
