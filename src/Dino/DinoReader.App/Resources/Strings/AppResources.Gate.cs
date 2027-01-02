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

	// Slice 826 part D: the lock's other ways (the boards LockFace, LockFaceNo, PassEnter, PassForgot).
	public static string Gate_LookAtPhone => GetFrom(GateSet);
	public static string Gate_UnlockWith => GetFrom(GateSet);
	public static string Gate_Failed => GetFrom(GateSet);
	public static string Gate_FailedSub => GetFrom(GateSet);
	public static string Gate_TryAgain => GetFrom(GateSet);
	public static string Gate_FaceFinger => GetFrom(GateSet);
	public static string Gate_FaceFingerUnlock => GetFrom(GateSet);
	public static string Gate_FaceFingerFailed => GetFrom(GateSet);
	public static string Gate_FaceFingerAgain => GetFrom(GateSet);
	public static string Gate_Passcode => GetFrom(GateSet);
	public static string Gate_Sum => GetFrom(GateSet);
	public static string Gate_EnterPasscode => GetFrom(GateSet);
	public static string Gate_WrongPasscode => GetFrom(GateSet);
	public static string Gate_PasscodeWait => GetFrom(GateSet);
	public static string Gate_Forgot => GetFrom(GateSet);
	public static string Gate_PhoneCode => GetFrom(GateSet);
	public static string Gate_PhoneCodeAsk => GetFrom(GateSet);
	public static string Gate_NewPasscode => GetFrom(GateSet);
	public static string Gate_UnlockDino => GetFrom(GateSet);
	public static string Gate_FaceId => GetFrom(GateSet);
	public static string Gate_TouchId => GetFrom(GateSet);
	public static string Gate_GettingReady => GetFrom(GateSet);
	public static string Gate_CheckingPasscode => GetFrom(GateSet);

	private const string OpticId = "Optic ID"; // Apple's and Microsoft's own names, the same in every language
	private const string WindowsHello = "Windows Hello";

	/// <summary>The phone's own name for face or fingerprint: the button that offers it.</summary>
	public static string GateFaceName(BiometricName name) => name switch
	{
		BiometricName.FaceId => Gate_FaceId,
		BiometricName.TouchId => Gate_TouchId,
		BiometricName.OpticId => OpticId,
		BiometricName.WindowsHello => WindowsHello,
		_ => Gate_FaceFinger,
	};

	/// <summary>The heading while the phone asks: "Look at your phone" where it reads a face; elsewhere, where a finger or a PIN may be asked, the way is named.</summary>
	public static string GateFaceTitle(BiometricName name) => name is BiometricName.FaceId or BiometricName.OpticId ? Gate_LookAtPhone : GateFaceUnlock(name);

	/// <summary>What a screen reader says of the round button: "Unlock with Face ID".</summary>
	public static string GateFaceUnlock(BiometricName name) => HasOwnName(name) ? Format(Gate_UnlockWith, GateFaceName(name)) : Gate_FaceFingerUnlock;

	public static string GateFaceFailed(BiometricName name) => HasOwnName(name) ? Format(Gate_Failed, GateFaceName(name)) : Gate_FaceFingerFailed;

	public static string GateFaceAgain(BiometricName name) => HasOwnName(name) ? Format(Gate_TryAgain, GateFaceName(name)) : Gate_FaceFingerAgain;

	/// <summary>"Wait 30 s, then try again.", in the language's digits.</summary>
	public static string GatePasscodeWait(int seconds) => Format(Gate_PasscodeWait, GateNumber(seconds));

	private static bool HasOwnName(BiometricName name) => name is BiometricName.FaceId or BiometricName.TouchId or BiometricName.OpticId or BiometricName.WindowsHello;

	private static string GateNumber(int number) => NativeDigits.Shown(number.ToString(CultureInfo.InvariantCulture), BackCover_Digits);
}
