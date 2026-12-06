using System;
using System.Numerics;
using ETS2LA.Game.Utils;
using TruckLib;
using TruckLib.ScsMap;

namespace ETS2LA.Game.Data;

public class ParsedRoad : IParsedItem
{
	public Road Road;

	public Node StartNode;

	public Node EndNode;

	public MapItem? Last;

	public MapItem? Next;

	public float[]? LeftLaneOffsetsStart;

	public float[] LeftLaneOffsetsEnd;

	public float[]? RightLaneOffsetsStart;

	public float[] RightLaneOffsetsEnd;

	public ParsedRoad(Road road)
	{
		Road = road;
		Last = road.BackwardItem as MapItem;
		Next = road.ForwardItem as MapItem;
		LeftLaneOffsetsEnd = RoadUtils.CalculateRoadLaneCenters(road).Left;
		RightLaneOffsetsEnd = RoadUtils.CalculateRoadLaneCenters(road).Right;
		EndNode = (Node)road.ForwardNode;
		StartNode = (Node)road.Node;
		if (Last is Road road2)
		{
			LeftLaneOffsetsStart = RoadUtils.CalculateRoadLaneCenters(road2).Left;
			RightLaneOffsetsStart = RoadUtils.CalculateRoadLaneCenters(road2).Right;
		}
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
		if (side != Side.Left)
		{
			return RightLaneOffsetsEnd.Length;
		}
		return LeftLaneOffsetsEnd.Length;
	}

	public int GetTotalLaneCount()
	{
		return LeftLaneOffsetsEnd.Length + RightLaneOffsetsEnd.Length;
	}

	public int GetBestLaneFor(Vector3 Position, bool inverted = false, bool allowRetry = true)
	{
		float num = GetFactorForPoint(Position);
		if (inverted)
		{
			num = 1f - num;
		}
		int result = -1;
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
		return Road.InterpolateCurve(t);
	}

	public OrientedPoint? InterpolateDist(float dist)
	{
		if (dist < 0f || dist > Road.Length)
		{
			throw new ArgumentOutOfRangeException("dist", "dist must be between 0 and road length");
		}
		return Road.InterpolateCurveDist(dist);
	}

	public OrientedPoint InterpolateLane(float t, Side side, int laneIndex, float additionalOffset = 0f)
	{
		if (t < 0f || t > 1f)
		{
			throw new ArgumentOutOfRangeException("t", "t must be between 0 and 1");
		}
		if (side == Side.Left && (laneIndex < 0 || laneIndex >= LeftLaneOffsetsEnd.Length))
		{
			throw new ArgumentOutOfRangeException("laneIndex", $"laneIndex ({laneIndex}) must be between 0 and {LeftLaneOffsetsEnd.Length - 1} for left side");
		}
		if (side == Side.Right && (laneIndex < 0 || laneIndex >= RightLaneOffsetsEnd.Length))
		{
			throw new ArgumentOutOfRangeException("laneIndex", $"laneIndex ({laneIndex}) must be between 0 and {RightLaneOffsetsEnd.Length - 1} for right side");
		}
		float num = ((side == Side.Left) ? LeftLaneOffsetsEnd[laneIndex] : RightLaneOffsetsEnd[laneIndex]);
		float num2;
		if (side != Side.Left)
		{
			num2 = ((RightLaneOffsetsStart != null) ? RightLaneOffsetsStart[laneIndex] : num);
		}
		else
		{
			num2 = ((LeftLaneOffsetsStart != null) ? LeftLaneOffsetsStart[laneIndex] : num);
		}
		if (num != num2)
		{
			num = RoadUtils.Lerp(num2, num, t);
		}
		OrientedPoint result = Road.InterpolateCurve(t);
		Vector3 vector = Vector3.Normalize(Vector3.Transform(Vector3.UnitX, result.Rotation));
		result.Position += vector * (0f - (num + additionalOffset));
		return result;
	}

	public OrientedPoint InterpolateLane(float t, int laneIndex, float additionalOffset = 0f)
	{
		int num = LeftLaneOffsetsEnd.Length;
		if (laneIndex < 0 || laneIndex >= num + RightLaneOffsetsEnd.Length)
		{
			throw new ArgumentOutOfRangeException("laneIndex", $"laneIndex ({laneIndex}) must be between 0 and {num + RightLaneOffsetsEnd.Length - 1}");
		}
		if (laneIndex < num)
		{
			return InterpolateLane(t, Side.Left, laneIndex, additionalOffset);
		}
		return InterpolateLane(t, Side.Right, laneIndex - num, additionalOffset);
	}

	public OrientedPoint? InterpolateLaneDist(float dist, Side side, int laneIndex, float additionalOffset = 0f)
	{
		float t = DistanceToFactor(dist);
		return InterpolateLane(t, side, laneIndex, additionalOffset);
	}

	public OrientedPoint? InterpolateLaneDist(float dist, int laneIndex, float additionalOffset = 0f)
	{
		int num = LeftLaneOffsetsEnd.Length;
		if (laneIndex < 0 || laneIndex >= num + RightLaneOffsetsEnd.Length)
		{
			throw new ArgumentOutOfRangeException("laneIndex", $"laneIndex ({laneIndex}) must be between 0 and {num + RightLaneOffsetsEnd.Length - 1}");
		}
		if (laneIndex < num)
		{
			return InterpolateLaneDist(dist, Side.Left, laneIndex, additionalOffset);
		}
		return InterpolateLaneDist(dist, Side.Right, laneIndex - num, additionalOffset);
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
		float num = 0f;
		float num2 = float.MaxValue;
		Vector3 vector = Interpolate(0f).Position;
		for (int i = 0; i < 8; i++)
		{
			Vector3 position = Interpolate((float)(i + 1) * 0.125f).Position;
			Vector3 vector2 = position - vector;
			float num3 = Vector3.Dot(vector2, vector2);
			if (num3 > 0f)
			{
				float num4 = Math.Clamp(Vector3.Dot(point - vector, vector2) / num3, 0f, 1f);
				Vector3 value = vector + num4 * vector2;
				float num5 = Vector3.DistanceSquared(point, value);
				if (num5 < num2)
				{
					num2 = num5;
					num = ((float)i + num4) * 0.125f;
				}
			}
			vector = position;
		}
		float num6 = 0.125f;
		for (int j = 0; j < 4; j++)
		{
			float num7 = num6 * 0.25f;
			float num8 = Math.Clamp(num - num7, 0f, 1f);
			float num9 = Math.Clamp(num + num7, 0f, 1f);
			float num10 = Vector3.DistanceSquared(point, Interpolate(num8).Position);
			float num11 = Vector3.DistanceSquared(point, Interpolate(num).Position);
			float num12 = Vector3.DistanceSquared(point, Interpolate(num9).Position);
			if (num10 < num11 && num10 < num12)
			{
				num = num8;
			}
			else if (num12 < num11)
			{
				num = num9;
			}
			num6 *= 0.5f;
		}
		return num;
	}

	public float FactorToDistance(float factor)
	{
		return factor * Road.Length;
	}

	public float DistanceToFactor(float distance)
	{
		return distance / Road.Length;
	}
}
