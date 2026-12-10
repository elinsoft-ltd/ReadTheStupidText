namespace DinoReader.Core;

/// <summary>
/// Slice 484: the loudness slider of the music page. The slider's middle mark is Dino's own level (the owner's, from the music pack); left of it the music gets quieter down to silence, right of it
/// louder up to <see cref="MaxVolume"/>, which stays below full so the voice always stays on top. Pure: the page keeps the slider position, the player gets the volume.
/// </summary>
public static class MusicLoudness
{
	/// <summary>The slider position of Dino's level, and the position a parent who never touched the slider has.</summary>
	public const double Middle = 0.5;

	/// <summary>The loudest the music gets, with the slider all the way right.</summary>
	public const double MaxVolume = 0.8;

	private const double LowestDinoLevel = 0.05;

	/// <summary>The player volume (0 to 1) for a slider <paramref name="position"/> (0 to 1) when Dino's own level is <paramref name="dinoLevel"/>.</summary>
	public static double VolumeFor(double position, double dinoLevel)
	{
		double at = Math.Clamp(position, 0, 1);
		double dino = Math.Clamp(dinoLevel, LowestDinoLevel, MaxVolume);
		return at <= Middle ? dino * at / Middle : dino + (MaxVolume - dino) * (at - Middle) / (1 - Middle);
	}
}
