using DinoReader.BookBuilder;

namespace DinoReader.Tests;

/// <summary>
/// Slice 826 part B: the Windows VM runs a Release test package with no hook dispatcher, so "Make a passcode" opens there through <c>passcode.request</c> (Platforms/Windows/FullShelfRequest.cs). The MAUI parts are not built by
/// this project, so these read their source: the request file serves the passcode hooks, the hook file is compiled only in Debug and test-book packages (never a store build), and the VM check and the iOS flow exist.
/// The class name starts with <c>Passcode</c> and reads source, so it runs with the scanners.
/// </summary>
public sealed class PasscodeRequestSourceTests
{
	private static readonly string Root = StarterBuilder.RepoRoot();
	private static readonly string App = Path.Combine(Root, "src", "Dino", "DinoReader.App");

	private static string Read(params string[] parts) => File.ReadAllText(Path.Combine([Root, .. parts]));

	[Fact]
	public void The_Windows_request_file_runs_the_passcode_hooks()
	{
		string request = File.ReadAllText(Path.Combine(App, "Platforms", "Windows", "FullShelfRequest.cs"));
		Assert.Contains("PasscodeFileName = \"passcode.request\"", request);
		Assert.Contains("TakeRequest(PasscodeFileName)", request);
		Assert.Contains("DinoTestCommands.RunPasscodeRequest(", request);
		Assert.Contains("DinoTestCommands.ParsePasscodeRequest(", request);
	}

	[Fact]
	public void The_passcode_hooks_are_compiled_out_of_store_builds()
	{
		string hooks = File.ReadAllText(Path.Combine(App, "Testing", "DinoTestCommands.Passcode.cs"));
		Assert.StartsWith("#if DEBUG || DINO_TEST_BOOKS", hooks);
		Assert.EndsWith("#endif", hooks.TrimEnd());
		int chain = hooks.IndexOf("internal static void ChainPasscodeHooks", StringComparison.Ordinal);
		Assert.True(chain > 0);
		Assert.Contains("#if DEBUG", hooks[..chain].Split("\n").Reverse().First(line => line.StartsWith("#if ", StringComparison.Ordinal)));
		Assert.DoesNotContain("DINO_TEST_BOOKS", hooks[..chain].Split("\n").Reverse().First(line => line.StartsWith("#if ", StringComparison.Ordinal)));
		string app = File.ReadAllText(Path.Combine(App, "App.xaml.cs"));
		int call = app.IndexOf("ChainPasscodeHooks()", StringComparison.Ordinal);
		Assert.Equal("#if DEBUG", app[..call].Split("\n").Reverse().First(line => line.StartsWith("#if ", StringComparison.Ordinal)).Trim());
	}

	[Fact]
	public void The_Windows_check_and_the_iOS_flow_drive_the_page_in_English_and_Persian()
	{
		string check = Read("tools", "desktop-vm", "checks", "dino-passcode.ps1");
		Assert.Contains("passcode.request", check);
		Assert.Contains("passcode-make", check);
		Assert.Contains("window-trace.log", check);
		string flow = Read(".maestro", "dino", "passcode-make.yaml");
		Assert.Contains("helpers/ios-hook.yaml", flow);
		Assert.Contains("826-passcode-ios-en", flow);
		Assert.Contains("826-passcode-ios-fa", flow);
		Assert.Contains("passcode-state", flow);
	}
}
