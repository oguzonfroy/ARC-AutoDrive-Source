using System;
using System.Numerics;

namespace ETS2LA.Overlay.AR;

public struct ARCoordinate
{
	public float OffsetX;

	public float OffsetY;

	public float OffsetZ;

	public ARCoordinateCenter Center;

	public ARCoordinate(float offsetX, float offsetY, float offsetZ, ARCoordinateCenter center = ARCoordinateCenter.World)
	{
		OffsetX = offsetX;
		OffsetY = offsetY;
		OffsetZ = offsetZ;
		Center = center;
	}

	public ARCoordinate(Vector3 offset, ARCoordinateCenter center = ARCoordinateCenter.World)
	{
		OffsetX = offset.X;
		OffsetY = offset.Y;
		OffsetZ = offset.Z;
		Center = center;
	}

	public static implicit operator ARCoordinate(Vector3 offset)
	{
		return new ARCoordinate(offset);
	}

	public Vector3 OffsetToVector3()
	{
		return new Vector3(OffsetX, OffsetY, OffsetZ);
	}

	public static ARCoordinate operator +(ARCoordinate a, ARCoordinate b)
	{
		if (a.Center != b.Center)
		{
			throw new InvalidOperationException("Cannot add ARCoordinates with different centers.");
		}
		return new ARCoordinate(a.OffsetX + b.OffsetX, a.OffsetY + b.OffsetY, a.OffsetZ + b.OffsetZ, a.Center);
	}

	public static ARCoordinate operator -(ARCoordinate a, ARCoordinate b)
	{
		if (a.Center != b.Center)
		{
			throw new InvalidOperationException("Cannot subtract ARCoordinates with different centers.");
		}
		return new ARCoordinate(a.OffsetX - b.OffsetX, a.OffsetY - b.OffsetY, a.OffsetZ - b.OffsetZ, a.Center);
	}

	public static ARCoordinate operator *(ARCoordinate a, float scalar)
	{
		return new ARCoordinate(a.OffsetX * scalar, a.OffsetY * scalar, a.OffsetZ * scalar, a.Center);
	}

	public static ARCoordinate operator *(float scalar, ARCoordinate a)
	{
		return new ARCoordinate(a.OffsetX * scalar, a.OffsetY * scalar, a.OffsetZ * scalar, a.Center);
	}

	public static ARCoordinate InDirection(Quaternion rotation, float distance, ARCoordinateCenter center = ARCoordinateCenter.World)
	{
		return new ARCoordinate(Vector3.Transform(Vector3.UnitZ, rotation) * distance, center);
	}

	public static ARCoordinate FromAngles(float yaw, float pitch, float roll, float distance, ARCoordinateCenter center = ARCoordinateCenter.World)
	{
		return InDirection(Quaternion.CreateFromYawPitchRoll(yaw, pitch, roll), distance, center);
	}
}
