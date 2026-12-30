using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DinoReader.Tests;

/// <summary>Slice 772: the Release bundle leaves unused Android resources out. The first half checks that everything found by name is in <c>keep.xml</c>; the second half runs the real
/// <c>DinoR8Resources.targets</c> in a small project whose targets carry the SDK's names (no Android SDK, no R8, no release build).</summary>
public class AndroidResourceShrinkTests
{
    private const string TargetsPath = "src/Dino/DinoReader.App/Platforms/Android/R8/DinoR8Resources.targets";
    private const string KeepPath = "src/Dino/DinoReader.App/Platforms/Android/Resources/raw/keep.xml";
    private const string ProjectPath = "src/Dino/DinoReader.App/DinoReader.App.csproj";
    private const string FirebasePath = "src/Dino/DinoReader.App/Platforms/Android/google-services.json";

    private static readonly string[] AppSources = ["src/Dino/DinoReader.App", "src/Shared/Sirous.Reading.Mobile.Shared"];
    private static readonly string[] NotAndroid = ["/obj/", "/bin/", "/Platforms/iOS/", "/Platforms/Windows/"];
    private static readonly string[] SdkTargets = ["_CreateBaseApk", "_CalculateProguardConfigurationFiles", "_CompileToDalvik", "_BuildApkEmbed"];
    private const string GuardHooks = "Build;Publish"; // public targets, so the guard is not silenced by the same renames as the steps

    [Fact]
    public void Every_picture_the_app_ships_or_names_is_on_the_kept_list()
    {
        HashSet<string> kept = KeptNames();
        string[] shipped = Regex.Matches(SourceText.Read(ProjectPath), @"<MauiImage Include=""([^""]+)""").Select(m => Path.GetFileNameWithoutExtension(m.Groups[1].Value.Replace('\\', '/'))).ToArray();
        Assert.NotEmpty(shipped);
        string[] named = AndroidSources().SelectMany(s => Regex.Matches(s.Text, @"""([a-z0-9_]+)\.(?:png|svg)""")).Select(m => m.Groups[1].Value).Where(PictureExists).ToArray();
        Assert.Contains("dino_wait", named);

        Assert.Empty(shipped.Concat(named).Distinct().Where(n => !kept.Contains("drawable/" + n)));
    }

    [Fact]
    public void Every_resource_the_manifest_or_an_activity_names_is_on_the_kept_list()
    {
        HashSet<string> kept = KeptNames();
        string[] named = AndroidSources().SelectMany(s => Regex.Matches(s.Text, @"""@(drawable|mipmap|style|string|xml|raw|color)/([\w.]+)""")).Select(m => $"{m.Groups[1].Value}/{m.Groups[2].Value.Replace('.', '_')}").Distinct().ToArray();
        Assert.Contains("mipmap/ic_launcher", named);
        Assert.Contains("style/Maui_SplashTheme", named);

        Assert.Empty(named.Where(n => !kept.Contains(n)));
    }

    [Fact]
    public void Every_string_the_build_makes_from_the_Firebase_file_is_on_the_kept_list()
    {
        HashSet<string> kept = KeptNames();
        Assert.Empty(FirebaseStrings().Where(n => !kept.Contains("string/" + n)));
    }

    [Fact]
    public void A_kept_name_is_written_the_way_R8_matches_it()
    {
        string[] names = [.. KeptNames()];
        Assert.NotEmpty(names);
        Assert.All(names, n => Assert.Matches("^[a-z]+/[A-Za-z0-9_]+$", n)); // R8 ignores a name with a dot
    }

    [Fact]
    public void The_app_looks_up_no_resource_by_a_name_made_at_run_time()
    {
        Assert.Empty(AndroidSources().Where(s => Regex.IsMatch(s.Text, @"\bGetIdentifier\s*\(")).Select(s => s.Path));
    }

    [Fact]
    public void The_app_project_uses_the_step_and_the_step_hooks_the_SDK_targets()
    {
        Assert.Contains(@"<Import Project=""Platforms\Android\R8\DinoR8Resources.targets""", SourceText.Read(ProjectPath));
        string[] hooks = Regex.Matches(SourceText.Read(TargetsPath), @"AfterTargets=""([^""]+)""").Select(m => m.Groups[1].Value).ToArray();
        Assert.Equal([.. SdkTargets, GuardHooks], hooks);
    }

    [Fact]
    public void The_installed_Android_SDK_still_has_the_names_the_step_uses()
    {
        string packs = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(typeof(object).Assembly.Location)!, "..", "..", "..", "packs"));
        string? sdk = !Directory.Exists(packs) ? null : Directory.GetDirectories(packs, "Microsoft.Android.Sdk.*").SelectMany(Directory.GetDirectories).Where(d => File.Exists(CommonTargets(d))).MaxBy(d => Version.TryParse(Path.GetFileName(d), out Version? v) ? v : new Version(0, 0));
        Assert.SkipWhen(sdk is null, $"No .NET for Android SDK under {packs}; the build itself fails on a renamed target.");

        string text = string.Concat(Directory.GetFiles(sdk!, "*.targets", SearchOption.AllDirectories).Select(File.ReadAllText));
        Assert.Empty(SdkTargets.Where(t => !Regex.IsMatch(text, $@"<Target\s+Name=""{t}""")));
        string[] used = ["$(_PackagedResources)", "$(_BaseZipIntermediate)", "$(_AndroidStampDirectory)_CompileToDalvik.stamp", "$(_AndroidIntermediateJavaSourceDirectory)", "$(AndroidR8ExtraArguments)", "@(_ShrunkAssemblies)"];
        Assert.Empty(used.Where(u => !text.Contains(u, StringComparison.Ordinal)));
    }

    [Fact]
    public void Resources_NET_code_uses_by_number_are_kept_and_the_bundle_holds_the_shrunk_file()
    {
        using var build = new FakeBuild();
        build.Run().AssertPassed();

        string list = build.Read("obj/dinores/keep-by-number.xml");
        Assert.Contains("tools:keep=\"@layout/navigationlayout,@style/Maui_Material3_Theme\"", list); // the number is in the assembly; the dot is written as '_'
        Assert.Equal(list, build.ReadZip("obj/dinores/r8-input.ap_", "res/raw/dino_generated_keep.xml"));
        string[] arguments = build.Read("r8-args.txt").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Assert.Equal(["--android-resources", "obj/dinores/r8-input.ap_", "obj/dinores/r8-output.ap_"], arguments[..3]); // R8's response file: one argument a line, no quotes
        Assert.Equal(File.ReadAllBytes(build.PathOf("r8-result.zip")), File.ReadAllBytes(build.PathOf("obj/base.zip")));
        string java = build.Read("obj/java/lib/R.java");
        Assert.Contains("public static int navigationlayout=0x7f010001;", java); // R8 cannot follow a final id
        Assert.Contains("public static final int[] Toolbar=", java);
    }

    [Theory]
    [InlineData("layout/navigationlayout")] // by number
    [InlineData("style/Maui.Material3.Theme")] // by number, a dotted name
    [InlineData("drawable/dino_icon")] // by name
    public void A_kept_resource_that_R8_removed_fails_the_build(string lost)
    {
        using var build = new FakeBuild();
        build.WriteR8Result([.. FakeBuild.Removed, lost]);
        build.Run().AssertFailed("R8 removed resources that are on the kept list: " + lost.Replace('.', '_'));
    }

    [Fact]
    public void A_name_in_the_kept_file_that_matches_nothing_fails_the_build()
    {
        using var build = new FakeBuild(keep: "@drawable/dino_icon,@drawable/dino_icom");
        build.Run().AssertFailed("names resources the app does not have (write '_' for '.'): drawable/dino_icom");
    }

    [Fact]
    public void A_bundle_whose_resources_were_not_shrunk_fails_the_build()
    {
        using var build = new FakeBuild();
        build.WriteR8Result([]);
        build.Run().AssertFailed("shrinking did not take effect");
    }

    [Theory]
    [InlineData("_CreateBaseApk", "DinoR8NonFinalResourceIds did not run")]
    [InlineData("_CalculateProguardConfigurationFiles", "DinoR8PrepareResources did not run")]
    [InlineData("_CompileToDalvik", "the bundle does not hold R8's shrunk resources")]
    [InlineData("_BuildApkEmbed", "without shrinking its resources")]
    public void A_renamed_SDK_target_fails_the_build(string target, string message)
    {
        using var build = new FakeBuild();
        build.Rename(target);
        build.Run().AssertFailed(message);
    }

    [Fact]
    public void Every_hooked_SDK_target_renamed_at_once_fails_the_build()
    {
        using var build = new FakeBuild();
        build.Rename(SdkTargets);
        build.Run().AssertFailed("without shrinking its resources");
    }

    [Theory]
    [InlineData("-p:AndroidLinkTool=")]
    [InlineData("-p:AndroidLinkTool=proguard")]
    public void A_bundle_made_without_R8_fails_the_build(string linkTool)
    {
        using var build = new FakeBuild();
        build.Run(linkTool).AssertFailed("without shrinking its resources");
    }

    [Fact]
    public void A_bundle_made_by_a_build_that_is_no_publish_is_guarded_too()
    {
        using var build = new FakeBuild();
        build.Rename("_BuildApkEmbed");
        build.Run("-t:Build").AssertFailed("without shrinking its resources");
    }

    [Theory]
    [InlineData("Publish", "-p:AndroidPackageFormat=apk")]
    [InlineData("Build", "-p:BuildingInsideVisualStudio=true")] // inside an IDE, Build packages nothing
    public void A_build_that_makes_no_bundle_is_left_alone(string target, string property)
    {
        using var build = new FakeBuild();
        build.Run("-t:" + target, property).AssertPassed();
        Assert.Equal(property.EndsWith("apk", StringComparison.Ordinal), File.Exists(build.PathOf("obj/base.zip")));
    }

    [Fact]
    public void An_SDK_that_packages_another_file_fails_the_build()
    {
        using var build = new FakeBuild();
        build.EditProject(p => p.Replace("<Copy SourceFiles=\"$(_PackagedResources)\"", "<Copy SourceFiles=\"obj/packaged_resources\"", StringComparison.Ordinal));
        build.Run().AssertFailed("the bundle does not hold R8's shrunk resources");
    }

    [Fact]
    public void An_assembly_in_the_package_that_was_not_read_fails_the_build()
    {
        using var build = new FakeBuild();
        File.Delete(build.PathOf("obj/android-arm64/linked/Maui.dll"));
        build.Run().AssertFailed("packaged assemblies that are not in obj/android-arm64/linked, so their resources would be missed: Maui.dll");
    }

    [Fact]
    public void R8_runs_again_when_only_the_resources_changed_and_not_when_nothing_did()
    {
        using var build = new FakeBuild();
        build.Run().AssertPassed();
        File.Delete(build.PathOf("r8-args.txt"));
        build.Run().AssertPassed();
        Assert.False(File.Exists(build.PathOf("r8-args.txt")), "R8 ran again though nothing changed.");

        File.SetLastWriteTimeUtc(build.PathOf("obj/packaged_resources"), DateTime.UtcNow.AddSeconds(1));
        Thread.Sleep(1100); // the new R8 input must be newer than the linked file
        build.Run().AssertPassed();
        Assert.True(File.Exists(build.PathOf("r8-args.txt")), "R8 did not run for changed resources.");
    }

    private static string CommonTargets(string sdk) => Path.Combine(sdk, "tools", "Xamarin.Android.Common.targets");

    private static HashSet<string> KeptNames()
    {
        Match keep = Regex.Match(SourceText.Read(KeepPath), @"tools:keep=""([^""]+)""");
        Assert.True(keep.Success, "keep.xml has no tools:keep.");
        return [.. keep.Groups[1].Value.Split(',').Select(n => n.Trim().TrimStart('@'))];
    }

    private static IEnumerable<(string Path, string Text)> AndroidSources()
    {
        string root = RepoRoot();
        return AppSources.SelectMany(folder => Directory.EnumerateFiles(Path.Combine(root, folder), "*.*", SearchOption.AllDirectories))
            .Select(file => file.Replace('\\', '/'))
            .Where(file => (file.EndsWith(".cs", StringComparison.Ordinal) || file.EndsWith(".xaml", StringComparison.Ordinal) || file.EndsWith("/AndroidManifest.xml", StringComparison.Ordinal)) && !NotAndroid.Any(file.Contains))
            .Select(file => (file, File.ReadAllText(file)));
    }

    // a file name in the code that is not one of the app's own pictures (a page of a book) is no Android resource
    private static bool PictureExists(string name) => Directory.EnumerateFiles(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Resources", "Images"), name + ".*").Any();

    // the strings the SDK's Google services step writes: which field of the file gives which string
    private static IEnumerable<string> FirebaseStrings()
    {
        using JsonDocument file = JsonDocument.Parse(SourceText.Read(FirebasePath));
        JsonElement project = file.RootElement.GetProperty("project_info");
        JsonElement client = file.RootElement.GetProperty("client")[0];
        (string Field, string Name)[] fields = [("project_number", "gcm_defaultSenderId"), ("project_id", "project_id"), ("storage_bucket", "google_storage_bucket"), ("firebase_url", "firebase_database_url")];
        IEnumerable<string> names = fields.Where(f => project.TryGetProperty(f.Field, out _)).Select(f => f.Name).Append("google_app_id");
        if (client.GetProperty("api_key").GetArrayLength() > 0)
        {
            names = names.Append("google_api_key").Append("google_crash_reporting_api_key");
        }

        const int webClient = 3;
        bool web = client.GetProperty("oauth_client").EnumerateArray().Any(o => o.GetProperty("client_type").GetInt32() == webClient);
        return (web ? names.Append("default_web_client_id") : names).ToArray();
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

    private sealed record BuildResult(int ExitCode, string Output)
    {
        public void AssertPassed() => Assert.True(ExitCode == 0, Output);

        public void AssertFailed(string message)
        {
            Assert.NotEqual(0, ExitCode);
            Assert.Contains(message, Output, StringComparison.Ordinal);
        }
    }

    /// <summary>A folder with made-up linked resources, trimmed assemblies and R8 output, and a project whose targets have the SDK's names and order (37.2.65): <c>dotnet publish</c> runs
    /// Publish -> GetApplicationArtifacts -> Build -> _CompileDex, _CopyPackage, _Sign, and never SignAndroidPackage.</summary>
    private sealed class FakeBuild : IDisposable
    {
        /// <summary>What the made-up R8 removes.</summary>
        public static readonly string[] Removed = ["layout/unused", "drawable/unused"];

        private static readonly (uint Id, string Name)[] Table =
        [
            (0x7f010001, "layout/navigationlayout"), (0x7f010002, "layout/unused"), (0x7f020001, "style/Maui.Material3.Theme"), (0x7f030001, "drawable/dino_icon"), (0x7f030002, "drawable/unused"),
        ];

        private const string Project = """
            <Project DefaultTargets="Publish">
              <PropertyGroup>
                <BuildDependsOn>_CompileDex</BuildDependsOn>
                <BuildDependsOn Condition="'$(BuildingInsideVisualStudio)' != 'true'">$(BuildDependsOn);_CopyPackage;_Sign</BuildDependsOn>
                <Configuration>Release</Configuration>
                <TargetFramework>net11.0-android</TargetFramework>
                <AndroidPackageFormat>aab</AndroidPackageFormat>
                <AndroidLinkTool>r8</AndroidLinkTool>
                <IntermediateOutputPath>obj/</IntermediateOutputPath>
                <_PackagedResources>obj/packaged_resources</_PackagedResources>
                <_BaseZipIntermediate>obj/base.zip</_BaseZipIntermediate>
                <_AndroidStampDirectory>obj/stamp/</_AndroidStampDirectory>
                <_AndroidIntermediateJavaSourceDirectory>obj/java/</_AndroidIntermediateJavaSourceDirectory>
                <DinoMinKeptResources>1</DinoMinKeptResources>
              </PropertyGroup>
              <ItemGroup>
                <_ShrunkAssemblies Include="obj/shrunk/Maui.dll;obj/shrunk/App.r2r.dll;obj/shrunk/de/Maui.resources.dll" />
              </ItemGroup>
              <Import Project="{TARGETS}" />
              <Target Name="_CreateBaseApk" />
              <Target Name="DinoR8LoosenClassPins"><PropertyGroup><_DinoRid>android-arm64</_DinoRid></PropertyGroup></Target>
              <Target Name="_CalculateProguardConfigurationFiles" />
              <Target Name="_CompileToDalvik" DependsOnTargets="_CreateBaseApk;_CalculateProguardConfigurationFiles" Inputs="classes.txt" Outputs="obj/stamp/_CompileToDalvik.stamp">
                <WriteLinesToFile File="r8-args.txt" Lines="$(AndroidR8ExtraArguments)" Overwrite="true" />
                <Copy SourceFiles="r8-result.zip" DestinationFiles="$(_DinoR8ResourcesOut)" Condition="'$(_DinoR8ResourcesOut)' != ''" />
                <Touch Files="$(_DinoR8ResourcesOut);obj/stamp/_CompileToDalvik.stamp" AlwaysCreate="true" />
              </Target>
              <Target Name="_CompileDex" DependsOnTargets="_CompileToDalvik" />
              <Target Name="_BuildApkEmbed">
                <Copy SourceFiles="$(_PackagedResources)" DestinationFiles="$(_BaseZipIntermediate)" />
              </Target>
              <Target Name="_CopyPackage" DependsOnTargets="_BuildApkEmbed" />
              <Target Name="_Sign" />
              <Target Name="Build" DependsOnTargets="$(BuildDependsOn)" />
              <Target Name="GetApplicationArtifacts" DependsOnTargets="Build" />
              <Target Name="Publish" DependsOnTargets="GetApplicationArtifacts" />
              <Target Name="SignAndroidPackage" DependsOnTargets="Build;_CopyPackage;_Sign" />
            </Project>
            """;

        private readonly string _folder = Directory.CreateTempSubdirectory("dino-res-").FullName;

        public FakeBuild(string keep = "@drawable/dino_icon")
        {
            foreach (string folder in new[] { "obj/stamp", "obj/java/lib", "obj/android-arm64/linked" })
            {
                Directory.CreateDirectory(PathOf(folder));
            }

            File.WriteAllText(PathOf("classes.txt"), "classes");
            File.WriteAllText(PathOf("obj/java/lib/R.java"), "public final class R { public static final class layout { public static final int navigationlayout=0x7f010001; } public static final int[] Toolbar=new int[]{0x7f040001}; }");
            File.WriteAllBytes(PathOf("obj/android-arm64/linked/_Microsoft.Android.Resource.Designer.dll"), [0x4d, 0x5a]); // the trimmer leaves almost nothing in it
            File.WriteAllBytes(PathOf("obj/android-arm64/linked/Maui.dll"), [0x7f, 0x20, 0x01, 0x00, 0x01, 0x7f, 0x2a, 0x20, 0x01, 0x00, 0x02, 0x7f, 0x20, 0x99, 0x99, 0x01, 0x7f, 0x7f]); // ldc.i4 of two resource ids and of one that is none
            WriteResources("obj/packaged_resources", [], keep);
            WriteR8Result(Removed);
            File.WriteAllText(PathOf("app.proj"), Project.Replace("{TARGETS}", Path.Combine(RepoRoot(), TargetsPath), StringComparison.Ordinal));
        }

        public string PathOf(string file) => Path.Combine(_folder, file);

        public string Read(string file) => File.ReadAllText(PathOf(file));

        public string ReadZip(string file, string entry)
        {
            using ZipArchive zip = ZipFile.OpenRead(PathOf(file));
            using var reader = new StreamReader(zip.GetEntry(entry)!.Open());
            return reader.ReadToEnd();
        }

        public void EditProject(Func<string, string> edit)
        {
            string before = Read("app.proj");
            string after = edit(before);
            Assert.NotEqual(before, after);
            File.WriteAllText(PathOf("app.proj"), after);
        }

        public void WriteR8Result(string[] removed) => WriteResources("r8-result.zip", removed, keep: null);

        /// <summary>What an SDK update that renames targets looks like: the target and every mention of it get the new name.</summary>
        public void Rename(params string[] targets)
        {
            foreach (string target in targets)
            {
                EditProject(p => Regex.Replace(p, $@"(?<!\w){target}(?!\w)", target + "New"));
            }
        }

        public BuildResult Run(params string[] options)
        {
            var start = new ProcessStartInfo("dotnet", ["msbuild", "app.proj", "-nologo", "-nodeReuse:false", "-v:m", .. options]) { WorkingDirectory = _folder, RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (string name in start.Environment.Keys.Where(k => k.StartsWith("MSBUILD", StringComparison.OrdinalIgnoreCase)).ToArray())
            {
                start.Environment.Remove(name); // set by the `dotnet test` that runs this test, for its own SDK
            }

            using Process process = Process.Start(start)!;
            Task<string> errors = process.StandardError.ReadToEndAsync();
            string output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            return new BuildResult(process.ExitCode, output + errors.Result);
        }

        public void Dispose() => Directory.Delete(_folder, recursive: true);

        // a removed resource keeps its row in the table, without a value, and loses its file: what R8 does
        private void WriteResources(string file, string[] removed, string? keep)
        {
            File.Delete(PathOf(file));
            using ZipArchive zip = ZipFile.Open(PathOf(file), ZipArchiveMode.Create);
            Add(zip, "AndroidManifest.xml", [1, 2, 3]);
            Add(zip, "assets/font.ttf", [4, 5, 6]);
            Add(zip, "resources.pb", ResourceTable(removed));
            foreach ((uint _, string name) in Table.Where(r => !removed.Contains(r.Name)))
            {
                Add(zip, $"res/{name}.xml", [7]);
            }

            if (keep is not null)
            {
                Add(zip, "res/raw/keep.xml", Encoding.UTF8.GetBytes($"<resources xmlns:tools=\"http://schemas.android.com/tools\" tools:keep=\"{keep}\" />"));
            }
        }

        private static void Add(ZipArchive zip, string name, byte[] bytes)
        {
            using Stream stream = zip.CreateEntry(name).Open();
            stream.Write(bytes);
        }

        // aapt2's Resources.proto, only the fields the step reads
        private static byte[] ResourceTable(string[] removed)
        {
            IEnumerable<byte> types = Table.GroupBy(r => (Type: r.Id >> 16 & 0xff, Name: r.Name.Split('/')[0])).SelectMany(type => Message(3,
                [.. IdMessage(type.Key.Type), .. Message(2, Encoding.UTF8.GetBytes(type.Key.Name)), .. type.SelectMany(r => Message(3,
                    [.. IdMessage(r.Id & 0xffff), .. Message(2, Encoding.UTF8.GetBytes(r.Name.Split('/')[1])), .. removed.Contains(r.Name) ? [] : Message(6, [])]))]));
            return Message(2, [.. IdMessage(0x7f), .. types]);
        }

        private static byte[] IdMessage(uint id) => Message(1, [0x08, .. Varint(id)]);

        private static byte[] Message(int field, byte[] body) => [(byte)(field << 3 | 2), .. Varint((uint)body.Length), .. body];

        private static byte[] Varint(uint value)
        {
            var bytes = new List<byte>();
            for (; value > 0x7f; value >>= 7)
            {
                bytes.Add((byte)(value & 0x7f | 0x80));
            }

            bytes.Add((byte)value);
            return [.. bytes];
        }
    }
}
