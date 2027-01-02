namespace DinoReader.Tests;

/// <summary>Slice 826 part D: without a keychain access group a Debug simulator build saves no passcode, and no test this project can run reaches the simulator's Keychain.</summary>
public sealed class SimulatorKeychainSourceGuardTests
{
    private const string App = "src/Dino/DinoReader.App/";

    [Fact]
    public void A_debug_simulator_build_asks_for_a_keychain_group()
    {
        string project = SourceText.Read(App + "DinoReader.App.csproj");

        Assert.Matches(@"'\$\(Configuration\)' == 'Debug' And \$\(RuntimeIdentifier\.StartsWith\('iossimulator'\)\)"">\s*<CodesignEntitlements>Platforms\\iOS\\Entitlements\.Simulator\.plist<", project);
        // CI has no certificate and no profile, and entitlements make the build ask for both.
        Assert.Contains("<CodesignKey>-</CodesignKey>", project);
        Assert.Contains("<CodesignRequireProvisioningProfile>false</CodesignRequireProvisioningProfile>", project);
        Assert.Contains("<key>keychain-access-groups</key>", SourceText.Read(App + "Platforms/iOS/Entitlements.Simulator.plist"));
    }
}
