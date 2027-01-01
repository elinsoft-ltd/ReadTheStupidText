#if ANDROID
using Android.Widget;
using DinoReader.Core;
#if DEBUG
using Sirous.Reading.Mobile.Shared.Testing;
#endif

namespace DinoReader;

/// <summary>Android's reader (Slice 171): the <c>Layout</c> the label's own <c>TextView</c> drew its text with. Positions are in dp from the top of the text.</summary>
public sealed class AndroidTextLineSource : ITextLineSource
{
	// The TextView's own spacing (extra 0, multiplier m), then the label's measure is asked again so the scroll height follows.
	public void SetLineSpacing(Label label, double multiplier)
	{
		if (label.Handler?.PlatformView is TextView view)
		{
			if (Math.Abs(view.LineSpacingMultiplier - (float)multiplier) < 0.0005f && view.LineSpacingExtra == 0f)
			{
				return; // already drawn at this value: no new measure
			}

			view.SetLineSpacing(0f, (float)multiplier);
			label.InvalidateMeasure();
		}
	}

	private const double BoundaryRoomDp = 2;

	public TextLines? Read(Label label)
	{
		if (label.Handler?.PlatformView is not TextView view || view.Layout is not { LineCount: > 0 } layout)
		{
			return null;
		}

		// The first measure can come from another width's pass; wait for the layout built for the width on screen.
		int contentWidth = view.Width - view.CompoundPaddingLeft - view.CompoundPaddingRight;
		if (Math.Abs(layout.Width - contentWidth) > 1)
		{
			return null;
		}

		float density = view.Resources?.DisplayMetrics?.Density ?? 1f;
		double inset = view.CompoundPaddingTop / density;
		int count = layout.LineCount;
		var tops = new double[count];
		var bottoms = new double[count];
		var starts = new int[count];
		for (int line = 0; line < count; line++)
		{
			tops[line] = inset + layout.GetLineTop(line) / density;
			bottoms[line] = inset + layout.GetLineBottom(line) / density;
			starts[line] = layout.GetLineStart(line);
		}

		// Slice 802: Hindi marks reach a little above their own line's top, into the blank the line spacing leaves under the line before; each boundary moves up into that blank (read from the lines: the view's multiplier says
		// 1 or less for a label drawn from FormattedText), so a card ending on one does not show their tips. iOS puts the spacing above the letters and needs none.
		var read = new TextLines(tops, bottoms, starts);
		TextLines lines = read.WithRoomAbove(BoundaryRoomDp);
#if DEBUG
		LogRoomAbove(read.Bottom(0) - lines.Bottom(0), lines.Count);
#endif
		return lines;
	}

#if DEBUG
	private (string Moved, int Count) _roomLogged;

	// Proof for the device flows that the move happens: once per new value or line count, not once per read.
	private void LogRoomAbove(double moved, int count)
	{
		var room = (Moved: FormattableString.Invariant($"{moved:0.##}"), Count: count);
		if (moved <= 0 || room == _roomLogged)
		{
			return;
		}

		_roomLogged = room;
		TestHookLog.Write($"[Reading] text-card room above lines moved={room.Moved}");
	}
#endif
}
#endif
