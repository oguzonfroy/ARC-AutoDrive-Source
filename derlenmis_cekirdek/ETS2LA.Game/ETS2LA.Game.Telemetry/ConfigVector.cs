using System.Numerics;

namespace ETS2LA.Game.Telemetry;

public class ConfigVector
{
	public Vector3 cabinPosition = Vector3.Zero;

	public Vector3 headPosition = Vector3.Zero;

	public Vector3 truckHookPosition = Vector3.Zero;

	public Vector3[] truckWheelPositions = new Vector3[16];
}
