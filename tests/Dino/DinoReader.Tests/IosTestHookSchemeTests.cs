using System.Text.RegularExpressions;
using Xunit;

namespace DinoReader.Tests;

/// <summary>
/// Slice 504 item B4: the Debug build merges TestHooks.Dino.plist into Info.plist and the merge replaces the whole CFBundleURLTypes array, so every URL scheme the app declares
/// (dinoreader for the Sonos link) must also be in the test plist, or an openLink on it fails with LSApplicationWorkspaceErrorDomain 115 in Debug builds.
/// </summary>
public sealed class IosTestHookSchemeTests
{
	private static readonly Regex SchemeBlock = new(@"<key>CFBundleURLSchemes</key>\s*<array>(?<body>.*?)</array>", RegexOptions.Singleline);
	private static readonly Regex Str = new(@"<string>(?<s>[^<]+)</string>");

	[Fact]
	public void EveryInfoPlistUrlSchemeIsInTheTestHookPlist()
	{
		string root = FindRoot();
		IReadOnlySet<string> app = Schemes(Path.Combine(root, "src", "Dino", "DinoReader.App", "Platforms", "iOS", "Info.plist"));
		IReadOnlySet<string> test = Schemes(Path.Combine(root, "src", "Shared", "Sirous.Reading.Mobile.Shared", "Testing", "TestHooks.Dino.plist"));

		Assert.Contains("dinoreader", app);
		Assert.Contains("dino-test", test);
		Assert.Empty(app.Except(test));
	}

	private static HashSet<string> Schemes(string file) =>
		SchemeBlock.Matches(File.ReadAllText(file)).SelectMany(m => Str.Matches(m.Groups["body"].Value)).Select(m => m.Groups["s"].Value).ToHashSet();

	private static string FindRoot()
	{
		string? dir = AppContext.BaseDirectory;
		while (dir is not null && !File.Exists(Path.Combine(dir, "ReadTheStupidText.slnx")))
		{
			dir = Path.GetDirectoryName(dir);
		}

		return dir ?? throw new DirectoryNotFoundException("repo root not found");
	}
}
