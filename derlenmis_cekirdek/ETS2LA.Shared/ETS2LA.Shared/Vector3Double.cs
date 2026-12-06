using System.Numerics;

namespace ETS2LA.Shared;

public class Vector3Double
{
	public double X;

	public double Y;

	public double Z;

	public static Vector3Double Zero => new Vector3Double(0.0, 0.0, 0.0);

	public static Vector3Double One => new Vector3Double(1.0, 1.0, 1.0);

	public Vector3Double(double x, double y, double z)
	{
		X = x;
		Y = y;
		Z = z;
	}

	public override string ToString()
	{
		return $"({X}, {Y}, {Z})";
	}

	public double[] ToArray()
	{
		return new double[3] { X, Y, Z };
	}

	public Vector3 ToVector3()
	{
		return new Vector3((float)X, (float)Y, (float)Z);
	}

	public static Vector3Double operator -(Vector3Double a, Vector3Double b)
	{
		return new Vector3Double(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
	}

	public static Vector3Double operator +(Vector3Double a, Vector3Double b)
	{
		return new Vector3Double(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
	}

	public static Vector3Double operator *(Vector3Double a, double b)
	{
		return new Vector3Double(a.X * b, a.Y * b, a.Z * b);
	}

	public static Vector3Double operator /(Vector3Double a, double b)
	{
		return new Vector3Double(a.X / b, a.Y / b, a.Z / b);
	}
}
