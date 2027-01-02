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

	// Slice 826 part E: the choose-your-ways control and its Settings page (boards LockSettings and Settings).
	public static string LockWays_Title => GetFrom(LockWaysSet);
	public static string LockWays_Intro => GetFrom(LockWaysSet);
	public static string LockWays_SumName => GetFrom(LockWaysSet);
	public static string LockWays_FaceSub => GetFrom(LockWaysSet);
	public static string LockWays_PasscodeSub => GetFrom(LockWaysSet);
	public static string LockWays_SumSub => GetFrom(LockWaysSet);
	public static string LockWays_Default => GetFrom(LockWaysSet);
	public static string LockWays_MakeDefault => GetFrom(LockWaysSet);
	public static string LockWays_TurnedOff => GetFrom(LockWaysSet);
	public static string LockWays_Change => GetFrom(LockWaysSet);
	public static string LockWays_WarnFace => GetFrom(LockWaysSet);
	public static string LockWays_WarnFinger => GetFrom(LockWaysSet);
	public static string LockWays_WarnEither => GetFrom(LockWaysSet);
	public static string LockWays_WarnHello => GetFrom(LockWaysSet);
	public static string LockWays_Allow => GetFrom(LockWaysSet);
	public static string LockWays_MakeDefaultFor => GetFrom(LockWaysSet);
	public static string LockWays_DefaultFor => GetFrom(LockWaysSet);
	public static string LockWays_Working => GetFrom(LockWaysSet);

	// Slice 826 part F: the sentence setup and the update page add to the warning line (board SetupLock).
	public static string LockWays_ChangeAnyTime => GetFrom(LockWaysSet);

	// Slice 826 part F: the setup step's heading and line (board SetupLock).
	public static string LockWays_SetupTitle => GetFrom(LockWaysSet);
	public static string LockWays_SetupSub => GetFrom(LockWaysSet);

	/// <summary>The warning line under the cards, worded for what the phone saves under this name ("Any face saved ...", "Any finger saved ...", "Any face or finger ...", Windows Hello's sign-in).</summary>
	public static string LockWaysWarning(BiometricName name)
	{
		string text = name switch
		{
			BiometricName.FaceId or BiometricName.OpticId => LockWays_WarnFace,
			BiometricName.TouchId => LockWays_WarnFinger,
			BiometricName.WindowsHello => LockWays_WarnHello,
			_ => LockWays_WarnEither,
		};
		return Format(text, GateFaceName(name));
	}

	/// <summary>A way's name on its card: the phone's own name for face or fingerprint, "Passcode", "Hold and a sum".</summary>
	public static string LockWayName(LockWay way, BiometricName name) => way switch
	{
		LockWay.Face => GateFaceName(name),
		LockWay.Passcode => Gate_Passcode,
		_ => LockWays_SumName,
	};

	/// <summary>The words under a way's name on its card.</summary>
	public static string LockWaySub(LockWay way) => way switch
	{
		LockWay.Face => LockWays_FaceSub,
		LockWay.Passcode => LockWays_PasscodeSub,
		_ => LockWays_SumSub,
	};

	/// <summary>The words at the right of a card: "Default", "Make default" or "Turned off".</summary>
	public static string LockDefaultWords(LockDefaultLabel label) => label switch
	{
		LockDefaultLabel.Default => LockWays_Default,
		LockDefaultLabel.MakeDefault => LockWays_MakeDefault,
		_ => LockWays_TurnedOff,
	};

	/// <summary>The passcode's length in the language's own digits, for "{0} numbers that ...".</summary>
	public static string PasscodeLengthShown => PasscodeDigit(Passcode.Length);

	/// <summary>What a screen reader says of the dots: how many numbers are typed, never which ("1 of 4 numbers typed").</summary>
	public static string PasscodeTypedSaid(int typed) => Format(Passcode_Typed, PasscodeDigit(typed), PasscodeDigit(Passcode.Length));

	/// <summary>One key's face in the language's own digits.</summary>
	public static string PasscodeDigit(int number) => NativeDigits.Shown(number.ToString(System.Globalization.CultureInfo.InvariantCulture), BackCover_Digits);
}
