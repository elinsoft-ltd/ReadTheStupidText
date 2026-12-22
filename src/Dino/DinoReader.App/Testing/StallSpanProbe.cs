using System.Diagnostics;
using Microsoft.Maui.LifecycleEvents;

namespace DinoReader.Testing;

/// <summary>
/// Slice 672 (only in a build with <c>DINO_STALL_SPANS</c>; every call is removed otherwise): what happens around a return from the background. Each activation writes
/// <c>[Main] activated</c> and, at the first idle run-loop turn after it, <c>[Main] active-to-idle ms=&lt;n&gt;</c> (iOS: <c>UIApplication.DidBecomeActive</c> to a post-when-idle notification;
/// Android: <c>OnResume</c> to the looper's idle handler). <see cref="Watch"/> writes a view's handler and load events with the time since the last activation
/// (<c>[Main] view=Store loaded sinceActive=&lt;ms&gt;</c>), so a handler created or a view attached again on a background return shows. Lines go to <c>LayoutPassTrace</c> (not a cref: that type exists only with the symbol, and this comment is compiled without it).
/// </summary>
internal static class StallSpanProbe
{
#if DINO_STALL_SPANS
	private static readonly Stopwatch SinceActive = new();
#endif

	/// <summary>Starts the stall meter, the trace file and the activation timing.</summary>
	[Conditional("DINO_STALL_SPANS")]
	internal static void Start(MauiAppBuilder builder)
	{
#if DINO_STALL_SPANS
#if ANDROID || IOS
		MainThreadStallTrace.Start();
#endif
#if !DEBUG
		LayoutPassTrace.Open(); // Debug opens the file at the first page instead, which proves a page was reached
#endif
#if IOS
		ObserveActivation();
#elif ANDROID
		builder.ConfigureLifecycleEvents(events => events.AddAndroid(android => android.OnResume(_ => OnActivated(AwaitIdle))));
#endif
#endif
	}

	/// <summary>Writes <paramref name="view"/>'s handler and load events under <paramref name="name"/>.</summary>
	[Conditional("DINO_STALL_SPANS")]
	internal static void Watch(ContentView view, string name) // ContentView only: Loaded on other views can crash iOS 17 (LifecycleSubscriptionTests)
	{
#if DINO_STALL_SPANS
		view.HandlerChanging += (_, e) => ViewEvent(name, e.NewHandler is null ? "handler-removing" : "handler-setting");
		view.HandlerChanged += (_, _) => ViewEvent(name, view.Handler is null ? "handler-removed" : "handler-set");
		view.Loaded += (_, _) => ViewEvent(name, "loaded");
		view.Unloaded += (_, _) => ViewEvent(name, "unloaded");
#endif
	}

#if DINO_STALL_SPANS
	private static void ViewEvent(string name, string what) =>
		LayoutPassTrace.Note($"[Main] view={name} {what} sinceActive={(SinceActive.IsRunning ? SinceActive.ElapsedMilliseconds : -1)}");

	private static void OnActivated(Action<long> awaitIdle)
	{
		SinceActive.Restart();
		LayoutPassTrace.Note("[Main] activated");
		awaitIdle(Stopwatch.GetTimestamp());
	}

	private static void OnIdle(long activated) =>
		LayoutPassTrace.Note($"[Main] active-to-idle ms={(long)Stopwatch.GetElapsedTime(activated).TotalMilliseconds}");
#endif

#if DINO_STALL_SPANS && IOS
	private const string IdleNotification = "DinoStallSpansIdle";
	private static long _activated;
	private static Foundation.NSObject? _activeObserver; // kept, or the observers are collected
	private static Foundation.NSObject? _idleObserver;

	private static void ObserveActivation()
	{
		if (_activeObserver is not null)
		{
			return;
		}

		using var idleName = new Foundation.NSString(IdleNotification);
		_idleObserver = Foundation.NSNotificationCenter.DefaultCenter.AddObserver(idleName, _ => OnIdle(_activated));
		_activeObserver = UIKit.UIApplication.Notifications.ObserveDidBecomeActive((_, _) => OnActivated(AwaitIdle));
	}

	// Posted when the main run loop has nothing left to do.
	private static void AwaitIdle(long activated)
	{
		_activated = activated;
		Foundation.NSNotificationQueue.DefaultQueue.EnqueueNotification(
			Foundation.NSNotification.FromName(IdleNotification, null), Foundation.NSPostingStyle.PostWhenIdle);
	}
#endif

#if DINO_STALL_SPANS && ANDROID
	private static void AwaitIdle(long activated) => global::Android.OS.Looper.MyQueue().AddIdleHandler(new IdleOnce(activated));

	private sealed class IdleOnce(long activated) : Java.Lang.Object, global::Android.OS.MessageQueue.IIdleHandler
	{
		public bool QueueIdle()
		{
			OnIdle(activated);
			return false; // once
		}
	}
#endif
}
