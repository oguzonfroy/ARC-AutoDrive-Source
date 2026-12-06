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

public class SemaphoreProvider
{
	private static readonly Lazy<SemaphoreProvider> _instance = new Lazy<SemaphoreProvider>(() => new SemaphoreProvider());

	public string EventString = "ETS2LA.Game.SDK.Semaphore.Data";

	private MemoryReader _reader;

	private SemaphoreData? _currentData = new SemaphoreData();

	private string mmapName = "Local\\ETS2LASemaphore";

	private string mmapNameLinux = "/dev/shm/ETS2LASemaphore";

	private int mmapSize = 1920;

	private MemoryMappedFile? _mmf;

	private MemoryMappedViewAccessor? _accessor;

	private byte[] _buffer = Array.Empty<byte>();

	private readonly Stopwatch _sinceReconnect = Stopwatch.StartNew();

	public static SemaphoreProvider Current => _instance.Value;

	private float UpdateRate { get; set; } = 1f / 60f;

	public SemaphoreProvider()
	{
		_buffer = new byte[mmapSize];
		_reader = new MemoryReader(_buffer);
		Thread thread = new Thread(UpdateThread);
		thread.IsBackground = true;
		thread.Start();
	}

	public SemaphoreData? GetCurrentData()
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
				Logger.Error(ex.ToString(), T._("Error in semaphore update loop."), 146);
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
			Logger.Error(T._("Error initializing memory mapped file: {0}", ex2.Message), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\SDK\\Semaphores.cs", 176);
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
			_currentData = new SemaphoreData();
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
			List<Semaphore> list = new List<Semaphore>();
			int num = 0;
			for (int i = 0; i < 40; i++)
			{
				Semaphore semaphore = new Semaphore();
				semaphore.position = new Vector3(_reader.ReadFloat(num), _reader.ReadFloat(num + 4), _reader.ReadFloat(num + 8));
				num += 12;
				semaphore.cx = _reader.ReadShort(num);
				num += 2;
				semaphore.cy = _reader.ReadShort(num);
				num += 2;
				semaphore.rotation = new Quaternion(_reader.ReadFloat(num), _reader.ReadFloat(num + 4), _reader.ReadFloat(num + 8), _reader.ReadFloat(num + 12));
				num += 16;
				semaphore.type = (SemaphoreType)_reader.ReadInt(num);
				num += 4;
				semaphore.time_remaining = _reader.ReadFloat(num);
				num += 4;
				semaphore.state = _reader.ReadInt(num);
				num += 4;
				semaphore.id = _reader.ReadInt(num);
				num += 4;
				list.Add(semaphore);
			}
			_currentData.semaphores = list.ToArray();
			Events.Current.Publish(EventString, _currentData);
			if (_sinceReconnect.Elapsed.TotalSeconds > 1.0)
			{
				CloseMemory();
				_sinceReconnect.Restart();
			}
		}
	}
}
