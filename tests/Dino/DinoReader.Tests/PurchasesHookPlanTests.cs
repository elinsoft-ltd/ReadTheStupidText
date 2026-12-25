using System.Text.RegularExpressions;
using DinoReader.Testing;

namespace DinoReader.Tests;

/// <summary>
/// Slice 647: iOS passes a launch argument on only when its name is in the app's launch keys, so a name the fake-purchases or fake-subscription hook reads but the list lacks is read as its default
/// (simulator run 50487522701: <c>failprices=7</c> read as 0). Every name the hooks read, and every launch argument an iOS flow passes, must be passed on.
/// </summary>
public sealed class PurchasesHookPlanTests
{
	// Launch keys other hooks of DinoTestCommands already pass on (the shared dispatcher's cmd and lang, and the app's own list).
	private static readonly string[] PassedOnElsewhere = ["cmd", "lang", "mode", "id", "page", "play"];

	[Theory]
	[InlineData("failprices")]
	[InlineData("unpriced")]
	[InlineData("trial")]
	[InlineData("norecords")]
	[InlineData("days")]
	[InlineData("plan")]
	[InlineData("events")]
	[InlineData("state")]
	[InlineData("paid")]
	[InlineData("owned")]
	[InlineData("kept")]
	[InlineData("price")]
	[InlineData("buy")]
	[InlineData("buycode")]
	[InlineData("book")]
	[InlineData("offline")]
	public void Every_key_the_purchase_hooks_read_is_a_launch_key(string key)
	{
		Assert.Contains(key, PurchasesHookPlan.LaunchKeys);
	}

	[Fact]
	public void Every_launch_argument_an_ios_flow_passes_is_passed_on()
	{
		string folder = Path.Combine(RepoRoot(), ".maestro", "dino");
		var missing = new List<string>();
		foreach (string file in Directory.GetFiles(folder, "ios-*.yaml"))
		{
			foreach (string key in ArgumentKeys(File.ReadAllLines(file)))
			{
				if (!PassedOnElsewhere.Contains(key) && !PurchasesHookPlan.LaunchKeys.Contains(key))
				{
					missing.Add($"{Path.GetFileName(file)}: {key}");
				}
			}
		}

		Assert.Empty(missing);
	}

	private static IEnumerable<string> ArgumentKeys(string[] lines)
	{
		int indent = -1;
		foreach (string line in lines)
		{
			int own = line.Length - line.TrimStart().Length;
			if (indent >= 0 && line.Trim().Length > 0 && own > indent)
			{
				Match key = Regex.Match(line, @"^\s*([A-Za-z0-9_-]+):");
				if (key.Success)
				{
					yield return key.Groups[1].Value;
				}

				continue;
			}

			indent = line.TrimStart().StartsWith("arguments:", StringComparison.Ordinal) ? own : -1;
		}
	}

	private static string RepoRoot()
	{
		string? dir = AppContext.BaseDirectory;
		while (dir is not null && !Directory.Exists(Path.Combine(dir, ".maestro")))
		{
			dir = Path.GetDirectoryName(dir);
		}

		return dir ?? throw new DirectoryNotFoundException("repo root");
	}
}
