using System;
using System.Collections.Concurrent;
using System.Numerics;
using ETS2LA.Game.SiiFiles;
using ETS2LA.Logging;
using ETS2LA.Translations;
using TruckLib.ScsMap;
using TruckLib.Sii;

namespace ETS2LA.Game.Utils;

public static class RoadUtils
{
	private static readonly ConcurrentDictionary<string, (float[] Left, float[] Right)> _roadLaneCache = new ConcurrentDictionary<string, (float[], float[])>();

	public static (float[] Left, float[] Right) CalculateRoadLaneCenters(Road road)
	{
		string key = road.RoadType.ToString();
		if (_roadLaneCache.TryGetValue(key, out (float[], float[]) value))
		{
			return value;
		}
		Unit roadUnit = SiiFileHandler.Current.GetRoadUnit("road." + road.RoadType.ToString());
		if (roadUnit == null)
		{
			roadUnit = SiiFileHandler.Current.GetRoadUnit(road.RoadType.ToString());
		}
		if (roadUnit == null)
		{
			Logger.Error(T._("Road template for {0} not found in SII file.", road.RoadType), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Data\\Utils.cs", 45);
			return (Left: Array.Empty<float>(), Right: Array.Empty<float>());
		}
		bool flag = roadUnit.Attributes.TryGetValue("lanes_right", out var value2);
		bool flag2 = roadUnit.Attributes.TryGetValue("lanes_left", out var value3);
		float num = 0f;
		dynamic val = ((!flag2) ? ((object)0) : value3?.Count) + ((!flag) ? ((object)0) : value2?.Count);
		if ((flag & flag2) && val % 2 == 1)
		{
			num = (float)(int)(value3?.Count - value2?.Count) * 4.5f;
		}
		float[] array = new float[(int)(flag ? value2.Count : ((object)0))];
		if (flag)
		{
			array[0] = 0f;
			if (flag2)
			{
				array[0] = num + 2.25f;
			}
			else if (!flag2 && value2?.Count == 1)
			{
				array[0] = num + 2.25f;
			}
			else if (value2?.Count % 2 == 1 && !flag2)
			{
				array[0] = num - 2.25f;
			}
			else
			{
				array[0] = num + MathF.Ceiling(value2?.Count / 2f) * -4.5f + 2.25f;
			}
			for (int i = 1; i < value2?.Count; i++)
			{
				array[i] = array[i - 1] + 4.5f;
			}
		}
		float[] array2 = new float[(int)(flag2 ? value3.Count : ((object)0))];
		if (flag2)
		{
			if (flag)
			{
				array2[0] = num - 2.25f;
				for (int j = 1; j < value3?.Count; j++)
				{
					array2[j] = array2[j - 1] - 4.5f;
				}
			}
			else
			{
				if (value3?.Count == 1)
				{
					array2[0] = num - 2.25f;
				}
				else if (value3?.Count % 2 == 1)
				{
					array2[0] = num + 2.25f;
				}
				else
				{
					array2[0] = num + MathF.Ceiling(value3?.Count / 2f) * 4.5f - 2.25f;
				}
				for (int k = 1; k < value3?.Count; k++)
				{
					array2[k] = array2[k - 1] - 4.5f;
				}
			}
		}
		if (roadUnit.Attributes.TryGetValue("road_offset", out var value4))
		{
			for (int l = 0; l < array.Length; l++)
			{
				float[] array3 = array;
				int num2 = l;
				array3[num2] += value4;
			}
			for (int m = 0; m < array2.Length; m++)
			{
				float[] array3 = array2;
				int num2 = m;
				array3[num2] -= value4;
			}
		}
		if (flag && roadUnit.Attributes.TryGetValue("lane_offsets_right", out var value5))
		{
			for (int n = 0; n < array.Length; n++)
			{
				if (value5[n] is Vector2 vector)
				{
					array[n] += vector.X;
				}
				else if (value5[n] is (int, int) tuple)
				{
					array[n] += tuple.Item1;
				}
			}
		}
		if (flag2 && roadUnit.Attributes.TryGetValue("lane_offsets_left", out var value6))
		{
			for (int num3 = 0; num3 < array2.Length; num3++)
			{
				if (value6[num3] is Vector2 vector2)
				{
					array2[num3] -= vector2.X;
				}
				else if (value6[num3] is (int, int) tuple2)
				{
					array2[num3] -= tuple2.Item1;
				}
			}
		}
		(float[], float[]) tuple3 = (array2, array);
		_roadLaneCache[key] = tuple3;
		return tuple3;
	}

	public static float Lerp(float a, float b, float t)
	{
		return a + (b - a) * t;
	}

	public static float GetRoadResolution(Road road)
	{
		return road.Resolution switch
		{
			RoadResolution.Normal => 15f, 
			RoadResolution.HighPoly => 5f, 
			RoadResolution.Superfine => 1f, 
			_ => 15f, 
		};
	}
}
