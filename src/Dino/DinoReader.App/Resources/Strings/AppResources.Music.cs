using System.Resources;

namespace DinoReader.Resources.Strings;

// Slice 484: the background music's strings (Features/Music.resx and its language files): the Settings Listening row, the music page, the About credits heading.
public static partial class AppResources
{
	private static readonly ResourceManager MusicSet = FeatureSet("Music");

	public static string Music_Title => GetFrom(MusicSet);
	public static string Music_Subtitle => GetFrom(MusicSet);
	public static string Music_Quiet => GetFrom(MusicSet);
	public static string Music_Medium => GetFrom(MusicSet);
	public static string Music_Loud => GetFrom(MusicSet);
	public static string Music_PreviewPlace => GetFrom(MusicSet);
	public static string Music_PauseTrack => GetFrom(MusicSet);
	public static string Music_PreviousTrack => GetFrom(MusicSet);
	public static string Music_NextTrack => GetFrom(MusicSet);
	public static string Music_Back10 => GetFrom(MusicSet);
	public static string Music_Ahead10 => GetFrom(MusicSet);
	public static string Music_UseTrack => GetFrom(MusicSet);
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
	public static string Music_RowWaiting => GetFrom(MusicSet);
	public static string Music_RowDownloading => GetFrom(MusicSet);
	public static string Music_RowRetry => GetFrom(MusicSet);
	public static string Music_ListWaiting => GetFrom(MusicSet);
	public static string Music_ListFailed => GetFrom(MusicSet);
	public static string Music_Which => GetFrom(MusicSet);
	public static string Music_DinoAndMine => GetFrom(MusicSet);
	public static string Music_OnlyMine => GetFrom(MusicSet);
	public static string Music_AddOwn => GetFrom(MusicSet);
	public static string Music_OwnCount => GetFrom(MusicSet);
	public static string Music_OwnHelper => GetFrom(MusicSet);
	public static string Music_Yours => GetFrom(MusicSet);
	public static string Music_RemoveTrack => GetFrom(MusicSet);
	public static string Music_RemoveAsk => GetFrom(MusicSet);
	public static string Music_Remove => GetFrom(MusicSet);
	public static string Music_TooBig => GetFrom(MusicSet);
	public static string Music_WrongKind => GetFrom(MusicSet);
	public static string Music_CantPlay => GetFrom(MusicSet);
	public static string Music_Full => GetFrom(MusicSet);
	public static string Music_Copying => GetFrom(MusicSet);
}
