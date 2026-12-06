using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using ETS2LA.Game.SDK;
using ETS2LA.Logging;
using ETS2LA.State;
using Hexa.NET.OpenGL;
using TruckLib;
using TruckLib.ScsMap;

namespace ETS2LA.ML.Vision;

public class VisionHandler
{
	private static readonly Lazy<VisionHandler> _instance = new Lazy<VisionHandler>(() => new VisionHandler());

	public GL? gl;

	private int viewDistance = 300;

	private float nodeUpdateInterval = 5f;

	private IReadOnlyList<Node> nearbyNodes = new List<Node>();

	private List<Vector3> roadGeometryBuffer = new List<Vector3>();

	private SolidColor? solidColor;

	private RoadMesh? roadMesh;

	private VehicleMesh? trafficMesh;

	private VehicleMesh? vehicleMesh;

	private bool shutdown;

	public static VisionHandler Current => _instance.Value;

	public List<VirtualCamera> Cameras { get; private set; } = new List<VirtualCamera>();

	public bool Initialized => gl != null;

	public void Initialize(GL gl)
	{
		this.gl = gl;
		gl.DepthMask(flag: true);
		AddCamera("Front", 480, 480, Quaternion.CreateFromAxisAngle(Vector3.UnitX, (float)Math.PI / 10f), new Vector3(0f, -1f, 3f));
		AddCamera("Top", 240, 480, Quaternion.CreateFromAxisAngle(Vector3.UnitX, (float)Math.PI / 2f), new Vector3(0f, -900f, 0f), 14f);
		solidColor = new SolidColor(gl);
		roadMesh = new RoadMesh(gl);
		trafficMesh = new VehicleMesh(gl);
		vehicleMesh = new VehicleMesh(gl);
		Task.Run(() =>
		{
			while (!shutdown)
			{
				UpdateNearbyNodes();
				Thread.Sleep((int)(nodeUpdateInterval * 1000f));
			}
		});
	}

	private void UpdateNearbyNodes()
	{
		CameraData currentData = CameraProvider.Current.GetCurrentData();
		if (currentData != null)
		{
			Vector3 truckPosition = currentData.truckPosition;
			double minX = truckPosition.X - (float)viewDistance;
			double maxX = truckPosition.X + (float)viewDistance;
			double minZ = truckPosition.Z - (float)viewDistance;
			double maxZ = truckPosition.Z + (float)viewDistance;
			nearbyNodes = ApplicationState.Current.RunningGame?.GetMapData()?.Nodes.Within(minX, minZ, maxX, maxZ) ?? new List<Node>();
			roadGeometryBuffer = VisionRoadUtils.BuildRoadGeometry(nearbyNodes.ToArray());
		}
	}

	public void Render()
	{
		CameraData currentData = CameraProvider.Current.GetCurrentData();
		if (gl == null || currentData == null)
		{
			return;
		}
		Vector3 truckPosition = currentData.truckPosition;
		Quaternion truckRotation = currentData.truckRotation;
		Vector3 vector = truckRotation.ToEuler();
		vector.Y = 0f - vector.Y - (float)Math.PI;
		truckRotation = Quaternion.CreateFromYawPitchRoll(vector.Y, vector.X, vector.Z);
		Vector3[] array = new Vector3[roadGeometryBuffer.Count + 1];
		for (int i = 0; i < roadGeometryBuffer.Count; i++)
		{
			try
			{
				array[i] = roadGeometryBuffer[i] - truckPosition;
			}
			catch
			{
			}
		}
		roadMesh?.UpdateVertices(array);
		List<Vector3> list = VisionVehicleUtils.BuildVehicleGeometry(TrafficProvider.Current.GetCurrentTrafficData(), ParkedVehiclesProvider.Current.GetCurrentParkedVehicleData());
		for (int j = 0; j < list.Count; j++)
		{
			list[j] -= truckPosition;
		}
		trafficMesh?.UpdateVertices(list);
		List<Vector3> list2 = VisionVehicleUtils.BuildCurrentVehicleGeometry();
		for (int k = 0; k < list2.Count; k++)
		{
			list2[k] -= truckPosition;
		}
		vehicleMesh?.UpdateVertices(list2);
		solidColor?.Use();
		foreach (VirtualCamera camera in Cameras)
		{
			camera.BeginRender();
			solidColor?.SetViewProjection(camera.GetViewProjectionMatrix(Vector3.Zero, truckRotation));
			solidColor?.SetColor(new Vector4(0f, 1f, 0f, 1f));
			roadMesh?.Draw();
			solidColor?.SetColor(new Vector4(1f, 0f, 0f, 1f));
			trafficMesh?.Draw();
			solidColor?.SetColor(new Vector4(0f, 0f, 1f, 1f));
			vehicleMesh?.Draw();
			camera.EndRender();
		}
		solidColor?.End();
	}

	public void AddCamera(string name, int width, int height, Quaternion? rotation = null, Vector3? offset = null, float fieldOfView = 90f)
	{
		if (gl == null)
		{
			Logger.Error("VisionHandler: Cannot add camera, GL context is not initialized.", "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.ML\\Vision\\Vision.cs", 153);
		}
		else
		{
			Cameras.Add(new VirtualCamera(name, width, height, gl, rotation ?? Quaternion.Identity, offset ?? Vector3.Zero, fieldOfView));
		}
	}

	public void Shutdown()
	{
		shutdown = true;
	}
}
