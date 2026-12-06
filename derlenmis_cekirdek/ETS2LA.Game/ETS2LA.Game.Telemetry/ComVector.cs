using System.Numerics;

namespace ETS2LA.Game.Telemetry;

public class ComVector
{
	public Vector3 linearVelocity = Vector3.Zero;

	public Vector3 angularVelocity = Vector3.Zero;

	public Vector3 linearAcceleration = Vector3.Zero;

	public Vector3 angularAcceleration = Vector3.Zero;

	public Vector3 hookPosition = Vector3.Zero;

	public Vector3[] wheelPositions = new Vector3[16];
}
