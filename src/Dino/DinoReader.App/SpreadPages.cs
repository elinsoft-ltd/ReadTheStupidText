using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// Text only on the open book (Slice 403 item 2, mocks DI5, FI5, UI5): the story as a two-page spread drawn by the reading surface itself. The text is paginated once, at ONE column's width
/// (<see cref="FoldLayout.SpreadColumnsOf"/>), by two <see cref="TextPages"/> over the same text and card (one draws the left column, the other the right), so the swipe, a sentence tap, the highlight,
/// the labels the screen reader reads and right-to-left all come from the existing text renderer. A "page" of this renderer is a spread: spread k holds pages 2k and 2k+1 (the right-to-left book the
/// other way round, <see cref="FoldLayout.SpreadPagesOf"/>), a swipe turns by one spread and the last odd page stands alone. The back cover, when the book has one, is one more spread: the drawn cover
/// in the right column and nothing in the left (the page puts "The end" there), at the same surface size, so leaving it never repaginates.
/// </summary>
public sealed class SpreadPages : IPageRenderer
{
	private readonly TextPages _left;
	private readonly TextPages _right;
	private readonly BackCoverPages? _back;
	private readonly bool _rightToLeft;
	private readonly FoldLayout.SpreadColumns _columns;
	private readonly AbsoluteLayout _leftHost = Host();
	private readonly AbsoluteLayout _rightHost = Host();
	private readonly PageLayers _leftLayers;
	private readonly PageLayers _rightLayers;
	private ReadingTheme _theme;
	private double _height;

	public SpreadPages(Func<TextPages> newColumn, BackCoverView? back, string font, bool rightToLeft, ReadingTheme theme, FoldLayout.SpreadColumns columns)
	{
		_left = newColumn();
		_right = newColumn();
		_back = back is null ? null : new BackCoverPages(_right, back, font, rightToLeft);
		_rightToLeft = rightToLeft;
		_theme = theme;
		_columns = columns;
		_leftLayers = new PageLayers(new AbsoluteLayout(), _leftHost);
		_rightLayers = new PageLayers(new AbsoluteLayout(), _rightHost);
	}

	private static AbsoluteLayout Host() => new() { InputTransparent = true };

	/// <summary>The spread after the last one, when the book has a back cover; otherwise -1.</summary>
	public int BackPage => _back is null ? -1 : FoldLayout.SpreadCount(_left.PageCount);

	public int PageCount => FoldLayout.SpreadCount(_left.PageCount) + (_back is null ? 0 : 1);

	public double CornerRadius => _left.CornerRadius;

	public void Compose(Size card)
	{
		_height = card.Height;
		var column = new Size(_columns.Width, card.Height);
		_left.Compose(column);
		_right.AdoptLayout(_left); // Slice 542 item 3: both columns hold the same text at the same width, so it is paginated once
		_back?.SetCard(column);
	}

	/// <summary>The text page the spread keeps on a fold or unfold (Slice 542 item 5): the one holding the sentence being read when it is in this spread, else the spread's first page.</summary>
	public int ShownTextPageOf(int spread, int sentence, int position) =>
		FoldLayout.ShownPageOfSpread(spread, sentence < 0 ? -1 : _left.PageOf(sentence, position));

	public int FirstSentenceOfTextPage(int textPage) => _left.FirstSentenceOf(textPage);

	public int FirstPositionOfTextPage(int textPage) => _left.FirstPositionOf(textPage);

	public void SetTheme(ReadingTheme theme)
	{
		_theme = theme;
		_left.SetTheme(theme);
		_right.SetTheme(theme);
		_back?.SetTheme(theme);
	}

	public int PageOf(int sentence, int position = -1) => FoldLayout.SpreadOfPage(_left.PageOf(sentence, position));

	public int FirstPositionOf(int page) => IsBack(page) ? -1 : _left.FirstPositionOf(2 * page);

	public int FirstSentenceOf(int page) => IsBack(page) ? -1 : _left.FirstSentenceOf(2 * page);

	public Color CardColour(int page) => IsBack(page) ? Colors.Transparent : _theme.TextCard;

	private bool IsBack(int page) => _back is not null && page == BackPage;

	public void DrawPage(PageLayers layers, int page)
	{
		layers.Boxes.Children.Clear();
		layers.Text.Children.Clear();
		_rightHost.BackgroundColor = null;
		FoldLayout.SpreadPair pair = IsBack(page) ? new FoldLayout.SpreadPair(null, null) : FoldLayout.SpreadPagesOf(page, _left.PageCount, _rightToLeft);
		_left.DrawPage(_leftLayers, pair.Left ?? -1);
		_right.DrawPage(_rightLayers, pair.Right ?? -1);
		if (IsBack(page))
		{
			_back!.DrawPage(_rightLayers, _back.BackPage);
			_rightHost.BackgroundColor = _back.CardColour(_back.BackPage);
		}

		Place(_leftHost, 0);
		Place(_rightHost, _columns.RightX);
		layers.Text.Children.Add(_rightToLeft ? _rightHost : _leftHost); // reading order, so a screen reader starts at the first page
		layers.Text.Children.Add(_rightToLeft ? _leftHost : _rightHost);
	}

	private void Place(AbsoluteLayout host, double x) =>
		AbsoluteLayout.SetLayoutBounds(host, new Rect(x, 0, _columns.Width, _height));

	public void Mark(PageLayers layers, int page, int sentence)
	{
		FoldLayout.SpreadPair pair = PairOf(page);
		_left.Mark(_leftLayers, pair.Left ?? -1, sentence);
		_right.Mark(_rightLayers, pair.Right ?? -1, sentence);
	}

	public void MarkPage(PageLayers layers, int page, int first, int last)
	{
		FoldLayout.SpreadPair pair = PairOf(page);
		_left.MarkPage(_leftLayers, pair.Left ?? -1, first, last);
		_right.MarkPage(_rightLayers, pair.Right ?? -1, first, last);
	}

	private FoldLayout.SpreadPair PairOf(int page) =>
		IsBack(page) ? new FoldLayout.SpreadPair(null, null) : FoldLayout.SpreadPagesOf(page, _left.PageCount, _rightToLeft);

	public int SentenceAt(int page, Point point)
	{
		FoldLayout.SpreadPair pair = PairOf(page);
		if (point.X >= _columns.RightX && point.X <= _columns.RightX + _columns.Width)
		{
			return pair.Right is { } rightPage ? _right.SentenceAt(rightPage, new Point(point.X - _columns.RightX, point.Y)) : -1;
		}

		return point.X >= 0 && point.X <= _columns.Width && pair.Left is { } leftPage ? _left.SentenceAt(leftPage, point) : -1;
	}
}
