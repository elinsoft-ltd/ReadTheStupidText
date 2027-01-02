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
    /// What the short card keeps above and below the pad's rows: its padding (20 and 18) and the step bars with their gap. "Back to my books" is no longer in it: on the short card the words, the other ways and Back
    /// stand in their own column beside the pad (Slice 830 part B batch 2), so the pad no longer decides whether Back is whole.
    /// </summary>
    public const double ShortCardChrome = 60;

    /// <summary>The short card's padding and step bars (without the pad), and the block heights of the words column at normal text: the heading, the answer field with its gap, the gap above the foot.</summary>
    public const double ShortFrame = 57;
    public const double ShortHeadHeight = 80;
    public const double ShortFieldBlock = 76;
    public const double ShortFootGap = 14;

    /// <summary>The least room the words column's foot (the other ways and "Back to my books") is given, so Back is always reachable inside it.</summary>
    public const double ShortFootFloor = 48;
    public const double ShortKeyHeightFloor = 40;
    public const int PadRows = 4;

    /// <summary>
    /// Slice 836: on a phone held sideways the pad's four rows take the room the card has after its chrome, down to <see cref="ShortKeyHeightFloor"/> (still a touch target), never over <see cref="ShortKeyHeight"/>,
    /// so "Back to my books" stays whole under the pad before any scrolling is needed.
    /// </summary>
    public static double ShortKeyHeightFor(double windowHeight, double verticalInsets = 0, double textScale = 1)
    {
        // The bars and a notch take room CardRoot keeps clear of; the words in the chrome grow with the system text.
        double room = CardMaxHeight(windowHeight - Math.Max(0, verticalInsets)) - (ShortCardChrome * Math.Max(1, textScale)) - ((PadRows - 1) * ShortKeyGap);
        return Math.Clamp(Math.Floor(room / PadRows), ShortKeyHeightFloor, ShortKeyHeight);
    }

    /// <summary>
    /// Slice 830 part B batch 2: the tallest the short card's foot (the other ways and "Back to my books") may be, in the words column beside the ring or the pad. What is taller scrolls inside the foot, so the ring
    /// and the pad never scroll and Back never depends on what the pad leaves over. <paramref name="question"/> is the sum step (with the answer field in the column). Never under <see cref="ShortFootFloor"/>.
    /// </summary>
    public static double ShortFootRoom(double windowHeight, bool question, double verticalInsets = 0, double textScale = 1)
    {
        double scale = Math.Max(1, textScale);
        double words = (ShortHeadHeight + (question ? ShortFieldBlock : 0)) * scale;
        return ShortFootRoomFor(windowHeight, words, verticalInsets);
    }

    /// <summary>
    /// The same room from the real height of the words column above the foot (measured after layout: the heading and the field wrap taller in some languages than the estimate of <see cref="ShortFootRoom"/>).
    /// </summary>
    public static double ShortFootRoomFor(double windowHeight, double wordsHeight, double verticalInsets = 0)
    {
        double room = CardMaxHeight(windowHeight - Math.Max(0, verticalInsets)) - ShortFrame - Math.Max(0, wordsHeight) - ShortFootGap;
        return Math.Max(ShortFootFloor, Math.Floor(room));
    }

    /// <summary>The height the words above the foot take: the heading, and with the answer field (<paramref name="fieldHeight"/> 0 or more) the field and the gap above it; a negative field height means there is no field.</summary>
    public static double ShortWordsHeight(double headHeight, double fieldHeight) => Math.Max(0, headHeight) + (fieldHeight >= 0 ? fieldHeight + ShortFootGap : 0);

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
