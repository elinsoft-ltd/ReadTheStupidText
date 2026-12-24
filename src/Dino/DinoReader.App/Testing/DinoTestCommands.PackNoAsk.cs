#if DEBUG
using DinoReader.Core;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application;
using Sirous.Reading.Mobile.Shared.Testing;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader.Testing;

/// <summary>
/// Slice 720 D1 (Debug only): the three hooks <c>tools/phone/checks/pack-no-ask.ps1</c> needs on top of the existing ones. The app's own code is untouched.
/// <para><c>list-audio-pack id=&lt;test book stem&gt; lang=&lt;code&gt;</c>: the test store lists version 1 of a pack whose clips match the book's text on the phone (the built-in fixture pack matches nothing),
/// also in the book's own language. Without <c>lang</c> none is listed. Outcome: <c>HOOK list-audio-pack ok &lt;book id&gt; &lt;lang&gt;</c>, <c>ok off</c> or <c>failed ...</c>.</para>
/// <para><c>story-sides lang=&lt;code,code|none&gt; [pick=&lt;code&gt;]</c>: saves exactly these side languages the way Settings does (a run of a language that left is stopped by the app) and the reading language.
/// It starts no download. Outcome: <c>HOOK story-sides ok &lt;sides&gt; pick=&lt;code&gt; was &lt;sides&gt; pick=&lt;code&gt;</c>.</para>
/// <para><c>installed-packs id=&lt;book&gt;</c>: outcome <c>HOOK installed-packs ok &lt;book id&gt; &lt;code,code|none&gt;</c>.</para>
/// </summary>
internal static partial class DinoTestCommands
{
	private const string ListAudioPackName = "list-audio-pack";
	private const string StorySidesName = "story-sides";
	private const string InstalledPacksName = "installed-packs";
	private const string PickKey = "pick";
	private const string NoneWord = "none";
	private const char CodeSeparator = ',';
	private const int ListedPackVersion = 1;

	// A pack made by a hook is made for the reader that runs it. A listing that says nothing means reader 1, which the app refuses as soon as ReaderSchema.Version is raised.
	private static BookSchema ThisReader => new(ReaderSchema.Version, []);

	private static string? RunPackNoAsk(TestHookCommand command)
	{
		string id = command.Get(IdKey, string.Empty).Trim();
		string language = command.Get(TestHookDispatcher.LanguageKey, string.Empty).Trim();
		switch (command.Name)
		{
			case ListAudioPackName:
				_ = BackgroundWork.Run(FallbackArea.Store, () => ListAudioPackAsync(id, language), FallbackReason.UpdateCheckFailed); // both catch everything themselves and log it
				return StartedOutcome;
			case StorySidesName:
				return StorySides(language, command.Get(PickKey, string.Empty).Trim());
			case InstalledPacksName:
				_ = BackgroundWork.Run(FallbackArea.Store, () => InstalledPacksAsync(id), FallbackReason.UpdateCheckFailed);
				return StartedOutcome;
			default:
				return null;
		}
	}

	private static async Task ListAudioPackAsync(string stem, string language)
	{
		try
		{
			if (language.Length == 0)
			{
				TestStore.ListPack(null);
				Log($"{ListAudioPackName} ok off");
				return;
			}

			IServiceProvider services = IPlatformApplication.Current!.Services;
			Story? story = TestStore.AllStems.Contains(stem) ? await FindWhenImportedAsync(services.GetRequiredService<IStoryLibrary>(), stem) : null;
			string key = BundledTranslations.Key(language);
			IEnumerable<string>? texts = story is null ? null : await PackFit.PhoneTextsAsync(story, key, CancellationToken.None); // the texts the app itself checks a pack against (Slice 720 D3)
			if (story?.SourceId is not { } bookId || texts is null)
			{
				Log($"{ListAudioPackName} failed no test book {stem} or no table for {language}");
				return;
			}

			string zip = await WriteFixturePackAsync(bookId, key, texts);
			TestStore.ListPack(new TestListedPack(stem, key, new AudioPackInfo(ListedPackVersion, new FileInfo(zip).Length, TestStore.FileScheme + zip) { Schema = ThisReader }));
			Log($"{ListAudioPackName} ok {bookId} {key}");
		}
		catch (Exception ex)
		{
			// no-fallback: Debug test hook, logs the fault
			Log($"{ListAudioPackName} failed {TestHookLog.FaultSummary(ex)}");
		}
	}

	private static string StorySides(string codes, string pick)
	{
		string[] sides = codes == NoneWord ? [] : codes.Split(CodeSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		if (codes.Length == 0 || sides.Any(code => !UiLanguage.IsSupported(code)) || (pick.Length > 0 && !UiLanguage.IsSupported(pick)))
		{
			return $"{TestHookDispatcher.Failed} {TestHookDispatcher.Unknown} {codes} {pick}";
		}

		string was = SidesNow();
		StoryLanguages.SaveSides(StoryLanguageSet.Create(LanguageChoice.Current(), sides));
		if (pick.Length > 0)
		{
			StoryLanguages.SetPick(pick);
		}

		return $"{TestHookDispatcher.Ok} {SidesNow()} was {was}";
	}

	private static string SidesNow() => $"{CodesOf(StoryLanguages.Current().Sides)} pick={StoryLanguages.Pick()}";

	private static string CodesOf(IEnumerable<string> codes)
	{
		string joined = string.Join(CodeSeparator, codes);
		return joined.Length == 0 ? NoneWord : joined;
	}

	private static async Task InstalledPacksAsync(string id)
	{
		try
		{
			IServiceProvider services = IPlatformApplication.Current!.Services;
			Story? story = await FindWhenImportedAsync(services.GetRequiredService<IStoryLibrary>(), id);
			Log(story?.SourceId is { } bookId
				? $"{InstalledPacksName} ok {bookId} {CodesOf(services.GetRequiredService<AudioPackStore>().InstalledLanguages(bookId))}"
				: $"{InstalledPacksName} failed no book {id}");
		}
		catch (Exception ex)
		{
			// no-fallback: Debug test hook, logs the fault
			Log($"{InstalledPacksName} failed {TestHookLog.FaultSummary(ex)}");
		}
	}
}
#endif
