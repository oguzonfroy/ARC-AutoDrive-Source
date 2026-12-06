using System;
using System.Numerics;
using ETS2LA.Shared;

namespace ETS2LA.Game.SDK;

public class TrafficVehicle : BaseVehicle
{
	public float speed;

	public float acceleration;

	public short trailer_count;

	public short id;

	public bool isTMP;

	public bool isTrailer;

	public TrafficTrailer[] trailers = Array.Empty<TrafficTrailer>();

	public KalmanFilter speedFilter = new KalmanFilter(0.008f, 0.4f);

	public Vector3 lastPosition = Vector3.Zero;

	public float lastUpdateTime;
}
