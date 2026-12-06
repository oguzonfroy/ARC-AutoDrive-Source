using System;
using SoundFlow.Providers;

namespace ETS2LA.Audio.Generator;

public static class AudioGenerator
{
	public const int SampleRate = 48000;

	public const int Channels = 2;

	public static float[] HarmonicBeep(float freq, float durationSeconds)
	{
		int num = (int)(48000f * durationSeconds);
		float[] array = new float[num * 2];
		float num2 = (float)Math.PI * 2f * freq / 48000f;
		for (int i = 0; i < num; i++)
		{
			float num3 = MathF.Sin(num2 * (float)i);
			float num4 = MathF.Exp((float)(-i) / 5500f);
			float num5 = num3 * num4;
			int num6 = i * 2;
			for (int j = 0; j < 2; j++)
			{
				array[num6 + j] = num5;
			}
		}
		return array;
	}

	public static RawDataProvider HarmonicBeepProvider(float freq, float durationSeconds)
	{
		return new RawDataProvider(HarmonicBeep(freq, durationSeconds));
	}
}
