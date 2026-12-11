using System.Reflection;
using Sirous.Reading.Infrastructure.Logging;
using Sirous.Reading.Infrastructure.Reading;
using Sirous.Reading.Infrastructure.Usage;

namespace Shared.Windows.Tests;

/// <summary>
/// Slice 615: what only Infrastructure's Windows target (net11.0-windows10.0.19041.0) has. The plain net11.0 target, which Linux
/// builds, leaves these files out (Sirous.Reading.Infrastructure.csproj, the Compile Remove list); these tests fail on the PC
/// if one of them falls out of the Windows target, or if the sherpa-onnx native runtime stops loading there.
/// </summary>
public class WindowsTargetTests
{
    [Fact]
    public void WindowsTarget_HasTheWinRtAndWin32Types()
    {
        Type[] windowsOnly =
        [
            typeof(SpeechReader),
            typeof(SupertonicSpeechReader),
            typeof(CompositeSpeechReader),
            typeof(ClipboardReader),
            typeof(UsageFileStore),
            typeof(WindowsUsage),
        ];

        Assert.All(windowsOnly, type => Assert.Equal("Sirous.Reading.Infrastructure", type.Assembly.GetName().Name));
    }

    [Fact]
    public void LogPaths_HasThePackagedDefaultConstructorOnWindows()
    {
        ConstructorInfo? packaged = typeof(LogPaths).GetConstructor(Type.EmptyTypes);

        Assert.NotNull(packaged);
    }

    [Fact]
    public void SherpaOnnxNativeRuntime_LoadsOnWindows()
    {
        // Calls into sherpa-onnx-c-api.dll; no model is loaded.
        string version = SherpaOnnx.VersionInfo.Version;

        Assert.Matches(@"^\d+\.\d+\.\d+", version);
    }
}
