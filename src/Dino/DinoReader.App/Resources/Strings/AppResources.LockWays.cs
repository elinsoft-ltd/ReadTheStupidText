using System.Resources;
using DinoReader.Core;

namespace DinoReader.Resources.Strings;

// Slice 826 part B: the Make a passcode page's words (Features/LockWays.resx and its language files).
public static partial class AppResources
{
	private static readonly ResourceManager LockWaysSet = FeatureSet("LockWays");

	public static string Passcode_Title => GetFrom(LockWaysSet);
	public static string Passcode_TitleAgain => GetFrom(LockWaysSet);
	public static string Passcode_TitleSaved => GetFrom(LockWaysSet);
	public static string Passcode_Sub => GetFrom(LockWaysSet);
	public static string Passcode_SubAgain => GetFrom(LockWaysSet);
	public static string Passcode_SubSaved => GetFrom(LockWaysSet);
	public static string Passcode_Mismatch => GetFrom(LockWaysSet);
	public static string Passcode_Typed => GetFrom(LockWaysSet);
	public static string Passcode_Skip => GetFrom(LockWaysSet);

	/// <summary>The passcode's length in the language's own digits, for "{0} numbers that ...".</summary>
	public static string PasscodeLengthShown => PasscodeDigit(Passcode.Length);

	/// <summary>What a screen reader says of the dots: how many numbers are typed, never which ("1 of 4 numbers typed").</summary>
	public static string PasscodeTypedSaid(int typed) => Format(Passcode_Typed, PasscodeDigit(typed), PasscodeDigit(Passcode.Length));

	/// <summary>One key's face in the language's own digits.</summary>
	public static string PasscodeDigit(int number) => NativeDigits.Shown(number.ToString(System.Globalization.CultureInfo.InvariantCulture), BackCover_Digits);
}
