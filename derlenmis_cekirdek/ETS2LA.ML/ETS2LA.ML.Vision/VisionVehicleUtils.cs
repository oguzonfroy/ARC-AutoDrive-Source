using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ETS2LA.Game.SDK;
using ETS2LA.Game.Telemetry;
using TruckLib;

namespace ETS2LA.ML.Vision;

public static class VisionVehicleUtils
{
	public static List<Vector3> BuildVehicleGeometry(TrafficData? traffic, ParkedVehicleData? parked)
	{
		List<Vector3> list = new List<Vector3>();
		if (parked != null)
		{
			foreach (ParkedVehicle vehicle in parked.vehicles)
			{
				AddBox(list, vehicle.Position, vehicle.Rotation, vehicle.Size);
			}
		}
		if (traffic != null)
		{
			TrafficVehicle[] vehicles = traffic.vehicles;
			foreach (TrafficVehicle trafficVehicle in vehicles)
			{
				AddBox(list, trafficVehicle.Position, trafficVehicle.Rotation, trafficVehicle.Size);
				TrafficTrailer[] trailers = trafficVehicle.trailers;
				foreach (TrafficTrailer trafficTrailer in trailers)
				{
					AddBox(list, trafficTrailer.Position, trafficTrailer.Rotation, trafficTrailer.Size);
				}
			}
		}
		return list;
	}

	public static List<Vector3> BuildCurrentVehicleGeometry()
	{
		List<Vector3> list = new List<Vector3>();
		GameTelemetry.Current.ReadTrailerData = true;
		GameTelemetryData currentData = GameTelemetry.Current.GetCurrentData();
		if (currentData != null)
		{
			float num = currentData.truckPlacement.rotation.ToVector3().X * 360f;
			if (num < 0f)
			{
				num += 360f;
			}
			num = 360f - num;
			Quaternion rotation = Quaternion.CreateFromYawPitchRoll(num * (float)Math.PI / 180f, (0f - (float)currentData.truckPlacement.rotation.Y) * 360f * (float)Math.PI / 180f, (0f - (float)currentData.truckPlacement.rotation.Z) * 360f * (float)Math.PI / 180f);
			Vector3 vector = Vector3.Zero;
			Vector3 vector2 = Vector3.Zero;
			Vector3 vector3 = new Vector3(0.5f, 0.2f, 0.5f);
			Vector3[] truckWheelPositions = currentData.configVector.truckWheelPositions;
			for (int i = 0; i < truckWheelPositions.Length; i++)
			{
				Vector3 vector4 = truckWheelPositions[i];
				Vector3 value = new Vector3(vector4.X, vector4.Y, vector4.Z);
				vector = Vector3.Max(vector, value);
				vector2 = Vector3.Min(vector2, value);
			}
			AddBox(list, currentData.truckPlacement.coordinate.ToVector3(), rotation, vector - vector2 + vector3);
			TrailerInfo[] trailers = currentData.trailers;
			foreach (TrailerInfo trailerInfo in trailers)
			{
				if (!trailerInfo.comBool.attached)
				{
					continue;
				}
				Vector3 worldRotation = trailerInfo.comDouble.worldRotation;
				float num2 = worldRotation.X * 360f;
				if (num2 < 0f)
				{
					num2 += 360f;
				}
				num2 = 360f - num2;
				Quaternion rotation2 = Quaternion.CreateFromYawPitchRoll(num2 * (float)Math.PI / 180f, (0f - worldRotation.Y) * 360f * (float)Math.PI / 180f, (0f - worldRotation.Z) * 360f * (float)Math.PI / 180f);
				Vector3 vector5 = Vector3.Zero;
				Vector3 vector6 = Vector3.Zero;
				Vector3 vector7 = new Vector3(0.5f, 0.2f, 0.5f);
				foreach (Vector3 item in trailerInfo.comVector.wheelPositions.Concat(new _003C_003Ez__ReadOnlySingleElementList<Vector3>(trailerInfo.comVector.hookPosition)))
				{
					Vector3 value2 = new Vector3(item.X, item.Y, item.Z);
					vector5 = Vector3.Max(vector5, value2);
					vector6 = Vector3.Min(vector6, value2);
				}
				AddBox(list, trailerInfo.comDouble.worldPosition, rotation2, vector5 - vector6 + vector7);
			}
		}
		return list;
	}

	private static void AddBox(List<Vector3> vertices, Vector3 center, Quaternion rotation, Vector3 size)
	{
		Vector3 vector = size / 2f;
		Vector3[] array = new Vector3[8]
		{
			new Vector3(0f - vector.X, 0f - vector.Y, 0f - vector.Z),
			new Vector3(vector.X, 0f - vector.Y, 0f - vector.Z),
			new Vector3(vector.X, 0f - vector.Y, vector.Z),
			new Vector3(0f - vector.X, 0f - vector.Y, vector.Z),
			new Vector3(0f - vector.X, vector.Y, 0f - vector.Z),
			new Vector3(vector.X, vector.Y, 0f - vector.Z),
			new Vector3(vector.X, vector.Y, vector.Z),
			new Vector3(0f - vector.X, vector.Y, vector.Z)
		};
		Vector3 vector2 = rotation.ToEuler();
		vector2.Y = 0f - vector2.Y + (float)Math.PI;
		rotation = Quaternion.CreateFromYawPitchRoll(vector2.Y, vector2.X, vector2.Z);
		Matrix4x4 matrix = Matrix4x4.CreateFromQuaternion(rotation) * Matrix4x4.CreateTranslation(center);
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = Vector3.Transform(array[i], matrix);
		}
		int[] array2 = new int[36]
		{
			0, 1, 2, 0, 2, 3, 4, 6, 5, 4,
			7, 6, 0, 4, 5, 0, 5, 1, 1, 5,
			6, 1, 6, 2, 2, 6, 7, 2, 7, 3,
			3, 7, 4, 3, 4, 0
		};
		foreach (int num in array2)
		{
			vertices.Add(array[num]);
		}
	}
}
