using System.Runtime.InteropServices;

namespace Sirous.Reading.Mobile.Shared.Crashes;

/// <summary>Windows' own "available physical memory is running low" signal (Slice 720 E1): a system-wide object, open to packaged desktop apps, asked without waiting. Never throws.</summary>
internal static class WindowsMemorySignal
{
    private const int LowMemoryResourceNotification = 0;
    private static readonly Lazy<IntPtr> Signal = new(() => CreateMemoryResourceNotification(LowMemoryResourceNotification)); // closed by the system when the app ends

    /// <summary>Whether Windows is short of memory now; null when it cannot be asked.</summary>
    public static bool? IsLow() =>
        Signal.Value != IntPtr.Zero && QueryMemoryResourceNotification(Signal.Value, out bool low) ? low : null;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr CreateMemoryResourceNotification(int notificationType);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QueryMemoryResourceNotification(IntPtr signal, [MarshalAs(UnmanagedType.Bool)] out bool isLow);
}
