using System.Numerics;

namespace ETS2LA.Shared;

public class KalmanFilter2D
{
	private KalmanFilter _filterX;

	private KalmanFilter _filterY;

	public KalmanFilter2D(float q = 0.01f, float r = 0.1f, float p = 1f)
	{
		_filterX = new KalmanFilter(q, r, p);
		_filterY = new KalmanFilter(q, r, p);
	}

	public Vector2 Update(Vector2 measurement)
	{
		float x = _filterX.Update(measurement.X);
		float y = _filterY.Update(measurement.Y);
		return new Vector2(x, y);
	}

	public void Reset()
	{
		_filterX.Reset();
		_filterY.Reset();
	}
}
