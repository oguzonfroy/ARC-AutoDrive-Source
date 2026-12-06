using System.Numerics;

namespace ETS2LA.Game.Telemetry;

public class TruckVector
{
	public Vector3 linearVelocityAcceleration = Vector3.Zero;

	public Vector3 angularVelocityAcceleration = Vector3.Zero;

	public Vector3 acceleration = Vector3.Zero;

	public Vector3 angularRotationAcceleration = Vector3.Zero;

	public Vector3 cabinAngularVelocity = Vector3.Zero;

	public Vector3 cabinAngularAcceleration = Vector3.Zero;
}
