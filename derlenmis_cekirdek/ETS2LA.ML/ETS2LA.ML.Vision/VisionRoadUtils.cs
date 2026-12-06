using System.Collections.Generic;
using System.Numerics;
using ETS2LA.Game.Data;
using ETS2LA.Game.PpdFiles;
using ETS2LA.Game.Utils;
using TruckLib;
using TruckLib.Models.Ppd;
using TruckLib.ScsMap;

namespace ETS2LA.ML.Vision;

public static class VisionRoadUtils
{
	private static float LaneWidth = 4.25f;

	public static List<Vector3> BuildRoadGeometry(Node[] nearbyNodes)
	{
		List<Vector3> list = new List<Vector3>();
		Dictionary<ulong, Road> dictionary = new Dictionary<ulong, Road>();
		Dictionary<ulong, Prefab> dictionary2 = new Dictionary<ulong, Prefab>();
		foreach (Node obj in nearbyNodes)
		{
			if (obj.BackwardItem is Road road && !dictionary.ContainsKey(road.Uid))
			{
				dictionary.Add(road.Uid, road);
			}
			if (obj.ForwardItem is Road road2 && !dictionary.ContainsKey(road2.Uid))
			{
				dictionary.Add(road2.Uid, road2);
			}
			if (obj.BackwardItem is Prefab prefab && !dictionary2.ContainsKey(prefab.Uid))
			{
				dictionary2.Add(prefab.Uid, prefab);
			}
			if (obj.ForwardItem is Prefab prefab2 && !dictionary2.ContainsKey(prefab2.Uid))
			{
				dictionary2.Add(prefab2.Uid, prefab2);
			}
		}
		foreach (Road value in dictionary.Values)
		{
			try
			{
				ParsedRoad parsedRoad = new ParsedRoad(value);
				float roadResolution = RoadUtils.GetRoadResolution(value);
				float length = value.Length;
				if (!(length <= 0f))
				{
					float stepLength = 1f / length * roadResolution;
					ExtractLanes(list, parsedRoad, Side.Left, stepLength);
					ExtractLanes(list, parsedRoad, Side.Right, stepLength);
				}
			}
			catch
			{
			}
		}
		foreach (Prefab value2 in dictionary2.Values)
		{
			try
			{
				if (PpdFileHandler.Current.GetPpdFile(value2.Model.ToString()) is PrefabDescriptor desc)
				{
					ExtractPrefabCurves(list, desc, value2);
				}
			}
			catch
			{
			}
		}
		return list;
	}

	private static void ExtractLanes(List<Vector3> roadBuffer, ParsedRoad parsedRoad, Side side, float stepLength)
	{
		int laneCount = parsedRoad.GetLaneCount(side);
		for (int i = 0; i < laneCount; i++)
		{
			List<Vector3> list = new List<Vector3>();
			float num = 0f;
			while (num < 1f + stepLength)
			{
				list.Add(parsedRoad.InterpolateLane(num, side, i).Position);
				num += stepLength;
				if (num > 1f && num < 1f + stepLength)
				{
					num = 1f;
				}
			}
			if (list.Count >= 2)
			{
				CreatePathVertices(roadBuffer, list, LaneWidth);
			}
		}
	}

	private static void ExtractPrefabCurves(List<Vector3> roadBuffer, PrefabDescriptor desc, Prefab prefab)
	{
		int origin = prefab.Origin;
		Vector3 vector = prefab.Nodes[0].Position - desc.Nodes[origin].Position;
		Matrix4x4 matrix = Matrix4x4.CreateRotationY((prefab.Nodes[0].Rotation.ToEuler() - MathEx.GetNodeRotation(desc.Nodes[origin].Direction).ToEuler()).Y, prefab.Nodes[0].Position);
		foreach (NavCurve navCurf in desc.NavCurves)
		{
			if (navCurf.Length <= 0f)
			{
				continue;
			}
			List<Vector3> list = new List<Vector3>();
			float num = 1f / navCurf.Length / 1f;
			for (float num2 = 0f; num2 < 1f + num; num2 += num)
			{
				if (num2 > 1f && num2 < 1f + num)
				{
					num2 = 1f;
				}
				Vector3 vector2 = PrefabUtils.InterpolateNavCurve(navCurf, num2);
				vector2 = Vector3.Transform(vector2 + vector, matrix);
				list.Add(vector2);
			}
			CreatePathVertices(roadBuffer, list, LaneWidth);
		}
	}

	private static void CreatePathVertices(List<Vector3> vertices, List<Vector3> centers, float laneWidth)
	{
		if (centers.Count >= 2)
		{
			List<Vector3> list = new List<Vector3>(centers.Count);
			List<Vector3> list2 = new List<Vector3>(centers.Count);
			for (int i = 0; i < centers.Count; i++)
			{
				Vector3 value;
				if (i != 0)
				{
					value = ((i != centers.Count - 1) ? (centers[i + 1] - centers[i - 1]) : (centers[i] - centers[i - 1]));
				}
				else
				{
					value = centers[1] - centers[0];
				}
				value = Vector3.Normalize(value);
				Vector3 vector = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, value)) * (laneWidth * 0.5f);
				list.Add(centers[i] - vector);
				list2.Add(centers[i] + vector);
			}
			for (int j = 0; j < centers.Count - 1; j++)
			{
				vertices.Add(list[j]);
				vertices.Add(list2[j]);
				vertices.Add(list[j + 1]);
				vertices.Add(list2[j]);
				vertices.Add(list2[j + 1]);
				vertices.Add(list[j + 1]);
			}
		}
	}
}
