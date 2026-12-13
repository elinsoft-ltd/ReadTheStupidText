#if DEBUG
using DinoReader.Core;
using DinoReader.Core.Playlists;
using DinoReader.Playlists;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application;
using Sirous.Reading.Mobile.Shared.Testing;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader.Testing;

/// <summary>
/// Slice 598 item 14 (Debug only): <c>playlist-seed [count=2] [id=a,b]</c> saves one playlist ("Seeded list", id <c>seeded</c>) holding the named books (<c>id</c>, comma separated) or else the first <c>count</c> books of the shelf, in shelf order, so a flow plays two short books in a row without tapping
/// through the maker. A lapsed book is made by <c>fake-subscription state=expired</c> before it; the books themselves come from <c>import-test-book</c>. Outcome: <c>HOOK playlist-seed ok seeded books=a,b</c> or <c>failed ...</c>.
/// <c>playlist-state</c> writes <c>HOOK playlist-state ok lists=n all-books-music=on|off books=n seeded=a,b</c> so a flow reads what was saved (order and removals).
/// </summary>
internal static partial class DinoTestCommands
{
	private const string PlaylistSeedName = "playlist-seed";
	private const string PlaylistStateName = "playlist-state";
	private const string PlaylistCountKey = "count";
	private const string SeededPlaylistId = "seeded";
	private const string SeededPlaylistName = "Seeded list";
	private const int SeededDefaultCount = 2;

	// Chained from ChainBigShelfHooks (MauiProgram.cs already calls it inside #if DEBUG).
	private static void ChainPlaylistHooks()
	{
		Func<TestHookCommand, string?>? previous = TestHookDispatcher.AppCommands;
		TestHookDispatcher.AppCommands = command => PlaylistCommand(command) ?? previous?.Invoke(command);
		TestHookDispatcher.AppLaunchKeys = TestHookDispatcher.AppLaunchKeys.Concat([PlaylistCountKey]).Distinct().ToList();
	}

	private static string? PlaylistCommand(TestHookCommand command)
	{
		switch (command.Name)
		{
			case PlaylistSeedName:
				int count = int.TryParse(command.Get(PlaylistCountKey, string.Empty), out int parsed) && parsed > 0 ? parsed : SeededDefaultCount;
				string[] named = [.. command.Get(TestHookDispatcher.IdKey, string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];
				_ = BackgroundWork.Run(FallbackArea.Ui, () => PlaylistSeedAsync(count, named), FallbackReason.TapFailed); // PlaylistSeedAsync catches everything itself and logs it
				return StartedOutcome;
			case PlaylistStateName:
				_ = BackgroundWork.Run(FallbackArea.Ui, PlaylistStateAsync, FallbackReason.TapFailed); // PlaylistStateAsync catches everything itself and logs it
				return StartedOutcome;
			default:
				return null;
		}
	}

	private static async Task PlaylistSeedAsync(int count, string[] named)
	{
		try
		{
			IServiceProvider services = IPlatformApplication.Current!.Services;
			IReadOnlyList<Story> shelf = await services.GetRequiredService<IStoryLibrary>().ListAsync();
			// A named book is a package id, story id or title slug (as open-book takes it); a playlist holds story ids, so an unresolved name would show as a skipped book.
			string[] ids = named.Length > 0 ? [.. named.Select(name => BookMatch.Find(shelf, name)?.Id ?? name)] : [.. shelf.Take(count).Select(story => story.Id)];
			var playlist = new Playlist(SeededPlaylistId, SeededPlaylistName, MusicOn: true, ids, IconIndex: 0);
			await services.GetRequiredService<PlaylistStore>().UpdateAsync(state => state with { Playlists = [.. state.Playlists.Where(p => p.Id != SeededPlaylistId), playlist] });
			// books= repeats the names the flow asked for (a flow's expect-log can only know those; a resolved story id differs from the slug), ids= the story ids saved.
			string requested = named.Length > 0 ? string.Join(',', named) : string.Join(',', ids);
			Log($"{PlaylistSeedName} ok {SeededPlaylistId} books={requested} ids={string.Join(',', ids)}");
		}
		catch (Exception ex)
		{
			// no-fallback: Debug-only test hook; the fault is written to the hook log
			Log($"{PlaylistSeedName} failed {TestHookLog.FaultSummary(ex)}");
		}
	}

	private static async Task PlaylistStateAsync()
	{
		try
		{
			PlaylistState state = await IPlatformApplication.Current!.Services.GetRequiredService<PlaylistStore>().LoadAsync();
			Playlist? seeded = state.Playlists.FirstOrDefault(p => p.Id == SeededPlaylistId);
			// Story ids and a store book's package id are both hashes: each book is shown as its title slug, which a flow can name, when the shelf has it.
			IReadOnlyList<Story> shelf = await IPlatformApplication.Current!.Services.GetRequiredService<IStoryLibrary>().ListAsync();
			string[] names = [.. (seeded?.BookIds ?? []).Select(id => shelf.FirstOrDefault(story => story.Id == id) is { } book ? BookMatch.Slug(book.Title) : id)];
			// books= tells a removal apart: a marker is matched as a substring, so the names alone would also match a longer list.
			Log($"{PlaylistStateName} ok lists={state.Playlists.Count} all-books-music={(state.AllBooksMusicOn ? "on" : "off")} books={names.Length} {SeededPlaylistId}={string.Join(',', names)}");
		}
		catch (Exception ex)
		{
			// no-fallback: Debug-only test hook; the fault is written to the hook log
			Log($"{PlaylistStateName} failed {TestHookLog.FaultSummary(ex)}");
		}
	}
}
#endif
