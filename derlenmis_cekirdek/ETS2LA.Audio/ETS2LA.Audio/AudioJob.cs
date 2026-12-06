using System;
using SoundFlow.Providers;

namespace ETS2LA.Audio;

internal class AudioJob
{
	public AudioJobType Type { get; }

	public string? Filename { get; }

	public RawDataProvider? Data { get; }

	public Func<bool>? LoopCondition { get; }

	public int LoopCount { get; }

	public AudioJob(AudioJobType type, string filename = "", RawDataProvider? data = null, Func<bool>? condition = null, int loopCount = 0)
	{
		Type = type;
		Filename = filename;
		Data = data;
		LoopCondition = condition;
		LoopCount = loopCount;
	}
}
