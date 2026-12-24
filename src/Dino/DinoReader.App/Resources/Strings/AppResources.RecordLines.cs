using System.Resources;

namespace DinoReader.Resources.Strings;

// Slice 486: the strings of the two steps around a book on the Record screen, its name and its ending line (Features/RecordLines.resx and its language files).
public static partial class AppResources
{
	private static readonly ResourceManager RecordLinesSet = FeatureSet("RecordLines");

	public static string RecordLines_TitleStep => GetFrom(RecordLinesSet);
	public static string RecordLines_SayTitle => GetFrom(RecordLinesSet);
	public static string RecordLines_EndingStep => GetFrom(RecordLinesSet);
	public static string RecordLines_SayEnding => GetFrom(RecordLinesSet);
	public static string RecordLines_RecordedFor => GetFrom(RecordLinesSet);
	public static string RecordLines_RecordAgain => GetFrom(RecordLinesSet);
}
