using System.Resources;

namespace DinoReader.Resources.Strings;

// Slice 484: the background music's strings (Features/Music.resx and its language files): the Settings Listening row, the music page, the About credits heading.
public static partial class AppResources
{
	private static readonly ResourceManager MusicSet = FeatureSet("Music");

	public static string Music_Title => GetFrom(MusicSet);
	public static string Music_Group => GetFrom(MusicSet);
	public static string Music_SwitchTitle => GetFrom(MusicSet);
	public static string Music_SwitchSub => GetFrom(MusicSet);
	public static string Music_LoudnessTitle => GetFrom(MusicSet);
	public static string Music_LoudnessHelper => GetFrom(MusicSet);
	public static string Music_ModeTitle => GetFrom(MusicSet);
	public static string Music_ModeNext => GetFrom(MusicSet);
	public static string Music_ModeRepeat => GetFrom(MusicSet);
	public static string Music_RepeatTitle => GetFrom(MusicSet);
	public static string Music_PlaylistTitle => GetFrom(MusicSet);
	public static string Music_Reset => GetFrom(MusicSet);
	public static string Music_WholePlaylist => GetFrom(MusicSet);
	public static string Music_CreditsTitle => GetFrom(MusicSet);
	public static string Music_MoveTrack => GetFrom(MusicSet);
	public static string Music_TickTrack => GetFrom(MusicSet);
	public static string Music_PickTrack => GetFrom(MusicSet);
	public static string Music_Getting => GetFrom(MusicSet);
	public static string Music_GetFailed => GetFrom(MusicSet);
}
