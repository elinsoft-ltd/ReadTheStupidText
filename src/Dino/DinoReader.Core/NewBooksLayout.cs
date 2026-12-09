namespace DinoReader.Core;

/// <summary>One slot-count layout of the takeover (Slice 470 Design table): the cover width, the widest the cover rows may be, and the title size under each cover.</summary>
public sealed record NewBooksLayoutSpec(double CoverWidth, double MaxRowWidth, double TitleSize)
{
    /// <summary>How many slots fit in one row of <see cref="MaxRowWidth"/> with <see cref="NewBooksLayout.Gap"/> between them.</summary>
    public int PerRow => (int)Math.Floor((MaxRowWidth + NewBooksLayout.Gap) / (CoverWidth + NewBooksLayout.Gap));
}

/// <summary>Slice 470: the sizes the takeover draws for 1 to 5 slots (covers plus the "+N" tile), and how the slots split into rows. No MAUI types, so it is unit-tested.</summary>
public static class NewBooksLayout
{
    public const double Gap = 16;
    public const double CoverAspect = 4.0 / 3.0;

    /// <summary>The sizes for <paramref name="slotCount"/> slots (1 to 5; anything outside is clamped).</summary>
    public static NewBooksLayoutSpec For(int slotCount) => Math.Clamp(slotCount, 1, NewBooksRules.MaxSlots) switch
    {
        1 => new NewBooksLayoutSpec(230, 230, 19),
        2 => new NewBooksLayoutSpec(160, 336, 15),
        3 or 4 => new NewBooksLayoutSpec(138, 292, 15),
        _ => new NewBooksLayoutSpec(104, 344, 13),
    };

    /// <summary>
    /// The sizes for <paramref name="slotCount"/> slots on a screen with <paramref name="availableWidth"/> to draw in (Slice 470 review #1): the mock's widths when its widest row fits, else the cover width scaled down
    /// (aspect and gaps kept) so the widest row is exactly the available width; the rows still split the same way. A width that is not positive gives the mock's sizes.
    /// </summary>
    public static NewBooksLayoutSpec For(int slotCount, double availableWidth)
    {
        NewBooksLayoutSpec spec = For(slotCount);
        if (!(availableWidth > 0))
        {
            return spec;
        }

        int widest = Rows(slotCount).Max();
        double rowWidth = widest * spec.CoverWidth + (widest - 1) * Gap;
        if (rowWidth <= availableWidth)
        {
            return spec;
        }

        double cover = Math.Floor((availableWidth - (widest - 1) * Gap) / widest);
        return spec with { CoverWidth = Math.Max(cover, 1) };
    }

    /// <summary>The slot counts per row, top to bottom: 1 gives [1], 2 gives [2], 3 gives [2, 1], 4 gives [2, 2], 5 gives [3, 2].</summary>
    public static IReadOnlyList<int> Rows(int slotCount)
    {
        int slots = Math.Clamp(slotCount, 1, NewBooksRules.MaxSlots);
        int perRow = For(slots).PerRow;
        List<int> rows = [];
        for (int left = slots; left > 0; left -= perRow)
        {
            rows.Add(Math.Min(perRow, left));
        }

        return rows;
    }
}
