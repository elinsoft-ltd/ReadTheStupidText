#if DEBUG
using DinoReader.Core;

namespace DinoReader.Testing;

/// <summary>
/// Slice 641 (Debug only): <c>store-pack-schema id=&lt;test book stem&gt; lang=&lt;code&gt; schema=&lt;n&gt; [compatible=&lt;n,n&gt;]</c> makes the test store list a sound pack in that language for that book
/// with those <c>Schema-version</c> and <c>Compatibility-Schema-Versions</c> fields. The book's package is served unchanged, and an update keeps the stored title, so a flow reads from the
/// <c>book_update</c> log line whether a newer copy was taken. Without <c>schema</c> the listing is the normal one again.
/// The listed pack is version 1, so a flow installs its own fixture pack above it first (<c>install-audio-pack version=9999</c>) and nothing is downloaded for it.
/// Outcome: <c>HOOK store-pack-schema ok &lt;stem&gt; &lt;lang&gt; schema=&lt;n&gt; compatible=&lt;list&gt;</c>, <c>HOOK store-pack-schema ok off</c> or <c>failed ...</c>.
/// </summary>
internal static partial class DinoTestCommands
{
	private const string PackSchemaName = "store-pack-schema";
	private const string SchemaKey = "schema";
	private const string CompatibleKey = "compatible";
	private const char CompatibleSeparator = ',';

	private static string PackSchema(string stem, string language, string schema, string compatible)
	{
		if (schema.Length == 0)
		{
			TestStore.ListPackSchema(null);
			Log($"{PackSchemaName} ok off");
			return StartedOutcome;
		}

		if (!TestStore.AllStems.Contains(stem) || language.Length == 0 || !int.TryParse(schema, out int version) || version < 1)
		{
			Log($"{PackSchemaName} failed needs a test book stem, lang and schema>=1: id={stem} lang={language} schema={schema}");
			return StartedOutcome;
		}

		int[] older = [.. compatible.Split(CompatibleSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(text => int.TryParse(text, out int number) ? number : 0).Where(number => number > 0)];
		string key = BundledTranslations.Key(language);
		TestStore.ListPackSchema(new TestPackSchema(stem, key, new BookSchema(version, older)));
		Log($"{PackSchemaName} ok {stem} {key} schema={version} compatible={string.Join(CompatibleSeparator, older)}");
		return StartedOutcome;
	}
}
#endif
