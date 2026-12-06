namespace ETS2LA.Shared;

public class KalmanFilter
{
	private float _q;

	private float _r;

	private float _p;

	private float _x;

	private bool _isInitialized;

	public KalmanFilter(float q = 0.01f, float r = 0.1f, float p = 1f)
	{
		_q = q;
		_r = r;
		_p = p;
		_isInitialized = false;
	}

	public float Update(float measurement)
	{
		if (!_isInitialized)
		{
			_x = measurement;
			_isInitialized = true;
			return _x;
		}
		_p += _q;
		float num = _p / (_p + _r);
		_x += num * (measurement - _x);
		_p = (1f - num) * _p;
		return _x;
	}

	public void Reset()
	{
		_isInitialized = false;
	}
}
