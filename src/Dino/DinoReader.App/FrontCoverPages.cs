using DinoReader.Core;
using Microsoft.Maui.Layouts;

namespace DinoReader;

/// <summary>What the front cover shows (Slice 814): the cover picture the shelf shows (a file path), the book's colour around it and the book's title for a screen reader.</summary>
public sealed record FrontCoverView(string Picture, Color Colour, string Title);

/// <summary>
/// The book's front cover before its first page (Slice 814): the story's own renderer (its back cover and the open book's spread included) with one more page before its first. That page's index is
/// <see cref="FrontPage"/>, so every story page keeps its number and the page count, the progress and the page labels never know of the cover. It has no sentences: it is never read, marked, tapped or counted as a page.
/// The whole picture shows, with the book's colour around it; on an open foldable it is one cover in the middle of both pages.
/// </summary>
public sealed class FrontCoverPages(IPageRenderer inner, FrontCoverView view) : IPageRenderer
{
	/// <summary>The AutomationId of the front cover, so a UI test finds it by identity.</summary>
	public const string FrontCoverId = "FrontCover";

	/// <summary>The index of the front cover page: before the first page (0).</summary>
	public const int FrontPage = SkipPlanner.FrontCoverPage;

	private ReadingTheme? _theme;

	/// <summary>The renderer of the book behind its cover.</summary>
	public IPageRenderer Inner => inner;

	public int PageCount => inner.PageCount;

	public bool IsZoomed => inner.IsZoomed;

	public double CornerRadius => inner.CornerRadius;

	public void Compose(Size card) => inner.Compose(card);

	public void SetTheme(ReadingTheme theme)
	{
		_theme = theme;
		inner.SetTheme(theme);
	}

	public int PageOf(int sentence, int position = -1) => inner.PageOf(sentence, position);

	public int FirstPositionOf(int page) => page == FrontPage ? -1 : inner.FirstPositionOf(page);

	public int FirstSentenceOf(int page) => page == FrontPage ? -1 : inner.FirstSentenceOf(page);

	public Color CardColour(int page) =>
		page != FrontPage ? inner.CardColour(page) : _theme is { IsBedtime: true } ? _theme.PageCard(0) : view.Colour;

	public void DrawPage(PageLayers layers, int page)
	{
		if (page != FrontPage)
		{
			inner.DrawPage(layers, page);
			return;
		}

		layers.Boxes.Children.Clear();
		layers.Text.Children.Clear();
		layers.Text.Children.Add(BuildCover());
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write("FRONTCOVER shown");
#endif
	}

	public void Mark(PageLayers layers, int page, int sentence)
	{
		if (page != FrontPage)
		{
			inner.Mark(layers, page, sentence);
		}
	}

	public void MarkPage(PageLayers layers, int page, int first, int last)
	{
		if (page != FrontPage)
		{
			inner.MarkPage(layers, page, first, last);
		}
	}

	public int SentenceAt(int page, Point point) => page == FrontPage ? -1 : inner.SentenceAt(page, point);

	// Fitted, never filled: filling a phone's tall screen would cut the title printed on the picture at both sides.
	private Grid BuildCover()
	{
		var picture = new Image { Source = ImageSource.FromFile(view.Picture), Aspect = Aspect.AspectFit, InputTransparent = true };
		SemanticProperties.SetDescription(picture, view.Title);
		var host = new Grid { AutomationId = FrontCoverId, InputTransparent = true, Children = { picture } };
		AbsoluteLayout.SetLayoutFlags(host, AbsoluteLayoutFlags.All);
		AbsoluteLayout.SetLayoutBounds(host, new Rect(0, 0, 1, 1));
		return host;
	}
}
