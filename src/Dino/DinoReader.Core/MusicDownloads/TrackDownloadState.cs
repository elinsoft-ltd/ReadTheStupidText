namespace DinoReader.Core.MusicDownloads;

/// <summary>Slice 656b: which of the four states a music track row is in.</summary>
public enum TrackDownloadKind
{
	/// <summary>Not started: "Waiting to download".</summary>
	Waiting,

	/// <summary>Being fetched: "Downloading 35%".</summary>
	Downloading,

	/// <summary>On the phone and checked: plays.</summary>
	Ready,

	/// <summary>Failed; "Couldn't download yet, trying again" until <see cref="TrackDownloadState.NextTry"/>.</summary>
	RetryLater,
}

/// <summary>Slice 656b: the state of one music track's download, pure. The percentage moves in 5% steps, rounded down (the Slice 596 rule for book covers).</summary>
public readonly record struct TrackDownloadState(TrackDownloadKind Kind, int Percent = 0, DateTimeOffset? NextTry = null)
{
	/// <summary>The size of one percentage step.</summary>
	public const int PercentStep = 5;

	public static TrackDownloadState Waiting => new(TrackDownloadKind.Waiting);

	public static TrackDownloadState Ready => new(TrackDownloadKind.Ready, 100);

	/// <summary>Downloading with <paramref name="percent"/> (0 to 100, clamped) rounded down to a 5% step.</summary>
	public static TrackDownloadState Downloading(int percent) => new(TrackDownloadKind.Downloading, StepPercent(percent));

	/// <summary>A failed try; the next one is due at <paramref name="nextTry"/>.</summary>
	public static TrackDownloadState RetryLater(DateTimeOffset nextTry) => new(TrackDownloadKind.RetryLater, 0, nextTry);

	/// <summary>The percentage rounded down to a multiple of 5, kept between 0 and 100.</summary>
	public static int StepPercent(int percent) => Math.Clamp(percent, 0, 100) / PercentStep * PercentStep;

	/// <summary>Whether the track is on the phone and can play.</summary>
	public bool IsReady => Kind == TrackDownloadKind.Ready;
}
