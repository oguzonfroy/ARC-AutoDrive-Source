using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ETS2LA.Game.PpdFiles;
using TruckLib;
using TruckLib.Models.Ppd;
using TruckLib.ScsMap;

namespace ETS2LA.Game.Data;

public class ParsedPrefab : IParsedItem
{
	public Prefab Prefab;

	public PrefabDescriptor? Descriptor;

	private Vector3 prefabStart;

	private Matrix4x4 rotationMatrix;

	public ParsedPrefab(Prefab prefab)
	{
		Prefab = prefab;
		Descriptor = (PrefabDescriptor)PpdFileHandler.Current.GetPpdFile(prefab.Model.ToString());
		prefabStart = prefab.Nodes[0].Position - Descriptor.Nodes[prefab.Origin].Position;
		Quaternion nodeRotation = MathEx.GetNodeRotation(Descriptor.Nodes[prefab.Origin].Direction);
		Quaternion quaternion = Quaternion.Normalize(prefab.Nodes[0].Rotation * Quaternion.Conjugate(nodeRotation));
		Vector3 position = prefab.Nodes[0].Position;
		rotationMatrix = Matrix4x4.CreateTranslation(-position) * Matrix4x4.CreateFromQuaternion(quaternion) * Matrix4x4.CreateTranslation(position);
	}

	public ControlNode GetControlNodeForNode(Node node)
	{
		int num = Prefab.Nodes.IndexOf(node) + Prefab.Origin;
		if (num >= Descriptor.Nodes.Count)
		{
			num -= Descriptor.Nodes.Count;
		}
		return Descriptor.Nodes[num];
	}

	public Node GetNodeForControlNode(ControlNode node)
	{
		int num = Descriptor.Nodes.IndexOf(node) - Prefab.Origin;
		if (num < 0)
		{
			num += Descriptor.Nodes.Count;
		}
		return (Node)Prefab.Nodes[num];
	}

	public Node GetNodeInCommon(ParsedPrefab other)
	{
		foreach (INode node in Prefab.Nodes)
		{
			if (other.Prefab.Nodes.Contains(node))
			{
				return (Node)node;
			}
		}
		throw new ArgumentException("No common node between the two prefabs");
	}

	public Node GetNodeInCommon(ParsedRoadList roadList)
	{
		foreach (INode node in Prefab.Nodes)
		{
			if (node.Uid == roadList.StartNode.Uid || node.Uid == roadList.EndNode.Uid)
			{
				return (Node)node;
			}
		}
		throw new ArgumentException("No common node between the prefab and the road list");
	}

	public Node GetNodeInCommon(ParsedRoad road)
	{
		foreach (INode node in Prefab.Nodes)
		{
			if (node.Uid == road.StartNode.Uid || node.Uid == road.EndNode.Uid)
			{
				return (Node)node;
			}
		}
		throw new ArgumentException("No common node between the prefab and the road");
	}

	public Node GetNodeMostInFront(Vector3 position, Quaternion rotation, List<Node>? ignoreNodes = null, bool inverted = false)
	{
		Vector3 vector = Vector3.Transform(Vector3.UnitX, rotation);
		Node node = null;
		float num = (inverted ? float.MinValue : float.MaxValue);
		foreach (INode node2 in Prefab.Nodes)
		{
			if (ignoreNodes == null || !ignoreNodes.Contains(node2))
			{
				Vector3 vector2 = node2.Position - position;
				float num2 = Math.Abs(Vector3.Dot(vector, vector2));
				if ((!inverted && num2 < num) || (inverted && num2 > num))
				{
					num = num2;
					node = (Node)node2;
				}
			}
		}
		if (node == null)
		{
			throw new ArgumentException("Prefab has no nodes");
		}
		return node;
	}

	private List<int> GetCurveIdsForControlNode(ControlNode node, Direction dir)
	{
		List<int> list = ((dir == Direction.Forward) ? node.OutputLines.ToList() : node.InputLines.ToList());
		list.RemoveAll((int id) => id == -1);
		return list;
	}

	private List<NavCurve> TraverseCurveUntilTarget(NavCurve start, NavCurve target)
	{
		if (start == target)
		{
			return new List<NavCurve> { start };
		}
		Queue<NavCurve> queue = new Queue<NavCurve>();
		Dictionary<NavCurve, NavCurve> dictionary = new Dictionary<NavCurve, NavCurve>();
		queue.Enqueue(start);
		dictionary[start] = null;
		bool flag = false;
		while (queue.Count > 0)
		{
			NavCurve navCurve = queue.Dequeue();
			if (navCurve == target)
			{
				flag = true;
				break;
			}
			foreach (int item in navCurve.PreviousLines.Concat(navCurve.NextLines).ToList())
			{
				NavCurve navCurve2 = Descriptor.NavCurves[item];
				if (!dictionary.ContainsKey(navCurve2))
				{
					dictionary[navCurve2] = navCurve;
					queue.Enqueue(navCurve2);
				}
			}
		}
		if (!flag)
		{
			return new List<NavCurve>();
		}
		List<NavCurve> list = new List<NavCurve>();
		for (NavCurve navCurve3 = target; navCurve3 != null; navCurve3 = dictionary[navCurve3])
		{
			list.Add(navCurve3);
		}
		list.Reverse();
		return list;
	}

	public (List<PrefabPath>, List<PrefabPath>) GetPathsFromNodeToNode(Node startNode, Node endNode, Vector3 startPosition)
	{
		ControlNode controlNodeForNode = GetControlNodeForNode(startNode);
		ControlNode controlNodeForNode2 = GetControlNodeForNode(endNode);
		List<int> curveIdsForControlNode = GetCurveIdsForControlNode(controlNodeForNode, Direction.Forward);
		List<int> curveIdsForControlNode2 = GetCurveIdsForControlNode(controlNodeForNode, Direction.Backward);
		int bestCurve = GetClosestCurve(startPosition, curveIdsForControlNode.Concat(curveIdsForControlNode2).ToList());
		Direction direction = ((!curveIdsForControlNode.Contains(bestCurve)) ? Direction.Backward : Direction.Forward);
		Direction dir = ((direction == Direction.Forward) ? Direction.Backward : Direction.Forward);
		List<int> source = ((direction == Direction.Forward) ? curveIdsForControlNode : curveIdsForControlNode2);
		List<int> curveIdsForControlNode3 = GetCurveIdsForControlNode(controlNodeForNode2, dir);
		List<NavCurve> list = source.Select((int id) => Descriptor.NavCurves[id]).ToList();
		List<NavCurve> list2 = curveIdsForControlNode3.Select((int id) => Descriptor.NavCurves[id]).ToList();
		List<PrefabPath> list3 = new List<PrefabPath>();
		foreach (NavCurve item in list)
		{
			foreach (NavCurve item2 in list2)
			{
				List<NavCurve> list4 = TraverseCurveUntilTarget(item, item2);
				if (list4.Count > 0 && list4.Last() == item2)
				{
					list3.Add(new PrefabPath(this, startNode, endNode, list4, direction, rotationMatrix, prefabStart));
				}
			}
		}
		List<PrefabPath> source2 = list3.Where((PrefabPath p) => p.Curves.First() == Descriptor.NavCurves[bestCurve]).ToList();
		List<PrefabPath> source3 = list3.Where((PrefabPath p) => p.Curves.First() != Descriptor.NavCurves[bestCurve]).ToList();
		source2 = source2.OrderBy((PrefabPath p) => p.Length).ToList();
		source3 = source3.OrderBy((PrefabPath p) => p.Length).ToList();
		return (source2, source3);
	}

	public int GetClosestCurve(Vector3 position, List<int> curveIds)
	{
		int result = -1;
		float num = float.MaxValue;
		foreach (int curveId in curveIds)
		{
			NavCurve navCurve = Descriptor.NavCurves[curveId];
			Vector3 value = Vector3.Transform(navCurve.StartPosition + prefabStart, rotationMatrix);
			Vector3 value2 = Vector3.Transform(navCurve.EndPosition + prefabStart, rotationMatrix);
			float val = Vector3.DistanceSquared(position, value);
			float val2 = Vector3.DistanceSquared(position, value2);
			float num2 = Math.Min(val, val2);
			if (num2 < num)
			{
				num = num2;
				result = curveId;
			}
		}
		return result;
	}
}
