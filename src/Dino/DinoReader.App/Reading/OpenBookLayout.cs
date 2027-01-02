using System.Diagnostics;
using DinoReader.Core;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Mobile.Shared;
using DinoReader.Resources.Strings;

namespace DinoReader;

// Slice 552: the reading page's open-book arrangement on a foldable, moved out of ReadingPage.xaml.cs.
public partial class ReadingPage
{
	// Slice 403 item 2 (mocks DI5, FI5, UI5, DI7). On a foldable's inner screen with a fold in the window the page is an open book: the picture on the left page and everything else on the right
	// (the page lays itself out as the upright phone on the right half); picture only spans both pages, text only is a two-page spread the surface draws itself (SpreadPages: one pagination at a column's width, the page index is a spread); the back cover goes right with "The end" left.
	// The front cover (Slice 814) is one picture across both pages with nothing over it: the back button floats in the top start corner with no title, the controls stand under it.
	// ReadingLayoutRules never sees the fold: LayoutFor answers Upright while a book is open, and Core FoldLayout decides everything else.
	private BookPages? _book;
	private ReadingContent? _content;
	private (OpenBookView View, bool BackCover, bool FrontCover)? _bookArranged;
	private Size _bookArrangedFor; // the window size the open book was last arranged for (review 2 #10)
	private Action? _foldChanged;

	private void SubscribeFold()
	{
		UnsubscribeFold();
		_foldChanged = () => Dispatcher.Dispatch(ApplyOpenBook);
		FoldState.Changed += _foldChanged;
		ApplyOpenBook();
	}

	private void UnsubscribeFold()
	{
		if (_foldChanged is not null)
		{
			FoldState.Changed -= _foldChanged;
			_foldChanged = null;
		}
	}

	private ReadingMode SurfaceModeOf(ReadingMode mode) =>
		_book is null || FoldLayout.ViewOf(mode) == OpenBookView.WordsAcross ? mode : ReadingMode.PictureOnly;

	// The page kept: only the arrangement changes (the session, page and sentence are untouched), so a fold or unfold resumes on the same page.
	private void ApplyOpenBook()
	{
		BookPages? book = _onboarding is null ? BookOf(_layoutSize.Width, _layoutSize.Height) : null;
		Surface.SetSpread(book is { } pages ? FoldLayout.SpreadColumnsOf(pages, 0) : null);
		if (book == _book)
		{
			RearrangeOnResize();
			return;
		}

		_book = book;
		_bookArrangedFor = _layoutSize;
		_bookArranged = null;
		Surface.SetMode(SurfaceModeOf(_mode));
		_layoutKind = (ReadingLayout)(-1); // forces the header and transport to be placed again
		UpdateHeaderLayout(_layoutSize.Width, _layoutSize.Height);
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Fold] reading book={(book is null ? "closed" : "open")} page={Surface.CurrentPage} mode={_mode}");
#endif
	}

	// The two pages: the fold's, else (the free preview only, Slice 648 F3 review 2) the Store's equal halves when the platform reports no fold position, so the preview is two panes wherever the Store is.
	private BookPages? BookOf(double width, double height) =>
		(_preview is not null ? StoreLayout.PreviewPagesOf(width, height, FoldState.Screen, FoldState.Gutter) : null) ?? FoldLayout.OpenBookOf(FoldState.Screen, width, height, FoldState.Gutter);

	// A resize with an unchanged book (an equal BookPages after the new padding applies) still has new column widths: arrange again (review 2 #10).
	private void RearrangeOnResize()
	{
		if (_book is null || _bookArrangedFor == _layoutSize)
		{
			return;
		}

		_bookArrangedFor = _layoutSize;
		_bookArranged = null;
		ArrangeOpenBook();
	}

	private bool OnBackCoverPage =>_hasBackCover && Surface.PageCount > 0 && Surface.CurrentPage == Surface.PageCount - 1;

	private void ArrangeOpenBook()
	{
		if (_book is not { } pages)
		{
			ResetOpenBook();
			return;
		}

		OpenBookView view = FoldLayout.ViewOf(_mode);
		bool cover = OnFrontCoverPage;
		if (cover && view == OpenBookView.PictureLeftWordsRight)
		{
			view = OpenBookView.PictureAcross; // Slice 814: one front cover in the middle of both pages
		}

		bool back = OnBackCoverPage;
		if (_bookArranged == (view, back, cover))
		{
			return;
		}

		_bookArranged = (view, back, cover);
		Root.ColumnDefinitions = [new ColumnDefinition(new GridLength(Math.Max(1, pages.Right.X))), new ColumnDefinition(GridLength.Star)];
		bool spread = view == OpenBookView.WordsAcross;
		ApplyPreviewDuo(pages);
		ApplyHeaderLayout(); // Slice 814: a floating back button with no title on the front cover, the usual header on every other page
		PlaceBookControls(pages, back, spread && !back, cover);
		PlaceBookPicture(view, back, spread, cover);
		PlaceBookWords(view, back);
		ShowBackCoverText(back);
		RefreshOpenBook();
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Fold] reading arranged view={view} backCover={back} pictureCol={Grid.GetColumn(SurfaceHost)} spread={spread}");
#endif
	}

	// Header, transport, status and dots: the right page, both pages in text only, the left page on the back cover. On the front cover (Slice 814) the header keeps the top start corner and the rest stands under the picture.
	private void PlaceBookControls(BookPages pages, bool back, bool across, bool cover)
	{
		(int column, int span) = cover ? FoldLayout.CoverControlsOf(pages) : (back || across ? 0 : 1, across ? 2 : 1);
		Place(Header, cover ? 0 : column, cover ? 1 : span);
		Place(Transport, column, span);
		Place(StatusPill, column, span);
		Place(Dots, column, span);
		Place(PlaylistLockHost, cover ? column : 0, cover ? span : 1);
	}

	// Text only (<paramref name="spread"/>): the surface spans both pages at one size on every story page and the back cover, so leaving the back cover never repaginates (review 2 #4).
	// The front cover (Slice 814) ends above the controls and starts at the top, its corner the back button's; under the header's row while the playlist's line is there, so nothing is over the picture.
	private void PlaceBookPicture(OpenBookView view, bool back, bool spread, bool cover)
	{
		Place(SurfaceHost, spread ? 0 : back ? 1 : 0, spread || (view == OpenBookView.PictureAcross && !back) ? 2 : 1);
		(int row, int rows) = cover ? PlaylistMode is null ? (0, 2) : (1, 1) : spread ? (1, 1) : (0, 5);
		Grid.SetRow(SurfaceHost, row);
		Grid.SetRowSpan(SurfaceHost, rows);
		SurfaceHost.Margin = spread && !cover ? new Thickness(0) : SurfaceHostMargin();
	}

	// The words' swipe turns the page the way the surface's own swipe does, zoom guard included (review 2 #9).
	private void OnBookWordsSwiped(object? sender, bool toNext) => Surface.Swipe(toNext);

	// The words beside the picture (the picture and text view, right page); text only is the surface's own spread and picture only has no words.
	private void PlaceBookWords(OpenBookView view, bool back)
	{
		BookWords.IsVisible = !back && view == OpenBookView.PictureLeftWordsRight;
		Place(BookWords, 1, 1);
	}

	private void ShowBackCoverText(bool back)
	{
		Place(BookEnd, 0, 1);
		BookEnd.IsVisible = back;
		FillBackCoverText();
	}

	// Slice 542 item 4: also refreshed while on the back cover (RefreshOpenBook), so a title or language change reaches it.
	private void FillBackCoverText()
	{
		BookEndLabel.Text = AppResources.Reading_TheEnd;
		BookEndTitle.Text = TitleLabel.Text;
		BookEndAgain.Text = ReadingText.ReadAgain;
		BookEndAgain.IsVisible = ReadAgainOffered; // Slice 814: only after the ending line
	}

	private static void Place(View element, int column, int span)
	{
		Grid.SetColumn(element, column);
		Grid.SetColumnSpan(element, span);
	}

	// Slice 648 F3: the free preview's two-pane look (the words panel, the 56 / 72 / 56 controls, the end choices in the right pane over a darkened picture) follows the open book; every other page keeps its own.
	private void ApplyPreviewDuo(BookPages? pages)
	{
		bool duo = pages is not null && PreviewDuo;
		BookWords.SetPreviewPanel(duo);
		Surface.SetPreviewCover(duo);
		ApplyPreviewPaneLine(duo);
		Transport.Duo = duo;
		_endSheet?.SetTwoPane(duo, duo && pages is { } book ? book.Right.X : 0);
		if (_endSheet is not null && _previewFrame is null)
		{
			Grid.SetColumn(_endSheet, 0);
			Grid.SetColumnSpan(_endSheet, pages is null ? 1 : Math.Max(1, Root.ColumnDefinitions.Count)); // the sheet spans both pages of an open book (it only covered the left page before); every other layout (a phone held sideways has its own two columns) keeps the one column
		}
#if DEBUG
		if (_preview is not null)
		{
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Fold] preview twopane={duo}");
		}
#endif
	}

	private BoxView? _previewPaneLine;

	// Slice 648 F3 (boards DuoPreview and DuoPreviewEnd): the 1 px #2b2540 line between the panes, on the right edge of the left page (the left column holds the picture and the line), above the end sheet's dark layer too. Made once, shown only in two panes.
	private void ApplyPreviewPaneLine(bool duo)
	{
		if (_previewPaneLine is null)
		{
			if (!duo)
			{
				return;
			}

			_previewPaneLine = new BoxView { Color = Color.FromArgb("#2b2540"), WidthRequest = StoreLayout.PaneLine, HorizontalOptions = LayoutOptions.End, InputTransparent = true, ZIndex = 50 };
			AutomationProperties.SetIsInAccessibleTree(_previewPaneLine, false);
			Root.Children.Add(_previewPaneLine);
		}

		Grid.SetColumn(_previewPaneLine, 0);
		Grid.SetColumnSpan(_previewPaneLine, 1);
		Grid.SetRow(_previewPaneLine, 0);
		Grid.SetRowSpan(_previewPaneLine, Math.Max(1, Root.RowDefinitions.Count));
		_previewPaneLine.IsVisible = duo;
	}

	private void ResetOpenBook()
	{
		ApplyPreviewDuo(null);
		_bookArranged = null;
		BookWords.IsVisible = false;
		BookEnd.IsVisible = false;
		SurfaceHost.Margin = SurfaceHostMargin();
		foreach (View element in new View[] { Header, StatusPill, Dots, SurfaceHost, BookWords, BookEnd, PlaylistLockHost })
		{
			Place(element, 0, 1);
		}

		Place(Transport, _railApplied ? 1 : 0, 1); // review 2 #4: the controls and the picture's rows go back to ApplyTransportLayout's, not the open book's column span and rows
		Grid.SetRow(SurfaceHost, FloatingHeader ? 0 : 1);
		Grid.SetRowSpan(SurfaceHost, !FloatingHeader ? 1 : 2);
	}

	// The words of the page held and the sentence spoken, drawn on the right page beside the picture (text only draws them in the surface).
	private void RefreshOpenBook()
	{
		if (_book is null)
		{
			return;
		}

		ArrangeOpenBook();
		if (OnBackCoverPage)
		{
			FillBackCoverText();
		}

		if (_content is not { } content || OnBackCoverPage || FoldLayout.ViewOf(_mode) != OpenBookView.PictureLeftWordsRight)
		{
			return;
		}

		int first = Surface.FirstSentenceOnPage(Surface.CurrentPage);
		int next = -1;
		for (int page = Surface.CurrentPage + 1; page < Surface.PageCount && next < 0; page++)
		{
			next = Surface.FirstSentenceOnPage(page);
		}

		int current = _session.CurrentSentence;
		(int marked, int lastMarked) = SentenceMarks.BeingRead(current, _session.RecordedRangeOf(current));
		BookWords.SetPage(FoldLayout.SentencesOfPage(first, next, content.Sentences.Count), marked, lastMarked);
	}
}
