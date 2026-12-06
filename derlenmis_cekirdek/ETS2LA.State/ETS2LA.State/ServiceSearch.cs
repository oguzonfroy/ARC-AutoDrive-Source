using System.Numerics;

namespace ETS2LA.State;

public sealed class ServiceSearch
{
	public volatile bool Done;

	public ServiceGoal? Result;

	public string Note = "";

	public int Kind { get; init; }

	public Vector3 Truck { get; init; }

	public double Heading { get; init; }

	public float MaxCost { get; init; }
}
