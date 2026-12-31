using System.Runtime.InteropServices;
using Sirous.Reading.Application.Crashes;
using Sirous.Reading.Application.Usage;
#if ANDROID
using Sirous.Reading.Mobile.Shared.Crashes;
#endif

namespace Sirous.Reading.Mobile.Shared.Usage;

/// <summary>
/// Slice 786 F: one request header an app adds to every request to its OWN server. <paramref name="OwnAddress"/> is that server; a request to any other host, or over plain http, never gets the header.
/// <paramref name="Value"/> is read lazily at the first request (it may read <see cref="UsageGate.Reason"/>) and cached by the app; a value that cannot be read or sent means no header: a label never stops a request.
/// A sender that is given none (null) changes nothing, so another app is unaffected.
/// </summary>
public sealed record ClientLabelSource(string Header, string OwnAddress, Func<string?> Value)
{
    /// <summary>Adds the header to <paramref name="request"/> when it goes to the own server; never throws.</summary>
    public void Apply(HttpRequestMessage request)
    {
        try
        {
            if (!IsOwnRequest(request.RequestUri) || Value() is not { Length: > 0 } value)
            {
                return;
            }

            request.Headers.Remove(Header);
            request.Headers.TryAddWithoutValidation(Header, value);
        }
        catch (Exception ex)
        {
            // no-fallback: a label must never stop a request; the request goes without it
            System.Diagnostics.Debug.WriteLine($"Client label not added: {ex.Message}");
        }
    }

    /// <summary>Adds the header when <paramref name="source"/> is given.</summary>
    public static void ApplyTo(ClientLabelSource? source, HttpRequestMessage request) => source?.Apply(request);

    private bool IsOwnRequest(Uri? uri)
    {
        var own = new Uri(OwnAddress);
        return uri is { IsAbsoluteUri: true } && uri.Scheme == Uri.UriSchemeHttps && uri.Host == own.Host;
    }
}

/// <summary>
/// Whether this build and device count (Slice 167, widened by Slice 179): the facts are read once at start and decided by <see cref="UsageEligibility"/>.
/// Debug build, an unstamped version, an emulator or simulator (MAUI <c>DeviceType.Virtual</c>), Android emulator and robot signs (build fingerprint,
/// hardware, model, an Intel process, a monkey), Firebase Test Lab (a setting that cannot be read counts as a test: fail closed) and Android Test Harness Mode (Slice 462; a flag that cannot be read counts as not a harness), our harnesses'
/// off switch, an iOS build from TestFlight or App Review and a Windows install not signed by the Store do not count. Windows is one head
/// (Dino Reader's); a real user in a Windows VM with a Store install still counts. Any other fact that cannot be read means the build is not counted.
/// </summary>
public static class UsageGate
{
    private const string TestLabSetting = "firebase.test.lab";

    private static readonly Lazy<UsageFacts?> CachedFacts = new(ReadFacts);
    private static readonly Lazy<UsageSkipReason> Cached = new(Decide);

    /// <summary>Why counts are not sent from here, or <see cref="UsageSkipReason.None"/> when they are.</summary>
    public static UsageSkipReason Reason => Cached.Value;

    /// <summary>The facts read once at start (Slice 227: crash reports decide on the same facts, with their own install-channel rule), or null when they could not be read.</summary>
    public static UsageFacts? Facts => CachedFacts.Value;

    /// <summary>
    /// Slice 251: the dataset this install's counts belong to. <see cref="UsageGate.Reason"/> is unchanged; only an app that sends <see cref="UsageChannel.Beta"/> (Dino Reader,
    /// through <see cref="UsageQueueOptions{TEvent}.SendsBeta"/>) reads this. Unreadable facts are <see cref="UsageChannel.None"/>.
    /// </summary>
    public static UsageChannel Channel => Facts is { } facts ? UsageEligibility.ChannelOf(facts) : UsageChannel.None;

    private static UsageSkipReason Decide() =>
        Facts is { } facts ? UsageEligibility.Check(facts) : UsageSkipReason.Unreadable;

    private static UsageFacts? ReadFacts()
    {
        try
        {
            var facts = new UsageFacts(IsDebug(), UsageEnvironment.InstalledVersion, IsVirtual() || IsRobotDevice(), IsTestLab(), IsTestInstall(), IsNonStoreInstall(), SafeChannel());
            System.Diagnostics.Debug.WriteLine($"Usage gate: {UsageEligibility.Check(facts)} ({facts})");
            return facts;
        }
        catch (Exception ex)
        {
            // no-fallback: analytics eligibility only; unreadable facts mean nothing is counted
            System.Diagnostics.Debug.WriteLine($"Usage eligibility unreadable, not counted: {ex.Message}");
            return null;
        }
    }

    private static bool IsDebug()
    {
#if DEBUG
        return true;
#else
        return false;
#endif
    }

    private static bool IsVirtual()
    {
#if ANDROID || IOS
        return DeviceInfo.Current.DeviceType == DeviceType.Virtual;
#else
        return false;
#endif
    }

    private static bool IsTestLab()
    {
#if ANDROID
        try
        {
            var resolver = Microsoft.Maui.ApplicationModel.Platform.AppContext.ContentResolver;
            string? setting = global::Android.Provider.Settings.System.GetString(resolver, TestLabSetting);
            bool testHarness = IsInUserTestHarness();
            System.Diagnostics.Debug.WriteLine($"Usage gate (Android): testLabSetting={setting} userTestHarness={testHarness}");
            return UsageEligibility.IsTestLabDevice(setting, testHarness);
        }
        catch (Exception ex)
        {
            // no-fallback: analytics eligibility only; fails closed so nothing is counted
            System.Diagnostics.Debug.WriteLine($"Test Lab setting unreadable, treated as a test (fail closed): {ex.Message}");
            return true;
        }
#else
        return false;
#endif
    }

#if ANDROID
    // Slice 462: Test Harness Mode is a secondary signal, so a throw here means "not a harness" and real users stay counted (the Test Lab setting read keeps its fail-closed rule).
    // A fallback count cannot be reported from here: the usage queue asks this gate before it sends, so the call would re-enter the lazy facts being read.
    private static bool IsInUserTestHarness()
    {
        try
        {
            return OperatingSystem.IsAndroidVersionAtLeast(29) && global::Android.App.ActivityManager.IsRunningInUserTestHarness; // API 29: ActivityManager.isRunningInUserTestHarness()
        }
        catch (Exception ex)
        {
            // no-fallback: analytics eligibility only; an unreadable harness flag counts as not a harness, and the usage queue reads this gate, so reporting would loop
            System.Diagnostics.Debug.WriteLine($"Test Harness flag unreadable, treated as not a harness: {ex.Message}");
            return false;
        }
    }
#endif

    // Slice 179: emulator and robot signs beyond MAUI's DeviceType.Virtual. Real phones run ARM processes; Play's pre-launch robot is an Intel image.
    private static bool IsRobotDevice()
    {
#if ANDROID
        var arch = RuntimeInformation.ProcessArchitecture;
        return arch is Architecture.X86 or Architecture.X64
            || UsageEligibility.IsEmulatorBuild(global::Android.OS.Build.Fingerprint, global::Android.OS.Build.Hardware, global::Android.OS.Build.Model, global::Android.OS.Build.Product)
            || global::Android.App.ActivityManager.IsUserAMonkey;
#else
        return false;
#endif
    }

    // Slice 179: our harnesses switch counting off for Release runs: the env var everywhere, and on Android a marker file in the app's external files folder (adb can write there). Slice 790: and an Android package id ending in .dbg.
    private static bool IsTestInstall()
    {
        if (UsageEligibility.IsNoUsageValue(Environment.GetEnvironmentVariable(UsageEligibility.NoUsageVariable)))
        {
            return true;
        }

#if ANDROID
        try
        {
            // Slice 790: a package id ending in .dbg (the only package device checks drive) is a test install with or without the marker.
            if (UsageEligibility.IsTestPackage(Microsoft.Maui.ApplicationModel.Platform.AppContext.PackageName))
            {
                return true;
            }

            string? folder = Microsoft.Maui.ApplicationModel.Platform.AppContext.GetExternalFilesDir(null)?.AbsolutePath;
            return folder is not null && File.Exists(Path.Combine(folder, UsageEligibility.NoUsageMarkerFile));
        }
        catch (Exception)
        {
            // no-fallback: analytics eligibility only; an unreadable package id or marker means not a test install
            return false; // an unreadable marker means no marker: a real user still counts (the harness verifies its own write)
        }
#else
        return false;
#endif
    }

    // Slice 179, unchanged: only store installs count. iOS: TestFlight and App Review builds carry a sandboxReceipt (a missing or other receipt name still counts).
    // Windows: the package must be Store-signed. Android keeps counting every install except a .dbg package (Slice 790, IsTestInstall).
    // Slice 790: a missing receipt still counts here, but the Worker sends an iOS count whose version is above the one public on the App Store to the beta dataset.
    private static bool IsNonStoreInstall()
    {
#if IOS
        return InstallChannels.IsIosSandboxReceipt(Foundation.NSBundle.MainBundle.AppStoreReceiptUrl?.LastPathComponent);
#elif WINDOWS
        return !Sirous.Reading.Infrastructure.Usage.WindowsUsage.IsStoreInstall();
#else
        return false;
#endif
    }

    // Slice 227: a channel that cannot be read must never touch usage counts, which did not depend on it: it only means no crash reports (Dev sends nothing).
    private static InstallChannel SafeChannel()
    {
        try
        {
            return ReadChannel();
        }
        catch (Exception ex)
        {
            // no-fallback: only crash reporting depends on the channel; Dev means no crash reports are sent
            System.Diagnostics.Debug.WriteLine($"Install channel unreadable, no crash reports: {ex.Message}");
            return InstallChannel.Dev;
        }
    }

    // Slice 227: where the install came from, for crash reports only. iOS reads the receipt's file name (StoreKit 2's AppTransaction is Swift-only and not bound in .NET): "receipt" is the App Store, anything else TestFlight. Android the installer package, Windows the package signature.
    private static InstallChannel ReadChannel()
    {
#if IOS
        string? receipt = Foundation.NSBundle.MainBundle.AppStoreReceiptUrl?.LastPathComponent;
        System.Diagnostics.Debug.WriteLine($"Install receipt name: {receipt}");
        return InstallChannels.FromIosReceipt(receipt);
#elif ANDROID
        return InstallChannels.FromAndroidInstaller(AndroidInstallSource.InstallerPackage());
#elif WINDOWS
        return Sirous.Reading.Infrastructure.Usage.WindowsUsage.IsStoreInstall() ? InstallChannel.Store : InstallChannel.Dev;
#else
        return InstallChannel.Dev;
#endif
    }
}
