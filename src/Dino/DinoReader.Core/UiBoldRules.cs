using System.Text;

namespace DinoReader.Core;

/// <summary>Which face a bold UI label is drawn in (Slice 648 D).</summary>
public enum BoldFace
{
    /// <summary>Fredoka SemiBold, a static face with no font attribute: Android draws the variable Fredoka's "Bold" as the regular weight, so the weight is in the file.</summary>
    SemiBold,

    /// <summary>The text has letters Fredoka does not have (Latin Extended, Cyrillic, Greek, CJK ...): Fredoka plus the Bold attribute, so the system font that fills the gaps is drawn bold.</summary>
    SystemFallback,

    /// <summary>The family keeps its own Bold attribute: a bundled Noto (one Regular file), or a Fredoka label whose text is right to left (today's look: Fredoka plus Bold, the system font fills in).</summary>
    KeepBold,

    /// <summary>Vazirmatn SemiBold (Slice 750 S, batch 3), a static wght=600 instance of the variable Vazirmatn with no font attribute: Android draws the variable Vazirmatn's "Bold" as the regular weight, so the weight is in the file.</summary>
    PersianSemiBold,
}

/// <summary>The one rule that picks a bold label's face (Slice 648 D): SemiBold for text Fredoka can draw, the system fallback bold for the rest, Vazirmatn left alone. Pure, so it is unit-tested.</summary>
public static class UiBoldRules
{
    /// <summary>The bundled Fredoka covers Basic Latin, Latin-1, general punctuation and currency (no Latin Extended-A, so Turkish and Polish letters come from the system font).</summary>
    private const int LastCoveredLetter = 0xFF;

    /// <summary><paramref name="familyIsPersian"/>: the label's family is Vazirmatn or its SemiBold (whatever the words); <paramref name="familyKeepsBold"/>: a bundled Noto.</summary>
    public static BoldFace FaceOf(bool familyIsPersian, bool familyKeepsBold, string? text)
    {
        if (familyIsPersian)
        {
            return BoldFace.PersianSemiBold;
        }

        if (familyKeepsBold || TextDirection.StartsRightToLeft(text))
        {
            return BoldFace.KeepBold;
        }

        foreach (Rune rune in (text ?? string.Empty).EnumerateRunes())
        {
            if (Rune.IsLetter(rune) && rune.Value > LastCoveredLetter)
            {
                return BoldFace.SystemFallback;
            }
        }

        return BoldFace.SemiBold;
    }
}
