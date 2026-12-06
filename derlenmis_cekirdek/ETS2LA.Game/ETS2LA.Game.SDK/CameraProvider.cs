using System;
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

public class CameraProvider
{
	private static readonly Lazy<CameraProvider> _instance = new Lazy<CameraProvider>(() => new CameraProvider());

	public string EventString = "ETS2LA.Game.SDK.Camera.Data";

	private MemoryReader _reader;

	private CameraData? _currentData = new CameraData();

	private string mmapName = "Local\\ETS2LACameraProps";

	private string mmapNameLinux = "/dev/shm/ETS2LACameraProps";

	private int mmapSize = 128;

	private MemoryMappedFile? _mmf;

	private MemoryMappedViewAccessor? _accessor;

	private byte[] _buffer = Array.Empty<byte>();

	private readonly Stopwatch _sinceReconnect = Stopwatch.StartNew();

	public static CameraProvider Current => _instance.Value;

	private float UpdateRate { get; set; } = 1f / 60f;

	public CameraProvider()
	{
		_buffer = new byte[mmapSize];
		_reader = new MemoryReader(_buffer);
		Thread thread = new Thread(UpdateThread);
		thread.IsBackground = true;
		thread.Start();
	}

	public CameraData GetCurrentData()
	{
		if (_currentData == null)
		{
			_currentData = new CameraData();
		}
		return _currentData;
	}

	private void UpdateThread()
	{
		Stopwatch stopwatch = new Stopwatch();
		stopwatch.Start();
		while (true)
		{
			int num = (int)((double)(UpdateRate * 1000f) - stopwatch.Elapsed.TotalMilliseconds);
			if (num > 1)
			{
				Thread.Sleep(num - 1);
				continue;
			}
			stopwatch.Restart();
			try
			{
				Update();
			}
			catch (Exception ex)
			{
				Logger.Error(ex.ToString(), T._("Error in camera update loop."), 100);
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
			Logger.Error(T._("Error initializing memory mapped file: {0}", ex2.Message), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\SDK\\Camera.cs", 130);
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
			_currentData = new CameraData();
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
			int num = 0;
			_currentData.fov = _reader.ReadFloat(num);
			num += 4;
			_currentData.position = new Vector3(_reader.ReadFloat(num), _reader.ReadFloat(num + 4), _reader.ReadFloat(num + 8));
			num += 12;
			_currentData.cx = _reader.ReadInt16(num);
			num += 2;
			_currentData.cy = _reader.ReadInt16(num);
			num += 2;
			_currentData.rotation = new Quaternion(_reader.ReadFloat(num), _reader.ReadFloat(num + 4), _reader.ReadFloat(num + 8), _reader.ReadFloat(num + 12));
			num += 16;
			_currentData.projection = new Matrix4x4(_reader.ReadFloat(num), _reader.ReadFloat(num + 4), _reader.ReadFloat(num + 8), _reader.ReadFloat(num + 12), _reader.ReadFloat(num + 16), _reader.ReadFloat(num + 20), _reader.ReadFloat(num + 24), _reader.ReadFloat(num + 28), _reader.ReadFloat(num + 32), _reader.ReadFloat(num + 36), _reader.ReadFloat(num + 40), _reader.ReadFloat(num + 44), _reader.ReadFloat(num + 48), _reader.ReadFloat(num + 52), _reader.ReadFloat(num + 56), _reader.ReadFloat(num + 60));
			num += 64;
			_currentData.truckPosition = new Vector3(_reader.ReadFloat(num), _reader.ReadFloat(num + 4), _reader.ReadFloat(num + 8));
			num += 12;
			_currentData.truckRotation = new Quaternion(_reader.ReadFloat(num), _reader.ReadFloat(num + 4), _reader.ReadFloat(num + 8), _reader.ReadFloat(num + 12));
			num += 16;
			Events.Current.Publish(EventString, _currentData);
			if (_sinceReconnect.Elapsed.TotalSeconds > 1.0)
			{
				CloseMemory();
				_sinceReconnect.Restart();
			}
		}
	}
}
