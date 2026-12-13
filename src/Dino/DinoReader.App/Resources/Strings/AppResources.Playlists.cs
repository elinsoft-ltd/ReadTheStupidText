using System.Resources;

namespace DinoReader.Resources.Strings;

// Slice 598: the playlists strings (Features/Playlists.resx and its language files); templates with {0} go through AppResources.Format.
public static partial class AppResources
{
	private static readonly ResourceManager PlaylistsSet = FeatureSet("Playlists");

	public static string Playlists_Title => GetFrom(PlaylistsSet);
	public static string Playlists_Sub => GetFrom(PlaylistsSet);
	public static string Playlists_MusicList => GetFrom(PlaylistsSet);
	public static string Playlists_LockScreenTitle => GetFrom(PlaylistsSet);
	public static string Playlists_LockScreenSub => GetFrom(PlaylistsSet);
	public static string Playlists_DefaultBadge => GetFrom(PlaylistsSet);
	public static string Playlists_AllBooksName => GetFrom(PlaylistsSet);
	public static string Playlists_AllBooksSub => GetFrom(PlaylistsSet);
	public static string Playlists_BookCount => GetFrom(PlaylistsSet);
	public static string Playlists_OneBook => GetFrom(PlaylistsSet);
	public static string Playlists_SkippedCount => GetFrom(PlaylistsSet);
	public static string Playlists_MusicOn => GetFrom(PlaylistsSet);
	public static string Playlists_MusicOff => GetFrom(PlaylistsSet);
	public static string Playlists_AboutLength => GetFrom(PlaylistsSet);
	public static string Playlists_Minutes => GetFrom(PlaylistsSet);
	public static string Playlists_HoursMinutes => GetFrom(PlaylistsSet);
	public static string Playlists_NothingToPlay => GetFrom(PlaylistsSet);
	public static string Playlists_PlayLabel => GetFrom(PlaylistsSet);
	public static string Playlists_New => GetFrom(PlaylistsSet);
	public static string Playlists_EditTitle => GetFrom(PlaylistsSet);
	public static string Playlists_NameLabel => GetFrom(PlaylistsSet);
	public static string Playlists_MusicSwitch => GetFrom(PlaylistsSet);
	public static string Playlists_MusicSwitchSub => GetFrom(PlaylistsSet);
	public static string Playlists_ReadOrder => GetFrom(PlaylistsSet);
	public static string Playlists_WillPlay => GetFrom(PlaylistsSet);
	public static string Playlists_NotOnShelf => GetFrom(PlaylistsSet);
	public static string Playlists_AddBooks => GetFrom(PlaylistsSet);
	public static string Playlists_NothingToAdd => GetFrom(PlaylistsSet);
	public static string Playlists_Save => GetFrom(PlaylistsSet);
	public static string Playlists_Delete => GetFrom(PlaylistsSet);
	public static string Playlists_DeleteAsk => GetFrom(PlaylistsSet);
	public static string Playlists_RemoveBook => GetFrom(PlaylistsSet);
	public static string Playlists_MoveBook => GetFrom(PlaylistsSet);
	public static string Playlists_Back => GetFrom(PlaylistsSet);
	public static string Playlists_BackToPlaylists => GetFrom(PlaylistsSet);
	public static string Playlists_PreviousStory => GetFrom(PlaylistsSet);
	public static string Playlists_NextStory => GetFrom(PlaylistsSet);
	public static string Playlists_StoryOf => GetFrom(PlaylistsSet);
	public static string Playlists_UnlockedCountdown => GetFrom(PlaylistsSet);
	public static string Playlists_Cancel => GetFrom(PlaylistsSet);
	public static string Playlists_AllBooksNote => GetFrom(PlaylistsSet);
	public static string Playlists_SaveFailed => GetFrom(PlaylistsSet);
}
