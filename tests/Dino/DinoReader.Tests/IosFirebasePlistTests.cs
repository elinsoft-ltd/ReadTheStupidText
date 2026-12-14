using System.Xml.Linq;

namespace DinoReader.Tests;

/// <summary>
/// Slice 642: the iOS Firebase config must hold the keys Firebase needs at launch (a missing GOOGLE_APP_ID aborted the app), and its booleans are written self-closing
/// (<c>&lt;false/&gt;</c>): the build's plist step kept only what came before the first <c>&lt;false&gt;&lt;/false&gt;</c> in the shipped 1.138.x-1.139.6.
/// </summary>
public sealed class IosFirebasePlistTests
{
    private const string BundleId = "uk.sirous.dinoreader";
    private static readonly string[] RequiredKeys = ["GOOGLE_APP_ID", "GCM_SENDER_ID", "API_KEY", "PROJECT_ID", "BUNDLE_ID"];

    private static string PlistPath() => Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Platforms", "iOS", "GoogleService-Info.plist");

    [Fact]
    public void PlistParsesAndHoldsTheRequiredKeys()
    {
        Dictionary<string, string> values = Values();

        foreach (string key in RequiredKeys)
        {
            Assert.True(values.TryGetValue(key, out string? value) && value.Length > 0, $"{key} is missing or empty");
        }

        Assert.Equal(BundleId, values["BUNDLE_ID"]);
    }

    [Fact]
    public void PlistUsesNoEmptyElementBooleans()
    {
        string text = File.ReadAllText(PlistPath());

        Assert.DoesNotContain("<true></true>", text);
        Assert.DoesNotContain("<false></false>", text);
    }

    private static Dictionary<string, string> Values()
    {
        XElement dict = XDocument.Load(PlistPath()).Root!.Element("dict")!;
        var values = new Dictionary<string, string>();
        foreach (XElement key in dict.Elements("key"))
        {
            values[key.Value] = ((XElement)key.NextNode!).Value;
        }

        return values;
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
