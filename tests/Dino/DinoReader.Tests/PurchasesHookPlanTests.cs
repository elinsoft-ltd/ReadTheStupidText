using System.Text.RegularExpressions;
using DinoReader.Core;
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
	[InlineData("ownership")]
	[InlineData("group")]
	[InlineData("failcode")]
	[InlineData("afterbuy")]
	[InlineData("store")]
	[InlineData("offer")]
	[InlineData("thanks")]
	[InlineData("renew")]
	public void Every_key_the_purchase_hooks_read_is_a_launch_key(string key)
	{
		Assert.Contains(key, PurchasesHookPlan.LaunchKeys);
	}

	[Theory]
	[InlineData("", PurchaseProofs.IosStore, PurchaseProofs.IosStore)]
	[InlineData("", PurchaseProofs.WindowsStore, PurchaseProofs.WindowsStore)]
	[InlineData("google", PurchaseProofs.IosStore, PurchaseProofs.AndroidStore)]
	[InlineData("apple", PurchaseProofs.IosStore, null)]
	[InlineData("Google", PurchaseProofs.IosStore, null)]
	public void The_store_word_makes_the_pretend_store_Google_Play_and_without_it_the_name_is_the_platforms(string text, string realStore, string? expected)
	{
		Assert.Equal(expected, PurchasesHookPlan.StoreNameOf(text, realStore));
	}

	private static readonly DateTimeOffset HookNow = new(2027, 1, 1, 8, 0, 0, TimeSpan.Zero);

	// Slice 777 part B: AndroidPurchases reads only "purchased" for the one subscription product, so a trial looks like a paid plan there.
	[Fact]
	public void The_pretend_Google_Play_read_says_active_with_no_end_for_a_trial_too()
	{
		var trial = new SubscriptionStatus(SubscriptionState.Trial, HookNow.AddDays(7), SubscriptionProducts.Yearly);
		Assert.Equal(new SubscriptionStatus(SubscriptionState.Active, null, SubscriptionProducts.Subscription), PurchasesHookPlan.DeviceReadOf(trial, google: true));
		Assert.Same(trial, PurchasesHookPlan.DeviceReadOf(trial, google: false));
		Assert.Null(PurchasesHookPlan.DeviceReadOf(null, google: true));
		SubscriptionStatus expired = trial with { State = SubscriptionState.Expired };
		Assert.Same(expired, PurchasesHookPlan.DeviceReadOf(expired, google: true));
	}

	[Fact]
	public void A_pretend_cancel_keeps_the_running_trials_own_end()
	{
		var held = new SubscriptionRecord(SubscriptionState.Trial, HookNow.AddDays(6), HookNow, null, Confirmed: true);
		TimeSpan week = TimeSpan.FromDays(7);
		Assert.Equal(held.EndsAt, PurchasesHookPlan.EndOf(held, "trial", google: true, renew: false, week, HookNow));
		Assert.Equal(held.EndsAt, PurchasesHookPlan.EndOf(held, "trial", google: true, renew: true, week, HookNow));
		Assert.Equal(HookNow + week, PurchasesHookPlan.EndOf(held, "trial", google: true, renew: null, week, HookNow)); // a new trial
		Assert.Equal(HookNow + week, PurchasesHookPlan.EndOf(held, "active", google: true, renew: false, week, HookNow));
		Assert.Equal(HookNow + week, PurchasesHookPlan.EndOf(held, "trial", google: false, renew: false, week, HookNow));
		Assert.Equal(HookNow.AddDays(8) + week, PurchasesHookPlan.EndOf(held, "trial", google: true, renew: false, week, HookNow.AddDays(8))); // that trial is over
	}

	[Theory]
	[InlineData("on", true)]
	[InlineData("off", false)]
	[InlineData("", null)]
	[InlineData("Off", null)]
	public void The_renew_word_is_on_or_off_and_nothing_else(string text, bool? expected)
	{
		Assert.Equal(expected, PurchasesHookPlan.RenewOf(text));
	}

	// Slice 754 part D: only a Google Play store reads code 3 as "cannot take payments", and on an iPhone the pretend store is the App Store unless the line says otherwise (simulator run 52020780983).
	[Fact]
	public void An_ios_flow_that_expects_Google_Plays_words_makes_every_pretend_store_Google()
	{
		string[] flows = [.. Directory.GetFiles(Path.Combine(RepoRoot(), ".maestro", "dino"), "ios-*.yaml").Where(file => File.ReadAllText(file).Contains("Google Play can.t", StringComparison.Ordinal))];

		Assert.NotEmpty(flows);
		IEnumerable<string> without = flows.SelectMany(file => File.ReadLines(file)
			.Where(line => line.Contains("fake-purchases?mode=on", StringComparison.Ordinal) && !line.Contains("&store=google", StringComparison.Ordinal))
			.Select(line => $"{Path.GetFileName(file)}: {line.Trim()}"));
		Assert.Empty(without);
	}

	// Slice 775d batch 3: offer=<book>:<more>,... names the sold books on offer; nothing is no offer; anything else fails the hook.
	[Fact]
	public void The_offer_word_names_each_book_with_how_much_higher_its_normal_price_is()
	{
		Assert.Empty(PurchasesHookPlan.OffersOf("")!);
		Assert.Equal([("three-little-pigs", 1m)], PurchasesHookPlan.OffersOf("three-little-pigs:1")!);
		Assert.Equal([("a", 0.5m), ("b", 2.25m)], PurchasesHookPlan.OffersOf("a:0.5, b:2.25")!);
	}

	[Theory]
	[InlineData("three-little-pigs")]
	[InlineData(":1")]
	[InlineData("a:")]
	[InlineData("a:0")]
	[InlineData("a:-1")]
	[InlineData("a:much")]
	[InlineData("a:1,b")]
	public void A_mistyped_offer_word_is_refused(string text)
	{
		Assert.Null(PurchasesHookPlan.OffersOf(text));
	}

	private static readonly TimeSpan Limit = PurchasesHookPlan.AndroidOwnershipLimit;

	[Theory]
	[InlineData("")]
	[InlineData("0")]
	public void Without_the_ownership_word_the_pretend_store_answers_at_once(string text)
	{
		Assert.True(PurchasesHookPlan.OwnershipOf(text, Limit)!.IsAtOnce);
	}

	[Theory]
	[InlineData("silent", 15, false)]
	[InlineData("8", 8, true)]
	[InlineData("14", 14, true)]
	[InlineData("15", 15, false)] // the real platform has given up by then
	[InlineData("60", 15, false)]
	public void The_ownership_word_says_when_the_read_ends_and_whether_it_answers(string text, int seconds, bool answers)
	{
		Assert.Equal(new OwnershipAnswer(TimeSpan.FromSeconds(seconds), answers), PurchasesHookPlan.OwnershipOf(text, Limit));
	}

	[Theory]
	[InlineData("slient")]
	[InlineData("Silent")]
	[InlineData("-3")]
	[InlineData("2.5")]
	[InlineData(" ")]
	public void A_mistyped_ownership_word_is_refused(string text)
	{
		Assert.Null(PurchasesHookPlan.OwnershipOf(text, Limit));
	}

	[Theory]
	[InlineData("", false)]
	[InlineData("unpriced", true)]
	[InlineData("none", null)]
	public void The_group_word_takes_unpriced_only(string text, bool? expected)
	{
		Assert.Equal(expected, PurchasesHookPlan.GroupUnpricedOf(text));
	}

	[Theory]
	[InlineData("used", false)]
	[InlineData("unknown", null)]
	[InlineData("ok", true)]
	[InlineData("", true)]
	public void The_trial_word_gives_the_stores_three_answers(string text, bool? expected)
	{
		Assert.Equal(expected, PurchasesHookPlan.TrialAnswerOf(text));
	}

	[Theory]
	[InlineData("", 0)]
	[InlineData("2", 2)]
	[InlineData("silent", int.MaxValue)]
	[InlineData("-1", null)]
	[InlineData("two", null)]
	public void The_afterbuy_word_takes_a_number_of_reads_or_silent(string text, int? expected)
	{
		Assert.Equal(expected, PurchasesHookPlan.SilentReadsOf(text));
	}

	[Theory]
	[InlineData("$0.99", "0.99", "USD")]
	[InlineData("0.99", "0.99", "GBP")]
	[InlineData("£9.99", "9.99", "GBP")]
	[InlineData("€2", "2", "EUR")]
	public void A_pretend_price_text_gives_its_own_number_and_currency(string shown, string amount, string currency)
	{
		Assert.Equal((decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture), currency), PurchasesHookPlan.AmountOf(shown));
	}

	[Theory]
	[InlineData("")]
	[InlineData(" ")]
	[InlineData("£")]
	[InlineData("free")]
	[InlineData("9.99 kr")]
	public void A_pretend_price_text_with_no_readable_number_gives_none(string shown)
	{
		Assert.Null(PurchasesHookPlan.AmountOf(shown));
	}

	// The pretend store's two plans against the texts a flow reads on the Dino Plus page: the badge, the per-month line, and two books at a plain 19.99 (dino-plus-page.yaml) for the comparison.
	[Fact]
	public void The_pretend_plans_and_a_flows_book_price_show_every_worked_out_line()
	{
		BookPrice Priced(string shown) => BookPrice.From(shown, PurchasesHookPlan.AmountOf(shown)?.Amount, PurchasesHookPlan.AmountOf(shown)?.Currency)!;
		PlusShelfBook[] books = [new(Priced("19.99"), true), new(Priced("19.99"), true)];

		PlusOfferLines lines = PlusOffer.Of(Priced(PurchasesHookPlan.YearlyPrice), Priced(PurchasesHookPlan.MonthlyPrice), books);

		Assert.Equal(new PlusOfferLines(37, "£1.25", 2, "£39.98"), lines);
	}

	[Fact]
	public void A_silent_pretend_store_gives_up_when_the_real_platforms_do()
	{
		Assert.Equal(PurchasesHookPlan.AndroidOwnershipLimit, LimitIn("Android", "AndroidPurchases.cs", "SetupTimeout"));
		Assert.Equal(PurchasesHookPlan.IosOwnershipLimit, LimitIn("iOS", "IosPurchases.cs", "QueryTimeout"));
	}

	private static TimeSpan LimitIn(string platform, string file, string name)
	{
		string source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Platforms", platform, "Purchases", file));
		Match limit = Regex.Match(source, $@"TimeSpan {name} = TimeSpan\.FromSeconds\((\d+)\)");
		Assert.True(limit.Success, $"{file} has no {name} in seconds");
		return TimeSpan.FromSeconds(int.Parse(limit.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture));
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
