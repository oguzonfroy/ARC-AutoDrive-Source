using System;
using System.Numerics;
using ETS2LA.Game.SDK;
using ETS2LA.ML.Vision;
using ETS2LA.Overlay.AR;
using TruckLib;

namespace ETS2LA.Overlay.Window;

public class VisionCamerasARRenderer
{
	private Vector3 Unproject(Vector3 ndc, Matrix4x4 invViewProj)
	{
		Vector4 vector = Vector4.Transform(new Vector4(ndc, 1f), invViewProj);
		return new Vector3(vector.X, vector.Y, vector.Z) / vector.W;
	}

	public void Register()
	{
		OverlayHandler.Current.AR.RegisterRenderCallback(new ARRenderCallback
		{
			Definition = new ARRendererDefinition
			{
				Name = "Vision Cameras",
				Alpha = 1f
			},
			Render3D = () =>
			{
				if (VisionHandler.Current.gl == null)
				{
					return;
				}
				ARRenderer AR = OverlayHandler.Current.AR;
				Quaternion truckRotation = CameraProvider.Current.GetCurrentData().truckRotation;
				Vector3 vector = truckRotation.ToEuler();
				vector.Y = 0f - vector.Y;
				truckRotation = Quaternion.CreateFromYawPitchRoll(vector.Y, vector.X, vector.Z);
				foreach (VirtualCamera camera in VisionHandler.Current.Cameras)
				{
					Vector3 positionOffset = camera.PositionOffset;
					positionOffset.X *= -1f;
					positionOffset.Z *= -1f;
					Vector3 vector2 = Vector3.Transform(positionOffset, truckRotation);
					AR.Draw3DCircle(new ARCoordinate(vector2, ARCoordinateCenter.Truck), 2f, uint.MaxValue);
					AR.Draw3DText(new ARCoordinate(vector2, ARCoordinateCenter.Truck), camera.Name, uint.MaxValue, -0.1f);
					Quaternion rotation = camera.Rotation;
					Vector3 vector3 = rotation.ToEuler();
					rotation = Quaternion.CreateFromYawPitchRoll(vector3.Y, 0f - vector3.X, vector3.Z);
					rotation = truckRotation * rotation;
					Vector3 vector4 = Vector3.Normalize(Vector3.Transform(Vector3.UnitZ, rotation));
					Vector3 vector5 = Vector3.Normalize(Vector3.Transform(Vector3.UnitX, rotation));
					Vector3 vector6 = Vector3.Normalize(Vector3.Transform(Vector3.UnitY, rotation));
					float num = 0.1f;
					float num2 = 1f;
					float num3 = (float)camera.Width / (float)camera.Height;
					float num4 = MathF.Tan((float)Math.PI / 180f * camera.FieldOfView * 0.5f);
					float num5 = num * num4;
					float num6 = num5 * num3;
					float num7 = num2 * num4;
					float num8 = num7 * num3;
					Vector3 vector7 = vector2 + vector4 * num;
					Vector3 vector8 = vector2 + vector4 * num2;
					Vector3 vector9 = vector7 + vector6 * num5 - vector5 * num6;
					Vector3 vector10 = vector7 + vector6 * num5 + vector5 * num6;
					Vector3 vector11 = vector7 - vector6 * num5 + vector5 * num6;
					Vector3 vector12 = vector7 - vector6 * num5 - vector5 * num6;
					Vector3 vector13 = vector8 + vector6 * num7 - vector5 * num8;
					Vector3 vector14 = vector8 + vector6 * num7 + vector5 * num8;
					Vector3 vector15 = vector8 - vector6 * num7 + vector5 * num8;
					Vector3 vector16 = vector8 - vector6 * num7 - vector5 * num8;
					Edge(vector9, vector10);
					Edge(vector10, vector11);
					Edge(vector11, vector12);
					Edge(vector12, vector9);
					Edge(vector13, vector14);
					Edge(vector14, vector15);
					Edge(vector15, vector16);
					Edge(vector16, vector13);
					Edge(vector9, vector13);
					Edge(vector10, vector14);
					Edge(vector11, vector15);
					Edge(vector12, vector16);
				}
				void Edge(Vector3 a, Vector3 b)
				{
					AR.Draw3DLine(new ARCoordinate(a, ARCoordinateCenter.Truck), new ARCoordinate(b, ARCoordinateCenter.Truck), 4278255496u);
				}
			}
		});
	}
}
