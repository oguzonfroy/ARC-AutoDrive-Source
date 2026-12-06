using System;
using System.Collections.Generic;
using System.Linq;
using ETS2LA.Game.SiiFiles;
using ETS2LA.Logging;
using TruckLib;
using TruckLib.Models.Ppd;
using TruckLib.Sii;

namespace ETS2LA.Game.PpdFiles;

public class PpdFileHandler
{
	private static readonly Lazy<PpdFileHandler> _instance = new Lazy<PpdFileHandler>(() => new PpdFileHandler());

	private Dictionary<string, string> _prefabPathCache = new Dictionary<string, string>();

	private Dictionary<string, IBinarySerializable> _ppdCache = new Dictionary<string, IBinarySerializable>();

	private IFileSystem? _fs;

	public static PpdFileHandler Current => _instance.Value;

	public void SetFileSystem(IFileSystem fs)
	{
		_fs = fs;
	}

	private void UpdatePrefabPathCache()
	{
		if (_fs == null)
		{
			Logger.Error("File system not set for PpdFileHandler. Cannot update prefab path cache.", "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Data\\FileHandlers\\PpdFiles.cs", 33);
			return;
		}
		SiiFileHandler.Current.SetFileSystem(_fs);
		foreach (string item in (IEnumerable<string>)(from f in _fs.GetFiles("/def/world/")
			where f.EndsWith(".sii") && f.StartsWith("/def/world/prefab.")
			select f).ToArray())
		{
			SiiFile siiFile = SiiFileHandler.Current.GetSiiFile(item);
			if (siiFile == null)
			{
				Logger.Error("Failed to load " + item + " for prefab path cache.", "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Data\\FileHandlers\\PpdFiles.cs", 46);
				continue;
			}
			foreach (Unit unit in siiFile.Units)
			{
				string key = unit.Name.Split('.').Last();
				dynamic val = unit.Attributes["prefab_desc"].Trim('"');
				if (!_prefabPathCache.ContainsKey(key))
				{
					_prefabPathCache[key] = val;
				}
			}
		}
	}

	private IBinarySerializable? LoadPpdFile(string path, PpdFileType type)
	{
		try
		{
			if (type == PpdFileType.PrefabDescriptor)
			{
				if (_prefabPathCache.Count == 0)
				{
					UpdatePrefabPathCache();
				}
				if (!_prefabPathCache.ContainsKey(path))
				{
					Logger.Error("Prefab token " + path + " not found in prefab path cache.", "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Data\\FileHandlers\\PpdFiles.cs", 72);
					return null;
				}
				path = _prefabPathCache[path];
				return PrefabDescriptor.Open(path, _fs);
			}
			Logger.Error($"Unsupported PPD file type: {type}", "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Data\\FileHandlers\\PpdFiles.cs", 79);
			return null;
		}
		catch (Exception value)
		{
			Logger.Error($"Failed to load PPD file at {path}: {value}", "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Data\\FileHandlers\\PpdFiles.cs", 85);
			return null;
		}
	}

	public IBinarySerializable? GetPpdFile(string path, PpdFileType type = PpdFileType.PrefabDescriptor)
	{
		if (_ppdCache.ContainsKey(path))
		{
			return _ppdCache[path];
		}
		IBinarySerializable binarySerializable = LoadPpdFile(path, type);
		if (binarySerializable != null)
		{
			_ppdCache[path] = binarySerializable;
		}
		return binarySerializable;
	}
}
