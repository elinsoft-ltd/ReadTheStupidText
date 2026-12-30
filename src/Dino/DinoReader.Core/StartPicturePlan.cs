namespace DinoReader.Core;

/// <summary>
/// Slice 764 item 6: the pure decisions of the Windows start picture (<c>Platforms/Windows/StartPicture.cs</c>), the small picture of Dino that shows while the app itself loads
/// (about 17 seconds after a PC starts, on two cores): how big it is, where it stands, which picture file and which dot, and when it has to go.
/// </summary>
public static class StartPicturePlan
{
    /// <summary>The picture window's class name. The VM checks find the picture by it, so it is never the app's own window to them.</summary>
    public const string WindowClass = "DinoStartPicture";

    /// <summary>Held by the first process of a session for its whole life; a later start that finds it shows no picture. It decides nothing else: who runs is <c>SingleInstanceHost</c>'s decision.</summary>
    public const string MutexName = @"Local\uk.sirous.dinoreader.start-picture";

    /// <summary>The picture's size at 100% scale: the size of the package's splash picture.</summary>
    public const int BaseWidth = 620;

    /// <inheritdoc cref="BaseWidth"/>
    public const int BaseHeight = 300;

    /// <summary>The dots under Dino that take turns, so the wait is seen to be alive.</summary>
    public const int DotCount = 3;

    /// <summary>One dot's turn.</summary>
    public const int DotMilliseconds = 400;

    /// <summary>The picture never stays longer than this, whatever happened to the start.</summary>
    public static readonly TimeSpan Limit = TimeSpan.FromSeconds(60);

    private const int BaseDpi = 96;
    private const int FullPercent = 100;
    private const int DotSize = 9;
    private const int DotGap = 8;
    private const int DotTop = 276; // under Dino's feet: the drawing ends at 256 of the 300

    /// <summary>The scales the package has a splash picture for, smallest first.</summary>
    private static readonly int[] PictureScales = [100, 125, 150, 200, 400];

    /// <summary>
    /// The picture in the middle of a display's work area at the display's DPI, made smaller (same shape) when the area is too small for it. An unreadable DPI (0) counts as 96.
    /// </summary>
    public static PixelRect Place(PixelRect workArea, int dpi)
    {
        double scale = ScaleOf(dpi);
        double fit = Math.Min(1.0, Math.Min(workArea.Width / (BaseWidth * scale), workArea.Height / (BaseHeight * scale)));
        int width = Math.Max(1, (int)Math.Round(BaseWidth * scale * fit));
        int height = Math.Max(1, (int)Math.Round(BaseHeight * scale * fit));
        return new PixelRect(workArea.X + ((workArea.Width - width) / 2), workArea.Y + ((workArea.Height - height) / 2), width, height);
    }

    /// <summary>The splash picture files to try, best first: the smallest one drawn for at least this DPI, then the larger ones, then the smaller ones (largest first).</summary>
    public static IReadOnlyList<string> PictureFiles(int dpi)
    {
        double wanted = ScaleOf(dpi) * FullPercent;
        return [.. PictureScales.Where(scale => scale >= wanted).Concat(PictureScales.Where(scale => scale < wanted).Reverse()).Select(scale => $"SplashScreen.scale-{scale}.png")];
    }

    /// <summary>The dots' places inside a picture of this size, left to right.</summary>
    public static IReadOnlyList<PixelRect> Dots(int width, int height)
    {
        double scale = (double)width / BaseWidth;
        int size = Math.Max(2, (int)Math.Round(DotSize * scale));
        int step = size + Math.Max(1, (int)Math.Round(DotGap * scale));
        int left = (width - ((step * (DotCount - 1)) + size)) / 2;
        int top = Math.Min(height - size, (int)Math.Round(DotTop * scale));
        return [.. Enumerable.Range(0, DotCount).Select(i => new PixelRect(left + (i * step), top, size, size))];
    }

    /// <summary>The dot whose turn it is after this many turns.</summary>
    public static int ActiveDot(int turns) => ((turns % DotCount) + DotCount) % DotCount;

    /// <summary>True once the picture has been up for its longest time.</summary>
    public static bool HasExpired(TimeSpan shownFor) => shownFor >= Limit;

    /// <summary>True when a page of this size has been laid out: the app shows something itself, so the picture goes.</summary>
    public static bool IsLaidOut(double width, double height) => width > 0 && height > 0;

    private static double ScaleOf(int dpi) => dpi <= 0 ? 1.0 : (double)dpi / BaseDpi;
}

/// <summary>Slice 764 item 6: the closed set of <c>start_time</c>'s detail, what the start picture did in this start. The Worker takes exactly these.</summary>
public static class StartPictureDetail
{
    /// <summary>It was on screen until the first page's first layout.</summary>
    public const string Picture = "picture";

    /// <summary>It was shown, and <see cref="StartPicturePlan.Limit"/> closed it first.</summary>
    public const string Expired = "picture_expired";

    /// <summary>It never showed: it could not be made, or another process still held the mutex.</summary>
    public const string NoPicture = "no_picture";

    public static string Of(bool shown, bool expired)
    {
        if (!shown)
        {
            return NoPicture;
        }

        return expired ? Expired : Picture;
    }
}

/// <summary>
/// Slice 764 item 6: the start picture's window lives on its own thread, and the start may end (or fail) before that window exists. This keeps the two in order from any thread:
/// a close that comes first means the window is never shown, and a window is asked to close once.
/// </summary>
public sealed class StartPictureLife
{
    private readonly object _gate = new();
    private bool _closeAsked;
    private bool _shown;
    private bool _expired;
    private nint _window;

    /// <summary>What the picture did in this start (<see cref="StartPictureDetail"/>). The answer is the same before and after the close at the first layout.</summary>
    public string Detail
    {
        get
        {
            lock (_gate)
            {
                return StartPictureDetail.Of(_shown, _expired);
            }
        }
    }

    /// <summary>The longest time is over. It counts only when nothing had asked the picture to go before.</summary>
    public void Expire()
    {
        lock (_gate)
        {
            _expired |= !_closeAsked;
        }
    }

    /// <summary>The window exists. False when the picture was already told to go: do not show it.</summary>
    public bool TryOpen(nint window)
    {
        lock (_gate)
        {
            if (_closeAsked)
            {
                return false;
            }

            _window = window;
            _shown = true; // the caller shows a window it was not refused
            return true;
        }
    }

    /// <summary>The picture has to go. Returns the window to close, or 0 when there is none (not made yet, already asked, or gone).</summary>
    public nint AskClose()
    {
        lock (_gate)
        {
            _closeAsked = true;
            nint window = _window;
            _window = 0;
            return window;
        }
    }
}
