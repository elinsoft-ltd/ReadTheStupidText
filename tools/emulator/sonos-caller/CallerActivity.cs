using Android.App;
using Android.Content;
using Android.OS;
using Android.Util;

namespace SonosCaller;

/// <summary>
/// Stands in for the Sonos app on an emulator (Slice 766 item 4): starts Dino's link for a result, as Sonos does, and writes what comes back to logcat.
/// Only the names and lengths of the extras are written, never a value.
/// </summary>
[Activity(Name = "com.sonos.dinotest.CallerActivity", MainLauncher = true, Exported = true)]
public class CallerActivity : Activity
{
	private const string Tag = "SonosCaller";
	private const string LinkExtra = "link";
	private const string PackageExtra = "package";
	private const string DefaultPackage = "uk.sirous.dinoreader.dbg";
	private const int LinkRequest = 1;

	protected override void OnCreate(Bundle? savedInstanceState)
	{
		base.OnCreate(savedInstanceState);
		if (savedInstanceState is null)
		{
			StartLink(Intent?.GetStringExtra(LinkExtra), Intent?.GetStringExtra(PackageExtra) ?? DefaultPackage);
		}
	}

	private void StartLink(string? link, string package)
	{
		if (link is null)
		{
			Log.Error(Tag, "no link extra, nothing started");
			return;
		}

		try
		{
			using var view = new Intent(Intent.ActionView, Android.Net.Uri.Parse(link));
			view.SetPackage(package);
			StartActivityForResult(view, LinkRequest);
			Log.Info(Tag, $"started {package}");
		}
		catch (ActivityNotFoundException)
		{
			Log.Error(Tag, $"no activity in {package} takes this link");
		}
	}

	protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
	{
		base.OnActivityResult(requestCode, resultCode, data);
		Log.Info(Tag, $"result code={(int)resultCode} extras={data?.Extras?.Size() ?? 0}");
		foreach (string name in data?.Extras?.KeySet() ?? [])
		{
			Log.Info(Tag, $"extra {name} length={data!.GetStringExtra(name)?.Length ?? -1}");
		}
	}
}
