namespace DinoReader.Core;

/// <summary>One box of the marker behind the sentence being read, in device-independent units.</summary>
public readonly record struct MarkerBox(double X, double Y, double Width, double Height);

/// <summary>The rounded marker behind the sentence being read (Slice 701, board i8_O3: 8 px corners and a 4 px halo of the same colour), worked out from the pieces of text the platform's layout gives.</summary>
public static class SentenceMarker
{
	/// <summary>How far the marker reaches past the words on every side.</summary>
	public const double Halo = 4;

	/// <summary>The outer corner: the board's 8 px corner grown by the halo.</summary>
	public const double Corner = 8 + Halo;

	/// <summary>The box grown by the halo on every side.</summary>
	public static MarkerBox WithHalo(MarkerBox box) => new(box.X - Halo, box.Y - Halo, box.Width + (2 * Halo), box.Height + (2 * Halo));

	/// <summary>One box per line of text: pieces (characters) on the same line are joined. <paramref name="pieces"/> come in reading order, in either direction.</summary>
	public static IReadOnlyList<MarkerBox> PerLine(IEnumerable<MarkerBox> pieces)
	{
		var lines = new List<MarkerBox>();
		foreach (MarkerBox piece in pieces)
		{
			if (lines.Count > 0 && SameLine(lines[^1], piece))
			{
				lines[^1] = Join(lines[^1], piece);
			}
			else
			{
				lines.Add(piece);
			}
		}

		return lines;
	}

	// The piece's middle falls inside the line's height.
	private static bool SameLine(MarkerBox line, MarkerBox piece)
	{
		double middle = piece.Y + (piece.Height / 2);
		return middle > line.Y && middle < line.Y + line.Height;
	}

	private static MarkerBox Join(MarkerBox a, MarkerBox b)
	{
		double left = Math.Min(a.X, b.X);
		double top = Math.Min(a.Y, b.Y);
		return new MarkerBox(left, top, Math.Max(a.X + a.Width, b.X + b.Width) - left, Math.Max(a.Y + a.Height, b.Y + b.Height) - top);
	}
}
