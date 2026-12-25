using System.Text.RegularExpressions;
using DinoReader.Testing;

namespace DinoReader.Tests;

/// <summary>
/// Slice 647: iOS passes a launch argument on only when its name is in the app's launch keys, so a name the fake-purchases or fake-subscription hook reads but the list lacks is read as its default
/// (simulator run 50487522701: <c>failprices=7</c> read as 0). Every name the hooks read, and every launch argument an iOS flow passes, must be passed on.
/// </summary>
public sealed class PurchasesHookPlanTests
{
	// Slice 633 item 9: the names the iOS entry point passes on besides PurchasesHookPlan.LaunchKeys are read from the source that passes them on
	// (the app's TestHookDispatcher.AppLaunchKeys lists and the shared dispatcher's own Build call), never typed here.
	private static readonly Regex KeyConstant = new(@"const\s+string\s+(\w+Key)\s*=\s*(?:""([^""]*)""|[\w.]*?(\w+Key))\s*;", RegexOptions.Compiled);
	private static readonly Regex KeyName = new(@"\b(\w+Key)\b", RegexOptions.Compiled);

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
		HashSet<string> passedOn = PassedOnElsewhere(RepoRoot());
		string folder = Path.Combine(RepoRoot(), ".maestro", "dino");
		var missing = new List<string>();
		foreach (string file in Directory.GetFiles(folder, "ios-*.yaml"))
		{
			foreach (string key in ArgumentKeys(File.ReadAllLines(file)))
			{
				if (!passedOn.Contains(key) && !PurchasesHookPlan.LaunchKeys.Contains(key))
				{
					missing.Add($"{Path.GetFileName(file)}: {key}");
				}
			}
		}

		Assert.Empty(missing);
	}

	[Fact]
	public void The_source_lists_the_keys_the_flows_rely_on()
	{
		HashSet<string> passedOn = PassedOnElsewhere(RepoRoot());

		Assert.Contains("cmd", passedOn);
		Assert.Contains("lang", passedOn);
		Assert.Contains("mode", passedOn);
		Assert.Contains("page", passedOn);
	}

	private static HashSet<string> PassedOnElsewhere(string root)
	{
		string[] sources = SourceFiles(root);
		var values = new Dictionary<string, HashSet<string>>();
		foreach (string file in sources)
		{
			foreach (Match m in KeyConstant.Matches(File.ReadAllText(file)))
			{
				AddValue(values, m.Groups[1].Value, m.Groups[2].Success ? m.Groups[2].Value : null, m.Groups[3].Value);
			}
		}

		// An alias such as IdKey = TestHookDispatcher.IdKey has no literal of its own: it takes the values of the name it points at.
		var passed = new HashSet<string>();
		foreach (string line in sources.SelectMany(File.ReadAllLines).Where(IsPassOnLine))
		{
			foreach (Match name in KeyName.Matches(line))
			{
				passed.UnionWith(values.GetValueOrDefault(name.Groups[1].Value) ?? []);
			}
		}

		return passed;
	}

	private static void AddValue(Dictionary<string, HashSet<string>> values, string name, string? literal, string alias)
	{
		if (!values.TryGetValue(name, out HashSet<string>? set))
		{
			values[name] = set = [];
		}

		if (literal is not null)
		{
			set.Add(literal);
		}
		else if (values.TryGetValue(alias, out HashSet<string>? target))
		{
			set.UnionWith(target);
		}
	}

	private static bool IsPassOnLine(string line)
	{
		return line.Contains("AppLaunchKeys = [", StringComparison.Ordinal)
			|| line.Contains("AppLaunchKeys.Concat([", StringComparison.Ordinal)
			|| line.Contains("TestHookLaunchKeys.Build(", StringComparison.Ordinal);
	}

	private static string[] SourceFiles(string root)
	{
		string[] folders = [Path.Combine("src", "Dino", "DinoReader.App", "Testing"), Path.Combine("src", "Shared", "Sirous.Reading.Mobile.Shared", "Testing")];
		return folders.SelectMany(f => Directory.GetFiles(Path.Combine(root, f), "*.cs")).OrderBy(f => f, StringComparer.Ordinal).ToArray();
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
