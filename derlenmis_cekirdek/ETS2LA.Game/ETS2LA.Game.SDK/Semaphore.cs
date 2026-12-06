using System.Numerics;

namespace ETS2LA.Game.SDK;

public class Semaphore
{
	public Vector3 position = Vector3.Zero;

	public float cx;

	public float cy;

	public Quaternion rotation = Quaternion.Identity;

	public SemaphoreType type;

	public float time_remaining;

	public int state;

	public int id;

	public Vector3 GetWorldCoordinates()
	{
		return position + new Vector3(cx, 0f, cy) * 512f;
	}

	public uint GetColor()
	{
		if (type == SemaphoreType.TRAFFICLIGHT)
		{
			return state switch
			{
				0 => 858993663u, 
				1 => 4288243455u, 
				2 => 4284901119u, 
				4 => 4288243455u, 
				8 => 2012116991u, 
				32 => 858993663u, 
				_ => 858993663u, 
			};
		}
		if (type == SemaphoreType.GATE)
		{
			return state switch
			{
				0 => 4288243455u, 
				1 => 4284901119u, 
				2 => 4288243455u, 
				3 => 2012116991u, 
				_ => 858993663u, 
			};
		}
		return 858993663u;
	}
}
