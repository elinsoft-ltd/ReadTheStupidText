using System.Diagnostics;
using DinoReader.Core;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Mobile.Shared;
using Sirous.Reading.Mobile.Shared.Crashes;
using DinoReader.Resources.Strings;

namespace DinoReader;

// Slice 552: the reading page's story-language button and switch, moved out of ReadingPage.xaml.cs.
public partial class ReadingPage
{
	private readonly StoryLanguageButton _languageButton; // Slice 173: the child's story-language button, shown only when this book can be read in two or more story languages
	private int _languageButtonVersion; // bumped by every UpdateLanguageButtonAsync call; a result of an older call is dropped
	private IReadOnlyList<string> _readable = []; // the story languages this book can be read in right now (with nothing to download)

	// A book that can only be read one way (an own book on Windows or without its pack, a family with one story language) has no button and reads in the app
	// language; otherwise the child's pick applies, as long as this book can be read in it. A recorded book keeps the button (Slice 286: each language has its own takes).
	private async Task RefreshLanguageButtonAsync()
	{
		if (_story is not { } story)
		{
			return;
		}

		if (_preview is { } preview)
		{
			SettlePreviewLanguage(preview); // Slice 648 E3: a free preview reads in the language the store settled for it, with no switch
			return;
		}

		StoryLanguageSet set = StoryLanguages.Current();
		var translator = _services.GetRequiredService<StoryTranslator>();
		bool switchable = LanguagePick.BookSwitchable(set.HasChoice);
		_readable = switchable ? await ReadableLanguagesAsync(story, set, translator) : [];
		string effective = EffectiveLanguage(set);
		_session.SetReadingLanguage(effective);
		_languageButton.SetLanguage(effective);
		_languageButton.IsVisible = _readable.Count >= 2;
		ApplyLanguageChrome();
	}

	// The child's pick when the book can be read in it (its voice, and for an own book its translation pack, are on the phone); else the app language, or when that is not on the list either the list's first language, so the button
	// never shows a flag that is not in its own list. With no choice to offer the book reads in the app language.
	private string EffectiveLanguage(StoryLanguageSet set)
	{
		return LanguagePick.Effective(_readable, set.Main, StoryLanguages.Pick());
	}

	// The languages the child may switch to (Slice 173, Decision 2): the book can be read in it with nothing to download, and the book's pre-made audio in it is already on the phone.
	// The child can never start a download; the audio comes from Settings or the intro, behind the gate (Slice 278 part B: no voice pack is involved any more).
	private async Task<IReadOnlyList<string>> ReadableLanguagesAsync(Story story, StoryLanguageSet set, StoryTranslator translator)
	{
		var readable = new List<string>();
		var shelfAudio = _services.GetRequiredService<ShelfAudioPacks>();
		foreach (string language in set.All)
		{
			if (shelfAudio.OffersBook(language, set.Main, story.SourceId) && await translator.CanReadInAsync(story, language)) // the snapshot's one rule, never the disk
			{
				readable.Add(language);
			}
		}

		return readable;
	}

	// A pack that finished, or an own book that just got its table, changes what the child can switch to; only the choices are worked out again then.
	// The open book is never re-rendered and ReadingLanguage never changes under a read: a newly installed language is used when the child picks it or opens the book again.
	private async Task UpdateLanguageButtonAsync()
	{
		if (_story is not { } story || !_onStack || _preview is not null)
		{
			return;
		}

		int version = ++_languageButtonVersion;
		StoryLanguageSet set = StoryLanguages.Current();
		var translator = _services.GetRequiredService<StoryTranslator>();
		bool switchable = LanguagePick.BookSwitchable(set.HasChoice);
		IReadOnlyList<string> readable = switchable ? await ReadableLanguagesAsync(story, set, translator) : [];
		if (version != _languageButtonVersion || !_onStack)
		{
			return; // a newer call started meanwhile (or the page was left): only the latest result is applied
		}

		if (!readable.SequenceEqual(_readable))
		{
			StoryLanguageMenu.DismissOpen(Root); // a list open over the old choices closes (its Back path resumes the read) rather than staying orphaned
		}

		_readable = readable;
		_languageButton.IsVisible = _readable.Count >= 2;
	}

	// A book's audio pack that finished (the shelf audio run raises Changed after each book) changes what the child can switch to.
	private void OnShelfAudioChanged(object? sender, EventArgs e)
	{
		ShowAudioStatus(); // the audio status line follows the run's progress
		_ = UpdateLanguageButtonSafeAsync();
	}

	private async Task UpdateLanguageButtonSafeAsync()
	{
		try
		{
			await UpdateLanguageButtonAsync();
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			// no-fallback: logged only; the language button keeps its last value
			Debug.WriteLine($"Dino Reader could not refresh the story languages: {ex}");
		}
	}

	// The button sits on the same quiet fill as the view switch, and on the white chip when it floats over a picture.
	private void ApplyLanguageChrome()
	{
		_languageButton.Colour(_theme.ControlFill, _theme.BackIcon);
		_languageButton.SetOnPicture(FloatingHeader || _languageOnPicture, _theme.TextCard); // Slice 698 B4: a preview's button on the picture sits on the white chip too
	}

	// Reading pauses while the list is open; the pick restarts the sentence in the new voice (mock 89), the same language carries on.
	private async Task OnLanguageTappedAsync()
	{
		UiUsage.Tap(UiControls.Language); // Slice 352: the story-language button
		if (_story is not { } story || _readable.Count < 2 || _previewSwitch.Running)
		{
			return; // a preview's switch is still fetching: a second tap does nothing (Slice 693 B3)
		}

		_languageChoosing = true; // Slice 720 C1: a read waiting for its pack stays pending while the list is open and the pick is applied, then reads in the chosen language
		try
		{
			await ChooseLanguageAsync(story);
		}
		finally
		{
			_languageChoosing = false;
		}
	}

	private async Task ChooseLanguageAsync(Story story)
	{
		bool wasActive = PauseForLanguageSwitch();
		_languageButton.SetOpen(true);
		string? picked = await StoryLanguageMenu.PickAsync(Root, _languageButton, _readable, _session.ReadingLanguage, MenuGap, shop: _preview is not null);
		_languageButton.SetOpen(false);
		if (picked is null || picked == _session.ReadingLanguage)
		{
			if (wasActive && _session.State == SessionState.Paused)
			{
				_session.Resume(counted: false);
			}

			return;
		}

		if (_preview is { } preview)
		{
			await SwitchPreviewLanguageAsync(preview, picked, wasActive); // Slice 693 B3: the sound is fetched first; the pick is saved only after it loaded (Slice 698 B4)
			return;
		}

		await SwitchLanguageAsync(_story ?? story, picked, wasActive);
	}

	// Reading pauses while the choice is made; true when a read was running and so goes on after the choice.
	private bool PauseForLanguageSwitch()
	{
		bool wasActive = _session.State is SessionState.Playing or SessionState.Loading;
		if (wasActive)
		{
			_session.Pause(TraceLines.ReadingReason.Other, counted: false); // the app's own pause is not a count
		}

		return wasActive;
	}

	// A shelf book's switch counts with its book; a preview's saved switch counts like the shelf button's, about no book (Slice 698 B4: a preview adds no count of a shelf book). A reading that is not remembered counts nothing new here.
	private void RecordLanguageSwitched(Story story, string language, bool remembered)
	{
		if (_preview is null)
		{
			_usage.Record(UsageEventName.StoryLanguageSwitched, story, language: language);
		}
		else if (remembered)
		{
			_usage.RecordGeneral(UsageEventName.StoryLanguageSwitched, language);
		}
	}

	// Slice 801: a switch to a language whose sound is not on the phone (nothing on its way, none listed, a sound only a newer app can take) changes nothing; one that can still arrive is asked for again.
	private bool ClosedInLanguage(Story story, string language)
	{
		var packs = _services.GetRequiredService<ShelfAudioPacks>();
		if (packs.DoorOf(story, language).Reason is not { } reason)
		{
			return false;
		}

		if (BookDoorAnswer.Closed(reason).CanArrive && story.SourceId is { } id)
		{
			packs.Repair.OnBookOpened(id, [language]);
		}

		_usage.Record(UsageEventName.BookClosed, story, BookDoorUsage.Detail(reason, BookDoorUsage.Tap), language, count: packs.PackLanguagesOnPhone(story));
		return true;
	}

	// remember = false is the "Read in {0}" button of the sound card (Slice 360): this reading only, the child's stored pick is left alone.
	private async Task SwitchLanguageAsync(Story story, string language, bool restart, bool remember = true, Func<bool>? mayStart = null)
	{
		if (_preview is null && ClosedInLanguage(story, language))
		{
			if (restart && _session.State == SessionState.Paused)
			{
				_session.Resume(counted: false); // Slice 801: the book stays in the language it had
			}

			return;
		}

		int sentence = DemoFirstSentence() ?? Math.Max(0, _session.CurrentSentence); // Slice 362: the demo page always restarts at its first sentence
		if (remember)
		{
			StoryLanguages.SetPick(language);
		}

		_session.Stop(ReadStopReason.LanguageChanged);
		_session.SetReadingLanguage(language);
		_languageButton.SetLanguage(language);
		_previewTwoWay?.Select(language);
		RecordLanguageSwitched(story, language, remember);

		await ShowStoryAsync();
		if (restart && (mayStart?.Invoke() ?? true))
		{
			await _session.StartAtAsync(sentence);
		}
	}
}
