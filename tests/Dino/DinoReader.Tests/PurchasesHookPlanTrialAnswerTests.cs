using System.Text.RegularExpressions;

namespace DinoReader.Tests;

/// <summary>Slice 829 part D: switching the pretend store forgets the trial answer the earlier store gave.</summary>
public class PurchasesHookPlanTrialAnswerTests
{
    [Fact]
    public void Switching_the_pretend_store_forgets_the_earlier_trial_answer()
    {
        string hook = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Testing", "DinoTestCommands.Purchases.cs"));
        string purchases = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Purchases", "BookPurchases.cs"));

        int forget = hook.IndexOf("ForgetTrialAnswerForTest()", StringComparison.Ordinal);
        int modeCheck = hook.IndexOf("command.Get(ModeKey", StringComparison.Ordinal);
        Assert.True(forget >= 0 && forget < modeCheck, "the hook forgets the trial answer before it branches on on/off");
        Assert.Matches(new Regex(@"#if\s+DEBUG[\s\S]*ForgetTrialAnswerForTest\(\) => _snapshot = _snapshot with \{ TrialAvailable = null \};[\s\S]*#endif"), purchases);
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ReadTheStupidText.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new DirectoryNotFoundException("Repo root (ReadTheStupidText.slnx) not found.");
    }
}
