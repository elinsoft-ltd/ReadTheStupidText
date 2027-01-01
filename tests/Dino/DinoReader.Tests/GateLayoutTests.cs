using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using System.Xml.Linq;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>
/// Slice 774 B6: the grown-ups' question and its number pad fit in every language, on a phone 360 wide and at Windows' 225% text size. The widths are the app's own fonts', read from the font files, so the sizes
/// <see cref="GateLayout"/> works out from letter counts are held to what is drawn. The sum and a key's word stay on one line (Slice 803); the message and the way back wrap, so there "fits" means that no single word is wider than its room.
/// </summary>
public sealed class GateLayoutTests
{
    private const double WindowsLargestText = 2.25;
    private const double SystemFontLetter = 0.6; // a letter none of the app's fonts has (Cyrillic, some Turkish and Polish): the system's font draws it, in about this share of the size
    private static readonly GateShape Sheet = OnboardingLayout.Gate(360, 800);
    private static readonly GateShape Card = OnboardingLayout.Gate(1100, 760);
    private static readonly GateShape ShortCard = OnboardingLayout.Gate(852, 393);

    /// <summary>The window, the text scale: a small phone, the same with large text, Windows' card and short card at 100% and 225%, and a phone held sideways.</summary>
    public static TheoryData<double, double, double> Windows => new()
    {
        { 360, 800, 1 },
        { 360, 800, 1.3 },
        { 360, 800, 2 },
        { 500, 700, WindowsLargestText }, // a narrow Windows window shows the sheet
        { 1100, 760, 1 },
        { 1100, 760, WindowsLargestText },
        { 1100, 500, WindowsLargestText },
        { 852, 393, 1 },
        { 852, 393, 1.3 },
    };

    [Theory]
    [MemberData(nameof(Windows))]
    public void The_sum_fits_on_one_line_in_every_language(double width, double height, double scale)
    {
        GateShape shape = OnboardingLayout.Gate(width, height);
        double full = shape.Short ? GateLayout.ShortQuestionSize : GateLayout.QuestionSize;
        double room = GateLayout.QuestionRoom(shape, width);
        foreach (string language in UiLanguage.Supported)
        {
            foreach (string sum in Sums(language))
            {
                double size = GateLayout.LineSize(sum, full, room, scale);
                double drawn = TextWidth(sum) * size * scale;
                Assert.True(drawn <= room, $"{language}: \"{sum}\" is {drawn:0.0} wide at size {size}, room {room:0.0}");
            }
        }
    }

    [Theory]
    [MemberData(nameof(Windows))]
    public void Delete_and_OK_fit_their_keys_in_every_language(double width, double height, double scale)
    {
        GateShape shape = OnboardingLayout.Gate(width, height);
        double gap = shape.Short ? GateLayout.ShortKeyGap : GateLayout.KeyGap;
        double room = GateLayout.KeyRoom(shape, width, GateLayout.PadColumns, gap);
        foreach (string language in UiLanguage.Supported)
        {
            foreach ((string key, double full) in new[] { ("Gate_Backspace", GateLayout.DeleteSize), ("Common_Ok", GateLayout.OkSize) })
            {
                string text = Texts("AppResources", language)[key];
                double size = GateLayout.LineSize(text, full, room, scale);
                double drawn = TextWidth(text) * size * scale;
                Assert.True(drawn <= room, $"{language}: \"{text}\" is {drawn:0.0} wide at size {size}, room {room:0.0}");
            }
        }
    }

    // On a phone 360 wide, and for the sum on a phone held sideways, everything keeps the size the mock draws at the usual text size.
    [Fact]
    public void A_small_phone_needs_no_smaller_text()
    {
        foreach (string language in UiLanguage.Supported)
        {
            Assert.All(Sums(language), sum => Assert.Equal(GateLayout.QuestionSize, GateLayout.LineSize(sum, GateLayout.QuestionSize, GateLayout.QuestionRoom(Sheet, 360), 1)));
            Assert.All(Sums(language), sum => Assert.Equal(GateLayout.ShortQuestionSize, GateLayout.LineSize(sum, GateLayout.ShortQuestionSize, GateLayout.QuestionRoom(ShortCard, 852), 1)));
            double key = GateLayout.KeyRoom(Sheet, 360, GateLayout.PadColumns, GateLayout.KeyGap);
            Assert.Equal(GateLayout.DeleteSize, GateLayout.LineSize(Texts("AppResources", language)["Gate_Backspace"], GateLayout.DeleteSize, key, 1));
            Assert.Equal(GateLayout.OkSize, GateLayout.LineSize(Texts("AppResources", language)["Common_Ok"], GateLayout.OkSize, key, 1));
        }
    }

    [Fact]
    public void The_message_and_the_way_back_fit_a_small_phone_in_every_language()
    {
        double room = GateLayout.QuestionRoom(Sheet, 360);
        foreach (string language in UiLanguage.Supported)
        {
            Dictionary<string, string> texts = Texts("Features/Gate", language);
            Assert.InRange(WidestWord(texts["Gate_NotQuite"]) * 16, 1, room);
            Assert.InRange(WidestWord(texts["Gate_BackToMyBooks"]) * 16, 1, room - 58); // the icon and the link's own sides
        }
    }

    [Fact]
    public void A_digit_fits_its_key_at_the_largest_text_and_on_a_folded_pad()
    {
        double digit = TextWidth("0") * GateLayout.DigitSize * WindowsLargestText;
        Assert.InRange(digit, 1, GateLayout.KeyRoom(ShortCard, 852, GateLayout.PadColumns, GateLayout.ShortKeyGap));
        Assert.InRange(digit, 1, GateLayout.KeyRoom(Card, 1100, GateLayout.PadColumnsOnBook, 36)); // a wide hinge: 20 and 8 on each side
    }

    [Theory]
    [InlineData(360, 800, 312)] // the mock's sheet: 24 on each side
    [InlineData(1100, 760, 368)]
    [InlineData(852, 393, 182)] // beside the 210 wide pad
    public void The_question_has_the_room_its_arrangement_leaves(double width, double height, double room) =>
        Assert.Equal(room, GateLayout.QuestionRoom(OnboardingLayout.Gate(width, height), width));

    [Fact]
    public void The_sizes_are_the_mocks()
    {
        Assert.Equal((26, 24, 54, 9), (GateLayout.QuestionSize, GateLayout.DigitSize, GateLayout.KeyHeight, GateLayout.KeyGap));
        Assert.Equal(98 - 4,GateLayout.KeyRoom(Sheet, 360, GateLayout.PadColumns, GateLayout.KeyGap));
        Assert.True(GateLayout.ShortKeyHeight >= 44, "a finger needs 44");
    }

    [Theory]
    [InlineData("ab cd", 26, 1000, 26)] // fits: as drawn
    [InlineData("abcdefghij", 26, 73.1, 10)] // ten letters in 73: size 10
    [InlineData("abcde fghij", 26, 76.6, 10)] // and a space: the whole line counts, not the longest word
    [InlineData("얼마일까요?", 26, 57.4, 10)] // five wide letters and a sign
    [InlineData("\u202Dabcdefghij\u202C", 26, 73.1, 10)] // the marks that set the direction have no width
    [InlineData("", 26, 100, 26)]
    [InlineData("abcdefghij", 26, 0, 26)] // not measured yet
    public void The_whole_line_sets_the_size(string text, double full, double room, double expected) => Assert.Equal(expected, GateLayout.LineSize(text, full, room, 1));

    private static IEnumerable<string> Sums(string language)
    {
        string digits = Texts("AppResources", language)["BackCover_Digits"];
        for (int number = GateChallenge.MinNumber; number <= GateChallenge.MaxNumber; number++)
        {
            yield return GateChallenge.SumText(number, number, digits);
        }
    }

    private static readonly Dictionary<string, Dictionary<string, string>> Loaded = [];

    private static Dictionary<string, string> Texts(string set, string language)
    {
        string file = language == UiLanguage.English ? $"{set}.resx" : $"{set}.{language}.resx";
        lock (Loaded)
        {
            return Loaded.TryGetValue(file, out Dictionary<string, string>? texts) ? texts : Loaded[file] = XDocument.Load(AppFile("Resources", "Strings", file)).Root!
                .Elements("data")
                .ToDictionary(d => (string)d.Attribute("name")!, d => (string)d.Element("value")!);
        }
    }

    private static double WidestWord(string text) => text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Max(word => word.Any(IsHanOrKana) ? word.Max(c => TextWidth(c.ToString())) : TextWidth(word));

    private static bool IsHanOrKana(char c) => c >= '⺀' && c is < '가' or > '힣'; // U+2E80 on, less Hangul

    /// <summary>The width of <paramref name="text"/> at size 1 in the font the app draws bold text of its script in, letter by letter (Arabic joins only make it narrower).</summary>
    private static double TextWidth(string text)
    {
        FontWidths font = text.Any(c => c is >= '؀' and <= 'ۿ') ? Persian.Value : text.Any(c => c is >= 'ऀ' and <= 'ॿ') ? Hindi.Value : text.Any(c => c is >= '가' and <= '힣') ? Korean.Value : Latin.Value;
        return text.Sum(c => CharUnicodeInfo.GetUnicodeCategory(c) is UnicodeCategory.NonSpacingMark or UnicodeCategory.Format ? 0 : font.Of(c) ?? (IsHanOrKana(c) ? 1 : SystemFontLetter));
    }

    private static readonly Lazy<FontWidths> Latin = new(() => new FontWidths("Fredoka-SemiBold.ttf"));
    private static readonly Lazy<FontWidths> Persian = new(() => new FontWidths("Vazirmatn-ExtraBold.ttf"));
    private static readonly Lazy<FontWidths> Hindi = new(() => new FontWidths("NotoSansDevanagari-Regular.ttf"));
    private static readonly Lazy<FontWidths> Korean = new(() => new FontWidths("NotoSansKR-Regular.otf"));

    private static string AppFile(params string[] parts)
    {
        string? dir = AppContext.BaseDirectory;
        while (dir is not null && !Directory.Exists(Path.Combine(dir, "src", "Dino", "DinoReader.App")))
        {
            dir = Path.GetDirectoryName(dir);
        }

        return Path.Combine([dir ?? throw new DirectoryNotFoundException("Repo root not found."), "src", "Dino", "DinoReader.App", .. parts]);
    }

    /// <summary>The advance widths of a font file: the tables cmap (format 4), hhea, hmtx and head.</summary>
    private sealed class FontWidths
    {
        private readonly byte[] _font;
        private readonly int _map;
        private readonly int _metrics;
        private readonly int _metricCount;
        private readonly double _unitsPerEm;

        public FontWidths(string file)
        {
            _font = File.ReadAllBytes(AppFile("Resources", "Fonts", file));
            _unitsPerEm = U16(TableAt("head") + 18);
            _metricCount = U16(TableAt("hhea") + 34);
            _metrics = TableAt("hmtx");
            int cmap = TableAt("cmap");
            _map = Enumerable.Range(0, U16(cmap + 2)).Select(i => cmap + (int)U32(cmap + 4 + (i * 8) + 4)).First(at => U16(at) == 4);
        }

        /// <summary>The width of <paramref name="c"/> as a share of the font size, or null when the font has no such letter.</summary>
        public double? Of(char c)
        {
            int glyph = GlyphOf(c);
            return glyph == 0 ? null : U16(_metrics + (Math.Min(glyph, _metricCount - 1) * 4)) / _unitsPerEm;
        }

        private int GlyphOf(char c)
        {
            int segments = U16(_map + 6) / 2;
            int ends = _map + 14;
            int starts = ends + (segments * 2) + 2;
            int deltas = starts + (segments * 2);
            int offsets = deltas + (segments * 2);
            for (int i = 0; i < segments; i++)
            {
                if (c > U16(ends + (i * 2)))
                {
                    continue;
                }

                int start = U16(starts + (i * 2));
                if (c < start)
                {
                    return 0;
                }

                int offset = U16(offsets + (i * 2));
                int glyph = offset == 0 ? c : U16(offsets + (i * 2) + offset + ((c - start) * 2));
                return glyph == 0 ? 0 : (glyph + U16(deltas + (i * 2))) & 0xFFFF;
            }

            return 0;
        }

        private int TableAt(string tag)
        {
            int record = Enumerable.Range(0, U16(4)).Select(i => 12 + (i * 16)).First(at => Encoding.ASCII.GetString(_font, at, 4) == tag);
            return (int)U32(record + 8);
        }

        private int U16(int at) => BinaryPrimitives.ReadUInt16BigEndian(_font.AsSpan(at));

        private uint U32(int at) => BinaryPrimitives.ReadUInt32BigEndian(_font.AsSpan(at));
    }
}
