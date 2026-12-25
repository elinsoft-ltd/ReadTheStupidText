using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// Draws the rounded marker behind one sentence of a label (Slice 701 B2, board i8_O3): MAUI's <c>Span.BackgroundColor</c> is a square with no corner and no room around the words.
/// It lies under the label in the same grid, so the label stays one element for a screen reader and wraps as it did; the grid gives it <see cref="SentenceMarker.Halo"/> of room round the label.
/// </summary>
internal sealed class SentenceMarkerView : GraphicsView, IDrawable
{
	// A draw can come before the label has a native layout for its new text; it is asked again this often, this far apart.
	private const int Retries = 10;
	private static readonly TimeSpan RetryAfter = TimeSpan.FromMilliseconds(50);

	private readonly Label _words;
	private readonly Color _colour;
	private int _start;
	private int _length;
	private int _tries;

	public SentenceMarkerView(Label words, Color colour)
	{
		_words = words;
		_colour = colour;
		Drawable = this;
		InputTransparent = true;
		AutomationProperties.SetIsInAccessibleTree(this, false);
		words.SizeChanged += (_, _) => Redraw(); // rotation, another language, another text size
		SizeChanged += (_, _) => Redraw();
	}

	/// <summary>Marks <paramref name="length"/> characters from <paramref name="start"/> of the label's text; a length of 0 marks nothing.</summary>
	public void Mark(int start, int length)
	{
		_start = start;
		_length = length;
		Redraw();
	}

	/// <summary>Draws again after the layout pass now pending.</summary>
	public void Redraw()
	{
		_tries = 0;
		Dispatcher.Dispatch(Invalidate);
	}

	// The words alone size the cell: the marker asks for no room, and Fill still stretches it over the words and their halo.
	// An iOS view answers a measure with the size it already has, which held the panel at its tallest after a longer text.
	protected override Size MeasureOverride(double widthConstraint, double heightConstraint)
	{
		base.MeasureOverride(widthConstraint, heightConstraint); // the platform view is still measured, as WinUI expects before an arrange
		return Size.Zero;
	}

	void IDrawable.Draw(ICanvas canvas, RectF dirtyRect)
	{
		if (_length <= 0)
		{
			return;
		}

		if (SentenceBoxes.Read(_words, this, _start, _length) is not { } boxes)
		{
			if (_tries++ < Retries)
			{
				Dispatcher.DispatchDelayed(RetryAfter, Invalidate);
			}

			return;
		}

		canvas.FillColor = _colour;
		foreach (MarkerBox box in boxes)
		{
			MarkerBox marked = SentenceMarker.WithHalo(box);
			canvas.FillRoundedRectangle((float)marked.X, (float)marked.Y, (float)marked.Width, (float)marked.Height, (float)SentenceMarker.Corner);
		}
	}
}
