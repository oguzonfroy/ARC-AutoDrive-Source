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

public class ParkedVehiclesProvider
{
	private static readonly Lazy<ParkedVehiclesProvider> _instance = new Lazy<ParkedVehiclesProvider>(() => new ParkedVehiclesProvider());

	public string EventString = "ETS2LA.Game.SDK.ParkedVehicles.Data";

	private MemoryReader _reader;

	private ParkedVehicleData? _currentData;

	private string mmapName = "Local\\ETS2LAParkedVehicles";

	private string mmapNameLinux = "/dev/shm/ETS2LAParkedVehicles";

	private int mmapSize = 1720;

	private MemoryMappedFile? _mmf;

	private MemoryMappedViewAccessor? _accessor;

	private byte[] _buffer = Array.Empty<byte>();

	private readonly Stopwatch _sinceReconnect = Stopwatch.StartNew();

	public static ParkedVehiclesProvider Current => _instance.Value;

	private float UpdateRate { get; set; } = 1f / 60f;

	public ParkedVehiclesProvider()
	{
		_buffer = new byte[mmapSize];
		_reader = new MemoryReader(_buffer);
		Thread thread = new Thread(UpdateThread);
		thread.IsBackground = true;
		thread.Start();
	}

	public ParkedVehicleData? GetCurrentParkedVehicleData()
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
				Logger.Error(ex.ToString(), T._("Error in parked vehicles update loop."), 78);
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
			Logger.Error(T._("Error initializing memory mapped file: {0}", ex2.Message), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\SDK\\ParkedVehicles.cs", 108);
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
			_currentData = new ParkedVehicleData
			{
				vehicles = new List<ParkedVehicle>()
			};
		}
		if (TryOpenMemory())
		{
			try
			{
				_accessor.ReadArray(0L, _buffer, 0, mmapSize);
			}
			catch (Exception)
			{
				CloseMemory();
				return;
			}
			List<ParkedVehicle> list = new List<ParkedVehicle>();
			int num = 0;
			for (int i = 0; i < 40; i++)
			{
				ParkedVehicle parkedVehicle = new ParkedVehicle();
				parkedVehicle.Position = new Vector3(_reader.ReadFloat(num), _reader.ReadFloat(num + 4), _reader.ReadFloat(num + 8));
				num += 12;
				parkedVehicle.Rotation = new Quaternion(_reader.ReadFloat(num), _reader.ReadFloat(num + 4), _reader.ReadFloat(num + 8), _reader.ReadFloat(num + 12));
				num += 16;
				parkedVehicle.Size = new Vector3(_reader.ReadFloat(num), _reader.ReadFloat(num + 4), _reader.ReadFloat(num + 8));
				num += 12;
				parkedVehicle.id = _reader.ReadShort(num);
				num += 2;
				parkedVehicle.isTrailer = _reader.ReadBool(num);
				num++;
				list.Add(parkedVehicle);
			}
			_currentData.vehicles = list;
			Events.Current.Publish(EventString, _currentData);
			if (_sinceReconnect.Elapsed.TotalSeconds > 1.0)
			{
				CloseMemory();
				_sinceReconnect.Restart();
			}
		}
	}
}
