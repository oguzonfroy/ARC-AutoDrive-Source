using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ETS2LA.Game.Utils;
using TruckLib;
using TruckLib.Models.Ppd;
using TruckLib.ScsMap;

namespace ETS2LA.Game.Data;

public class PrefabPath
{
	public ParsedPrefab Prefab;

	public Node StartNode;

	public Node EndNode;

	public List<NavCurve> Curves;

	public float Length;

	public Direction CurveDirection;

	private Vector3 prefabStart;

	private Matrix4x4 rotationMatrix;

	public PrefabPath(ParsedPrefab prefab, Node startNode, Node endNode, List<NavCurve> curves, Direction dir, Matrix4x4 rotationMatrix, Vector3 prefabStart)
	{
		Prefab = prefab;
		StartNode = startNode;
		EndNode = endNode;
		Curves = curves;
		Length = curves.Sum((NavCurve c) => c.Length);
		CurveDirection = dir;
		this.prefabStart = prefabStart;
		this.rotationMatrix = rotationMatrix;
	}

	public List<ParsedSemaphore> GetSemaphores()
	{
		PrefabDescriptor descriptor = Prefab.Descriptor;
		if (descriptor == null)
		{
			return new List<ParsedSemaphore>();
		}
		if (descriptor.Semaphores == null)
		{
			return new List<ParsedSemaphore>();
		}
		if (descriptor.Semaphores.Count == 0)
		{
			return new List<ParsedSemaphore>();
		}
		List<ParsedSemaphore> list = new List<ParsedSemaphore>();
		foreach (NavCurve curve in Curves)
		{
			if (curve.SemaphoreId != -1)
			{
				Semaphore semaphore = descriptor.Semaphores.FirstOrDefault((Semaphore s) => s.SemaphoreId == curve.SemaphoreId);
				if (semaphore != null)
				{
					list.Add(new ParsedSemaphore(semaphore, curve, rotationMatrix, prefabStart));
				}
			}
		}
		return list;
	}

	public NavCurve? GetCurrentCurve(Vector3 point)
	{
		if (Length <= 0f)
		{
			return null;
		}
		float num = float.MaxValue;
		float num2 = 0f;
		NavCurve result = null;
		IEnumerable<NavCurve> enumerable = Curves;
		if (CurveDirection == Direction.Backward)
		{
			enumerable = enumerable.Reverse();
		}
		foreach (NavCurve item in enumerable)
		{
			Vector3 vector = Vector3.Transform(item.StartPosition + prefabStart, rotationMatrix);
			Vector3 vector2 = Vector3.Transform(item.EndPosition + prefabStart, rotationMatrix) - vector;
			float num3 = vector2.LengthSquared();
			float num4 = 0f;
			if (num3 > 0f)
			{
				num4 = Vector3.Dot(point - vector, vector2) / num3;
				num4 = Math.Clamp(num4, 0f, 1f);
			}
			Vector3 value = vector + vector2 * num4;
			float num5 = Vector3.DistanceSquared(point, value);
			if (num5 < num)
			{
				num = num5;
				result = item;
			}
			num2 += item.Length;
		}
		return result;
	}

	public NavCurve? GetNextCurve(NavCurve curve)
	{
		IEnumerable<NavCurve> source = Curves;
		if (CurveDirection == Direction.Backward)
		{
			source = source.Reverse();
		}
		int num = source.ToList().IndexOf(curve);
		if (num == -1 || num == source.Count() - 1)
		{
			return null;
		}
		return source.ElementAt(num + 1);
	}

	public NavCurve? GetPreviousCurve(NavCurve curve)
	{
		IEnumerable<NavCurve> source = Curves;
		if (CurveDirection == Direction.Backward)
		{
			source = source.Reverse();
		}
		int num = source.ToList().IndexOf(curve);
		if (num == -1 || num == 0)
		{
			return null;
		}
		return source.ElementAt(num - 1);
	}

	public OrientedPoint? InterpolateDist(float distance, float additionalOffset = 0f)
	{
		if (distance < 0f || distance > Length)
		{
			throw new ArgumentOutOfRangeException("distance", "distance must be between 0 and path length");
		}
		float num = ((CurveDirection == Direction.Forward) ? 0f : Length);
		IEnumerable<NavCurve> enumerable = Curves.AsEnumerable();
		if (CurveDirection == Direction.Backward)
		{
			enumerable = enumerable.Reverse();
		}
		foreach (NavCurve item in enumerable)
		{
			if ((CurveDirection == Direction.Forward && num + item.Length >= distance) || (CurveDirection == Direction.Backward && num - item.Length <= distance))
			{
				float num2 = ((CurveDirection == Direction.Forward) ? (distance - num) : (num - distance)) / item.Length;
				if (CurveDirection == Direction.Backward)
				{
					num2 = 1f - num2;
				}
				OrientedPoint value = PrefabUtils.InterpolateNavCurveOriented(item, num2);
				value.Position = Vector3.Transform(value.Position + prefabStart, rotationMatrix);
				value.Rotation = Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(rotationMatrix) * value.Rotation);
				if (additionalOffset != 0f)
				{
					Vector3 vector = Vector3.Normalize(Vector3.Transform(Vector3.UnitX, value.Rotation));
					value.Position -= vector * additionalOffset;
				}
				return value;
			}
			num = ((CurveDirection != Direction.Forward) ? (num - item.Length) : (num + item.Length));
		}
		return null;
	}

	public OrientedPoint? Interpolate(float t, float additionalOffset = 0f)
	{
		if (t < 0f || t > 1f)
		{
			throw new ArgumentOutOfRangeException("t", "t must be between 0 and 1");
		}
		return InterpolateDist(t * Length, additionalOffset);
	}

	public float GetFactorForPoint(Vector3 point)
	{
		if (Length <= 0f)
		{
			return 0f;
		}
		float num = float.MaxValue;
		float num2 = 0f;
		float num3 = 0f;
		IEnumerable<NavCurve> enumerable = Curves;
		if (CurveDirection == Direction.Backward)
		{
			enumerable = enumerable.Reverse();
		}
		foreach (NavCurve item in enumerable)
		{
			Vector3 vector = Vector3.Transform(item.StartPosition + prefabStart, rotationMatrix);
			Vector3 vector2 = Vector3.Transform(item.EndPosition + prefabStart, rotationMatrix) - vector;
			float num4 = vector2.LengthSquared();
			float num5 = 0f;
			if (num4 > 0f)
			{
				num5 = Vector3.Dot(point - vector, vector2) / num4;
				num5 = Math.Clamp(num5, 0f, 1f);
			}
			Vector3 value = vector + vector2 * num5;
			float num6 = Vector3.DistanceSquared(point, value);
			if (num6 < num)
			{
				num = num6;
				float num7 = ((CurveDirection == Direction.Backward) ? (1f - num5) : num5);
				num2 = num3 + num7 * item.Length;
			}
			num3 += item.Length;
		}
		float num8 = Math.Clamp(num2 / Length, 0f, 1f);
		if (CurveDirection == Direction.Backward)
		{
			num8 = 1f - num8;
		}
		return num8;
	}
}
