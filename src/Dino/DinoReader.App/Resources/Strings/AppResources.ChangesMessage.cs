using System.Resources;

namespace DinoReader.Resources.Strings;

// Slice 828: the one-time message for people who already have the app (Features/ChangesMessage.resx and its language files); its OK is Common_Ok.
public static partial class AppResources
{
	private static readonly ResourceManager ChangesMessageSet = FeatureSet("ChangesMessage");

	public static string ChangesMessage_Title => GetFrom(ChangesMessageSet);
	public static string ChangesMessage_Body => GetFrom(ChangesMessageSet);
	public static string ChangesMessage_NewTitle => GetFrom(ChangesMessageSet);
	public static string ChangesMessage_NewBody => GetFrom(ChangesMessageSet);
	public static string ChangesMessage_NewBodyNoPrice => GetFrom(ChangesMessageSet);
	public static string ChangesMessage_BackupTitle => GetFrom(ChangesMessageSet);
	public static string ChangesMessage_BackupBody => GetFrom(ChangesMessageSet);
	public static string ChangesMessage_BackupBodyComputer => GetFrom(ChangesMessageSet);
	public static string ChangesMessage_PlusTitle => GetFrom(ChangesMessageSet);
	public static string ChangesMessage_PlusBody => GetFrom(ChangesMessageSet);
	public static string ChangesMessage_PlusNewTitle => GetFrom(ChangesMessageSet);
	public static string ChangesMessage_PlusNewBody => GetFrom(ChangesMessageSet);
	public static string ChangesMessage_PlusBackupBody => GetFrom(ChangesMessageSet);
	public static string ChangesMessage_PlusBackupBodyComputer => GetFrom(ChangesMessageSet);
}
