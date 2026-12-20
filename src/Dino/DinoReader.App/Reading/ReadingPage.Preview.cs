using System.Diagnostics;
using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Mobile.Shared.Crashes;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader;

/// <summary>What the reading screen needs to be a free preview (Slice 648 E3, E4): the store book, the language and page count of the opened file, the end sheet's words and what to do after the page closed on a choice.</summary>
public sealed record PreviewReading(StoreItem Item, string ReadingLanguage, int PageCount, PreviewEndInfo End, Func<PreviewEndChoice, Task> Chosen);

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
		Grid.SetRowSpan(_endSheet, Root.RowDefinitions.Count);
		Root.Children.Add(_endSheet);
		RenderPreviewChip();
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
