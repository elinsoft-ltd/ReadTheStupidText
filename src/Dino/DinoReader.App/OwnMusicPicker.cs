namespace DinoReader;

/// <summary>Slice 619: a picked file: its name and how to read it. <paramref name="Open"/> can be cancelled, since reading may first fetch the file from a cloud provider.</summary>
internal sealed record PickedMusic(string FileName, Func<CancellationToken, Task<Stream>> Open);

/// <summary>
/// Slice 619: the system file picker for the parent's own music: MP3, M4A and WAV. The picker is an activity the app starts, so it runs inside <see cref="ExternalActivityGuard"/>.
/// Android has its own half: MAUI's picker copies a cloud file on the UI thread before it returns, where no wait can show.
/// </summary>
internal static partial class OwnMusicPicker
{
	/// <summary>The picked file; null when the grown-up closed the picker.</summary>
	public static Task<PickedMusic?> PickAsync(ExternalActivityGuard external, string title) => external.RunAsync(() => PlatformPickAsync(title));

#if !ANDROID
	private static readonly FilePickerFileType AudioTypes = new(new Dictionary<DevicePlatform, IEnumerable<string>>
	{
		[DevicePlatform.iOS] = ["public.mp3", "com.apple.m4a-audio", "public.mpeg-4-audio", "com.microsoft.waveform-audio"],
		[DevicePlatform.WinUI] = [".mp3", ".m4a", ".wav"],
	});

	private static async Task<PickedMusic?> PlatformPickAsync(string title)
	{
		FileResult? picked = await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = title, FileTypes = AudioTypes });
		return picked is null ? null : new PickedMusic(picked.FileName, _ => picked.OpenReadAsync());
	}
#endif
}
