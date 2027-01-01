using DinoReader.Core;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Reading;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;
using Sirous.Reading.Mobile.Shared;
using DinoReader.Resources.Strings;

namespace DinoReader;

// Slice 552: the reading page's sound-pack status line, repair card and repair trigger (Slice 360), moved out of ReadingPage.xaml.cs.
public partial class ReadingPage
{
	private bool _pieceLacksAudio; // the piece now shown has no clip: the audio status line is shown
	private readonly PackRepairCard _soundCard; // Slice 360: SS2-SS4, built in the constructor beside the SS1 pill
	private readonly HashSet<string> _missingOnPlayReported = []; // books (with language) already counted as pack_missing_on_play on this visit
	private readonly PreviewSilenceLog _previewSilence = new(); // Slice 804 C: the languages of this preview open already counted as silent
#if DEBUG
	private string? _shownSoundState; // Debug marker dedupe
#endif

	// Slice 360 (Design SS2-SS4): the card for "no internet" / "couldn't get the sound" sits in the same strip as the SS1 pill (ReadingPage.xaml row 2); only one of the two shows at a time.
	private PackRepairCard AddSoundCard()
	{
		var card = new PackRepairCard(language => SwitchLanguageAsync(_story!, language, restart: true, remember: false), StoryLanguages.Current().Main) { IsVisible = false, Margin = new Thickness(14, 10, 14, 0) };
		Grid.SetRow(card, Grid.GetRow(StatusPill));
		((Grid)StatusPill.Parent).Children.Add(card);
		return card;
	}

	private void OnPieceAudio(bool hasClip)
	{
		_pieceLacksAudio = !hasClip;
		ShowAudioStatus();
	}

	// A piece with no clip is only shown for a beat, so the page says why there is no sound (Slice 360, Design SS1-SS4): the book's sound is downloading (SS1, the percent), there is no internet (SS2, or SS4
	// with nothing to switch to), the pack is missing on the server or failed (SS3), or the book simply has none. Shown while a read is going and its current piece has no clip; the intro's demo read is this same page.
	private void ShowAudioStatus()
	{
		if (_session.State == SessionState.Idle)
		{
			_pieceLacksAudio = false; // a stopped read says nothing; the next read's first piece sets it again
		}

		if (!_pieceLacksAudio || _story is not { } book)
		{
			HideAudioStatus();
			return;
		}

		if (_preview is not null)
		{
			ShowPreviewNoSound(book); // Slice 648 E3: a preview has no shelf pack to repair or wait for; a language with no listed sound says "no sound" as a shelf book without any does
			ReportPreviewNoSound(book, _preview); // Slice 804 C: and the silence is counted, once per open and language
			return;
		}

		string language = ReadIn(book);
		string nativeName = LanguageNames.NativeName(language);
		PackSoundView view = PackView(book, language);
		ReportMissingOnPlay(book, language, view);
		LogSoundState(view);
		switch (view.Kind)
		{
			case PackSoundKind.Getting:
				_soundCard.IsVisible = false;
				StatusPill.Show(new SoundStatusPillState(SoundStatusKind.Getting, view.Percent, PercentTotal), AppResources.Format(AppResources.Reading_GettingBookSound, nativeName, view.Percent), nativeName);
				StatusPill.IsVisible = true;
				break;
			case PackSoundKind.NoInternet:
			case PackSoundKind.Failed:
				StatusPill.IsVisible = false;
				_soundCard.Show(view, nativeName, view.SwitchTo is { } other ? LanguageNames.NativeName(other) : null);
				_soundCard.IsVisible = true;
				break;
			default:
				_soundCard.IsVisible = false;
				StatusPill.Show(new SoundStatusPillState(SoundStatusKind.NoSound), AppResources.Reading_NoSound, nativeName);
				StatusPill.IsVisible = true;
				break;
		}
	}

	private void ShowPreviewNoSound(Story book)
	{
		_soundCard.IsVisible = false;
		string nativeName = LanguageNames.NativeName(ReadIn(book));
		StatusPill.Show(new SoundStatusPillState(SoundStatusKind.NoSound), AppResources.Reading_NoSound, nativeName);
		StatusPill.IsVisible = true;
	}

	// Slice 804 C: a silent preview is counted with its reason. Not while a language switch is still fetching its sound (that is not a failure yet), nor when the sound is on the phone (one silent piece of it); the rules are PreviewSilenceLog (Core).
	private void ReportPreviewNoSound(Story book, PreviewReading preview)
	{
		string language = ReadIn(book);
		if (_previewSilence.Take(preview.Item, language, fetching: _previewSwitch.Downloading, hasSound: preview.HasSound) is not { } silence)
		{
			return;
		}

		string reason = silence == PreviewSilence.Unlisted ? FallbackReason.PreviewNoSoundUnlisted : FallbackReason.PreviewNoSoundFailed;
		_usage.RecordFallback(book, FallbackArea.PremadeAudio, reason, language);
	}

	private const int PercentTotal = 100;

	private void HideAudioStatus()
	{
		StatusPill.IsVisible = false;
		_soundCard.IsVisible = false;
	}

	// Never promises sound that is not coming: a book with no store id (an own book) is "no sound"; a store book's pack is judged by the repair state (a try running, no internet, a failed or missing pack).
	// "Read in {other}" is offered only for a family language whose sound for this book is on the phone (the language button's own list).
	private PackSoundView PackView(Story book, string language)
	{
		if (book.SourceId is not { } id)
		{
			return PackSoundView.Nothing;
		}

		var shelfAudio = _services.GetRequiredService<ShelfAudioPacks>();
		string? switchTo = PackSoundView.OtherInstalledLanguage(_readable, language, other => shelfAudio.HasPack(other, id));
		// The one expectation rule decides whether a pack is coming (known listing, else a store book in a language other than its own); an installed or not-expected pack says nothing.
		return shelfAudio.Repair.ViewOf(id, language, switchTo, shelfAudio.ExpectationFor(book, language), shelfAudio.HasPack(language, id));
	}

	// Slice 360: the case this slice is about shows in the data, once per book and language per visit.
	private void ReportMissingOnPlay(Story book, string language, PackSoundView view)
	{
		if (view.Kind is PackSoundKind.NoInternet or PackSoundKind.Failed)
		{
			ReportMissingOnPlay(book, language);
		}
	}

	private void ReportMissingOnPlay(Story book, string language)
	{
		if (_missingOnPlayReported.Add($"{book.SourceId}/{language}"))
		{
			_usage.RecordFallback(book, FallbackArea.PremadeAudio, FallbackReason.PackMissingOnPlay, language);
		}
	}

	private void LogSoundState(PackSoundView view)
	{
#if DEBUG
		string state = $"kind={view.Kind} percent={view.Percent} switch={(view.HasSwitch ? "yes" : "no")}";
		if (state != _shownSoundState)
		{
			_shownSoundState = state;
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Reading] sound-state {state}"); // Slice 360: a flow reads which of the four states the page chose
		}
#endif
	}

	// Slice 360 (Decision 2): opening a book whose sound is missing in a family language tries its packs at once, ignoring the hour; the repair state shows the result on the page.
	private void RepairMissingSound()
	{
		if (_story is not { SourceId: { } id } book || _preview is not null)
		{
			return;
		}

		var shelfAudio = _services.GetRequiredService<ShelfAudioPacks>();
		shelfAudio.Prefer(id); // Slice 720: a read may wait for this book's pack (the onboarding's demo too), so the shelf's runs take it next
		if (_demoRead)
		{
			return; // a demo read repairs nothing
		}

		IReadOnlyList<string> missing = shelfAudio.MissingExpectedLanguages(book);
		if (missing.Count > 0)
		{
			shelfAudio.Repair.OnBookOpened(id, missing); // even with no listing: offline it records Offline entries, so the network coming back retries
		}
	}

	private void OnRepairChanged() => MainThread.BeginInvokeOnMainThread(ShowAudioStatus);
}
