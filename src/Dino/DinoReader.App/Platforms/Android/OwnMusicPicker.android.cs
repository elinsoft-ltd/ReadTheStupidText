using Android.App;
using Android.Content;
using Android.Provider;
using Android.Webkit;
using AndroidUri = Android.Net.Uri;

namespace DinoReader;

// Slice 619: the app's own "open document" call. It hands back the content address, so the file (maybe still in the cloud) is read later, off the UI thread, behind the page's wait.
internal static partial class OwnMusicPicker
{
	private const int RequestCode = 4619;

	private static readonly string[] AudioMimeTypes = ["audio/mpeg", "audio/mp4", "audio/x-m4a", "audio/aac", "audio/wav", "audio/x-wav"];
	private static TaskCompletionSource<AndroidUri?>? _pending;

	/// <summary>Called by <see cref="MainActivity"/> with every activity result; only the picker's own completes a pick.</summary>
	public static void HandleActivityResult(int requestCode, Result resultCode, Intent? data)
	{
		if (requestCode == RequestCode)
		{
			_pending?.TrySetResult(resultCode == Result.Ok ? data?.Data : null);
		}
	}

	private static async Task<PickedMusic?> PlatformPickAsync(string title)
	{
		Activity activity = Platform.CurrentActivity ?? throw new InvalidOperationException("no activity for the picker");
		var intent = new Intent(Intent.ActionOpenDocument);
		intent.AddCategory(Intent.CategoryOpenable);
		intent.SetType("*/*");
		intent.PutExtra(Intent.ExtraMimeTypes, AudioMimeTypes);

		_pending?.TrySetResult(null);
		var pending = _pending = new TaskCompletionSource<AndroidUri?>(TaskCreationOptions.RunContinuationsAsynchronously);
		activity.StartActivityForResult(Intent.CreateChooser(intent, title), RequestCode);
		AndroidUri? uri = await pending.Task.ConfigureAwait(true);
		if (uri is null)
		{
			return null;
		}

		string name = await Task.Run(() => FileNameOf(uri));
		return new PickedMusic(name, token => OpenAsync(uri, token));
	}

	// The provider's name for the document; like MAUI's picker, a name without an ending gets the one of its type.
	private static string FileNameOf(AndroidUri uri)
	{
		ContentResolver resolver = Android.App.Application.Context.ContentResolver!;
		using var cursor = resolver.Query(uri, [IOpenableColumns.DisplayName], null, null, null);
		string name = (cursor?.MoveToFirst() == true ? cursor.GetString(0) : null) ?? uri.LastPathSegment ?? string.Empty;
		if (Path.HasExtension(name))
		{
			return name;
		}

		string? extension = MimeTypeMap.Singleton!.GetExtensionFromMimeType(resolver.GetType(uri) ?? string.Empty);
		return extension is null ? name : $"{name}.{extension}";
	}

	// A cloud provider downloads the file inside the open call, which cannot be interrupted: Cancel stops waiting for it, and a stream that still arrives is closed.
	private static async Task<Stream> OpenAsync(AndroidUri uri, CancellationToken cancellationToken)
	{
		Task<Stream> opening = Task.Run(() => Android.App.Application.Context.ContentResolver!.OpenInputStream(uri) ?? throw new IOException("the provider gave no stream"), CancellationToken.None);
		try
		{
			return await opening.WaitAsync(cancellationToken);
		}
		catch (OperationCanceledException)
		{
			_ = opening.ContinueWith(late => late.Result.Dispose(), CancellationToken.None, TaskContinuationOptions.OnlyOnRanToCompletion, TaskScheduler.Default);
			throw;
		}
	}
}
