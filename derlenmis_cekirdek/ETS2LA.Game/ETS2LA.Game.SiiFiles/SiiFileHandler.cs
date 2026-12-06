using System;
using System.Collections.Generic;
using System.Linq;
using ETS2LA.Logging;
using TruckLib;
using TruckLib.Sii;

namespace ETS2LA.Game.SiiFiles;

public class SiiFileHandler
{
	private static readonly Lazy<SiiFileHandler> _instance = new Lazy<SiiFileHandler>(() => new SiiFileHandler());

	private Dictionary<string, SiiFile> _siiFileCache = new Dictionary<string, SiiFile>();

	private Dictionary<string, Unit> _roadUnitCache = new Dictionary<string, Unit>();

	private IFileSystem? _fs;

	public static SiiFileHandler Current => _instance.Value;

	public void SetFileSystem(IFileSystem fs)
	{
		_fs = fs;
	}

	public SiiFile? GetSiiFile(string path)
	{
		if (_siiFileCache.ContainsKey(path))
		{
			return _siiFileCache[path];
		}
		try
		{
			SiiFile siiFile = SiiFile.Open(path, _fs);
			_siiFileCache[path] = siiFile;
			return siiFile;
		}
		catch (Exception ex)
		{
			Logger.Error("Failed to load SII file at " + path + ": " + ex.Message, "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Data\\FileHandlers\\SiiFiles.cs", 37);
			return null;
		}
	}

	private void PopulateRoadUnitCache()
	{
		string[] array = (_fs?.GetFiles("/def/world/") ?? Array.Empty<string>()).Where((string f) => f.EndsWith(".sii") && f.Contains("road_look")).ToArray();
		if (array.Length == 0)
		{
			Logger.Error("No road_look SII files found in /def/world/. Cannot populate road unit cache.", "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Data\\FileHandlers\\SiiFiles.cs", 48);
			return;
		}
		string[] array2 = array;
		foreach (string text in array2)
		{
			SiiFile siiFile = GetSiiFile(text);
			if (siiFile == null)
			{
				Logger.Error("Failed to load " + text + " for road unit cache.", "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Data\\FileHandlers\\SiiFiles.cs", 57);
				continue;
			}
			foreach (Unit unit in siiFile.Units)
			{
				_roadUnitCache[unit.Name] = unit;
			}
		}
	}

	public Unit? GetRoadUnit(string roadType)
	{
		if (_roadUnitCache.Count == 0)
		{
			PopulateRoadUnitCache();
		}
		_roadUnitCache.TryGetValue(roadType, out Unit value);
		return value;
	}
}
