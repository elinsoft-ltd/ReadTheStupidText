using System.Text.Json;

namespace DinoReader.Core;

/// <summary>
/// The page the onboarding plays and records on (Slice 362, Slice 701): <see cref="StoreId"/> is the book's package id (<c>Story.SourceId</c>), <see cref="Page"/> counts from 1 as the book's
/// <c>story.md</c> does, and <see cref="Character"/> is the speaker id (the character's name in the book's cast) whose line the grown-up records. The copy names the character through <c>{0}</c>, so no string is book-specific.
/// </summary>
public sealed record OnboardingDemoPage(string StoreId, int Page, string Character)
{
    /// <summary>The page's 0-based index in <c>Story.Pages</c>.</summary>
    public int PageIndex => Page - 1;
}

/// <summary>
/// The one page the listen and voice steps use (Slice 701): the straw house of The Three Little Pigs. Its picture, words and clips ship in the app as <see cref="OnboardingSample"/>, so the steps need no book on the shelf and no internet.
/// </summary>
public static class OnboardingDemo
{
    public const string ThreeLittlePigsId = "966400017c494fb5b045786f53852c9e";

    /// <summary>The sample's files in the app package: flat names, and each file in the folder already carries the prefix (the Windows package does not honour a rename).</summary>
    public const string AssetPrefix = "onboarding-";
    public const string SampleAsset = AssetPrefix + "sample.json";
    public const string PictureAsset = AssetPrefix + "page.jpg";

    /// <summary>The bundled picture's size in pixels.</summary>
    public const double PictureWidth = 720;
    public const double PictureHeight = 964;

    // The boards' object-position: the middle across, 38% down.
    private const double FocusX = 0.5;
    private const double FocusY = 0.38;

    public static readonly OnboardingDemoPage Page = new(ThreeLittlePigsId, 5, "Pip");

    /// <summary>Where the picture goes in a frame of this size so that it covers it (the boards' <c>object-fit: cover</c>): the left and top are zero or less, the size at least the frame's.</summary>
    public static (double X, double Y, double Width, double Height) Cover(double frameWidth, double frameHeight)
    {
        double scale = Math.Max(frameWidth / PictureWidth, frameHeight / PictureHeight);
        double width = PictureWidth * scale;
        double height = PictureHeight * scale;
        double x = (frameWidth - width) * FocusX;
        double leftEdge = PipLeft * scale;
        if (x + leftEdge < PipMargin)
        {
            x = Math.Max(frameWidth - width, Math.Min(0, PipMargin - leftEdge)); // Slice 757: a narrow frame moves the picture right just enough to keep Pip whole
        }

        return (x, (frameHeight - height) * FocusY, width, height);
    }

    // Pip's window in the picture's pixels (about x 115 to 240, y 400 to 530) and the room kept between it and the frame's left edge, in dp.
    private const double PipLeft = 115;
    private const double PipRight = 240;
    private const double PipMargin = 16;

    /// <summary>The picture's pixel columns Pip stands in; a frame at least this wide is never cut through him.</summary>
    public static (double Left, double Right) PipColumns => (PipLeft, PipRight);
}

/// <summary>One line of the bundled page in one language: its words, who says it (null for the storyteller; a cast name) and the clips that read it, in order.</summary>
public sealed record OnboardingSampleLine(string Text, string? Speaker, IReadOnlyList<string> Clips);

/// <summary>One clip of the read and the line (from 0) it belongs to.</summary>
public sealed record OnboardingSampleClip(int Line, string File);

/// <summary>The bundled page (Slice 701 part B), made by <c>tools/dino/onboarding-sample/build-sample.mjs</c> from the published book.</summary>
public sealed class OnboardingSample
{
    private readonly IReadOnlyDictionary<string, IReadOnlyList<OnboardingSampleLine>> _lines;

    private OnboardingSample(string story, int page, IReadOnlyDictionary<string, IReadOnlyList<OnboardingSampleLine>> lines)
    {
        Story = story;
        Page = page;
        _lines = lines;
    }

    public string Story { get; }

    public int Page { get; }

    public IReadOnlyCollection<string> Languages => [.. _lines.Keys];

    /// <summary>The name of the character the grown-up is the voice of, from the page's own speaker tag, so it can never drift from the book.</summary>
    public string Character => LinesOf(UiLanguage.English).Last(l => l.Speaker is not null).Speaker!;

    /// <summary>Reads <c>sample.json</c>; a file that is not a sample throws <see cref="JsonException"/>.</summary>
    public static OnboardingSample Parse(string json)
    {
        Dto? dto = JsonSerializer.Deserialize<Dto>(json, JsonSerializerOptions.Web);
        if (dto?.Languages is not { } languages || !languages.ContainsKey(UiLanguage.English))
        {
            throw new JsonException("The onboarding sample has no English page.");
        }

        return new OnboardingSample(dto.Story ?? string.Empty, dto.Page, languages.ToDictionary(l => l.Key, l => (IReadOnlyList<OnboardingSampleLine>)l.Value, StringComparer.Ordinal));
    }

    /// <summary>The page's lines in <paramref name="language"/>, or in English for a language the sample does not hold.</summary>
    public IReadOnlyList<OnboardingSampleLine> LinesOf(string language) => _lines[Held(language)];

    /// <summary>The language the page is shown and read in for <paramref name="language"/>: itself, or English when the sample does not hold it.</summary>
    public string Held(string language) => _lines.ContainsKey(language) ? language : UiLanguage.English;

    /// <summary>The whole read in <paramref name="language"/>, clip by clip.</summary>
    public IReadOnlyList<OnboardingSampleClip> ClipsOf(string language) =>
        [.. LinesOf(language).SelectMany((line, index) => line.Clips.Select(clip => new OnboardingSampleClip(index, clip)))];

    /// <summary>The words the grown-up records in <paramref name="language"/>.</summary>
    public string CharacterLine(string language) => LinesOf(language).Last(l => l.Speaker == Character).Text;

    private sealed record Dto(string? Story, int Page, Dictionary<string, List<OnboardingSampleLine>>? Languages);
}

/// <summary>Where the listen step's read is (Slice 701 part B): it walks one language's clips from the first to the last, and can start again at any time. Pure, so the page only plays what <see cref="Current"/> names.</summary>
public sealed class OnboardingReadAlong
{
    private IReadOnlyList<OnboardingSampleClip> _clips = [];
    private int _index;

    /// <summary>The clip to play now, or null before the first start, after the end and after <see cref="Stop"/>.</summary>
    public OnboardingSampleClip? Current => _index < _clips.Count ? _clips[_index] : null;

    /// <summary>The line being read, or null when nothing is.</summary>
    public int? Line => Current?.Line;

    /// <summary>A number that changes at every start and stop, so work that was waiting for a file sees that it is no longer wanted.</summary>
    public int Run { get; private set; }

    /// <summary>Starts at the first of <paramref name="clips"/> and returns the new <see cref="Run"/>.</summary>
    public int Start(IReadOnlyList<OnboardingSampleClip> clips)
    {
        _clips = clips;
        _index = 0;
        return ++Run;
    }

    /// <summary>The current clip is over (or could not be played): goes to the next one; false at the end of the page.</summary>
    public bool Next()
    {
        _index = Math.Min(_index + 1, _clips.Count);
        return Current is not null;
    }

    public void Stop()
    {
        _index = _clips.Count;
        Run++;
    }
}

/// <summary>
/// The steps of the first run (Slice 362; Slice 418 removed the corner tour, Slice 701 the books step): the step bar's segments, in order. The notifications step (Slice 629) is there only where push is available.
/// The numbers are what installs have saved, so a removed step never moves another: 2 was the books step, 5 the corner tour.
/// </summary>
public enum OnboardingStep
{
    Language = 0,
    StoryLanguages = 1,
    Listen = 3,
    Voice = 4,
    Notifications = 6,

    /// <summary>Slice 826 F: how the grown-up lock opens. Saved as 7, and placed before <see cref="Notifications"/> in the path: the saved numbers are names, not an order.</summary>
    Lock = 7,
}

/// <summary>Pure rules of the onboarding path: the step bar, the usage names and what comes after which step.</summary>
public static class OnboardingFlow
{
    // The path in order. The saved numbers have gaps (removed steps), so the place in this list, never the number, says where a step is.
    private static readonly OnboardingStep[] Path =
        [OnboardingStep.Language, OnboardingStep.StoryLanguages, OnboardingStep.Listen, OnboardingStep.Voice, OnboardingStep.Lock, OnboardingStep.Notifications];

    /// <summary>The steps in the order a person goes through them (the enum's numbers are saved names, not an order).</summary>
    public static IReadOnlyList<OnboardingStep> InOrder => Path;

    /// <summary>The bar has one segment per step the install really has: the notifications step, always the last one on the path, counts only where push is available (phones 6, Windows 5).</summary>
    public static int Count(bool withNotifications) => Path.Length - (withNotifications ? 0 : 1);

    /// <summary>"Step {0}" of the bar's screen-reader text: counted from 1.</summary>
    public static int NumberOf(OnboardingStep step) => Array.IndexOf(Path, step) + 1;

    /// <summary>How many segments are filled when <paramref name="current"/> shows: the current one and every one before it.</summary>
    public static int FilledAt(OnboardingStep current) => NumberOf(current);

    /// <summary>The closed name an <c>intro_step</c> count carries (the Worker keeps the same list, <see cref="IntroSteps"/>).</summary>
    public static string NameOf(OnboardingStep step) => step switch
    {
        OnboardingStep.Language => IntroSteps.Language,
        OnboardingStep.StoryLanguages => IntroSteps.StoryLanguages,
        OnboardingStep.Listen => IntroSteps.Listen,
        OnboardingStep.Voice => IntroSteps.Voice,
        OnboardingStep.Lock => IntroSteps.Lock,
        _ => IntroSteps.Notifications,
    };

    /// <summary>The step after <paramref name="step"/>, or null after the last.</summary>
    public static OnboardingStep? After(OnboardingStep step, bool withNotifications) =>
        NumberOf(step) < Count(withNotifications) ? Path[NumberOf(step)] : null;

    /// <summary>Whether the usage count says <paramref name="step"/> was tried. The notifications step is a yes or a no about the family,
    /// so it counts the same for either answer.</summary>
    public static bool CountedAsTried(OnboardingStep step, bool tried) => step == OnboardingStep.Notifications || tried;

    /// <summary>
    /// A saved step made valid. The two language steps are held by their gates (<see cref="OnboardingStep.Listen"/> is the first one saved); a value outside the steps, or one before the listen step, means onboarding is not
    /// running (null), so an old install never lands in the middle of a path it did not start. The removed books step (stored 2, Slice 701) resumes at the listen step that followed it. The old corner step
    /// (stored 5, removed by Slice 418) was the last one: it resumes at the next existing step, which is none, so setup is over (<see cref="OldCornerStep"/>).
    /// </summary>
    public static OnboardingStep? Saved(int stored) => stored switch
    {
        OldBooksStep or (int)OnboardingStep.Listen => OnboardingStep.Listen,
        (int)OnboardingStep.Voice => OnboardingStep.Voice,
        (int)OnboardingStep.Lock => OnboardingStep.Lock,
        (int)OnboardingStep.Notifications => OnboardingStep.Notifications, // an install saved here (an update came before the lock step existed) finishes without the lock step; the page after the update comes at its first unlock (part G)
        _ => null,
    };

    /// <summary>The stored value the removed books step had (Slice 701).</summary>
    public const int OldBooksStep = 2;

    /// <summary>The stored value the removed corner tour step had; an install saved on it has finished the path.</summary>
    public const int OldCornerStep = 5;

    /// <summary>True when a saved value is the removed corner step: the install was killed on it, so setup ends normally at the next start (the stored value is cleared and the intro's end is counted).</summary>
    public static bool IsOldCornerStep(int stored) => stored == OldCornerStep;
}
