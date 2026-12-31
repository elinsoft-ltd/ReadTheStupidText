using System.Globalization;

namespace DinoReader.Core;

/// <summary>
/// The sizes of the grown-ups' question and its number pad (Slice 774 part B, mock 2026-12-30-store-plus-lock Question 4b), as pure rules. The page's arrangement (sheet, card, short card) stays <see cref="OnboardingLayout.Gate"/>.
/// Heights are smallest heights: a large text setting makes a key or the field taller, and the question step then scrolls. A single word never breaks in two: <see cref="WordSize"/> makes the text smaller instead.
/// </summary>
public static class GateLayout
{
    public const double QuestionSize = 26;
    public const double ShortQuestionSize = 24;
    public const double DigitSize = 24;
    public const double DeleteSize = 16;
    public const double OkSize = 18;

    public const double KeyHeight = 54;
    public const double KeyGap = 9;

    /// <summary>The short card (a phone held sideways) has the pad beside the question, in the 414 dp inside its padding.</summary>
    public const double ShortKeyWidth = 66;
    public const double ShortKeyHeight = 44;
    public const double ShortKeyGap = 6;
    public const double ShortColumnGap = 22;

    public const double SheetSidePadding = 24;
    public const double CardSidePadding = 36;
    public const double ShortCardSidePadding = 28;

    /// <summary>The pad has three columns (1 to 9, then 0, Delete, OK); on an open foldable four, two on each side of the crease.</summary>
    public const int PadColumns = 3;
    public const int PadColumnsOnBook = 4;

    /// <summary>The room kept free beside a key's word.</summary>
    private const double KeySpare = 4;

    /// <summary>One letter's width as a share of the font size: more than the average of every word the gate shows, in every language (checked against the app's fonts in GateLayoutTests).</summary>
    private const double LetterWidth = 0.73;

    private const double ArabicLetterWidth = 0.86;
    private const char FirstArabic = '\u0600'; // Arabic and Farsi
    private const char LastArabic = '\u06FF';

    private const char FirstWide = '\u2E80'; // from here on Chinese, Japanese and Korean: a character is as wide as the font size
    private const char FirstHangul = '\uAC00'; // Korean words are kept whole; Chinese and Japanese break between any two characters
    private const char LastHangul = '\uD7A3';

    /// <summary>The width the question has in this arrangement.</summary>
    public static double QuestionRoom(GateShape shape, double windowWidth) => shape.Mode switch
    {
        GateMode.Sheet => windowWidth - (2 * SheetSidePadding),
        GateMode.Card => shape.CardWidth - (2 * CardSidePadding),
        _ => shape.CardWidth - (2 * ShortCardSidePadding) - ShortColumnGap - (PadColumns * ShortKeyWidth) - ((PadColumns - 1) * ShortKeyGap),
    };

    /// <summary>The width one key's word has in this arrangement, with <paramref name="columns"/> keys in a row <paramref name="gap"/> apart.</summary>
    public static double KeyRoom(GateShape shape, double windowWidth, int columns, double gap)
    {
        double key = shape.Short ? ShortKeyWidth : (QuestionRoom(shape, windowWidth) - ((columns - 1) * gap)) / columns;
        return key - KeySpare;
    }

    /// <summary>
    /// The font size at which the longest word of <paramref name="text"/> fits <paramref name="room"/> when the system draws text <paramref name="scale"/> times as large: <paramref name="full"/> when it fits as drawn, else smaller.
    /// </summary>
    public static double WordSize(string text, double full, double room, double scale) =>
        SizeFor(text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(WidestPart).DefaultIfEmpty(0).Max(), full, room, scale);

    /// <summary>As <see cref="WordSize"/> for a key's text, which stays on one line.</summary>
    public static double KeyTextSize(string text, double full, double room, double scale) => SizeFor(text.Sum(WidthOf), full, room, scale);

    private static double SizeFor(double widthAtSizeOne, double full, double room, double scale)
    {
        double width = widthAtSizeOne * scale;
        return width > 0 && room > 0 && full * width > room ? Math.Floor(room / width * 10) / 10 : full;
    }

    // The widest part of a word that no line break can cut: the whole word, or one character where the script breaks anywhere.
    private static double WidestPart(string word)
    {
        double widest = 0;
        double run = 0;
        foreach (char c in word)
        {
            run = BreaksAnywhere(c) ? WidthOf(c) : run + WidthOf(c);
            widest = Math.Max(widest, run);
        }

        return widest;
    }

    private static double WidthOf(char c) => c switch
    {
        _ when CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark => 0, // it sits on its letter
        >= FirstWide => 1,
        >= FirstArabic and <= LastArabic => ArabicLetterWidth,
        _ => LetterWidth,
    };

    private static bool BreaksAnywhere(char c) => c >= FirstWide && c is < FirstHangul or > LastHangul;
}
