using System.Diagnostics;
using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Controls.Shapes;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Images;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Mobile.Shared.Crashes;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader;

/// <summary>What the reading screen needs to be a free preview (Slice 648 E3, E4): the store book, the language and page count of the opened file, whether that language's sound is on the phone (Slice 804 C), the end sheet's words and what to do after the page closed on a choice.</summary>
public sealed record PreviewReading(
	StoreItem Item,
	string ReadingLanguage,
	int PageCount,
	bool HasSound,
	PreviewEndInfo End,
	Func<PreviewEndChoice, Task> Chosen,
	string StartedFrom, // Slice 775 C4: one of UsageDetail.PreviewStartedFrom, the detail of preview_started
	Func<CornerTab?, Task>? RailChosen = null,
	IReadOnlyList<string>? Languages = null,
	Func<string, CancellationToken, Task<PreviewOpened>>? OpenIn = null); // Slice 693 B3: the user's languages the preview has sound in, and how to fetch one more language's sound

// Slice 648 E3, E4 (mock boards 3 and 4): the normal reading screen as a free preview. It runs on the preview's own library and voices (PreviewStore), counts nothing of a read (MarkDemoRead is the model: no book opened, finished or left,
// no listening, no missing-sound repair), shows the chip "Free preview · N of M" beside the back button, hides what changes the shelf or the book (the story-language switch, the lock-screen card, the audio status) and ends with the end sheet.
public partial class ReadingPage : IPictureUnderStatusBar
{
	private const double ChipHeight = 30;
	private const double ChipRadius = 15;
	private const double ChipTextSize = 13;
	private static readonly Color ChipFill = Color.FromArgb("#FFF0C2");
	private static readonly Color ChipText = Color.FromArgb("#6b4a00");

	private PreviewReading? _preview;
	private PreviewEndSheet? _endSheet;
	private PreviewRail? _previewRail; // Slice 648 F1: the Windows preview's rail (null elsewhere), and the frame that holds it beside the reading screen
	private Grid? _previewFrame;
	private GrownUpMode? _previewGrownUp; // watched while the rail shows: the corner locking takes the rail away (review 1 item 2)
	private bool _previewRailGone; // the corner locked during the preview: the menu went and stays gone, the preview goes on over the whole width

	// The rail (the corner's menu) and its shortcuts exist while it was built and the corner has not locked.
	private bool PreviewRailShown => DinoKeyMap.PreviewRailShown(_previewRail is not null, !_previewRailGone);
	private Border? _previewChip;
	private Label? _previewChipLabel;
	private bool _endOpenedThisRead; // once per read; a new start (Play, a tapped sentence) lets the next end open it again
	private bool _endChosen; // the sheet took its one choice and the page is leaving; a new opening of the sheet clears it
	private bool _previewRestartsAtTop; // the sheet was opened by next with a read running or paused: the next Play starts at page 1

	/// <summary>The preview page left the navigation stack (Back, the end sheet's choice, any pop): the store that holds its book page behind it stops keeping it.</summary>
	public event Action? PreviewLeft;

	private void RaisePreviewLeft()
	{
		_previewSwitch.Interrupt(); // leaving the page cancels a running language switch's download
		if (_preview is not null)
		{
			PreviewLeft?.Invoke();
		}
	}

	/// <summary>Makes this page a free preview. Call before <see cref="Load"/>.</summary>
	public void MarkPreview(PreviewReading preview)
	{
		_preview = preview;
		MarkDemoRead();
		_previewChipLabel = new Label { FontSize = ChipTextSize, FontAttributes = FontAttributes.Bold, TextColor = ChipText, VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.NoWrap, MaxLines = 1 }; // Slice 820: one line, whatever the room
		_previewChip = new Border
		{
			HeightRequest = ChipHeight,
			Padding = new Thickness(12, 0),
			BackgroundColor = ChipFill,
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = ChipRadius },
			VerticalOptions = LayoutOptions.Center,
			HorizontalOptions = LayoutOptions.Start,
			AutomationId = "ReadingPreviewChip",
			Content = _previewChipLabel,
		};
		Grid.SetColumn(_previewChip, 1);
		Header.Children.Add(_previewChip);
		WatchPreviewChipRoom();
		_endSheet = new PreviewEndSheet(preview.End, _services.GetService<IPixelImageLoader>()) { PageSize = DesktopTips.IsWindows ? null : () => new Size(Width, Height) };
		_endSheet.Chosen += OnPreviewChosen;
		_endSheet.Dismissed += CloseEndSheet;
		_endSheet.PageChanged += OnEndPageChanged;
		if (DesktopTips.IsWindows && preview.RailChosen is not null)
		{
			AttachPreviewRail(); // Slice 648 F1 (W3): the Windows preview shows the corner's rail; the end pop-up's scrim covers the window, rail included
			Grid.SetColumnSpan(_endSheet, _previewFrame!.ColumnDefinitions.Count);
			_previewFrame.Children.Add(_endSheet);
		}
		else
		{
			Grid.SetRowSpan(_endSheet, Root.RowDefinitions.Count);
			Root.Children.Add(_endSheet);
		}

		RenderPreviewChip();
	}

	/// <summary>Slice 794: the end page's picture runs under the status bar, so the bar's icons follow it while it shows.</summary>
	double? IPictureUnderStatusBar.PictureLuminance => _endSheet?.PictureLuminance;

	// The end page opened, closed, turned to or from another shape, or its picture was read.
	private void OnEndPageChanged()
	{
		SetEndPageEdges(edgeToEdge: _onStack && _endSheet is { PageShown: true }); // the picture can be read after the page has left
		if (_visible)
		{
			SystemBarIcons.ForPage(this);
		}
	}

	private bool _endPageEdges; // the reading page is edge to edge for the end page now

	// Slice 794 (board PreviewEnd): the end page covers the reading page whole, so only while it shows the page and every layout in it stop keeping clear of the bars; closing it, a turn to another shape and leaving the page give the safe area back (ReadingPage.xaml: Container). Never on Windows, whose end is a pop-up.
	private void SetEndPageEdges(bool edgeToEdge)
	{
		if (_endPageEdges == edgeToEdge)
		{
			return;
		}

		_endPageEdges = edgeToEdge;
		SafeAreaEdges = edgeToEdge ? SafeAreaEdges.None : SafeAreaEdges.Container;
		ShelfEdges.Apply(Root, edgeToEdge);
		PreviewStore.Mark(edgeToEdge ? "end page edge to edge" : "end page edges restored");
	}

	// The page's content moves into a frame of two columns: the rail (210) and the reading screen as it was. A view has one parent, so the old content is taken out first.
	private void AttachPreviewRail()
	{
		_previewRail = new PreviewRail();
		_previewRail.TabChosen += tab => OnPreviewRailPressed(tab);
		_previewRail.LockChosen += () => OnPreviewRailPressed(null);
		View reading = Content;
		Content = null;
		_previewFrame = new Grid { ColumnDefinitions = [new ColumnDefinition(new GridLength(CornerLayout.WindowsCornerRail)), new ColumnDefinition(GridLength.Star)] };
		_previewFrame.Add(_previewRail, 0, 0);
		_previewFrame.Add(reading, 1, 0);
		Content = _previewFrame;
		_previewGrownUp = _services.GetRequiredService<GrownUpMode>();
		_previewGrownUp.PropertyChanged += OnPreviewGrownUpChanged;
	}

	// Raised from a non-UI thread: the screen changes on the main thread.
	private void OnPreviewGrownUpChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e) => Dispatcher.Dispatch(DropPreviewRailWhenLocked);

	private void UnsubscribePreviewLock()
	{
		if (_previewGrownUp is not null)
		{
			_previewGrownUp.PropertyChanged -= OnPreviewGrownUpChanged;
			_previewGrownUp = null;
		}
	}

	// The corner locked while the preview shows: the menu goes away at once and the preview takes the whole width, as an ordinary reading screen with its shortcuts stopped; the preview is not closed.
	// A tab or lock press already leaving (or the end sheet's choice) is let finish.
	private void DropPreviewRailWhenLocked()
	{
		if (_previewGrownUp is not { IsGrownUp: false } || !PreviewRailShown || _endChosen || _previewRail is null || _previewFrame is null)
		{
			return;
		}

		_previewRailGone = true;
		_previewRail.IsVisible = false;
		_previewFrame.ColumnDefinitions[0].Width = new GridLength(0);
		if (Width > 0 && Height > 0)
		{
			ApplyReadingSize(Width, Height);
		}
	}

	private static CornerTab PreviewRailTabOf(DinoKeyAction action) => action switch
	{
		DinoKeyAction.CornerBooks => CornerTab.Books,
		DinoKeyAction.CornerPlaylists => CornerTab.Playlists,
		DinoKeyAction.CornerStore => CornerTab.Store,
		_ => CornerTab.Settings,
	};

	// Ctrl+L on the preview with its rail is a press on the rail's lock row (the playlist screen's own Ctrl+L is in PlaylistScreen.cs).
	private bool TryPreviewLockFromKeyboard()
	{
		if (!PreviewRailShown || !_onStack || !_visible)
		{
			return false;
		}

		OnPreviewRailPressed(null);
		return true;
	}

	private void OnPreviewRailPressed(CornerTab? tab) =>
		BackgroundWork.Run(FallbackArea.Ui, () => LeaveThenRailAsync(tab), FallbackReason.TapFailed);

	// A tab (or the lock) pressed in the rail closes the preview first, as an end choice does: the voice stops in LeavePage and the preview's state is cleared (the store forgets the page); only when the page really left does the tab open or the corner lock.
	private async Task LeaveThenRailAsync(CornerTab? tab)
	{
		if (_preview is not { RailChosen: { } chosen } || _endChosen)
		{
			return; // one way out per opening: a second press while the page is leaving does nothing
		}

		_endChosen = true;
		try
		{
			await LeaveBookAsync();
			if (_onStack)
			{
				return; // the pop did not happen: the preview stays as it was
			}

			PreviewStore.Mark($"rail press {(tab is { } t ? t.ToString().ToLowerInvariant() : "lock")}");
		}
		finally
		{
			if (_onStack)
			{
				_endChosen = false;
			}
		}

		await chosen(tab);
	}

	private void RenderPreviewChip()
	{
		if (_preview is null || _previewChip is null || _previewChipLabel is null)
		{
			return;
		}

		PreviewProgress progress = PreviewProgress.Of(PreviewFilePage(), _preview.PageCount);
		_previewChipLabel.Text = AppResources.Format(AppResources.Preview_Chip, progress.Page, progress.Count);
		SemanticProperties.SetDescription(_previewChip, _previewChipLabel.Text);
		DinoFonts.ApplyBold(_previewChipLabel);
		MeasurePreviewChipWords();
		FitPreviewChip();
	}

	private double _previewChipWords; // Slice 820: the words' width at the full size, measured when the text or its font changes (0 = not measured yet)

	// The words' natural one-line width at the full size. The text size is put back to the full size first, so a page turn, a language switch or a bigger system text size start from the words as they are (the fit follows in the same pass: no frame shows between).
	private void MeasurePreviewChipWords()
	{
		Label label = _previewChipLabel!;
		label.FontSize = ChipTextSize;
		_previewChipWords = label.Handler is null ? 0 : label.Measure(double.PositiveInfinity, double.PositiveInfinity).Width;
	}

	// The text is worked out again when the header's or the controls' size changes, when the chip moves (header, trailing row, back) and when the page is sized. The room never depends on the chip's own width (the floating header's width follows the chip), so it settles at once.
	private void WatchPreviewChipRoom()
	{
		_previewChipLabel!.HandlerChanged += (_, _) => RenderPreviewChip();
		_previewChip!.ParentChanged += (_, _) => FitPreviewChip();
		Header.SizeChanged += (_, _) => FitPreviewChip();
		HeaderControls.SizeChanged += (_, _) => FitPreviewChip();
		_languageButton.SizeChanged += (_, _) => FitPreviewChip();
		Transport.SizeChanged += (_, _) => FitPreviewChip(); // the rail's width is a column of the page
		Root.SizeChanged += (_, _) => FitPreviewChip();
	}

	private void FitPreviewChip()
	{
		if (_previewChip is null || _previewChipLabel is null || _previewChip.Parent is null || Root.Width <= 0 || (!FloatingHeader && Header.Width <= 0))
		{
			return;
		}

		if (_previewChipWords <= 0)
		{
			MeasurePreviewChipWords();
		}

		double room = PreviewChipFit.RoomFor(HeaderCellWidth(), PreviewChipOtherParts(), _previewChip.Padding.HorizontalThickness);
		double size = PreviewChipFit.SizeFor(ChipTextSize, _previewChipWords, room);
		if (Math.Abs(_previewChipLabel.FontSize - size) > 0.05)
		{
			_previewChipLabel.FontSize = size;
		}
	}

	// The width the page gives the header: its own width while it fills its cell, else (the floating header, whose width follows its content) the Root columns under it less its margin. Never the chip's or the floating header's own width, so it cannot loop.
	private double HeaderCellWidth()
	{
		if (!FloatingHeader)
		{
			return Header.Width;
		}

		return ColumnsUnderHeader() - Header.Margin.HorizontalThickness;
	}

	// The Root columns the header spans: an open-book page is a fixed column, the sideways rail is an Auto column holding the transport, the rest is the star column; no columns means the whole page.
	private double ColumnsUnderHeader()
	{
		var columns = Root.ColumnDefinitions;
		if (columns.Count == 0)
		{
			return Root.Width;
		}

		IReadOnlyList<double?> fixedWidths = columns.Select(FixedColumnWidth).ToList();
		return PreviewChipFit.ColumnsWidth(Root.Width, fixedWidths, Grid.GetColumn(Header), Grid.GetColumnSpan(Header));
	}

	// An absolute column's width, an Auto column's content (only the rail's transport sits in one), null for a star column.
	private double? FixedColumnWidth(ColumnDefinition column)
	{
		GridLength width = column.Width;
		return width.IsAbsolute ? width.Value : width.IsAuto ? Math.Max(Transport.Width, 0) + Transport.Margin.HorizontalThickness : null; // the rail's own margin (26) is part of its column
	}

	// Everything else in the header's row: its padding, the back button, the gaps between the three columns and the controls (the view switch and the story-language button) or, in the split and two-pane previews, the story-language button beside the chip.
	private double PreviewChipOtherParts()
	{
		double controls = _previewChip!.Parent == _previewTrailing
			? (_languageButton.IsVisible ? Math.Max(_languageButton.Width, 0) + PreviewTrailingSpacing : 0)
			: Math.Max(HeaderControls.Width, 0);
		return Header.Padding.HorizontalThickness + BackButton.WidthRequest + (Header.ColumnSpacing * 2) + controls;
	}

	// A preview reads in the language the store settled for it (Slice 693 B2). Its language button shows when two or more of the user's languages have preview sound (B3); Slice 698 B4: a pick there is remembered, but only after the new language's sound has loaded.
	private void SettlePreviewLanguage(PreviewReading preview)
	{
		_readable = preview.Languages is { Count: >= LanguagePick.MinimumChoices } && preview.OpenIn is not null ? preview.Languages : [];
		_session.SetReadingLanguage(preview.ReadingLanguage);
		_languageButton.SetLanguage(preview.ReadingLanguage);
		_languageButton.IsVisible = _readable.Count >= LanguagePick.MinimumChoices;
		ApplyLanguageChrome();
		PlacePreviewLanguage(PreviewSplit || PreviewDuo); // Slice 698 B4: the two-way switch or the flag button on the picture
		(double size, double topInset) = TextStyleOf(_layoutKind, Surface.Mode); // Slice 810: the text-only view's top inset follows the control too
		Surface.SetTextStyle(size, topInset);
		FitOverlayTransport(); // Slice 810: the control may appear after the first layout pass, so the card's room is worked out again (a no-op when it did not change)
	}

	// Slice 698 B4: a tap on a segment of the two-way switch. The same path as the list's pick: the sound first, the pick saved only after it loaded.
	private async Task OnPreviewSwitchPickedAsync(string picked)
	{
		UiUsage.Tap(UiControls.Language); // Slice 352: the language switch, counted as a press
		if (_preview is not { } preview || _story is null || _previewSwitch.Running || ShopStoryLanguage.PickToSave(_session.ReadingLanguage, picked) is not { } language)
		{
			return; // a switch is still fetching, or the language is the one shown: nothing happens
		}

		_languageChoosing = true;
		try
		{
			bool wasActive = PauseForLanguageSwitch();
			await SwitchPreviewLanguageAsync(preview, language, wasActive);
		}
		finally
		{
			_languageChoosing = false;
		}
	}

	// Slice 693 B3: the sound comes first, behind the app's wait overlay with Cancel (after 500 ms, nothing under it); only when it is on the phone does the page change language, reading on from the same sentence.
	// Cancelled, offline, failed, or the page left meanwhile: the preview stays in its language (the sound-status pill says so when the sound is missing). Nothing is remembered; the outcome is counted (RecordPreviewSwitch).
	private async Task SwitchPreviewLanguageAsync(PreviewReading preview, string language, bool restart)
	{
		string before = _session.ReadingLanguage;
		if (!_previewSwitch.TryBegin(out CancellationToken interrupted)) // the wait's Cancel stops this fetch only: the page's own Cancel handler (stop the read, leave the page) stands aside while it runs
		{
			return; // one switch at a time: a second pick changes nothing of the first
		}

		try // the gate is held until the page has changed too (released below), so a second tap or the sheet opening meets it at every step
		{
			PreviewSwitchFailure failure = await FetchPreviewSoundAsync(preview, language, interrupted);
			await ApplyPreviewSwitchAsync(preview, language, restart, before, failure);
		}
		finally
		{
			_previewSwitch.End();
		}
	}

	private async Task ApplyPreviewSwitchAsync(PreviewReading preview, string language, bool restart, string before, PreviewSwitchFailure failure)
	{
		RecordPreviewSwitch(language, failure);
		PreviewSwitchResult result = PreviewSwitchRule.ResultOf(failure);
		if (!PreviewSwitchRule.SavesPick(result))
		{
			PreviewStore.Mark($"language switch to {language} kept {before}: {failure}");
			KeepOldPreviewLanguage(language, failure, restart);
			return;
		}

		PreviewStore.Mark($"language switch {before} -> {language}");
		_preview = preview with { ReadingLanguage = language, HasSound = true }; // a switch is saved only with the new language's sound on the phone (PreviewSwitchRule.Of)
		await SwitchLanguageAsync(_story!, language, restart, remember: PreviewSwitchRule.SavesPick(result), mayStart: MayStartPreviewRead); // Slice 698 B4: the sound is on the phone, so the pick is kept (the shelf and the shop follow); dropped after the language changed: page, button and sound all show the new language, only the read is not started
	}

	// Right before the read restarts: the switch was not dropped, the end sheet is not open and the page is still here.
	private bool MayStartPreviewRead() => _previewSwitch.MayStartRead && _endSheet is not { IsOpen: true } && _onStack;

	private readonly PreviewSwitchGate _previewSwitch = new(); // the one owner of "a language switch's fetch is running" (behind the wait overlay); the end sheet opening or the page leaving interrupts it

	// None when the language's sound is on the phone and the page is still here; else why the old language stays.
	private async Task<PreviewSwitchFailure> FetchPreviewSoundAsync(PreviewReading preview, string language, CancellationToken interrupted)
	{
		PreviewOpened opened = await OpenPreviewSoundAsync(preview, language, interrupted);
		if (_previewSwitch.Interrupted)
		{
			return _onStack ? PreviewSwitchFailure.EndSheetOpened : PreviewSwitchFailure.PageLeft; // the sheet wins: the old language stays and nothing starts reading behind it
		}

		if (!_onStack || !ReferenceEquals(_preview, preview) || _story is null)
		{
			return PreviewSwitchFailure.PageLeft;
		}

		PreviewSwitchResult result = PreviewSwitchRule.Of(opened.Outcome == PreviewOutcome.Cancelled, opened.Outcome == PreviewOutcome.Ready, opened.Story?.Id == _story.Id, opened.HasSound);
		return PreviewSwitchRule.FailureOf(result, offline: PreviewPhoneOffline());
	}

	// The download behind the wait overlay. Any exception ends as a failed or cancelled open, so the read paused for the language list is never left paused with no word said.
	private async Task<PreviewOpened> OpenPreviewSoundAsync(PreviewReading preview, string language, CancellationToken interrupted)
	{
		var opened = new PreviewOpened(PreviewOutcome.Failed);
		try
		{
			await _wait.RunAsync(WaitStage.GettingFile, AppResources.Preview_Waiting, canCancel: true, async cancel =>
			{
				using var both = CancellationTokenSource.CreateLinkedTokenSource(cancel, interrupted); // Cancel on the wait, the end sheet or leaving the page each stop the download
				opened = await preview.OpenIn!(language, both.Token);
				return opened;
			});
		}
		catch (OperationCanceledException)
		{
			// no-fallback: the wait's Cancel, the end sheet or leaving the page stopped the download; the old language stays
			opened = new PreviewOpened(PreviewOutcome.Cancelled);
		}
		catch (Exception ex)
		{
			// no-fallback: the failed switch is told to the child by the sound-status pill and counted as a failed switch (RecordPreviewSwitch); the old language stays and the read resumes
			Debug.WriteLine($"Dino Reader preview language switch to {language} failed: {ex.GetType().Name}");
		}
		finally
		{
			_previewSwitch.DownloadEnded(); // the wait overlay and its Cancel are over with the download
		}

		return opened;
	}

	private static bool PreviewPhoneOffline() => NetworkProbe.IsOffline(); // Slice 760 item 16: the one probe, with the Debug fake-offline hook

	// Slice 698 B4: how the switch ended, counted once about no book (language = the one asked for).
	private void RecordPreviewSwitch(string language, PreviewSwitchFailure failure)
	{
		PreviewSwitchResult result = PreviewSwitchRule.ResultOf(failure);
		_usage.RecordGeneral(UsageEventName.ShopLanguagePick, language, UsageDetail.ShopLanguagePick(UsageDetail.ShopWherePreview, UsageDetail.ShopOutcomeOf(result)));
	}

	// The old language stays: a failed load says why (no internet, or the sound failed), a cancel says nothing; the read resumes only when it may (the end sheet is not open and the page is still here).
	private void KeepOldPreviewLanguage(string language, PreviewSwitchFailure failure, bool restart)
	{
		if (PreviewSwitchRule.ShowsMissingPill(failure))
		{
			ShowPreviewSoundMissing(language, failure);
		}

		if (restart && _session.State == SessionState.Paused && MayStartPreviewRead())
		{
			_session.Resume(counted: false);
		}
	}

	private void ShowPreviewSoundMissing(string language, PreviewSwitchFailure failure)
	{
		string nativeName = LanguageNames.NativeName(language);
		string text = failure == PreviewSwitchFailure.NoInternet ? AppResources.Format(AppResources.Reading_NoInternetSound, nativeName) : AppResources.Format(AppResources.Reading_SoundFailed, nativeName);
		StatusPill.Show(new SoundStatusPillState(SoundStatusKind.NoSound), text, nativeName);
		StatusPill.IsVisible = true;
	}

	// The preview starts at page 1 by itself once the page shows (the child pressed "Listen" already), without the intro's pop-back and without any count of a read.
	private void StartPreviewWhenShown()
	{
		if (_preview is null)
		{
			return;
		}

		BackgroundWork.Run(FallbackArea.Ui, PlayPreviewWhenShownAsync, FallbackReason.TapFailed);
	}

	private async Task PlayPreviewWhenShownAsync()
	{
		await _appeared.Task;
		if (!_onStack || _preview is not { } preview)
		{
			return;
		}

		_usage.RecordShelfBook(UsageEventName.PreviewStarted, preview.Item.Id, preview.Item.Language, preview.StartedFrom); // Slice 648 E5b: the one count of a preview opened, whatever it is replayed after
		PreviewStore.Mark($"preview started id={preview.Item.Id} pages={preview.PageCount} language={preview.ReadingLanguage}");
		await StartFromPlayAsync();
	}

	// A play of the file's last piece ends the read: the sheet opens then (rule 5), once per read.
	private void OpenPreviewEndWhenFinished()
	{
		if (_preview is null)
		{
			return;
		}

		if (!_session.Finished)
		{
			_endOpenedThisRead = false; // a new read (Play after the sheet closed, a tapped sentence) clears the finished flag and may open the sheet again at its end
			return;
		}

		if (PreviewEnd.ReadEndOpensSheet(_session.Finished, _endOpenedThisRead))
		{
			_endOpenedThisRead = true;
			OpenEndSheet("read ended");
		}
	}

	// The file's page (0-based) of what is on screen: the sentence being read when it is on the shown page, else the shown page's first sentence (a swipe moves the chip). In text mode the surface's pages are screens cut by font size, never the file's pages, so the chip and the end sheet both ask a sentence.
	private int PreviewFilePage()
	{
		if (_story is not { } story)
		{
			return 0;
		}

		int shown = _follower.ShownPage;
		int sentence = PreviewEnd.SentenceForShownPage(_session.CurrentSentence, Surface.PageOfSentence(_session.CurrentSentence), shown, Surface.FirstSentenceOnPage(shown));
		return PreviewEnd.FilePageOfSentence(story.Pages, _sentences, sentence);
	}

	// Text mode: the sheet waits for the last text screen (the back cover, when the book has one, is no text screen); the picture modes show the file's own pages.
	private bool OnLastPreviewScreen() =>
		_mode != ReadingMode.Text || _follower.ShownPage >= Surface.PageCount - (_hasBackCover ? 2 : 1);

	// Next on the last page of the file (the last text screen in text mode) opens the sheet at once and stops what plays, so Play afterwards starts again at page 1 with the title; anywhere else next is the normal skip.
	private bool PreviewNextOpensEnd(int delta)
	{
		if (_preview is not { } preview || !PreviewEnd.NextOpensSheet(PreviewFilePage(), preview.PageCount, delta, OnLastPreviewScreen()))
		{
			return false;
		}

		if (_session.State is SessionState.Playing or SessionState.Loading or SessionState.Paused)
		{
			_session.Stop(ReadStopReason.Other); // not a pause: a Paused read would resume mid-sentence without the title
		}

		_previewRestartsAtTop = true;
		OpenEndSheet("next on the last page");
		return true;
	}

	// Play after the sheet that "next" opened starts the file again from sentence 0 (the title is spoken with it), as after a read that ended; the first start of any kind uses it up.
	private bool TakePreviewRestart()
	{
		bool restart = _previewRestartsAtTop;
		_previewRestartsAtTop = false;
		return restart;
	}

	private void OpenEndSheet(string why)
	{
		if (_endSheet is not { IsOpen: false } sheet || _preview is not { } preview)
		{
			return;
		}

		_endChosen = false; // a new opening of the sheet takes one choice again
		_previewSwitch.Interrupt(); // a language switch still fetching is dropped: the sheet wins
		sheet.Open();
		Transport.SetTipsHidden(true); // Slice 838 part D: no button tooltip over the pop-up (Windows)
		_usage.RecordShelfBook(UsageEventName.PreviewFinished, preview.Item.Id, preview.Item.Language, string.Empty); // Slice 648 E5b: the end sheet opening is the preview's end
		PreviewStore.Mark($"end sheet opened ({why})");
	}

	private void CloseEndSheet()
	{
		if (_endSheet is { IsOpen: true } sheet)
		{
			sheet.Close();
			Transport.SetTipsHidden(false);
			PreviewStore.Mark("end sheet closed, the preview stays on its last page");
		}
	}

	// Android back with the sheet open closes the sheet only; the preview stays on its page where Play starts it again.
	private bool DismissPreviewEnd()
	{
		if (_endSheet is not { IsOpen: true })
		{
			return false;
		}

		CloseEndSheet();
		return true;
	}

	private async void OnPreviewChosen(PreviewEndChoice choice) // event-handler: the sheet's buttons; the work is below
	{
		if (_preview is not { } preview || _endChosen)
		{
			return; // one choice per opened sheet: a second tap while the page is leaving counts and does nothing
		}

		_endChosen = true;
		await BackgroundWork.Run(FallbackArea.Ui, () => LeaveThenChooseAsync(preview, choice), FallbackReason.TapFailed);
	}

	// The preview closes first (its voice stops in LeavePage); only when the page really left is the choice counted and the book page told. A pop that did not happen leaves the sheet as it was, ready for another choice.
	private async Task LeaveThenChooseAsync(PreviewReading preview, PreviewEndChoice choice)
	{
		try
		{
			await LeaveBookAsync();
			if (_onStack)
			{
				return;
			}

			_usage.RecordShelfBook(UsageEventName.PreviewEndChoice, preview.Item.Id, preview.Item.Language, StoreUsage.EndChoiceOf(choice)); // Slice 648 E5b
			PreviewStore.Mark($"end choice {StoreUsage.EndChoiceOf(choice)}");
		}
		finally
		{
			if (_onStack)
			{
				_endChosen = false;
			}
		}

		await preview.Chosen(choice);
	}
}
