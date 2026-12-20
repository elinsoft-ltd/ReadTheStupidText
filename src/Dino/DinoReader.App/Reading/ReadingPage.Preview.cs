using System.Diagnostics;
using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Controls.Shapes;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Mobile.Shared.Crashes;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader;

/// <summary>What the reading screen needs to be a free preview (Slice 648 E3, E4): the store book, the language and page count of the opened file, the end sheet's words and what to do after the page closed on a choice.</summary>
public sealed record PreviewReading(StoreItem Item, string ReadingLanguage, int PageCount, PreviewEndInfo End, Func<PreviewEndChoice, Task> Chosen, Func<CornerTab?, Task>? RailChosen = null);

// Slice 648 E3, E4 (mock boards 3 and 4): the normal reading screen as a free preview. It runs on the preview's own library and voices (PreviewStore), counts nothing of a read (MarkDemoRead is the model: no book opened, finished or left,
// no listening, no missing-sound repair), shows the chip "Free preview · N of M" beside the back button, hides what changes the shelf or the book (the story-language switch, the lock-screen card, the audio status) and ends with the end sheet.
public partial class ReadingPage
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
		_previewChipLabel = new Label { FontSize = ChipTextSize, FontAttributes = FontAttributes.Bold, TextColor = ChipText, VerticalOptions = LayoutOptions.Center };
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
		_endSheet = new PreviewEndSheet(preview.End);
		_endSheet.Chosen += OnPreviewChosen;
		_endSheet.Dismissed += CloseEndSheet;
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

	// Raised from the lock timer's thread: the screen changes on the main thread.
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
	}

	// A preview reads in the language the store settled for it and never offers the story-language switch (it changes a book's reading, and the preview holds one language).
	private void SettlePreviewLanguage(PreviewReading preview)
	{
		_readable = [];
		_session.SetReadingLanguage(preview.ReadingLanguage);
		_languageButton.IsVisible = false;
		ApplyLanguageChrome();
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

		_usage.RecordShelfBook(UsageEventName.PreviewStarted, preview.Item.Id, preview.Item.Language, string.Empty); // Slice 648 E5b: the one count of a preview opened, whatever it is replayed after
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
		sheet.Open();
		_usage.RecordShelfBook(UsageEventName.PreviewFinished, preview.Item.Id, preview.Item.Language, string.Empty); // Slice 648 E5b: the end sheet opening is the preview's end
		PreviewStore.Mark($"end sheet opened ({why})");
	}

	private void CloseEndSheet()
	{
		if (_endSheet is { IsOpen: true } sheet)
		{
			sheet.Close();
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
