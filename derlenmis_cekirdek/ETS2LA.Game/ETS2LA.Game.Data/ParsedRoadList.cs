using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ETS2LA.Game.Utils;
using TruckLib;
using TruckLib.ScsMap;

namespace ETS2LA.Game.Data;

public class ParsedRoadList : IParsedItem
{
	public List<ParsedRoad> Roads;

	public Node StartNode;

	public Node EndNode;

	public MapItem? Last;

	public MapItem? Next;

	public float TotalLength { get; }

	public ParsedRoadList(List<ParsedRoad> roads)
	{
		Roads = roads;
		Last = roads[0].Road.BackwardItem as MapItem;
		Next = roads[roads.Count - 1].Road.ForwardItem as MapItem;
		EndNode = (Node)roads[roads.Count - 1].Road.ForwardNode;
		StartNode = (Node)roads[0].Road.Node;
		TotalLength = roads.Sum((ParsedRoad r) => r.Road.Length);
	}

	public Node GetOtherNode(Node node)
	{
		if (node.Uid == StartNode.Uid)
		{
			return EndNode;
		}
		if (node.Uid == EndNode.Uid)
		{
			return StartNode;
		}
		throw new ArgumentException("Node is not part of this road");
	}

	public Node GetNodeInCommon(ParsedRoad other)
	{
		if (StartNode.Uid == other.StartNode.Uid || StartNode.Uid == other.EndNode.Uid)
		{
			return StartNode;
		}
		if (EndNode.Uid == other.StartNode.Uid || EndNode.Uid == other.EndNode.Uid)
		{
			return EndNode;
		}
		throw new ArgumentException("No common node between the two roads");
	}

	public Node GetNodeInCommon(ParsedPrefab prefab)
	{
		foreach (INode node in prefab.Prefab.Nodes)
		{
			if (node.Uid == StartNode.Uid || node.Uid == EndNode.Uid)
			{
				return (Node)node;
			}
		}
		throw new ArgumentException("No common node between the road and the prefab");
	}

	public int GetLaneCount(Side side)
	{
		return Roads[0].GetLaneCount(side);
	}

	public int GetTotalLaneCount()
	{
		return Roads[0].GetTotalLaneCount();
	}

	public ParsedRoad GetParsedRoadForFactor(float factor)
	{
		float num = factor * TotalLength;
		float num2 = 0f;
		foreach (ParsedRoad road in Roads)
		{
			if (num2 + road.Road.Length >= num - 1f)
			{
				return road;
			}
			num2 += road.Road.Length;
		}
		return Roads[Roads.Count - 1];
	}

	public float FactorToRoadFactor(float factor, ParsedRoad road)
	{
		float num = factor * TotalLength;
		float num2 = 0f;
		foreach (ParsedRoad road2 in Roads)
		{
			if (num2 + road2.Road.Length >= num - 1f)
			{
				return Math.Clamp((num - num2) / road2.Road.Length, 0f, 1f);
			}
			num2 += road2.Road.Length;
		}
		return 1f;
	}

	public int GetBestLaneFor(Vector3 Position, bool inverted = false, bool allowRetry = true)
	{
		float num = GetFactorForPoint(Position);
		if (inverted)
		{
			num = 1f - num;
		}
		int result = 0;
		float num2 = float.MaxValue;
		for (int i = 0; i < GetLaneCount(Side.Left); i++)
		{
			float num3 = Vector3.Distance(InterpolateLane(num, Side.Left, i).Position, Position);
			if (num3 < num2)
			{
				num2 = num3;
				result = -(i + 1);
			}
		}
		for (int j = 0; j < GetLaneCount(Side.Right); j++)
		{
			float num4 = Vector3.Distance(InterpolateLane(num, Side.Right, j).Position, Position);
			if (num4 < num2)
			{
				num2 = num4;
				result = j + 1;
			}
		}
		if (allowRetry && num2 > 13.5f)
		{
			result = GetBestLaneFor(Position, !inverted, allowRetry: false);
		}
		return result;
	}

	[Obsolete("Use GetBestLaneFor(Vector3 Position, bool inverted = false, bool allowRetry = true) instead. Included for plugins built for <= 3.4.33")]
	public int GetBestLaneFor(Vector3 Position, bool inverted = false)
	{
		return GetBestLaneFor(Position, inverted, true);
	}

	public OrientedPoint Interpolate(float t)
	{
		if (t < 0f || t > 1f)
		{
			throw new ArgumentOutOfRangeException("t", "t must be between 0 and 1");
		}
		return GetParsedRoadForFactor(t).Road.InterpolateCurve(t);
	}

	public OrientedPoint? InterpolateDist(float dist)
	{
		if (dist < 0f || dist > TotalLength)
		{
			throw new ArgumentOutOfRangeException("dist", "dist must be between 0 and total length");
		}
		float factor = dist / TotalLength;
		return GetParsedRoadForFactor(factor).Road.InterpolateCurveDist(dist);
	}

	public OrientedPoint InterpolateLane(float t, Side side, int laneIndex, float additionalOffset = 0f)
	{
		if (t < 0f || t > 1f)
		{
			throw new ArgumentOutOfRangeException("t", "t must be between 0 and 1");
		}
		if (side == Side.Left && (laneIndex < 0 || laneIndex >= GetLaneCount(Side.Left)))
		{
			throw new ArgumentOutOfRangeException("laneIndex", $"laneIndex ({laneIndex}) must be between 0 and {GetLaneCount(Side.Left) - 1} for left side");
		}
		if (side == Side.Right && (laneIndex < 0 || laneIndex >= GetLaneCount(Side.Right)))
		{
			throw new ArgumentOutOfRangeException("laneIndex", $"laneIndex ({laneIndex}) must be between 0 and {GetLaneCount(Side.Right) - 1} for right side");
		}
		ParsedRoad parsedRoadForFactor = GetParsedRoadForFactor(t);
		t = FactorToRoadFactor(t, parsedRoadForFactor);
		float num = ((side == Side.Left) ? parsedRoadForFactor.LeftLaneOffsetsEnd[laneIndex] : parsedRoadForFactor.RightLaneOffsetsEnd[laneIndex]);
		float num2;
		if (side != Side.Left)
		{
			num2 = ((parsedRoadForFactor.RightLaneOffsetsStart != null) ? parsedRoadForFactor.RightLaneOffsetsStart[laneIndex] : num);
		}
		else
		{
			num2 = ((parsedRoadForFactor.LeftLaneOffsetsStart != null) ? parsedRoadForFactor.LeftLaneOffsetsStart[laneIndex] : num);
		}
		if (num != num2)
		{
			num = RoadUtils.Lerp(num2, num, t);
		}
		OrientedPoint result = parsedRoadForFactor.Road.InterpolateCurve(t);
		Vector3 vector = Vector3.Normalize(Vector3.Transform(Vector3.UnitX, result.Rotation));
		result.Position += vector * (0f - (num + additionalOffset));
		return result;
	}

	public OrientedPoint InterpolateLane(float t, int laneIndex, float additionalOffset = 0f)
	{
		int laneCount = GetLaneCount(Side.Left);
		if (laneIndex < 0 || laneIndex >= laneCount + GetLaneCount(Side.Right))
		{
			throw new ArgumentOutOfRangeException("laneIndex", $"laneIndex ({laneIndex}) must be between 0 and {laneCount + GetLaneCount(Side.Right) - 1}");
		}
		if (laneIndex < laneCount)
		{
			return InterpolateLane(t, Side.Left, laneIndex, additionalOffset);
		}
		return InterpolateLane(t, Side.Right, laneIndex - laneCount, additionalOffset);
	}

	public OrientedPoint? InterpolateLaneDist(float dist, Side side, int laneIndex, float additionalOffset = 0f)
	{
		float t = DistanceToFactor(dist);
		return InterpolateLane(t, side, laneIndex, additionalOffset);
	}

	public OrientedPoint? InterpolateLaneDist(float dist, int laneIndex, float additionalOffset = 0f)
	{
		int laneCount = GetLaneCount(Side.Left);
		if (laneIndex < 0 || laneIndex >= laneCount + GetLaneCount(Side.Right))
		{
			throw new ArgumentOutOfRangeException("laneIndex", $"laneIndex ({laneIndex}) must be between 0 and {laneCount + GetLaneCount(Side.Right) - 1}");
		}
		if (laneIndex < laneCount)
		{
			return InterpolateLaneDist(dist, Side.Left, laneIndex, additionalOffset);
		}
		return InterpolateLaneDist(dist, Side.Right, laneIndex - laneCount, additionalOffset);
	}

	public OrientedPoint InterpolateBetweenLanes(float t, Side side, float laneIndexFloat, float additionalOffset = 0f)
	{
		int num = (int)Math.Floor(laneIndexFloat);
		int num2 = (int)Math.Ceiling(laneIndexFloat);
		if (num == num2)
		{
			return InterpolateLane(t, side, num, additionalOffset);
		}
		OrientedPoint orientedPoint = InterpolateLane(t, side, num, additionalOffset);
		OrientedPoint orientedPoint2 = InterpolateLane(t, side, num2, additionalOffset);
		float amount = laneIndexFloat - (float)num;
		Vector3 position = Vector3.Lerp(orientedPoint.Position, orientedPoint2.Position, amount);
		Quaternion rotation = Quaternion.Slerp(orientedPoint.Rotation, orientedPoint2.Rotation, amount);
		return new OrientedPoint(position, rotation);
	}

	public OrientedPoint InterpolateBetweenLanesDist(float dist, Side side, float laneIndexFloat, float additionalOffset = 0f)
	{
		float t = DistanceToFactor(dist);
		return InterpolateBetweenLanes(t, side, laneIndexFloat, additionalOffset);
	}

	public float GetFactorForPoint(Vector3 point)
	{
		float value = 0f;
		float num = float.MaxValue;
		float num2 = 0f;
		foreach (ParsedRoad road in Roads)
		{
			float factorForPoint = road.GetFactorForPoint(point);
			float num3 = Vector3.DistanceSquared(road.Interpolate(factorForPoint).Position, point);
			if (num3 < num)
			{
				num = num3;
				value = num2 + factorForPoint * (road.Road.Length / TotalLength);
			}
			num2 += road.Road.Length / TotalLength;
		}
		return Math.Clamp(value, 0f, 1f);
	}

	public float FactorToDistance(float factor)
	{
		return factor * TotalLength;
	}

	public float DistanceToFactor(float distance)
	{
		return distance / TotalLength;
	}
}
