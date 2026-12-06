using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ETS2LA.Game;
using ETS2LA.Game.Data;
using ETS2LA.Game.SDK;
using ETS2LA.Logging;
using TruckLib.ScsMap;

namespace ETS2LA.Overlay.AR;

public class DriveHud
{
	private const float PathLength = 120f;

	private const float PathStep = 5f;

	private const float MaxLaneDistance = 6f;

	private const float LeadTolerance = 3f;

	private const float LabelDistance = 150f;

	private const float LabelSideDistance = 15f;

	private const uint LeadColor = 951974143u;

	private const uint OtherColor = 2810968831u;

	private readonly Dictionary<Road, ParsedRoad> parsedRoads = new Dictionary<Road, ParsedRoad>();

	private List<Road>? roads;

	private MapData? roadsMap;

	private List<Vector3> path = new List<Vector3>();

	private Vector3 lastPosition;

	private Vector3 heading;

	private DateTime nextPathUpdate = DateTime.MinValue;

	private DateTime nextDiagnostic = DateTime.MinValue;

	private bool errorLogged;

	public void Register()
	{
		OverlayHandler.Current.AR.RegisterRenderCallback(new ARRenderCallback
		{
			Definition = new ARRendererDefinition
			{
				Name = "ARC Drive HUD",
				Alpha = 1f
			},
			Render3D = Render
		});
	}

	private void Render()
	{
		if (!OverlaySettingsHandler.Current.GetSettings().ShowDriveHud)
		{
			return;
		}
		try
		{
			Vector3 truckPosition = CameraProvider.Current.GetCurrentData().truckPosition;
			UpdateHeading(truckPosition);
			if (!(heading == Vector3.Zero))
			{
				if (DateTime.UtcNow >= nextPathUpdate)
				{
					nextPathUpdate = DateTime.UtcNow.AddMilliseconds(200.0);
					path = BuildPath(truckPosition);
				}
				DrawVehicles(truckPosition);
			}
		}
		catch (Exception value)
		{
			if (!errorLogged)
			{
				errorLogged = true;
				Logger.Error($"ARC Drive HUD: {value}", "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Overlay\\AR\\DriveHud.cs", 69);
			}
		}
	}

	private void UpdateHeading(Vector3 truck)
	{
		Vector3 value = truck - lastPosition;
		value.Y = 0f;
		if (!(value.Length() < 0.5f))
		{
			lastPosition = truck;
			if (value.Length() < 50f)
			{
				heading = Vector3.Normalize(value);
			}
		}
	}

	private ParsedRoad Parsed(Road road)
	{
		if (!parsedRoads.TryGetValue(road, out var value))
		{
			return parsedRoads[road] = new ParsedRoad(road);
		}
		return value;
	}

	private List<Road>? GetRoads()
	{
		MapData mapData = (from i in GameHandler.Current.Installations
			where i.IsParsed
			select i.GetMapData()).FirstOrDefault((MapData m) => m != null);
		if (mapData == null)
		{
			return null;
		}
		if (mapData != roadsMap)
		{
			roads = mapData.MapItems.Values.OfType<Road>().ToList();
			roadsMap = mapData;
			parsedRoads.Clear();
		}
		return roads;
	}

	private List<Vector3> BuildPath(Vector3 truck)
	{
		List<Vector3> list = new List<Vector3>();
		List<Road> list2 = GetRoads();
		if (list2 == null)
		{
			return list;
		}
		ParsedRoad parsedRoad = null;
		float num = 0f;
		float num2 = 6f;
		Side side = Side.Right;
		int num3 = 0;
		foreach (Road item in list2)
		{
			if (Vector3.Distance((item.Node.Position + item.ForwardNode.Position) / 2f, truck) > item.Length / 2f + 6f)
			{
				continue;
			}
			ParsedRoad parsedRoad2 = Parsed(item);
			float factorForPoint = parsedRoad2.GetFactorForPoint(truck);
			int bestLaneFor = parsedRoad2.GetBestLaneFor(truck, inverted: false, allowRetry: true);
			if (bestLaneFor == 0)
			{
				continue;
			}
			Side side2 = ((bestLaneFor >= 0) ? Side.Right : Side.Left);
			int num4 = Math.Abs(bestLaneFor) - 1;
			if (num4 < parsedRoad2.GetLaneCount(side2))
			{
				float num5 = Vector3.Distance(parsedRoad2.InterpolateLane(factorForPoint, side2, num4).Position, truck);
				if (num5 < num2)
				{
					num3 = num4;
					side = side2;
					num = factorForPoint;
					parsedRoad = parsedRoad2;
					num2 = num5;
				}
			}
		}
		if (parsedRoad == null)
		{
			return list;
		}
		bool flag = Vector3.Dot(parsedRoad.Road.ForwardNode.Position - parsedRoad.Road.Node.Position, heading) > 0f;
		float num6 = 0f;
		while (num6 < 120f)
		{
			float num7 = Math.Max(parsedRoad.Road.Length, 1f);
			list.Add(parsedRoad.InterpolateLane(Math.Clamp(num, 0f, 1f), side, num3).Position);
			num6 += 5f;
			num += (float)(flag ? 1 : (-1)) * 5f / num7;
			if (!(num >= 0f) || !(num <= 1f))
			{
				Road road = (flag ? (parsedRoad.Road.ForwardItem as Road) : (parsedRoad.Road.BackwardItem as Road));
				if (road == null || (flag ? road.Node : road.ForwardNode) != (flag ? parsedRoad.Road.ForwardNode : parsedRoad.Road.Node))
				{
					break;
				}
				parsedRoad = Parsed(road);
				if (num3 >= parsedRoad.GetLaneCount(side))
				{
					break;
				}
				num = ((!flag) ? 1 : 0);
			}
		}
		return list;
	}

	private bool IsInLane(TrafficVehicle vehicle, Vector3 toVehicle, float ahead)
	{
		if (path.Count <= 1)
		{
			return (toVehicle - heading * ahead).Length() < 3f;
		}
		return path.Any((Vector3 p) => Vector3.Distance(new Vector3(p.X, vehicle.Position.Y, p.Z), vehicle.Position) < 3f);
	}

	private void DrawVehicles(Vector3 truck)
	{
		TrafficVehicle[] array = TrafficProvider.Current.GetCurrentTrafficData()?.vehicles;
		if (array == null)
		{
			return;
		}
		ARRenderer aR = OverlayHandler.Current.AR;
		TrafficVehicle trafficVehicle = null;
		float num = float.MaxValue;
		int num2 = 0;
		float num3 = float.MaxValue;
		float num4 = 0f;
		TrafficVehicle[] array2 = array;
		foreach (TrafficVehicle trafficVehicle2 in array2)
		{
			if (trafficVehicle2.Position == Vector3.Zero || trafficVehicle2.isTrailer)
			{
				continue;
			}
			Vector3 vector = trafficVehicle2.Position - truck;
			vector.Y = 0f;
			if (vector.Length() < num3)
			{
				float num5 = vector.Length();
				num4 = trafficVehicle2.speed;
				num3 = num5;
			}
			float num6 = Vector3.Dot(vector, heading);
			if (!(num6 < 3f) && !(num6 > 150f) && !((vector - heading * num6).Length() > 15f))
			{
				num2++;
				bool flag = IsInLane(trafficVehicle2, vector, num6);
				if (flag && num6 < num)
				{
					num = num6;
					trafficVehicle = trafficVehicle2;
				}
				aR.Draw3DText(new ARCoordinate(trafficVehicle2.Position + new Vector3(0f, trafficVehicle2.Size.Y / 2f + 0.5f, 0f)), $"{trafficVehicle2.speed * 3.6f:0} km/sa\n{num6:0} m", uint.MaxValue, 0.5f, 1f, 252385996u, flag ? 951974143u : 2810968831u, 1f, 8f, 5f, 6f);
			}
		}
		if (trafficVehicle != null)
		{
			aR.Draw3DPolygon((from c in trafficVehicle.GetCornersOnGround()
				select new ARCoordinate(c)).ToArray(), 951974143u, filled: false, 2f);
		}
		if (!(DateTime.UtcNow < nextDiagnostic))
		{
			nextDiagnostic = DateTime.UtcNow.AddSeconds(15.0);
			Logger.Info($"ARC Drive HUD: {array.Count((TrafficVehicle v) => v.Position != Vector3.Zero)} araç, {array.Count((TrafficVehicle v) => v.isTMP)} TMP, en yakın {num3:0} m {num4 * 3.6f:0} km/sa, yazılan {num2}, şerit {path.Count} nokta, öndeki {((trafficVehicle == null) ? "yok" : $"{num:0} m")}", "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Overlay\\AR\\DriveHud.cs", 206);
		}
	}
}
