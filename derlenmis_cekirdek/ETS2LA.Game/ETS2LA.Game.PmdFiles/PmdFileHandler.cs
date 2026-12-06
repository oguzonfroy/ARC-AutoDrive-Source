using System;
using System.Collections.Generic;
using System.Linq;
using ETS2LA.Game.SiiFiles;
using ETS2LA.Logging;
using TruckLib;
using TruckLib.Models;
using TruckLib.Sii;

namespace ETS2LA.Game.PmdFiles;

public class PmdFileHandler
{
	private static readonly Lazy<PmdFileHandler> _instance = new Lazy<PmdFileHandler>(() => new PmdFileHandler());

	private Dictionary<string, string> _modelPathCache = new Dictionary<string, string>();

	private Dictionary<string, Model> _modelCache = new Dictionary<string, Model>();

	private IFileSystem? _fs;

	public static PmdFileHandler Current => _instance.Value;

	public void SetFileSystem(IFileSystem fs)
	{
		_fs = fs;
	}

	private void UpdateModelPathCache()
	{
		if (_fs == null)
		{
			Logger.Error("File system not set for PmdFileHandler. Cannot update model path cache.", "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Data\\FileHandlers\\PmdFiles.cs", 30);
			return;
		}
		SiiFileHandler.Current.SetFileSystem(_fs);
		foreach (string item in (IEnumerable<string>)(from f in _fs.GetFiles("/def/world/")
			where f.EndsWith(".sii") && f.Contains("model") && !f.Contains("curve")
			select f).ToArray())
		{
			try
			{
				SiiFile siiFile = SiiFileHandler.Current.GetSiiFile(item);
				if (siiFile == null)
				{
					Logger.Error("Failed to load " + item + " for model path cache.", "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Data\\FileHandlers\\PmdFiles.cs", 44);
					continue;
				}
				foreach (Unit unit in siiFile.Units)
				{
					try
					{
						string key = unit.Name.Split('.').Last();
						dynamic val = unit.Attributes["model_desc"].Trim('"');
						if (!_modelPathCache.ContainsKey(key))
						{
							_modelPathCache[key] = val;
						}
					}
					catch
					{
					}
				}
			}
			catch
			{
			}
		}
	}

	private Model? LoadPmdModel(string path)
	{
		try
		{
			if (_modelPathCache.Count == 0)
			{
				UpdateModelPathCache();
			}
			if (!_modelPathCache.ContainsKey(path))
			{
				Logger.Error("Model token " + path + " not found in model path cache.", "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Data\\FileHandlers\\PmdFiles.cs", 71);
				return null;
			}
			path = _modelPathCache[path];
			return Model.Open(path, _fs);
		}
		catch (Exception value)
		{
			Logger.Error($"Failed to load PMD file at {path}: {value}", "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Data\\FileHandlers\\PmdFiles.cs", 80);
			return null;
		}
	}

	public Model? GetPmdModel(string path)
	{
		if (_modelCache.ContainsKey(path))
		{
			return _modelCache[path];
		}
		Model model = LoadPmdModel(path);
		if (model != null)
		{
			_modelCache[path] = model;
		}
		return model;
	}
}
