using System.Resources;
using DinoReader.Core;

namespace DinoReader.Resources.Strings;

// Slice 774b: the grown-up gate's question in words (Features/Gate.resx and its language files).
public static partial class AppResources
{
	private static readonly ResourceManager GateSet = FeatureSet("Gate");

	public static string Gate_Question => GetFrom(GateSet);
	public static string Gate_NotQuite => GetFrom(GateSet);
	public static string Gate_BackToMyBooks => GetFrom(GateSet);
	public static string Gate_Number3 => GetFrom(GateSet);
	public static string Gate_Number4 => GetFrom(GateSet);
	public static string Gate_Number5 => GetFrom(GateSet);
	public static string Gate_Number6 => GetFrom(GateSet);
	public static string Gate_Number7 => GetFrom(GateSet);
	public static string Gate_Number8 => GetFrom(GateSet);
	public static string Gate_Number9 => GetFrom(GateSet);
	public static string Gate_Number12 => GetFrom(GateSet);
	public static string Gate_Number13 => GetFrom(GateSet);
	public static string Gate_Number14 => GetFrom(GateSet);
	public static string Gate_Number15 => GetFrom(GateSet);
	public static string Gate_Number16 => GetFrom(GateSet);
	public static string Gate_Number17 => GetFrom(GateSet);
	public static string Gate_Number18 => GetFrom(GateSet);
	public static string Gate_Number19 => GetFrom(GateSet);

	/// <summary>The gate's whole question with both numbers in words ("What is fourteen times six?"): the text shown and the text read out.</summary>
	public static string GateQuestion(int left, int right) => Format(Gate_Question, GateNumber(left), GateNumber(right));

	private static string GateNumber(int number) => GetFrom(GateSet, GateWords.KeyOf(number));
}
