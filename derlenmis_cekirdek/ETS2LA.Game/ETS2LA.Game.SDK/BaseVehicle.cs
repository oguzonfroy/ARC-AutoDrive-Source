using System;
using System.Collections.Generic;
using System.Numerics;
using TruckLib;

namespace ETS2LA.Game.SDK;

public class BaseVehicle
{
	public Vector3 Position { get; set; }

	public Quaternion Rotation { get; set; }

	public Vector3 Size { get; set; }

	public List<Vector3> GetCornersOnGround()
	{
		List<Vector3> list = new List<Vector3>();
		Vector3 vector = Size / 2f;
		list.Add(Position + new Vector3(0f - vector.X, 0f - vector.Y, 0f - vector.Z));
		list.Add(Position + new Vector3(vector.X, 0f - vector.Y, 0f - vector.Z));
		list.Add(Position + new Vector3(vector.X, 0f - vector.Y, vector.Z));
		list.Add(Position + new Vector3(0f - vector.X, 0f - vector.Y, vector.Z));
		Vector3 vector2 = Quaternion.Conjugate(Rotation).ToEuler();
		Quaternion rotation = Quaternion.CreateFromYawPitchRoll(0f - vector2.Y + (float)Math.PI, 0f - vector2.Z + (float)Math.PI, 0f - vector2.X);
		for (int i = 0; i < list.Count; i++)
		{
			list[i] = Vector3.Transform(list[i] - Position, rotation) + Position;
		}
		return list;
	}
}
