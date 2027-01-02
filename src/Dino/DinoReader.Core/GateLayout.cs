using System.Globalization;

namespace DinoReader.Core;

/// <summary>
/// The sizes of the grown-ups' question and its number pad (Slice 774 part B, mock 2026-12-30-store-plus-lock Question 4b), as pure rules. The page's arrangement (sheet, card, short card) stays <see cref="OnboardingLayout.Gate"/>.
/// Heights are smallest heights: a large text setting makes a key or the field taller, and the question step then scrolls. The sum and a key's word never break over two lines: <see cref="LineSize"/> makes the text smaller instead.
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
    private const double SpaceWidth = 0.35;

    private const double ArabicLetterWidth = 0.86;
    private const char FirstArabic = '\u0600'; // Arabic and Farsi
    private const char LastArabic = '\u06FF';

    private const char FirstWide = '\u2E80'; // from here on Chinese, Japanese and Korean: a character is as wide as the font size

    /// <summary>
    /// Slice 830 part B and Slice 836: the tallest the card may be, so its scroll view always has a bound (a window, a phone held sideways, a tall tablet). The card is only as tall as its content up to this,
    /// and what does not fit scrolls. Never negative.
    /// </summary>
    public static double CardMaxHeight(double windowHeight) => Math.Max(0, windowHeight - (2 * OnboardingLayout.GateCardMargin));

    /// <summary>
    /// Slice 830 part B batch 3: whether content <paramref name="contentHeight"/> tall does not fit a scroll view <paramref name="roomHeight"/> tall (a dp of slack for rounding), so the one scroll view of the card or
    /// the sheet must scroll. There is no other scroll view inside it, so every part is reached by one swipe anywhere.
    /// </summary>
    public static bool Overflows(double contentHeight, double roomHeight) => roomHeight > 0 && contentHeight > roomHeight + 1;

    /// <summary>
    /// Slice 830 part B batch 4 (H1): the height request of the card's scroll view: its content's own height (rounded up) while it does not scroll, so the card is only as tall as its content on every step;
    /// -1 (no request) when it scrolls or the content is not measured yet.
    /// </summary>
    public static double ScrollPin(bool scrolls, double contentHeight) => scrolls || !(contentHeight > 0) ? -1 : Math.Ceiling(contentHeight);

    /// <summary>The share of <see cref="LetterWidth"/> a word really takes in the app's fonts on average: the estimate for where a word would break, not for a size that must surely fit.</summary>
    private const double NaturalShare = 0.7;

    /// <summary>
    /// Slice 830 part B batch 3 (H2): whether the longest word of any of <paramref name="texts"/> is wider than <paramref name="room"/> when drawn at <paramref name="size"/> with the system text <paramref name="scale"/> times
    /// as large, so a button holding it would break inside the word. Two buttons side by side stand one above the other then.
    /// </summary>
    public static bool WordBreaks(IEnumerable<string> texts, double size, double room, double scale) =>
        room > 0 && texts.Any(text => text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Any(word => word.Sum(WidthOf) * NaturalShare * size * Math.Max(1, scale) > room));

    /// <summary>Slice 830 part B batch 2: the "Make a passcode" page is sideways (wider than tall and under this tall) when a phone is held on its side: the words and the foot then stand beside the pad.</summary>
    public const double PasscodeSidewaysHeight = 500;
    public const double PasscodeSidewaysKeyHeight = 44;

    public static bool PasscodeSideways(double width, double height) => width > height && height > 0 && height < PasscodeSidewaysHeight;

    /// <summary>The pad's key height on the passcode page: the sideways height keeps the dots and the whole pad in the room of a phone held sideways; upright keeps the design's <see cref="KeyHeight"/>.</summary>
    public static double PasscodeKeyHeight(bool sideways) => sideways ? PasscodeSidewaysKeyHeight : KeyHeight;

    /// <summary>Whether the card's content (its height when laid out in full) is taller than the room, so it must scroll.</summary>
    public static bool NeedsScroll(double contentHeight, double windowHeight) => contentHeight > CardMaxHeight(windowHeight);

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
    /// The font size at which <paramref name="text"/> fits <paramref name="room"/> on one line when the system draws text <paramref name="scale"/> times as large: <paramref name="full"/> when it fits as drawn, else smaller.
    /// </summary>
    public static double LineSize(string text, double full, double room, double scale)
    {
        double width = text.Sum(WidthOf) * scale;
        return width > 0 && room > 0 && full * width > room ? Math.Floor(room / width * 10) / 10 : full;
    }

    private static double WidthOf(char c) => CharUnicodeInfo.GetUnicodeCategory(c) switch
    {
        UnicodeCategory.NonSpacingMark or UnicodeCategory.Format => 0, // it sits on its letter, or only sets the direction
        UnicodeCategory.SpaceSeparator => SpaceWidth,
        _ when c >= FirstWide => 1,
        _ when c is >= FirstArabic and <= LastArabic => ArabicLetterWidth,
        _ => LetterWidth,
    };
}
