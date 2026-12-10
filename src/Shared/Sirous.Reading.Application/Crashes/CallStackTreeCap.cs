using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Sirous.Reading.Application.Crashes;

/// <summary>
/// Fits a MetricKit call-stack tree (<c>MXCallStackTree.JsonRepresentation</c>) into a report's size cap without losing the stuck part (Slice 601). MetricKit pretty-prints the tree, so the indentation of a deep
/// chain alone fills 16 KB before the branch that holds nearly all samples: a hang report once named no view because its stored stack ended 5 frames below the root. The tree is written compact, every frame's
/// sub-frames are ordered by sample count (heaviest first) and, when it still does not fit, the lightest leaf frames are dropped until it does. Pure; the cap is in UTF-8 bytes and the result is always valid JSON, only text that is not JSON is cut as plain text.
/// </summary>
public static class CallStackTreeCap
{
    private const string SubFramesKey = "subFrames";
    private const string RootFramesKey = "callStackRootFrames";
    private const string SampleCountKey = "sampleCount";
    private const string CallStacksKey = "callStacks";
    private const string ThreadAttributedKey = "threadAttributed";
    private const int MaxDepth = 1024; // two JSON levels per frame: a stack of several hundred frames still parses (FrameLists is iterative)
    private static readonly JsonDocumentOptions ParseOptions = new() { MaxDepth = MaxDepth };
    private static readonly JsonSerializerOptions WriteOptions = new() { MaxDepth = MaxDepth };

    /// <summary>What a tree that cannot be pruned any further becomes: valid JSON that says it was cut.</summary>
    public const string Truncated = "{\"callStacks\":[],\"truncated\":true}";

    /// <summary>
    /// The tree as compact JSON of at most <paramref name="maxBytes"/> UTF-8 bytes, heaviest branch first. Text is never cut: whole threads, light leaves and shallow root frames are removed instead, so the result is always
    /// valid JSON (<see cref="Truncated"/> when nothing is left to remove). Only text that does not parse as JSON at all is cut as plain text.
    /// </summary>
    public static string Fit(string? json, int maxBytes)
    {
        if (string.IsNullOrEmpty(json))
        {
            return string.Empty;
        }

        return TryFit(json, maxBytes) ?? CutText(json, maxBytes);
    }

    // Null when the text is not JSON this class can read (a syntax error, or duplicate keys, which JsonNode reports only when the object is first walked); the caller then cuts it as text.
    private static string? TryFit(string json, int maxBytes)
    {
        try
        {
            JsonNode? root = JsonNode.Parse(json, documentOptions: ParseOptions);
            return root is null ? null : FitTree(root, maxBytes);
        }
        catch (Exception)
        {
            // no-fallback: MetricKit delivery must never throw; text that is not JSON is cut as text by the caller, nothing here is reported
            return null;
        }
    }

    // Serialises the node, measures that exact string, and removes one more thing until it fits: the result is always a serialisation of the node.
    private static string FitTree(JsonNode root, int maxBytes)
    {
        OrderHeaviestFirst(root);
        OrderThreadsAttributedFirst(root);
        while (true)
        {
            string text = root.ToJsonString(WriteOptions);
            if (Encoding.UTF8.GetByteCount(text) <= maxBytes)
            {
                return text;
            }

            if (!DropOtherThreads(root) && !DropLightestLeaves(root) && !TrimShallowFrame(root))
            {
                return Truncated;
            }
        }
    }

    // Plain text only: cut at the byte cap on a character boundary (a surrogate pair is never split).
    private static string CutText(string text, int maxBytes)
    {
        int length = 0;
        int bytes = 0;
        while (length < text.Length)
        {
            int step = char.IsHighSurrogate(text[length]) && length + 1 < text.Length ? 2 : 1;
            int size = Encoding.UTF8.GetByteCount(text.AsSpan(length, step));
            if (bytes + size > maxBytes)
            {
                break;
            }

            bytes += size;
            length += step;
        }

        return text[..length];
    }

    // Whole stacks of threads that are not the attributed one go first, the lightest first, across every entry of callStacks (the attributed thread is ordered first and is never dropped here).
    private static bool DropOtherThreads(JsonNode root)
    {
        if (root is not JsonObject obj || obj[CallStacksKey] is not JsonArray stacks)
        {
            return false;
        }

        int lightest = -1;
        long lightestSamples = long.MaxValue;
        for (int i = 1; i < stacks.Count; i++)
        {
            long samples = StackSamples(stacks[i]);
            if (!IsAttributed(stacks[i]) && samples <= lightestSamples)
            {
                lightest = i;
                lightestSamples = samples;
            }
        }

        if (lightest < 0)
        {
            return false;
        }

        stacks.RemoveAt(lightest);
        return true;
    }

    private static long StackSamples(JsonNode? stack) =>
        stack is JsonObject o && o[RootFramesKey] is JsonArray roots ? roots.Sum(SamplesOf) : 0;

    // The last resort for one very long chain: the shallow root frame is replaced by its heaviest child, so the deepest frames (the stuck view) stay and the result is still a valid tree.
    private static bool TrimShallowFrame(JsonNode root)
    {
        if (root is not JsonObject obj || obj[CallStacksKey] is not JsonArray { Count: > 0 } stacks || stacks[0] is not JsonObject stack
            || stack[RootFramesKey] is not JsonArray { Count: > 0 } roots || roots[0] is not JsonObject top
            || top[SubFramesKey] is not JsonArray { Count: > 0 } children)
        {
            return false;
        }

        JsonNode? heaviest = children[0];
        children.RemoveAt(0);
        roots[0] = heaviest;
        return true;
    }

    // The attributed thread's stack first (stable for the rest), so dropping from the end loses the other threads.
    private static void OrderThreadsAttributedFirst(JsonNode root)
    {
        if (root is JsonObject obj && obj[CallStacksKey] is JsonArray stacks)
        {
            JsonNode?[] ordered = [.. stacks.OrderByDescending(IsAttributed)];
            stacks.Clear();
            foreach (JsonNode? stack in ordered)
            {
                stacks.Add(stack);
            }
        }
    }

    private static bool IsAttributed(JsonNode? stack) =>
        stack is JsonObject o && o.TryGetPropertyValue(ThreadAttributedKey, out JsonNode? value) && value is JsonValue v && v.TryGetValue(out bool attributed) && attributed;

    // Sorts every frame list by sample count, highest first (a stable order for equal counts), in place.
    private static void OrderHeaviestFirst(JsonNode node)
    {
        foreach (JsonArray frames in FrameLists(node))
        {
            JsonNode?[] ordered = [.. frames.OrderByDescending(SamplesOf)];
            frames.Clear();
            foreach (JsonNode? frame in ordered)
            {
                frames.Add(frame);
            }
        }
    }

    // Removes the leaf frames carrying the fewest samples that have a sibling (the last frame of a chain is never dropped, so the stuck path keeps its deepest frame; an only child stays); false when nothing can go.
    private static bool DropLightestLeaves(JsonNode root)
    {
        HashSet<JsonNode> heaviestPath = HeaviestPaths(root);
        List<(JsonArray Owner, JsonNode Frame, long Samples)> droppable = [];
        foreach (JsonArray frames in FrameLists(root))
        {
            droppable.AddRange(frames.Where(frame => IsLeaf(frame) && (frames.Count > 1 || !heaviestPath.Contains(frame!))).Select(frame => (frames, frame!, SamplesOf(frame))));
        }

        if (droppable.Count == 0)
        {
            return false;
        }

        long lightest = droppable.Min(leaf => leaf.Samples);
        foreach ((JsonArray owner, JsonNode frame, _) in Enumerable.Reverse(droppable.Where(leaf => leaf.Samples == lightest).ToList()))
        {
            if (owner.Count > 1 || !heaviestPath.Contains(frame)) // a list of equally light leaves keeps its first one; a lone leaf off the heaviest path goes (its light chain unwinds one frame a round)
            {
                owner.Remove(frame);
            }
        }

        return true;
    }

    // The frames of each call stack's heaviest path (first frame of every list, from the first root frame down): the stuck chain, which is never shortened here.
    private static HashSet<JsonNode> HeaviestPaths(JsonNode root)
    {
        HashSet<JsonNode> path = [];
        foreach (JsonArray roots in FrameLists(root).Where(list => list.Parent is JsonObject o && o.ContainsKey(RootFramesKey) && ReferenceEquals(o[RootFramesKey], list)))
        {
            JsonNode? frame = roots.Count > 0 ? roots[0] : null;
            while (frame is not null && path.Add(frame))
            {
                frame = frame is JsonObject o && o[SubFramesKey] is JsonArray { Count: > 0 } children ? children[0] : null;
            }
        }

        return path;
    }

    private static bool IsLeaf(JsonNode? frame) => frame is JsonObject o && (!o.TryGetPropertyValue(SubFramesKey, out JsonNode? sub) || sub is not JsonArray { Count: > 0 });

    private static long SamplesOf(JsonNode? frame) =>
        frame is JsonObject o && o.TryGetPropertyValue(SampleCountKey, out JsonNode? count) && count is JsonValue value && value.TryGetValue(out long samples) ? samples : 0;

    private static IEnumerable<JsonArray> FrameLists(JsonNode node)
    {
        Stack<JsonNode> pending = new();
        pending.Push(node);
        while (pending.Count > 0)
        {
            JsonNode current = pending.Pop();
            if (current is JsonArray array)
            {
                foreach (JsonNode? item in array)
                {
                    if (item is not null)
                    {
                        pending.Push(item);
                    }
                }
            }
            else if (current is JsonObject obj)
            {
                foreach ((string name, JsonNode? value) in obj)
                {
                    if (value is JsonArray list && (name == SubFramesKey || name == RootFramesKey))
                    {
                        yield return list;
                    }

                    if (value is not null)
                    {
                        pending.Push(value);
                    }
                }
            }
        }
    }
}
