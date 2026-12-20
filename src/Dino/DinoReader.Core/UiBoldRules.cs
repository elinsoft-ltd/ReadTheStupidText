using System.Text;

namespace DinoReader.Core;

/// <summary>Which face a bold UI label is drawn in (Slice 648 D).</summary>
public enum BoldFace
{
    /// <summary>Fredoka SemiBold, a static face with no font attribute: Android draws the variable Fredoka's "Bold" as the regular weight, so the weight is in the file.</summary>
    SemiBold,

    /// <summary>The text has letters Fredoka does not have (Latin Extended, Cyrillic, Greek, CJK ...): Fredoka plus the Bold attribute, so the system font that fills the gaps is drawn bold.</summary>
    SystemFallback,

    /// <summary>Vazirmatn (Farsi, Arabic) keeps its own Bold attribute; its family is never touched.</summary>
    KeepBold,
}

/// <summary>The one rule that picks a bold label's face (Slice 648 D): SemiBold for text Fredoka can draw, the system fallback bold for the rest, Vazirmatn left alone. Pure, so it is unit-tested.</summary>
public static class UiBoldRules
{
    /// <summary>The bundled Fredoka covers Basic Latin, Latin-1, general punctuation and currency (no Latin Extended-A, so Turkish and Polish letters come from the system font).</summary>
    private const int LastCoveredLetter = 0xFF;

    public static BoldFace FaceOf(bool familyIsPersian, string? text)
    {
        if (familyIsPersian || TextDirection.StartsRightToLeft(text))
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
