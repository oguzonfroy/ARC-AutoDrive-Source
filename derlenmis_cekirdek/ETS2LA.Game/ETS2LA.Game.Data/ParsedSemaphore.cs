using System.Numerics;
using TruckLib;
using TruckLib.Models.Ppd;

namespace ETS2LA.Game.Data;

public class ParsedSemaphore
{
	public Semaphore Semaphore;

	public NavCurve Curve;

	private Vector3 prefabStart;

	private Matrix4x4 rotationMatrix;

	public ParsedSemaphore(Semaphore semaphore, NavCurve curve, Matrix4x4 rotationMatrix, Vector3 prefabStart)
	{
		Semaphore = semaphore;
		Curve = curve;
		this.rotationMatrix = rotationMatrix;
		this.prefabStart = prefabStart;
	}

	public OrientedPoint GetCurveStartWorldCoordinates()
	{
		OrientedPoint result = new OrientedPoint(Curve.StartPosition, Curve.StartRotation);
		result.Position = Vector3.Transform(result.Position + prefabStart, rotationMatrix);
		result.Rotation = Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(rotationMatrix) * result.Rotation);
		return result;
	}

	public OrientedPoint GetCurveEndWorldCoordinates()
	{
		OrientedPoint result = new OrientedPoint(Curve.EndPosition, Curve.EndRotation);
		result.Position = Vector3.Transform(result.Position + prefabStart, rotationMatrix);
		result.Rotation = Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(rotationMatrix) * result.Rotation);
		return result;
	}

	public OrientedPoint GetWorldOrientedPoint()
	{
		OrientedPoint result = new OrientedPoint(Semaphore.Position, Semaphore.Rotation);
		result.Position = Vector3.Transform(result.Position + prefabStart, rotationMatrix);
		result.Rotation = Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(rotationMatrix) * result.Rotation);
		return result;
	}
}
