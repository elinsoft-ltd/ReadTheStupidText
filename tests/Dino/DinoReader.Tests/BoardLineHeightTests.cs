using System.Buffers.Binary;
using System.Text;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 486: a board's line height reaches the screen as drawn. MAUI multiplies the font's own line on Android and iOS, so the title and ending card divides it out.</summary>
public sealed class BoardLineHeightTests
{
    [Theory]
    [InlineData("Andika-Regular.ttf", BoardLineHeight.AndikaOwn)]
    [InlineData("Andika-Bold.ttf", BoardLineHeight.AndikaOwn)]
    [InlineData("Vazirmatn.ttf", BoardLineHeight.VazirmatnOwn)]
    [InlineData("NotoSansKR-Regular.otf", BoardLineHeight.NotoSansKoreanOwn)]
    [InlineData("NotoSansDevanagari-Regular.ttf", BoardLineHeight.NotoSansDevanagariOwn)]
    public void EachFontsOwnLineHeightIsTheFilesOwn(string file, double own) => Assert.Equal(own, OwnLineHeightOf(file), precision: 6);

    [Fact]
    public void OnAndroidAndIosTheLinesLandTheBoardsDistanceApart()
    {
        double multiplier = BoardLineHeight.Multiplier(1.4, BoardLineHeight.AndikaOwn, multipliesFontSize: false);

        Assert.Equal(23 * 1.4, 23 * BoardLineHeight.AndikaOwn * multiplier, precision: 6);
    }

    [Fact]
    public void OnWindowsTheBoardsNumberIsUsedAsItIs() => Assert.Equal(1.4, BoardLineHeight.Multiplier(1.4, BoardLineHeight.AndikaOwn, multipliesFontSize: true));

    // The card is a MAUI view this project does not build, so its use of the rule is guarded in the source.
    [Fact]
    public void TheTitleAndEndingCardUsesTheRule() =>
        Assert.Contains("BoardLineHeight.Multiplier(ending ? EndingLineHeight : TitleLineHeight", File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "RecordViews.cs")));

    // Slice 750 S batch 4: Vazirmatn-ExtraBold.ttf is a static wght=800 instance of the variable Vazirmatn.ttf: no fvar, weight class 800, the layout tables kept, the same line metrics, other widths.
    [Fact]
    public void TheVazirmatnExtraBoldFileIsAStaticInstanceOfTheVariableFont()
    {
        byte[] variable = FontBytes("Vazirmatn.ttf");
        byte[] extra = FontBytes("Vazirmatn-ExtraBold.ttf");

        Assert.True(HasTable(variable, "fvar"));
        Assert.False(HasTable(extra, "fvar"));
        foreach (string table in new[] { "GSUB", "GPOS", "GDEF", "cmap" })
        {
            Assert.True(HasTable(extra, table), table);
        }

        Assert.Equal(800, BinaryPrimitives.ReadUInt16BigEndian(extra.AsSpan(TableAt(extra, "OS/2") + 4)));
        Assert.Equal(variable.AsSpan(TableAt(variable, "hhea"), 10).ToArray(), extra.AsSpan(TableAt(extra, "hhea"), 10).ToArray()); // version, ascender, descender, line gap
        Assert.NotEqual(variable.AsSpan(TableAt(variable, "hmtx"), 400).ToArray(), extra.AsSpan(TableAt(extra, "hmtx"), 400).ToArray());
        Assert.Equal(BoardLineHeight.VazirmatnOwn, OwnLineHeightOf("Vazirmatn-ExtraBold.ttf"), precision: 6);
    }

    private static byte[] FontBytes(string file) => File.ReadAllBytes(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Resources", "Fonts", file));

    private static bool HasTable(byte[] font, string tag) =>
        Enumerable.Range(0, BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(4))).Any(i => Encoding.ASCII.GetString(font, 12 + (i * 16), 4) == tag);

    // hhea ascender less descender, over head's units per em.
    private static double OwnLineHeightOf(string file)
    {
        byte[] font = File.ReadAllBytes(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Resources", "Fonts", file));
        int hhea = TableAt(font, "hhea");
        int ascender = BinaryPrimitives.ReadInt16BigEndian(font.AsSpan(hhea + 4));
        int descender = BinaryPrimitives.ReadInt16BigEndian(font.AsSpan(hhea + 6));
        return (double)(ascender - descender) / BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(TableAt(font, "head") + 18));
    }

    private static int TableAt(byte[] font, string tag)
    {
        int count = BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(4));
        int record = Enumerable.Range(0, count).Select(i => 12 + (i * 16)).First(at => Encoding.ASCII.GetString(font, at, 4) == tag);
        return (int)BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(record + 8));
    }

    private static string RepoRoot()
    {
        string? dir = AppContext.BaseDirectory;
        while (dir is not null && !Directory.Exists(Path.Combine(dir, "src", "Dino", "DinoReader.App")))
        {
            dir = Path.GetDirectoryName(dir);
        }

        return dir ?? throw new DirectoryNotFoundException("Repo root not found.");
    }
}
