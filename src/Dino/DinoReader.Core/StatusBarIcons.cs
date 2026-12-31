using Sirous.Reading.Application.Images;

namespace DinoReader.Core;

/// <summary>The status bar icon colour rule (Slice 325 A4): light icons over the corner's ink header, else by the page behind the bar, or by the picture when one runs under it (Slice 794).</summary>
public static class StatusBarIcons
{
    // Relative luminance at which black and white icons have equal contrast (WCAG): about 0.179.
    private const double LightBackgroundLuminance = 0.179;
    private const double SrgbLinearCutoff = 0.04045;
    private const double SrgbLinearDivisor = 12.92;
    private const double SrgbOffset = 0.055;
    private const double SrgbScale = 1.055;
    private const double SrgbGamma = 2.4;
    private const double RedWeight = 0.2126;
    private const double GreenWeight = 0.7152;
    private const double BlueWeight = 0.0722;

    /// <summary>True when the corner's ink header runs under the status bar: grown-up mode on a bar chrome (a rail has no header on top). Slice 349: the page behind the bar is then ink itself, so the icons follow what is drawn.</summary>
    public static bool InkUnderBar(bool grownUp, bool rail) => grownUp && !rail;

    /// <summary>True when the icons should be dark. Ink under the bar always wants light icons; otherwise a light page wants dark ones.</summary>
    public static bool UseDarkIcons(bool inkUnderBar, bool lightBackground) => !inkUnderBar && lightBackground;

    /// <summary>True when dark icons read better than light ones over something of this <paramref name="luminance"/>.</summary>
    public static bool IsLight(double luminance) => luminance > LightBackgroundLuminance;

    /// <summary>The WCAG relative luminance (0 black, 1 white) of an sRGB colour, each channel 0 to 1.</summary>
    public static double RelativeLuminance(double red, double green, double blue) =>
        (RedWeight * Linear(red)) + (GreenWeight * Linear(green)) + (BlueWeight * Linear(blue));

    /// <summary>
    /// The mean luminance of the part of <paramref name="picture"/> behind a status bar <paramref name="barHeight"/> high and <paramref name="barWidth"/> wide, for a picture drawn in <paramref name="frame"/>
    /// (<see cref="StoreLayout.PreviewCoverFrame"/>, measured from the bar's top left corner). At least one row and one column are read, so a bar of no height still answers for the top edge.
    /// </summary>
    public static double LuminanceUnderBar(PixelImage picture, (double X, double Y, double Width, double Height) frame, double barWidth, double barHeight)
    {
        (int left, int right) = Span(-frame.X, barWidth - frame.X, frame.Width, picture.Width);
        (int top, int bottom) = Span(-frame.Y, barHeight - frame.Y, frame.Height, picture.Height);
        double sum = 0;
        for (int y = top; y < bottom; y++)
        {
            for (int x = left; x < right; x++)
            {
                sum += LuminanceAt(picture, x, y);
            }
        }

        return sum / ((right - left) * (double)(bottom - top));
    }

    // The pixels from one place of the drawn picture to another, inside the picture and never empty.
    private static (int First, int End) Span(double from, double to, double drawn, int pixels)
    {
        double scale = drawn > 0 ? pixels / drawn : 0;
        int first = Math.Clamp((int)Math.Floor(from * scale), 0, pixels - 1);
        return (first, Math.Clamp((int)Math.Ceiling(to * scale), first + 1, pixels));
    }

    private static double LuminanceAt(PixelImage picture, int x, int y)
    {
        int at = ((y * picture.Width) + x) * PixelImage.BytesPerPixel;
        return RelativeLuminance(picture.Bgr[at + 2] / 255.0, picture.Bgr[at + 1] / 255.0, picture.Bgr[at] / 255.0);
    }

    private static double Linear(double channel) =>
        channel <= SrgbLinearCutoff ? channel / SrgbLinearDivisor : Math.Pow((channel + SrgbOffset) / SrgbScale, SrgbGamma);
}
