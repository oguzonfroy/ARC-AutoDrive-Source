using System;
using System.Diagnostics;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Threading;
using ETS2LA.Backend.Events;
using ETS2LA.Logging;
using ETS2LA.Shared;
using ETS2LA.Translations;

namespace ETS2LA.Game.SDK;

public class NavigationProvider
{
	private static readonly Lazy<NavigationProvider> _instance = new Lazy<NavigationProvider>(() => new NavigationProvider());

	public string EventString = "ETS2LA.Game.SDK.Navigation.Data";

	private MemoryReader _reader;

	private NavigationData? _currentData = new NavigationData();

	private string mmapName = "Local\\ETS2LARoute";

	private string mmapNameLinux = "/dev/shm/ETS2LARoute";

	private int mmapSize = 96000;

	private MemoryMappedFile? _mmf;

	private MemoryMappedViewAccessor? _accessor;

	private byte[] _buffer = Array.Empty<byte>();

	private readonly Stopwatch _sinceReconnect = Stopwatch.StartNew();

	public static NavigationProvider Current => _instance.Value;

	private float UpdateRate { get; set; } = 1f;

	public NavigationProvider()
	{
		_buffer = new byte[mmapSize];
		_reader = new MemoryReader(_buffer);
		Thread thread = new Thread(UpdateThread);
		thread.IsBackground = true;
		thread.Start();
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
				Logger.Error(ex.ToString(), T._("Error in navigation update loop."), 92);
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
			Logger.Error(T._("Error initializing memory mapped file: {0}", ex2.Message), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\SDK\\Navigation.cs", 122);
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
			_currentData = new NavigationData();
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
			NavigationData navigationData = new NavigationData();
			navigationData.entries = new NavigationEntry[6000];
			int num = 0;
			for (int i = 0; i < 6000; i++)
			{
				NavigationEntry navigationEntry = new NavigationEntry();
				navigationEntry.nodeUid = _reader.ReadLongLong(num);
				num += 8;
				navigationEntry.distanceToEnd = _reader.ReadFloat(num);
				num += 4;
				navigationEntry.timeToEnd = _reader.ReadFloat(num);
				num += 4;
				navigationData.entries[i] = navigationEntry;
			}
			Events.Current.Publish(EventString, navigationData);
			if (_sinceReconnect.Elapsed.TotalSeconds > 1.0)
			{
				CloseMemory();
				_sinceReconnect.Restart();
			}
		}
	}
}
