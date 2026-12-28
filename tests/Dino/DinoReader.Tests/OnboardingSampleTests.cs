using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>
/// Slice 701 part B: the one book page that ships in the app (<c>Resources/Raw/onboarding-sample</c>). It holds every story language, stays small, and is the published page: when the page's words or clips change,
/// these tests fail until <c>tools/dino/onboarding-sample/build-sample.mjs</c> is run again. The comparisons with the book are skipped where the private book files are not pulled.
/// </summary>
public class OnboardingSampleTests
{
    // The owner's limit for the installed size of the sample (Slice 701, B1).
    private const long MaxBytes = 2_500_000;
    private const string Stem = "three-little-pigs";

    private static readonly string SampleFolder = Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "Resources", "Raw", "onboarding-sample");
    private static readonly OnboardingSample Sample = OnboardingSample.Parse(File.ReadAllText(Path.Combine(SampleFolder, OnboardingDemo.SampleAsset)));

    public static TheoryData<string> Languages => [.. LanguageNames.All.Select(l => l.Code)];

    [Fact]
    public void The_sample_stays_under_its_size_limit()
    {
        long size = new DirectoryInfo(SampleFolder).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length);

        Assert.True(size < MaxBytes, $"The onboarding sample is {size} bytes, the limit is {MaxBytes}.");
    }

    [Fact]
    public void The_sample_holds_every_story_language_and_no_other() =>
        Assert.Equal(LanguageNames.All.Select(l => l.Code).Order(StringComparer.Ordinal), Sample.Languages.Order(StringComparer.Ordinal));

    [Fact]
    public void The_sample_is_the_page_and_the_character_the_steps_name()
    {
        Assert.Equal(OnboardingDemo.Page.Page, Sample.Page);
        Assert.Equal(OnboardingDemo.Page.Character, Sample.Character);
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void Each_language_has_the_same_four_lines_said_by_the_same_speakers_with_its_clips_in_the_app(string language)
    {
        IReadOnlyList<OnboardingSampleLine> lines = Sample.LinesOf(language);

        Assert.Equal([null, null, "Wolf", "Pip"], lines.Select(l => l.Speaker));
        Assert.All(lines, l => Assert.False(string.IsNullOrWhiteSpace(l.Text)));
        Assert.All(Sample.ClipsOf(language), c => Assert.True(new FileInfo(Bundled(c.File)).Length > 0, c.File));
    }

    [Fact]
    public void The_folder_holds_only_the_files_the_sample_names()
    {
        IEnumerable<string> named = Sample.Languages.SelectMany(l => Sample.ClipsOf(l)).Select(c => OnboardingDemo.AssetPrefix + c.File).Append(OnboardingDemo.SampleAsset).Append(OnboardingDemo.PictureAsset);

        Assert.Equal(named.Order(StringComparer.Ordinal), FileNames().Order(StringComparer.Ordinal));
    }

    // The Windows package does not honour a LogicalName that changes a file's name, so each file is already called what the app opens.
    [Fact]
    public void Each_file_is_called_what_the_app_opens_and_the_project_renames_none()
    {
        string[] files = FileNames();
        Assert.All(files, f => Assert.StartsWith(OnboardingDemo.AssetPrefix, f, StringComparison.Ordinal));
        Assert.Contains(OnboardingDemo.SampleAsset, files);
        Assert.Contains(OnboardingDemo.PictureAsset, files);

        XDocument project = XDocument.Load(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "DinoReader.App.csproj"));
        XElement item = Assert.Single(project.Descendants("MauiAsset"), e => ((string?)e.Attribute("Include"))?.Contains("onboarding-sample", StringComparison.Ordinal) == true);
        Assert.Equal("%(Filename)%(Extension)", (string?)item.Attribute("LogicalName"));
    }

    [Fact]
    public void The_english_words_are_on_the_published_page()
    {
        string story = Path.Combine(BookFolderOrSkip(), "story.md");
        string page = Words(File.ReadAllText(story).ReplaceLineEndings("\n").Split("\n---\n")[OnboardingDemo.Page.PageIndex]);

        Assert.EndsWith(Words(string.Concat(Sample.LinesOf("en").Select(l => l.Text))), page);
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void Each_language_reads_the_words_and_clips_the_published_book_reads(string language)
    {
        string book = BookFolderOrSkip();
        int first = FirstSentence(ManifestOf(book, "en"));
        IReadOnlyList<Entry> entries = ManifestOf(book, language);
        IReadOnlyList<OnboardingSampleLine> lines = Sample.LinesOf(language);

        for (int i = 0; i < lines.Count; i++)
        {
            Entry[] published = [.. entries.Where(e => e.Sentence == first + i).OrderBy(e => e.Index)];
            Assert.Equal(Words(string.Concat(published.Select(e => e.Text))), Words(lines[i].Text));
            Assert.Equal(published.Length, lines[i].Clips.Count);
            Assert.All(published.Zip(lines[i].Clips), pair =>
                Assert.True(SameClip(Path.Combine(book, "audio", language, pair.First.Clip), Bundled(pair.Second)), $"{pair.Second} is not the published clip"));
        }
    }

    // Slice 750 P2: the picture is a smaller copy made by ffmpeg, so its bytes differ from the book's; its pixel size is compared: the page's own picture scaled to the sample width, not another page's.
    [Fact]
    public void The_sample_picture_is_the_published_page_picture_made_smaller()
    {
        string published = Path.Combine(BookFolderOrSkip(), "pictures", $"{OnboardingDemo.Page.PageIndex + 1}.jpg");
        Assert.SkipUnless(File.Exists(published) && !File.ReadAllText(published).StartsWith("version https", StringComparison.Ordinal), "the page picture is not pulled");
        var (width, height) = JpegSize.Of(File.ReadAllBytes(published))!.Value;
        var (sampleWidth, sampleHeight) = JpegSize.Of(File.ReadAllBytes(Path.Combine(SampleFolder, OnboardingDemo.PictureAsset)))!.Value;

        Assert.True(sampleWidth <= width, "the sample picture is not larger than the published one");
        Assert.InRange(Math.Abs((double)sampleHeight / sampleWidth - (double)height / width), 0, 0.01);
    }

    [Fact]
    public void A_clip_is_compared_by_its_bytes_or_by_what_its_git_lfs_pointer_records()
    {
        string folder = Directory.CreateTempSubdirectory("onboarding-clip-").FullName;
        try
        {
            byte[] clip = [1, 2, 3, 4];
            byte[] other = [1, 2, 3, 5];
            string Write(string name, byte[] content)
            {
                string path = Path.Combine(folder, name);
                File.WriteAllBytes(path, content);
                return path;
            }

            string Pointer(string name, byte[] of, int size) =>
                Write(name, Encoding.ASCII.GetBytes($"version https://git-lfs.github.com/spec/v1\noid sha256:{Convert.ToHexStringLower(SHA256.HashData(of))}\nsize {size}\n"));

            string bundled = Write("bundled.m4a", clip);

            Assert.True(SameClip(Write("real.m4a", clip), bundled));
            Assert.False(SameClip(Write("real-other.m4a", other), bundled));
            Assert.True(SameClip(Pointer("pointer.m4a", clip, clip.Length), bundled));
            Assert.False(SameClip(Pointer("pointer-other.m4a", other, other.Length), bundled));
            Assert.False(SameClip(Pointer("pointer-other-size.m4a", clip, clip.Length + 1), bundled));
            Assert.False(SameClip(Path.Combine(folder, "missing.m4a"), bundled));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    // Where a clip that sample.json names is in the app's folder.
    private static string Bundled(string clip) => Path.Combine(SampleFolder, OnboardingDemo.AssetPrefix + clip);

    private static string[] FileNames() => [.. Directory.EnumerateFiles(SampleFolder).Select(f => Path.GetFileName(f))];

    // On GitHub the book's audio is not pulled: each clip is a Git LFS pointer that records the sha256 and size of the real file (.github/actions/dino-content).
    private static bool SameClip(string published, string bundled) =>
        AudioCoverage.SizeInFolder(Path.GetDirectoryName(published)!, Path.GetFileName(published)) == new FileInfo(bundled).Length
        && HighResPack.TryOid(published) == HighResPack.Oid(bundled);

    private static string BookFolderOrSkip()
    {
        string folder = Path.Combine(Books.ContentRoot(), Stem);
        Assert.SkipUnless(Directory.Exists(folder), "content/dino is not pulled");
        return folder;
    }

    // Where the sample starts in the book: the one run of English sentences that says the sample's lines, so a sentence added on an earlier page moves nothing here.
    private static int FirstSentence(IReadOnlyList<Entry> english)
    {
        string[] sentences = [.. english.GroupBy(e => e.Sentence).OrderBy(g => g.Key).Select(g => Words(string.Concat(g.OrderBy(e => e.Index).Select(e => e.Text))))];
        string[] wanted = [.. Sample.LinesOf("en").Select(l => Words(l.Text))];
        int[] starts = [.. Enumerable.Range(0, sentences.Length - wanted.Length + 1).Where(at => sentences.AsSpan(at, wanted.Length).SequenceEqual(wanted))];
        return english.GroupBy(e => e.Sentence).Select(g => g.Key).Order().ElementAt(Assert.Single(starts));
    }

    // The manifests carry no quote marks, so only the letters and digits are compared.
    private static string Words(string text) => string.Concat(text.Where(char.IsLetterOrDigit));

    private static IReadOnlyList<Entry> ManifestOf(string book, string language) =>
        JsonSerializer.Deserialize<Manifest>(File.ReadAllText(Path.Combine(book, "audio", language, "manifest.json")), JsonSerializerOptions.Web)!.Entries;

    private sealed record Manifest(IReadOnlyList<Entry> Entries);

    private sealed record Entry(int Index, int Sentence, string Clip, string Text);

    // MAUI page code cannot run on Linux: source checks for the listen page and the box code (Slice 750 part P).
    [Fact]
    public void A_flag_after_Continue_restarts_nothing_and_Enter_as_Continue_is_counted()
    {
        string page = SourceText.Read("src/Dino/DinoReader.App/OnboardingListenPage.cs");
        int readIn = page.IndexOf("private void ReadIn(string code)", StringComparison.Ordinal);
        Assert.True(readIn > 0);
        Assert.Contains("if (_left)", page.Substring(readIn, 200));
        int enter = page.IndexOf("case DinoKeyAction.PickContinue when !_continue.IsFocused:", StringComparison.Ordinal);
        Assert.Contains("UiUsage.Tap(UiControls.Continue)", page.Substring(enter, 250));
    }

    [Fact]
    public void The_Android_sentence_boxes_are_short_methods()
    {
        string[] lines = SourceText.Read("src/Dino/DinoReader.App/SentenceBoxes.cs").ReplaceLineEndings("\n").Split('\n');
        int start = Array.FindIndex(lines, l => l.Contains("#if ANDROID", StringComparison.Ordinal));
        int end = Array.FindIndex(lines, start, l => l.Contains("#elif IOS", StringComparison.Ordinal));
        int open = -1;
        for (int i = start; i < end; i++)
        {
            if (lines[i].StartsWith("\tpublic static") || lines[i].StartsWith("\tprivate static")) { open = i; }
            if (lines[i] == "\t}") { Assert.True(i - open <= 31, $"the method at line {open + 1} is {i - open + 1} lines"); }
        }
    }
}
