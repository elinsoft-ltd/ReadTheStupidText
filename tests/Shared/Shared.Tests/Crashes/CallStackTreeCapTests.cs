using System.Text.Json;
using System.Text.Json.Nodes;
using Sirous.Reading.Application.Crashes;

namespace ReadTheStupidText.Tests.Crashes;

/// <summary>Slice 601: the report's 16 KB cap keeps the heaviest branch of a MetricKit call-stack tree, not the first one in the file.</summary>
public sealed class CallStackTreeCapTests
{
    private const int Cap = 16 * 1024;
    private const string FixtureFile = "Crashes/Fixtures/hang-calltree-2026-12-10.json";

    // The stored hang's tree (the owner's iPhone, 2026-12-10), cut by the old cap 5 frames below the 190-sample frame. Its 190-sample frame gets the two children the record describes:
    // a 1-sample branch first (what the old cap kept) and a 189-sample branch after it.
    private static JsonNode StoredHang()
    {
        JsonNode tree = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, FixtureFile)), documentOptions: Deep)!;
        JsonNode frame = tree["callStacks"]![0]!["callStackRootFrames"]![0]!;
        while (frame["sampleCount"]!.GetValue<int>() != 190)
        {
            frame = frame["subFrames"]![0]!;
        }

        JsonArray children = frame["subFrames"]!.AsArray();
        children.Add(Chain("HEAVY", 189, 40));
        return tree;
    }

    private static JsonNode Chain(string marker, int samples, int depth)
    {
        JsonObject node = new() { ["binaryUUID"] = marker, ["offsetIntoBinaryTextSegment"] = depth, ["sampleCount"] = samples };
        if (depth > 0)
        {
            node["subFrames"] = new JsonArray(Chain(marker, samples, depth - 1));
        }

        return node;
    }

    private static readonly JsonDocumentOptions Deep = new() { MaxDepth = 1024 };

    private static string Pretty(JsonNode tree) => tree.ToJsonString(new JsonSerializerOptions { WriteIndented = true, MaxDepth = 1024 });

    private static JsonObject Thread(bool attributed, string marker, int depth) =>
        new() { ["threadAttributed"] = attributed, ["callStackRootFrames"] = new JsonArray(Chain(marker, 5, depth)) };

    [Fact]
    public void AChainOfThreeHundredFramesStaysValidJsonWithItsDeepestFrame()
    {
        JsonObject tree = new() { ["callStacks"] = new JsonArray(Thread(true, "MAIN", 300)) };

        string fitted = CallStackTreeCap.Fit(Pretty(tree), Cap);

        Assert.True(fitted.Length <= Cap);
        JsonNode parsed = JsonNode.Parse(fitted, documentOptions: Deep)!; // valid JSON, not a cut string
        JsonNode frame = parsed["callStacks"]![0]!["callStackRootFrames"]![0]!;
        while (frame["subFrames"] is JsonArray { Count: > 0 } children)
        {
            frame = children[0]!;
        }

        Assert.Equal(0, frame["offsetIntoBinaryTextSegment"]!.GetValue<int>()); // the deepest frame is still there
    }

    [Fact]
    public void ManyLongThreadsDropTheOthersFirstAndStayValidJson()
    {
        JsonArray stacks = [];
        for (int i = 0; i < 8; i++)
        {
            stacks.Add(Thread(i == 5, i == 5 ? "STUCK" : "OTHER" + i, 60)); // the attributed thread is not the first one
        }

        string fitted = CallStackTreeCap.Fit(Pretty(new JsonObject { ["callStacks"] = stacks }), 4000);

        Assert.True(fitted.Length <= 4000);
        JsonNode parsed = JsonNode.Parse(fitted, documentOptions: Deep)!;
        Assert.Contains("STUCK", fitted);
        Assert.Equal("STUCK", parsed["callStacks"]![0]!["callStackRootFrames"]![0]!["binaryUUID"]!.GetValue<string>());
    }

    [Fact]
    public void AnOddTreeNeverThrows()
    {
        const string duplicateKeys = "{\"callStacks\":[{\"callStackRootFrames\":[{\"sampleCount\":1,\"sampleCount\":2}]}]}";
        const string notAnArray = "{\"callStacks\":[{\"callStackRootFrames\":[{\"sampleCount\":1,\"subFrames\":\"x\"}]}]}";

        Assert.True(CallStackTreeCap.Fit(duplicateKeys, 20).Length <= 20);
        Assert.Equal(notAnArray, CallStackTreeCap.Fit(notAnArray, 1000));
    }

    private static List<long> FirstChildSamples(JsonNode frame)
    {
        List<long> samples = [];
        while (frame["subFrames"] is JsonArray { Count: > 0 } children)
        {
            frame = children[0]!;
            samples.Add(frame["sampleCount"]!.GetValue<long>());
        }

        return samples;
    }

    [Fact]
    public void TheOldCapCutTheStoredTreeBeforeTheHeavyBranch()
    {
        string pretty = Pretty(StoredHang());

        string oldCap = pretty[..Cap];

        Assert.DoesNotContain("HEAVY", oldCap); // the 189-sample part was beyond the cut: no view was named
    }

    [Fact]
    public void TheHeavyBranchComesFirstAndFitsTheCap()
    {
        string pretty = Pretty(StoredHang());

        string fitted = CallStackTreeCap.Fit(pretty, Cap);

        Assert.True(fitted.Length <= Cap);
        Assert.Contains("HEAVY", fitted);
        JsonNode parsed = JsonNode.Parse(fitted, documentOptions: Deep)!; // still valid JSON, not a cut string
        JsonNode root = parsed["callStacks"]![0]!["callStackRootFrames"]![0]!;
        Assert.DoesNotContain(1L, FirstChildSamples(root)); // the first path never drops to the 1-sample branch
        Assert.Contains(189L, FirstChildSamples(root));
    }

    [Fact]
    public void ASmallCapDropsTheLightBranchesAndKeepsTheStuckChain()
    {
        string fitted = CallStackTreeCap.Fit(Pretty(StoredHang()), 6600); // the shared chain and the heavy branch fit, the light branch does not

        Assert.True(fitted.Length <= 6600);
        Assert.Contains("HEAVY", fitted);
        Assert.DoesNotContain("\"sampleCount\":1,", fitted); // the 1-sample branch went first
    }

    [Fact]
    public void ATreeThatAlreadyFitsIsOnlyMadeCompact()
    {
        const string small = "{ \"callStacks\" : [ { \"callStackRootFrames\" : [ { \"sampleCount\" : 2, \"subFrames\" : [ { \"sampleCount\" : 1 }, { \"sampleCount\" : 5 } ] } ] } ] }";

        string fitted = CallStackTreeCap.Fit(small, Cap);

        Assert.Equal("{\"callStacks\":[{\"callStackRootFrames\":[{\"sampleCount\":2,\"subFrames\":[{\"sampleCount\":5},{\"sampleCount\":1}]}]}]}", fitted);
    }

    private static void AssertFits(string fitted, int capBytes)
    {
        using JsonDocument _ = JsonDocument.Parse(fitted, new JsonDocumentOptions { MaxDepth = 1024 }); // valid JSON, never a cut string
        Assert.True(System.Text.Encoding.UTF8.GetByteCount(fitted) <= capBytes, $"{System.Text.Encoding.UTF8.GetByteCount(fitted)} bytes over the cap of {capBytes}");
    }

    [Fact]
    public void CharactersThatGrowWhenEncodedStayUnderTheByteCap()
    {
        JsonObject frame = new() { ["binaryName"] = "<é+日本語>\"\\", ["sampleCount"] = 5 };
        JsonArray roots = [];
        for (int i = 0; i < 120; i++)
        {
            roots.Add(new JsonObject { ["binaryName"] = "<é+日本語>\"\\" + i, ["sampleCount"] = i, ["subFrames"] = new JsonArray(frame.DeepClone()) });
        }

        string json = new JsonObject { ["callStacks"] = new JsonArray(new JsonObject { ["threadAttributed"] = true, ["callStackRootFrames"] = roots }) }.ToJsonString();

        string fitted = CallStackTreeCap.Fit(json, 3000); // the default encoder writes these as \uXXXX, longer than the text in the input

        AssertFits(fitted, 3000);
    }

    [Fact]
    public void ManyThreadsInLaterEntriesAreDroppedLightestFirstAndTheAttributedOneStays()
    {
        JsonArray stacks = [Thread(true, "STUCK", 3)];
        for (int i = 0; i < 40; i++)
        {
            JsonObject other = Thread(false, "OTHER" + i, 30);
            other["callStackRootFrames"]![0]!["sampleCount"] = i + 1;
            stacks.Add(other);
        }

        string fitted = CallStackTreeCap.Fit(new JsonObject { ["callStacks"] = stacks }.ToJsonString(), 1500);

        AssertFits(fitted, 1500);
        Assert.Contains("STUCK", fitted);
        Assert.DoesNotContain("OTHER0\"", fitted); // the lightest thread went before a heavier one
    }

    [Fact]
    public void ACapSmallerThanOneFrameStillReturnsValidJson()
    {
        string json = new JsonObject { ["callStacks"] = new JsonArray(Thread(true, "MAIN", 20)) }.ToJsonString();

        string fitted = CallStackTreeCap.Fit(json, 40);

        AssertFits(fitted, 40);
        Assert.Equal(CallStackTreeCap.Truncated, fitted);
    }

    [Fact]
    public void TextThatIsNotATreeIsCutAsText()
    {
        Assert.Equal("abc", CallStackTreeCap.Fit("abcdef", 3));
        Assert.Equal(string.Empty, CallStackTreeCap.Fit(null, 3));
    }
}
