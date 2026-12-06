using System.Numerics;

namespace ETS2LA.Shared;

public class KalmanFilter3D
{
	private KalmanFilter _filterX;

	private KalmanFilter _filterY;

	private KalmanFilter _filterZ;

	public KalmanFilter3D(float q = 0.01f, float r = 0.1f, float p = 1f)
	{
		_filterX = new KalmanFilter(q, r, p);
		_filterY = new KalmanFilter(q, r, p);
		_filterZ = new KalmanFilter(q, r, p);
	}

	public Vector3 Update(Vector3 measurement)
	{
		float x = _filterX.Update(measurement.X);
		float y = _filterY.Update(measurement.Y);
		float z = _filterZ.Update(measurement.Z);
		return new Vector3(x, y, z);
	}

	public void Reset()
	{
		_filterX.Reset();
		_filterY.Reset();
		_filterZ.Reset();
	}
}
