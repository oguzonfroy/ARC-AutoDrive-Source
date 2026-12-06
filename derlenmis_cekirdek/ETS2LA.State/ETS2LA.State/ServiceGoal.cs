using System;
using System.Collections.Generic;
using System.Numerics;

namespace ETS2LA.State;

public sealed class ServiceGoal
{
	public int Kind { get; init; }

	public IReadOnlyList<ulong> Order { get; init; } = Array.Empty<ulong>();

	public HashSet<ulong> Route { get; init; } = new HashSet<ulong>();

	public IReadOnlyList<Vector3> Points { get; init; } = Array.Empty<Vector3>();

	public Vector3 Spot { get; init; }

	public ulong Prefab { get; init; }

	public ulong Entry { get; init; }

	public ulong Exit { get; init; }

	public Vector3 EntryAt { get; init; }

	public float Cost { get; init; }
}
