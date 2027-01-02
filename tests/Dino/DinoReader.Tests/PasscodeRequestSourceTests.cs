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
	public void The_make_page_gives_its_bold_text_the_SemiBold_face_after_the_content_is_built()
	{
		string page = File.ReadAllText(Path.Combine(App, "Lock", "PasscodeMakePage.cs"));
		int content = page.IndexOf("Content = Layout(step);", StringComparison.Ordinal);
		int bold = page.IndexOf("DinoFonts.ApplyBoldTree(this);", StringComparison.Ordinal);
		Assert.True(content > 0 && bold > content, "the bold pass runs after the content is built, so it reaches the title, the pad keys and Skip");
		string sub = page.Substring(page.IndexOf("private readonly Label _sub", StringComparison.Ordinal), 200);
		Assert.DoesNotContain("FontAttributes", sub); // the board draws the subtitle regular
		Assert.Contains("FontAttributes = FontAttributes.Bold", File.ReadAllText(Path.Combine(App, "Lock", "PasscodePad.cs"))); // the pad keys are bold buttons the walk reaches
	}

	[Fact]
	public void The_Windows_check_finds_the_gate_ring_by_its_name_not_the_phone_layouts_id()
	{
		string check = Read("tools", "desktop-vm", "checks", "dino-passcode.ps1");
		Assert.DoesNotContain("'GateHoldRing'", check);
		Assert.Contains("Press and hold for 1 second", check);
	}

	[Fact]
	public void The_passcode_hooks_are_compiled_out_of_store_builds()
	{
		string hooks = File.ReadAllText(Path.Combine(App, "Testing", "DinoTestCommands.Passcode.cs"));
		Assert.StartsWith(IfDebug + " || DINO_TEST_BOOKS", hooks);
		Assert.EndsWith("#endif", hooks.TrimEnd());
		int chain = hooks.IndexOf("internal static void ChainPasscodeHooks", StringComparison.Ordinal);
		Assert.True(chain > 0);
		Assert.Equal(IfDebug, LastIfBefore(hooks, chain)); // the dispatcher chain exists only where the dispatcher does
		string app = File.ReadAllText(Path.Combine(App, "App.xaml.cs"));
		Assert.Equal(IfDebug, LastIfBefore(app, app.IndexOf("ChainPasscodeHooks()", StringComparison.Ordinal)));
	}

	// The marker is built in two pieces so WindowsOnlyTestsGuardTests does not take this file for one with a Debug-only case.
	private const string IfDebug = "#if " + "DEBUG";

	private static string LastIfBefore(string text, int index) =>
		text[..index].Split('\n').Reverse().First(line => line.StartsWith("#if ", StringComparison.Ordinal)).Trim();

	[Fact]
	public void The_passcode_keys_are_real_buttons_that_count_no_tap()
	{
		string pad = File.ReadAllText(Path.Combine(App, "Lock", "PasscodePad.cs"));
		Assert.Contains("new TightButton", pad); // a Button without Android's 48 dp minimum height (Slice 830 B); UI Automation exposes a Button as a pressable control with its AutomationId
		Assert.DoesNotContain("TapGestureRecognizer", pad);
		Assert.Contains("AutomationId = $\"PasscodeKey{number}\"", pad);
		Assert.Contains("AutomationId = \"PasscodeDelete\"", pad);
		Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(pad, @"Clicked \+=.*// no-tap-count: \S").Count);
		Assert.DoesNotContain("SemanticProperties", pad); // the typed digit is never announced
	}

	[Fact]
	public void The_trace_line_count_ignores_the_trailing_empty_line()
	{
		string check = Read("tools", "desktop-vm", "checks", "dino-passcode.ps1");
		Assert.Contains("(Get-TraceText).TrimEnd() -split", check);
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
