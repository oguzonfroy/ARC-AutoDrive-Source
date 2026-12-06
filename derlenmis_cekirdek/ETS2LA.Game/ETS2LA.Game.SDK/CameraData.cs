using System.Numerics;

namespace ETS2LA.Game.SDK;

public class CameraData
{
	public float fov;

	public Vector3 position = Vector3.Zero;

	public Vector3 truckPosition = Vector3.Zero;

	public short cx;

	public short cy;

	public Quaternion rotation = Quaternion.Identity;

	public Quaternion truckRotation = Quaternion.Identity;

	public Matrix4x4 projection;
}
