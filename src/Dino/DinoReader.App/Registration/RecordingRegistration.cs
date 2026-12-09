using Microsoft.Extensions.DependencyInjection;

namespace DinoReader.Registration;

public static class RecordingRegistration
{
	/// <summary>The family's own voice recordings: the microphone and the player of a take.</summary>
	public static IServiceCollection AddRecording(this IServiceCollection services)
	{
		services.AddTransient<IMicRecorder, MicRecorder>();
		services.AddTransient<IRecordingPlayer, RecordingPlayer>();
		return services;
	}
}
