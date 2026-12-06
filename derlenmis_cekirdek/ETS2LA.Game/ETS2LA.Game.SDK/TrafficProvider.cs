using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Numerics;
using System.Threading;
using ETS2LA.Backend.Events;
using ETS2LA.Logging;
using ETS2LA.Shared;
using ETS2LA.Translations;

namespace ETS2LA.Game.SDK;

public class TrafficProvider
{
	private static readonly Lazy<TrafficProvider> _instance = new Lazy<TrafficProvider>(() => new TrafficProvider());

	private float SpeedUpdateRateInTMP = 0.1f;

	public string EventString = "ETS2LA.Game.SDK.Traffic.Data";

	private MemoryReader _reader;

	private TrafficData? _currentData = new TrafficData();

	private TrafficVehicle[] _lastVehicles = Array.Empty<TrafficVehicle>();

	private readonly Dictionary<short, TrafficVehicle> _lastVehicleById = new Dictionary<short, TrafficVehicle>();

	private string mmapName = "Local\\ETS2LATraffic";

	private string mmapNameLinux = "/dev/shm/ETS2LATraffic";

	private int mmapSize = 6800;

	private MemoryMappedFile? _mmf;

	private MemoryMappedViewAccessor? _accessor;

	private byte[] _buffer = Array.Empty<byte>();

	private readonly Stopwatch _sinceReconnect = Stopwatch.StartNew();

	public static TrafficProvider Current => _instance.Value;

	private float UpdateRate { get; set; } = 1f / 60f;

	public TrafficProvider()
	{
		_buffer = new byte[mmapSize];
		_reader = new MemoryReader(_buffer);
		Thread thread = new Thread(UpdateThread);
		thread.IsBackground = true;
		thread.Start();
	}

	public TrafficData? GetCurrentTrafficData()
	{
		return _currentData;
	}

	private void UpdateThread()
	{
		Stopwatch stopwatch = new Stopwatch();
		stopwatch.Start();
		while (true)
		{
			int num = (int)((double)(UpdateRate * 1000f) - stopwatch.Elapsed.TotalMilliseconds);
			if (num > 0)
			{
				Thread.Sleep(num);
				continue;
			}
			stopwatch.Restart();
			try
			{
				Update();
			}
			catch (Exception ex)
			{
				Logger.Error(ex.ToString(), T._("Error in traffic update loop."), 129);
			}
		}
	}

	private bool TryOpenMemory()
	{
		if (_accessor != null)
		{
			return true;
		}
		try
		{
			_mmf = MemoryMappedFile.OpenExisting(mmapName);
			_accessor = _mmf.CreateViewAccessor(0L, mmapSize, MemoryMappedFileAccess.Read);
			return true;
		}
		catch (FileNotFoundException)
		{
			CloseMemory();
			Thread.Sleep(10000);
			return false;
		}
		catch (Exception ex2)
		{
			CloseMemory();
			Logger.Error(T._("Error initializing memory mapped file: {0}", ex2.Message), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\SDK\\Traffic.cs", 159);
			Thread.Sleep(10000);
			return false;
		}
	}

	private void CloseMemory()
	{
		_accessor?.Dispose();
		_accessor = null;
		_mmf?.Dispose();
		_mmf = null;
	}

	private void Update()
	{
		if (_currentData == null)
		{
			_currentData = new TrafficData();
		}
		if (!TryOpenMemory())
		{
			return;
		}
		try
		{
			_accessor.ReadArray(0L, _buffer, 0, mmapSize);
		}
		catch (Exception)
		{
			CloseMemory();
			return;
		}
		List<TrafficVehicle> list = new List<TrafficVehicle>();
		int num = 0;
		for (int i = 0; i < 39; i++)
		{
			TrafficVehicle trafficVehicle = new TrafficVehicle();
			trafficVehicle.Position = new Vector3(_reader.ReadFloat(num), _reader.ReadFloat(num + 4), _reader.ReadFloat(num + 8));
			num += 12;
			trafficVehicle.Rotation = new Quaternion(_reader.ReadFloat(num), _reader.ReadFloat(num + 4), _reader.ReadFloat(num + 8), _reader.ReadFloat(num + 12));
			num += 16;
			trafficVehicle.Size = new Vector3(_reader.ReadFloat(num), _reader.ReadFloat(num + 4), _reader.ReadFloat(num + 8));
			num += 12;
			trafficVehicle.speed = _reader.ReadFloat(num);
			num += 4;
			trafficVehicle.acceleration = _reader.ReadFloat(num);
			num += 4;
			trafficVehicle.trailer_count = _reader.ReadInt16(num);
			num += 2;
			trafficVehicle.id = _reader.ReadInt16(num);
			num += 2;
			trafficVehicle.isTMP = _reader.ReadBool(num);
			num++;
			trafficVehicle.isTrailer = _reader.ReadBool(num);
			num++;
			if (trafficVehicle.trailer_count > 2)
			{
				trafficVehicle.trailer_count = 2;
			}
			if (trafficVehicle.trailer_count < 0)
			{
				trafficVehicle.trailer_count = 0;
			}
			TrafficTrailer[] array = new TrafficTrailer[3];
			for (int j = 0; j < 3; j++)
			{
				TrafficTrailer trafficTrailer = new TrafficTrailer
				{
					parent = trafficVehicle
				};
				trafficTrailer.Position = new Vector3(_reader.ReadFloat(num), _reader.ReadFloat(num + 4), _reader.ReadFloat(num + 8));
				num += 12;
				trafficTrailer.Rotation = new Quaternion(_reader.ReadFloat(num), _reader.ReadFloat(num + 4), _reader.ReadFloat(num + 8), _reader.ReadFloat(num + 12));
				num += 16;
				trafficTrailer.Size = new Vector3(_reader.ReadFloat(num), _reader.ReadFloat(num + 4), _reader.ReadFloat(num + 8));
				num += 12;
				array[j] = trafficTrailer;
			}
			trafficVehicle.trailers = array;
			list.Add(trafficVehicle);
		}
		_lastVehicles = _currentData.vehicles;
		_currentData.vehicles = list.ToArray();
		bool flag = false;
		TrafficVehicle[] vehicles = _currentData.vehicles;
		for (int k = 0; k < vehicles.Length; k++)
		{
			if (vehicles[k].isTMP)
			{
				flag = true;
				break;
			}
		}
		_lastVehicleById.Clear();
		if (flag)
		{
			vehicles = _lastVehicles;
			foreach (TrafficVehicle trafficVehicle2 in vehicles)
			{
				_lastVehicleById.TryAdd(trafficVehicle2.id, trafficVehicle2);
			}
		}
		float num2 = (float)Environment.TickCount / 1000f;
		vehicles = _currentData.vehicles;
		foreach (TrafficVehicle trafficVehicle3 in vehicles)
		{
			if (trafficVehicle3.isTMP && _lastVehicleById.TryGetValue(trafficVehicle3.id, out TrafficVehicle value))
			{
				trafficVehicle3.speed = value.speed;
				trafficVehicle3.speedFilter = value.speedFilter;
				trafficVehicle3.lastPosition = value.lastPosition;
				trafficVehicle3.lastUpdateTime = value.lastUpdateTime;
				if (num2 - trafficVehicle3.lastUpdateTime > SpeedUpdateRateInTMP)
				{
					float num3 = Vector3.Distance(trafficVehicle3.lastPosition, trafficVehicle3.Position);
					trafficVehicle3.speed = trafficVehicle3.speedFilter.Update(num3 / (num2 - trafficVehicle3.lastUpdateTime));
					trafficVehicle3.lastPosition = trafficVehicle3.Position;
					trafficVehicle3.lastUpdateTime = num2;
				}
			}
		}
		Events.Current.Publish(EventString, _currentData);
		if (_sinceReconnect.Elapsed.TotalSeconds > 1.0)
		{
			CloseMemory();
			_sinceReconnect.Restart();
		}
	}
}
