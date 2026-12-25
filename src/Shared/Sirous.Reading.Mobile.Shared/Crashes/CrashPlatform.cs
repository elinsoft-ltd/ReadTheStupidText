#if WINDOWS
using Microsoft.Maui.LifecycleEvents;
#endif

namespace Sirous.Reading.Mobile.Shared.Crashes;

/// <summary>
/// The per-platform part of crash reporting (Slice 227), dispatched with the same <c>#if</c> blocks the other Mobile.Shared helpers use: the
/// system's own crash history (Android exit reasons, iOS MetricKit). Windows has neither, so a native crash there is known only from the run marker; what Windows adds
/// (Slice 720b) is a second running copy of the app and the end of the user's session. Neither phone platform has an extra managed hook: <c>AppDomain.UnhandledException</c> (installed by the reporter)
/// fires only for exceptions nothing handled, while Android's <c>UnhandledExceptionRaiser</c> and iOS's <c>MarshalManagedException</c> also fire for ones that are handled later.
/// </summary>
internal static class CrashPlatform
{
    /// <summary>The crashes the system recorded since <paramref name="lastSeen"/> and not seen before (Android: exit reasons; iOS delivers its MetricKit ones through <see cref="StartNativeDelivery"/>).</summary>
    public static IReadOnlyList<NativeCrash> ReadHistory(DateTimeOffset lastSeen)
    {
#if ANDROID
        return AndroidCrashHooks.ReadExitReasons(lastSeen);
#else
        return [];
#endif
    }

    /// <summary>Starts the platform's memory-warning trace line (Slice 243 item 5). Never throws.</summary>
    public static void HookMemoryTrace()
    {
#if ANDROID
        AndroidLifecycleTrace.HookMemory();
#elif IOS
        IosLifecycleTrace.HookMemory();
#endif
    }

    /// <summary>Slice 720 E1: whether the system says memory is short right now (Android, Windows); null when it cannot tell or tells by notification only (iOS). A "not short" says nothing of the time between looks (<c>LaunchMemoryWarning</c>). Off the UI thread; never throws.</summary>
    public static bool? MemoryIsLow()
    {
#if ANDROID
        return AndroidLifecycleTrace.MemoryIsLow();
#elif WINDOWS
        return WindowsMemorySignal.IsLow();
#else
        return null;
#endif
    }

    /// <summary>The main executable's UUID (iOS only; null elsewhere).</summary>
    public static string? BinaryUuid()
    {
#if IOS
        return IosRuntimeFacts.BinaryUuid();
#else
        return null;
#endif
    }

    /// <summary>The bytes the app can take before the system ends it (the same meaning on Android and iOS), or -1 when unknown.</summary>
    public static long MemoryHeadroomBytes()
    {
#if ANDROID
        return AndroidRuntimeFacts.MemoryHeadroomBytes();
#elif IOS
        return IosRuntimeFacts.MemoryHeadroomBytes();
#else
        return -1;
#endif
    }

#if WINDOWS
    private const string InstanceLockName = "instance.lock";
    private const uint EndSessionMessage = 0x0016; // WM_ENDSESSION; wParam is zero when the end of the session was cancelled
    private static FileStream? instanceLock; // held open for the whole run; Windows lets go of it however the process ends
    private static bool sessionEndHooked;

    /// <summary>Calls <paramref name="ending"/> when Windows ends the app with the session (sign-out, shutdown, an update): the process may be ended right after, with no window event.</summary>
    public static void HookSessionEnd(Action ending)
    {
        if (sessionEndHooked || IPlatformApplication.Current?.Services.GetService<ILifecycleEventService>() is not ILifecycleBuilder events)
        {
            return;
        }

        sessionEndHooked = true;
        events.AddEvent<WindowsLifecycle.OnPlatformMessage>(nameof(WindowsLifecycle.OnPlatformMessage), (_, message) =>
        {
            if (message.MessageId == EndSessionMessage && message.WParam != 0)
            {
                ending();
            }
        });
    }
#endif

    /// <summary>False when another copy of the app already runs (Windows only: a phone runs one): the run marker, log and pending reports in <paramref name="folder"/> are the first copy's.</summary>
    public static bool IsOnlyInstance(string folder)
    {
#if WINDOWS
        try
        {
            Directory.CreateDirectory(folder);
            instanceLock = new FileStream(Path.Combine(folder, InstanceLockName), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            return true;
        }
        catch (IOException)
        {
            // no-fallback: the first copy holds the lock and does the reporting; this one reports nothing
            return false;
        }
#else
        _ = folder;
        return true;
#endif
    }

    /// <summary>Starts the platform's own delivery of crash diagnostics (iOS MetricKit); <paramref name="deliver"/> is called on a background thread.</summary>
    public static void StartNativeDelivery(Action<NativeCrash> deliver)
    {
#if IOS
        IosCrashHooks.StartMetricKit(deliver);
#endif
    }
}
