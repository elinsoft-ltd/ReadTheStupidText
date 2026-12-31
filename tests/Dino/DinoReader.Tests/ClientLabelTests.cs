using System.Text.RegularExpressions;
using Sirous.Reading.Application.Usage;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 786 part F: the label every request to our server carries (platform/version/release or test), and a guard that each client of our server adds it.</summary>
public class ClientLabelTests
{
    private static readonly string[] Platforms = ["ios", "android", "windows"];

    public static TheoryData<UsageSkipReason> EveryReason() => new(Enum.GetValues<UsageSkipReason>());

    [Theory]
    [MemberData(nameof(EveryReason))]
    public void Every_reason_gives_test_except_none(UsageSkipReason reason)
    {
        string kind = ClientLabel.Build("android", "1.4.2", reason).Split('/')[2];

        Assert.Equal(reason == UsageSkipReason.None ? ClientLabel.ReleaseKind : ClientLabel.TestKind, kind);
    }

    [Fact]
    public void An_unreadable_install_is_a_test()
    {
        Assert.EndsWith("/test", ClientLabel.Build("windows", "2.0.0", UsageSkipReason.Unreadable));
    }

    [Theory]
    [InlineData("ios")]
    [InlineData("android")]
    [InlineData("windows")]
    public void The_label_is_three_parts_and_nothing_else(string platform)
    {
        Assert.Equal($"{platform}/1.4.2/release", ClientLabel.Build(platform, "1.4.2", UsageSkipReason.None));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1.0/evil")]
    [InlineData("1.0\r\nX-Other: 1")]
    [InlineData("a b")]
    [InlineData("1.0\n")]
    [InlineData("é1.0")]
    [InlineData("1.0.0.0.0.0.0.0.0.0.0.0.0.0.0.0.0.0.0.0.0")]
    public void An_odd_version_gives_the_fixed_word_and_never_throws(string? version)
    {
        string[] parts = ClientLabel.Build("android", version, UsageSkipReason.None).Split('/');

        Assert.Equal(3, parts.Length);
        Assert.Equal(ClientLabel.UnknownPart, parts[1]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Android")]
    [InlineData("linux/x")]
    public void An_odd_platform_gives_the_fixed_word(string? platform)
    {
        Assert.Equal($"{ClientLabel.UnknownPart}/1.0.0/release", ClientLabel.Build(platform, "1.0.0", UsageSkipReason.None));
    }

    [Fact]
    public void A_version_with_a_build_or_pre_release_part_is_kept()
    {
        Assert.Equal("ios/1.2.3-beta.4+5/release", ClientLabel.Build(Platforms[0], "1.2.3-beta.4+5", UsageSkipReason.None));
    }

    [Fact]
    public void Every_client_of_our_server_adds_the_label()
    {
        string[] roots = ["src/Dino/DinoReader.App", "src/Shared/Sirous.Reading.Mobile.Shared/Usage", "src/Shared/Sirous.Reading.Mobile.Shared/Crashes"];
        string[] clients = roots.SelectMany(SourceFiles).Where(CallsOurServer).ToArray();

        Assert.True(clients.Length >= 7, $"expected the known clients, found {clients.Length}: {string.Join(", ", clients)}");
        Assert.Matches(@"var request = new HttpRequestMessage\(HttpMethod\.Get, uri\);\s*Label\.Apply\(request\)", SourceText.Read("src/Dino/DinoReader.App/StoreClient.cs")); // the store client builds every request in RequestFor
        Assert.Empty(clients.Where(file => !Regex.IsMatch(SourceText.Read(file), @"ClientLabelSource\.ApplyTo|\bLabel\.Apply\(")));
    }

    // A file sends to our server when it makes requests and names our address (the store base address, the Sonos endpoint, or the base address in an options record).
    private static bool CallsOurServer(string file)
    {
        string text = SourceText.Read(file);
        bool sends = Regex.IsMatch(text, @"\bHttp\.(Send|Post|Get)Async\(|ClientFor\(\)\.(Send|Post|Get)Async\(");
        bool ours = Regex.IsMatch(text, @"StoreClient\.(BaseAddress|Resolve)|SonosEndpoint|options\.BaseAddress|\(string body, string address");
        return sends && ours && !file.EndsWith("RtstUsage.cs", StringComparison.Ordinal);
    }

    private static IEnumerable<string> SourceFiles(string folder)
    {
        string root = RepoRoot();
        return Directory.EnumerateFiles(Path.Combine(root, folder.Replace('/', Path.DirectorySeparatorChar)), "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Select(path => Path.GetRelativePath(root, path).Replace('\\', '/'));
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
