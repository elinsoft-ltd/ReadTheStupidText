using Xunit;

namespace DinoReader.Tests;

/// <summary>
/// Slice 729: <c>UIScreen.MainScreen</c> is obsoleted on iOS 26 and later, and CA1422 is an error in this repo (never suppressed), so the Xcode 27.3 build failed on it.
/// No code under the Dino iOS platform folder may use it; the scene's own traits are read instead (<c>IosSystemTheme</c>).
/// </summary>
public sealed class IosNoMainScreenTests
{
	[Fact]
	public void NoDinoIosPlatformFileUsesTheMainScreen()
	{
		string folder = Path.Combine(FindRoot(), "src", "Dino", "DinoReader.App", "Platforms", "iOS");
		string[] offenders = Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
			.Where(f => File.ReadAllLines(f).Any(l => !l.TrimStart().StartsWith("//", StringComparison.Ordinal) && l.Contains("UIScreen.MainScreen", StringComparison.Ordinal)))
			.Select(f => Path.GetRelativePath(folder, f))
			.ToArray();

		Assert.Empty(offenders);
	}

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
