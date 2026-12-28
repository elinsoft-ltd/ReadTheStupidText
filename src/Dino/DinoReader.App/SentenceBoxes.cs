using DinoReader.Core;
#if IOS
using CoreGraphics;
using Foundation;
using Microsoft.Maui.Platform;
using UIKit;
#endif

namespace DinoReader;

/// <summary>
/// Where some characters of a label are drawn, from the platform's own layout of it: one box per line, in the coordinates of <c>canvas</c>, which shares the label's grid.
/// Null while the label has no native layout for its text yet, and the caller asks again.
/// </summary>
internal static class SentenceBoxes
{
#if ANDROID
	public static IReadOnlyList<MarkerBox>? Read(Label label, View canvas, int start, int length)
	{
		if (label.Handler?.PlatformView is not Android.Widget.TextView view || view.Layout is not { } layout || view.Paint is not { } paint || start + length > (view.Text?.Length ?? 0))
		{
			return null;
		}

		// As in AndroidTextLineSource: wait for the layout built for the width on screen.
		if (Math.Abs(layout.Width - (view.Width - view.CompoundPaddingLeft - view.CompoundPaddingRight)) > 1)
		{
			return null;
		}

		var boxes = new List<MarkerBox>();
		for (int line = layout.GetLineForOffset(start); line <= layout.GetLineForOffset(start + length - 1); line++)
		{
			if (BoxOfLine(label, canvas, view, layout, paint, line, start, length) is { } box)
			{
				boxes.Add(box);
			}
		}

		return boxes;
	}

	// The box of the part of the sentence that sits on one line, or null when none of it does.
	private static MarkerBox? BoxOfLine(Label label, View canvas, Android.Widget.TextView view, Android.Text.Layout layout, Android.Graphics.Paint paint, int line, int start, int length)
	{
		int from = Math.Max(start, layout.GetLineStart(line));
		int to = Math.Min(start + length, layout.GetLineVisibleEnd(line));
		if (to <= from)
		{
			return null;
		}

		float density = view.Resources?.DisplayMetrics?.Density ?? 1f;
		float ascent = paint.Ascent();
		(float left, float right) = AcrossLine(layout, line, from, to);
		return new MarkerBox(
			label.X - canvas.X + ((view.CompoundPaddingLeft + left) / density),
			label.Y - canvas.Y + ((view.CompoundPaddingTop + layout.GetLineBaseline(line) + ascent) / density),
			(right - left) / density,
			(paint.Descent() - ascent) / density);
	}

	// The left and right of characters from..to of one line, in layout pixels.
	private static (float Left, float Right) AcrossLine(Android.Text.Layout layout, int line, int from, int to)
	{
		float lineLeft = layout.GetLineLeft(line);
		float lineRight = layout.GetLineRight(line);

		// A line that wraps with no space (Chinese, Japanese): a selection ending there runs into the next line, so the words before are taken off the line instead.
		if (line + 1 < layout.LineCount && to == layout.GetLineStart(line + 1))
		{
			int lineStart = layout.GetLineStart(line);
			if (from == lineStart)
			{
				return (lineLeft, lineRight);
			}

			(float beforeLeft, float beforeRight) = Selection(layout, lineStart, from);
			return Math.Abs(beforeLeft - lineLeft) <= Math.Abs(beforeRight - lineRight) ? (beforeRight, lineRight) : (lineLeft, beforeLeft);
		}

		return Selection(layout, from, to);
	}

	private static (float Left, float Right) Selection(Android.Text.Layout layout, int from, int to)
	{
		using var path = new Android.Graphics.Path();
		using var bounds = new Android.Graphics.RectF();
		layout.GetSelectionPath(from, to, path);
#pragma warning disable CA1422 // the one-argument ComputeBounds that replaces it needs Android 36
		path.ComputeBounds(bounds, true);
#pragma warning restore CA1422
		return (bounds.Left, bounds.Right);
	}
#elif IOS
	// TextKit set up as UILabel sets itself up, as in IosTextLineSource: UILabel exposes no layout of its own.
	public static IReadOnlyList<MarkerBox>? Read(Label label, View canvas, int start, int length)
	{
		if (label.Handler?.PlatformView is not UILabel view || view.AttributedText is not { Length: > 0 } text || start + length > text.Length || label.Width <= 0)
		{
			return null;
		}

		UIEdgeInsets insets = (view as MauiLabel)?.TextInsets ?? UIEdgeInsets.Zero;
		double width = label.Width - insets.Left - insets.Right;
		if (width <= 0)
		{
			return null;
		}

		using NSAttributedString styled = IosTextLineSource.WithLabelParagraph(text, view);
		using var storage = new NSTextStorage();
		storage.SetString(styled);
		using var manager = new NSLayoutManager();
		using var container = new NSTextContainer(new CGSize(width, nfloat.MaxValue)) { LineFragmentPadding = 0, LineBreakMode = IosTextLineSource.ContainerBreakMode(view) };
		manager.AddTextContainer(container);
		storage.AddLayoutManager(manager);
		manager.EnsureLayoutForTextContainer(container);
		var origin = new Point(label.X - canvas.X + insets.Left, label.Y - canvas.Y + insets.Top);
		return Boxes(manager, container, styled, view.Font, start, start + length, origin);
	}

	private static List<MarkerBox> Boxes(NSLayoutManager manager, NSTextContainer container, NSAttributedString text, UIFont fallback, int start, int end, Point origin)
	{
		string plain = text.Value!; // the label's own string, never null once made
		var boxes = new List<MarkerBox>();
		manager.EnumerateLineFragments(manager.GetGlyphRange(container), (CGRect rect, CGRect used, NSTextContainer box, NSRange range, out bool stop) =>
		{
			stop = false;
			NSRange characters = manager.GetCharacterRange(range, out _);
			int from = Math.Max(start, (int)characters.Location);
			int to = Math.Min(end, (int)(characters.Location + characters.Length));
			while (to > from && char.IsWhiteSpace(plain[to - 1]))
			{
				to--;
			}

			if (to <= from)
			{
				return;
			}

			NSRange glyphs = manager.GetGlyphRange(new NSRange(from, to - from));
			CGRect across = manager.GetBoundingRect(glyphs, container);
			UIFont font = text.GetAttribute(UIStringAttributeKey.Font, from, out _) as UIFont ?? fallback;
			double baseline = rect.Y + manager.GetLocationForGlyph((nuint)glyphs.Location).Y;
			boxes.Add(new MarkerBox(origin.X + across.X, origin.Y + baseline - font.Ascender, across.Width, font.Ascender - font.Descender));
		});
		return boxes;
	}
#elif WINDOWS
	public static IReadOnlyList<MarkerBox>? Read(Label label, View canvas, int start, int length)
	{
		if (label.Handler?.PlatformView is not Microsoft.UI.Xaml.Controls.TextBlock view || canvas.Handler?.PlatformView is not Microsoft.UI.Xaml.UIElement target)
		{
			return null;
		}

		// TransformToVisual also turns a right-to-left TextBlock's mirrored coordinates into the canvas's.
		Microsoft.UI.Xaml.Media.GeneralTransform toCanvas = view.TransformToVisual(target);
		var pieces = new List<MarkerBox>();
		int offset = 0;
		foreach (Microsoft.UI.Xaml.Documents.Run run in view.Inlines.OfType<Microsoft.UI.Xaml.Documents.Run>())
		{
			string text = run.Text;
			for (int i = Math.Max(0, start - offset); i < Math.Min(text.Length, start + length - offset); i++)
			{
				if (!char.IsWhiteSpace(text[i]) && Character(run, i) is { } rect)
				{
					Windows.Foundation.Rect moved = toCanvas.TransformBounds(rect);
					pieces.Add(new MarkerBox(moved.X, moved.Y, moved.Width, moved.Height));
				}
			}

			offset += text.Length;
		}

		return pieces.Count == 0 ? null : SentenceMarker.PerLine(pieces);
	}

	// One character of a run: from its leading edge to its trailing edge, which are both zero-width rectangles.
	private static Windows.Foundation.Rect? Character(Microsoft.UI.Xaml.Documents.Run run, int index)
	{
		const Microsoft.UI.Xaml.Documents.LogicalDirection forward = Microsoft.UI.Xaml.Documents.LogicalDirection.Forward;
		const Microsoft.UI.Xaml.Documents.LogicalDirection backward = Microsoft.UI.Xaml.Documents.LogicalDirection.Backward;
		if (run.ContentStart.GetPositionAtOffset(index, forward) is not { } before || run.ContentStart.GetPositionAtOffset(index + 1, backward) is not { } after)
		{
			return null;
		}

		Windows.Foundation.Rect leading = before.GetCharacterRect(forward);
		if (leading.IsEmpty)
		{
			return null;
		}

		Windows.Foundation.Rect trailing = after.GetCharacterRect(backward);
		if (!trailing.IsEmpty && Math.Abs(trailing.Y - leading.Y) < leading.Height / 2)
		{
			leading.Union(trailing);
		}

		return leading;
	}
#else
	public static IReadOnlyList<MarkerBox>? Read(Label label, View canvas, int start, int length) => null;
#endif
}
