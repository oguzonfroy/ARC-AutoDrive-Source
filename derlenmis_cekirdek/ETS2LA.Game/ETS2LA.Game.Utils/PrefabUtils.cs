using System.Collections.Generic;
using System.IO;
using System.Numerics;
using TruckLib;
using TruckLib.Models.Ppd;
using TruckLib.ScsMap;

namespace ETS2LA.Game.Utils;

public static class PrefabUtils
{
	public class FakeNode : INode, IMapObject, IBinarySerializable
	{
		public ulong Uid { get; set; }

		public byte BackwardCountry { get; set; }

		public IMapObject BackwardItem { get; set; }

		public byte ForwardCountry { get; set; }

		public IMapObject ForwardItem { get; set; }

		public bool FreeRotation { get; set; }

		public bool IsCountryBorder { get; set; }

		public bool IsRed { get; set; }

		public bool Locked { get; set; }

		public Vector3 Position { get; set; }

		public Quaternion Rotation { get; set; }

		public IItemContainer Parent { get; set; }

		public bool IsCurveLocator { get; set; }

		public bool PlayerVehicleTypeChange { get; set; }

		public bool FwdTruck { get; set; }

		public bool FwdBus { get; set; }

		public bool FwdCar { get; set; }

		public bool BwdTruck { get; set; }

		public bool BwdBus { get; set; }

		public bool BwdCar { get; set; }

		public bool IsOrphaned()
		{
			return false;
		}

		public void Move(Vector3 newPos)
		{
		}

		public void Translate(Vector3 translation)
		{
		}

		public void Merge(INode n2)
		{
		}

		public INode Split()
		{
			return this;
		}

		public new string ToString()
		{
			return "";
		}

		public void UpdateItemReferences(Dictionary<ulong, MapItem> allItems)
		{
		}

		public void Deserialize(BinaryReader r, uint? version = null)
		{
		}

		public void Serialize(BinaryWriter w)
		{
		}

		public FakeNode(Vector3 position, Quaternion rotation)
		{
			Position = position;
			Rotation = rotation;
			BackwardItem = new Node();
			ForwardItem = new Node();
		}
	}

	public static Vector3 InterpolateNavCurve(NavCurve curve, float t)
	{
		FakeNode start = new FakeNode(curve.StartPosition, curve.StartRotation);
		FakeNode end = new FakeNode(curve.EndPosition, curve.EndRotation);
		return HermiteSpline.InterpolatePolyline(start, end, t);
	}

	public static OrientedPoint InterpolateNavCurveOriented(NavCurve curve, float t)
	{
		FakeNode start = new FakeNode(curve.StartPosition, curve.StartRotation);
		FakeNode end = new FakeNode(curve.EndPosition, curve.EndRotation);
		Vector3 position = HermiteSpline.InterpolatePolyline(start, end, t);
		Quaternion nodeRotation = MathEx.GetNodeRotation(HermiteSpline.DerivativePolyline(start, end, t));
		return new OrientedPoint(position, nodeRotation);
	}
}
