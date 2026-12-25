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
	// ReadingLayoutRules never sees the fold: LayoutFor answers Upright while a book is open, and Core FoldLayout decides everything else.
	private BookPages? _book;
	private ReadingContent? _content;
	private (OpenBookView View, bool BackCover)? _bookArranged;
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
		Padding = new Thickness(FoldLayout.ContentLeftInset(FoldState.Screen), 0, 0, 0); // item 10: content clears the Duo's island strip, the page colour runs under it
		BookPages? book = _onboarding is null ? BookOf(_layoutSize.Width, _layoutSize.Height) : null;
		Surface.SetSpread(book is { } pages ? FoldLayout.SpreadColumnsOf(pages, FoldLayout.ContentLeftInset(FoldState.Screen)) : null);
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
		bool back = OnBackCoverPage;
		if (_bookArranged == (view, back))
		{
			return;
		}

		_bookArranged = (view, back);
		Root.ColumnDefinitions = [new ColumnDefinition(new GridLength(Math.Max(1, pages.Right.X - FoldLayout.ContentLeftInset(FoldState.Screen)))), new ColumnDefinition(GridLength.Star)];
		bool spread = view == OpenBookView.WordsAcross;
		ApplyPreviewDuo(pages);
		PlaceBookControls(back, spread && !back);
		PlaceBookPicture(view, back, spread);
		PlaceBookWords(view, back);
		ShowBackCoverText(back);
		RefreshOpenBook();
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Fold] reading arranged view={view} backCover={back} pictureCol={Grid.GetColumn(SurfaceHost)} spread={spread}");
#endif
	}

	// Header, transport, status and dots: the right page, both pages in text only, the left page on the back cover.
	private void PlaceBookControls(bool back, bool across)
	{
		int controls = back || across ? 0 : 1;
		int span = across ? 2 : 1;
		Place(Header, controls, span);
		Place(Transport, controls, span);
		Place(StatusPill, controls, span);
		Place(Dots, controls, span);
	}

	// Text only (<paramref name="spread"/>): the surface spans both pages at one size on every page, the back cover included, so leaving the back cover never repaginates (review 2 #4).
	private void PlaceBookPicture(OpenBookView view, bool back, bool spread)
	{
		Place(SurfaceHost, spread ? 0 : back ? 1 : 0, spread || (view == OpenBookView.PictureAcross && !back) ? 2 : 1);
		Grid.SetRow(SurfaceHost, spread ? 1 : 0);
		Grid.SetRowSpan(SurfaceHost, spread ? 1 : 5);
		SurfaceHost.Margin = spread ? new Thickness(0) : SurfaceHostMargin();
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
		_endSheet?.SetTwoPane(duo, duo && pages is { } book ? book.Right.X - FoldLayout.ContentLeftInset(FoldState.Screen) : 0);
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
		foreach (View element in new View[] { Header, StatusPill, Dots, SurfaceHost, BookWords, BookEnd })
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
