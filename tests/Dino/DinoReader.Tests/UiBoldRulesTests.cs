using System.Buffers.Binary;
using System.Text;
using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 648 D item 3: the face a bold Store label takes. Android drew the variable Fredoka's Bold attribute as the regular weight, so Latin words take the static SemiBold face with no Bold attribute;
// words with letters Fredoka lacks keep Fredoka plus Bold (the system font that fills in is drawn bold); Vazirmatn keeps its own Bold.
public class UiBoldRulesTests
{
    [Theory]
    [InlineData("Free books")]
    [InlineData("Livres gratuits")]
    [InlineData("Käufe wiederherstellen")] // Latin-1 letters are in the bundled Fredoka
    [InlineData("Kids' favourite · £0.99")]
    [InlineData("")]
    [InlineData(null)]
    public void Latin_text_takes_the_semibold_face(string? text) =>
        Assert.Equal(BoldFace.SemiBold, UiBoldRules.FaceOf(false, false, text));

    [Theory]
    [InlineData("Книги")] // Cyrillic
    [InlineData("无料の本")] // Chinese and Japanese
    [InlineData("おはなし")]
    [InlineData("Ağaç")] // Latin Extended-A is not in the bundled Fredoka
    [InlineData("Σχολείο")]
    [InlineData("Купити 0.99 £")]
    public void Text_with_letters_fredoka_lacks_keeps_fredoka_bold_for_the_system_fallback(string text) =>
        Assert.Equal(BoldFace.SystemFallback, UiBoldRules.FaceOf(false, false, text));

    [Theory]
    [InlineData("کتاب‌ها")]
    [InlineData("الكتب")]
    public void Right_to_left_text_in_a_fredoka_label_keeps_fredoka_plus_bold(string text) =>
        Assert.Equal(BoldFace.KeepBold, UiBoldRules.FaceOf(false, false, text));

    [Theory]
    [InlineData("کتاب‌ها")]
    [InlineData("Free books")] // a label already in Vazirmatn whose words are Latin
    [InlineData("Книги")]
    [InlineData("")]
    [InlineData(null)]
    public void A_label_in_vazirmatn_takes_the_semibold_face_whatever_the_words(string? text) =>
        Assert.Equal(BoldFace.PersianSemiBold, UiBoldRules.FaceOf(true, false, text));

    [Theory]
    [InlineData("한국어")]
    [InlineData("हिन्दी")]
    [InlineData("Free books")]
    [InlineData("کتاب")]
    public void A_noto_label_keeps_its_bold_attribute(string text) =>
        Assert.Equal(BoldFace.KeepBold, UiBoldRules.FaceOf(false, true, text));

    // The static face is a wght=600 instance of the variable Vazirmatn.ttf: no fvar, weight class 600, other widths, same line metrics, and it is registered under DinoFonts.PersianSemiBold.
    [Fact]
    public void The_semibold_file_is_a_static_instance_of_the_variable_font()
    {
        byte[] variable = Font("Vazirmatn.ttf");
        byte[] semi = Font("Vazirmatn-SemiBold.ttf");

        Assert.True(HasTable(variable, "fvar"));
        Assert.False(HasTable(semi, "fvar"));
        foreach (string table in new[] { "GSUB", "GPOS", "GDEF", "cmap" })
        {
            Assert.True(HasTable(semi, table), table);
        }

        Assert.Equal(600, BinaryPrimitives.ReadUInt16BigEndian(semi.AsSpan(TableAt(semi, "OS/2") + 4)));
        Assert.Equal(TableBytes(variable, "hhea", 8), TableBytes(semi, "hhea", 8)); // version, ascender, descender, line gap
        Assert.NotEqual(TableBytes(variable, "hmtx", 400), TableBytes(semi, "hmtx", 400));
    }

    [Fact]
    public void The_semibold_file_is_registered_under_its_constant()
    {
        string app = Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App");

        Assert.Contains("fonts.AddFont(\"Vazirmatn-SemiBold.ttf\", DinoFonts.PersianSemiBold);", File.ReadAllText(Path.Combine(app, "MauiProgram.cs")));
        Assert.Contains("PersianSemiBold = \"VazirmatnSemiBold\"", File.ReadAllText(Path.Combine(app, "DinoFonts.cs")));
    }

    private static byte[] Font(string file) => File.ReadAllBytes(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Resources", "Fonts", file));

    private static int Record(byte[] font, string tag) =>
        Enumerable.Range(0, BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(4))).Select(i => 12 + (i * 16)).FirstOrDefault(at => Encoding.ASCII.GetString(font, at, 4) == tag);

    private static bool HasTable(byte[] font, string tag) => Record(font, tag) != 0;

    private static int TableAt(byte[] font, string tag) => (int)BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(Record(font, tag) + 8));

    private static byte[] TableBytes(byte[] font, string tag, int count) => font.AsSpan(TableAt(font, tag), count).ToArray();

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
