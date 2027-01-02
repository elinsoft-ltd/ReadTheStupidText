namespace DinoReader.Core;

/// <summary>
/// Slice 838 part E: a staged book update whose swap keeps failing is counted <c>failed</c> once per staged book and version, across app starts, not at every apply.
/// A marker file beside the staged package says it was counted; it goes with the package, so a fresh download counts again.
/// </summary>
public static class ReportedFailures
{
    private const string Suffix = ".failed";

    /// <summary>
    /// True when the failure of <paramref name="packagePath"/> is to be reported now: the first time, which leaves the marker. False when the marker is already there.
    /// A marker that cannot be written reports as before (true).
    /// </summary>
    public static bool ClaimFirst(string packagePath)
    {
        string marker = packagePath + Suffix;
        try
        {
            if (File.Exists(marker))
            {
                return false;
            }

            File.WriteAllText(marker, string.Empty);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // no-fallback: a marker that cannot be written reports the failure as it did before, at every apply
            return true;
        }
    }

    /// <summary>Removes the marker of a package that is gone (no file, no error).</summary>
    public static void Delete(string packagePath) => File.Delete(packagePath + Suffix);
}
