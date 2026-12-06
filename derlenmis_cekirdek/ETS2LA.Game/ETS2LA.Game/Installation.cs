using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ARC.HaritaBudama;
using ETS2LA.Game.Data;
using ETS2LA.Game.Utils;
using ETS2LA.Logging;
using ETS2LA.Notifications;
using ETS2LA.Translations;
using TruckLib;
using TruckLib.HashFs;
using TruckLib.ScsMap;

namespace ETS2LA.Game;

public class Installation
{
	public List<string> FileExclusions = new List<string> { "dlc_winter.scs" };

	private AssetLoader? assetLoader;

	private MapData? map;

	private List<Mod>? selectedMods;

	public required GameType Type { get; set; }

	public required string Path { get; set; }

	public required string DocumentsPath { get; set; }

	public required string ExecutablePath { get; set; }

	public string Version { get; set; } = T._("Undetermined");

	public bool IsManuallyAdded { get; set; }

	public bool IsParsed { get; set; }

	public bool IsParsing { get; set; }

	public event Action? OnDataParsed;

	public event Action? OnDataNotParsed;

	public event Action? OnParsingStarted;

	public MapData? GetMapData()
	{
		return map;
	}

	public IFileSystem? GetFileSystem()
	{
		return assetLoader;
	}

	public List<string> GetLogFileContents()
	{
		string text = System.IO.Path.Combine(DocumentsPath, "game.log.txt");
		if (!File.Exists(text))
		{
			return new List<string>();
		}
		try
		{
			using FileStream fileStream = new FileStream(text, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
			byte[] array = new byte[fileStream.Length];
			int count = fileStream.Read(array, 0, array.Length);
			return Encoding.UTF8.GetString(array, 0, count).Split(new string[1] { Environment.NewLine }, StringSplitOptions.None).ToList();
		}
		catch (IOException ex)
		{
			Logger.Warn(T._("Failed to read log file at '{0}': {1}", text, ex.Message), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Installation.cs", 87);
			return new List<string>();
		}
	}

	public int GetPriority(string modName)
	{
		if (modName.StartsWith("promods"))
		{
			if (modName.Contains("def"))
			{
				return 1;
			}
			if (modName.Contains("map"))
			{
				return 2;
			}
			if (modName.Contains("assets"))
			{
				return 3;
			}
			return 4;
		}
		if (modName.StartsWith("eaa"))
		{
			if (modName.Contains("semeuropa"))
			{
				return 5;
			}
			if (modName.Contains("base_share"))
			{
				return 7;
			}
			return 6;
		}
		return 100;
	}

	private void GetBaseContent(List<string> scsFiles)
	{
		string[] files = Directory.GetFiles(Path, "*.scs");
		foreach (string text in files)
		{
			if (!FileExclusions.Contains(System.IO.Path.GetFileName(text)))
			{
				scsFiles.Add(text);
			}
		}
	}

	private string GetMapFilepath()
	{
		IList<string> list = assetLoader?.GetFiles("/map/") ?? new List<string>();
		if (Type == GameType.EuroTruckSimulator2)
		{
			list.Remove("/map/europe.mbd");
			foreach (string item in list)
			{
				if (item.EndsWith(".mbd") && !DataSettings.Current.ForceBaseMapName)
				{
					return item;
				}
			}
			return "/map/europe.mbd";
		}
		list.Remove("/map/usa.mbd");
		foreach (string item2 in list)
		{
			if (item2.EndsWith(".mbd") && !DataSettings.Current.ForceBaseMapName)
			{
				return item2;
			}
		}
		return "/map/usa.mbd";
	}

	private bool ParseActual()
	{
		List<string> logFileContents = GetLogFileContents();
		if (!DataSettings.Current.ForceMapLoad && !DataUtils.IsRunningBasedOnLogs(logFileContents))
		{
			Logger.Warn(T._("Installation at '{0}' is not currently running, waiting for load of profile.", Path), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Installation.cs", 167);
			return false;
		}
		List<string> list = (from mod in DataUtils.FindModsFromLogs(logFileContents)
			where !GameSettings.Current.IgnoredMods.Contains(mod)
			select mod).ToList();
		List<string> list2 = new List<string>();
		GetBaseContent(list2);
		List<IFileSystem> hashFsReaders = new List<IFileSystem>();
		foreach (string item in list2)
		{
			try
			{
				hashFsReaders.Add(HashFsReader.Open(item));
			}
			catch (Exception ex)
			{
				Logger.Error(T._("Error loading '{0}': {1}", item, ex.Message) + "\n\n" + T._("Ensure you don't have any mods installed in the root directory. Those have to be installed in Documents/Euro Truck Simulator 2/mod."), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Installation.cs", 181);
				NotificationHandler.Current.SendNotification(new Notification
				{
					Id = $"ETS2LA.Game.Error.{Guid.NewGuid()}",
					Title = T._("Error Loading File"),
					Content = T._("An error occurred while loading file '{0}': {1}", item, ex.Message) + "\n" + T._("Parsing will continue, however information contained in this file won't be available to ETS2LA."),
					IsProgressIndeterminate = false,
					Level = NotificationLevel.Danger,
					CloseAfter = 10f
				});
			}
		}
		int count = list.Count;
		List<Task> list3 = new List<Task>();
		foreach (string modFile in list)
		{
			Logger.Info(T._("Adding mod: {0}", modFile), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Installation.cs", 198);
			list3.Add(Task.Run(() =>
			{
				if (!DataUtils.UnpackMod(modFile, hashFsReaders))
				{
					Logger.Warn(T._("Failed to unpack mod '{0}'", modFile), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Installation.cs", 203);
					NotificationHandler.Current.SendNotification(new Notification
					{
						Id = $"ETS2LA.Game.Error.{Guid.NewGuid()}",
						Title = T._("Error Unpacking Mod"),
						Content = T._("An error occurred while unpacking mod '{0}'. Parsing will continue, however information contained in this mod won't be available to ARC.", modFile),
						IsProgressIndeterminate = false,
						Level = NotificationLevel.Danger,
						CloseAfter = 10f,
						Actions = new List<NotificationAction>
						{
							new NotificationAction
							{
								Label = T._("Exclude Mod"),
								Action = () =>
								{
									GameSettings.Current.IgnoredMods.Add(modFile);
									GameSettings.Current.Save();
									NotificationHandler.Current.SendNotification(new Notification
									{
										Id = $"ETS2LA.Game.ExcludeMod.{Guid.NewGuid()}",
										Title = T._("Mod Excluded"),
										Content = T._("Mod '{0}' has been excluded from future parsing.", modFile),
										IsProgressIndeterminate = false,
										Level = NotificationLevel.Success,
										CloseAfter = 5f
									});
								}
							}
						}
					});
				}
			}));
		}
		while (!Task.WhenAll(list3).IsCompleted)
		{
			int num = Enumerable.Count(list3, (Task t) => t.IsCompleted);
			NotificationHandler.Current.SendNotification(new Notification
			{
				Id = "ETS2LA.Game.Parsing",
				Title = T._("Unpacking Mods"),
				Content = T._("This might take a while... ({0}/{1})", num, count),
				IsProgressIndeterminate = false,
				Progress = (float)num / (float)count * 100f,
				CloseAfter = 0f
			});
			Thread.Sleep(500);
		}
		hashFsReaders.Reverse();
		assetLoader = new AssetLoader(hashFsReaders.ToArray());
		map = new MapData();
		string mapFilepath = GetMapFilepath();
		Logger.Info(T._("Loading map data from '{0}'", mapFilepath), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Installation.cs", 261);
		try
		{
			map.Read(mapFilepath, assetLoader);
			HaritaBudama.Buda(map);
		}
		catch (Exception ex2)
		{
			Logger.Error(T._("Error loading map data from '{0}': {1}", mapFilepath, ex2.Message), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Installation.cs", 269);
			NotificationHandler.Current.SendNotification(new Notification
			{
				Id = "ETS2LA.Game.ErrorParsing",
				Title = T._("Error Loading Map Data"),
				Content = T._("An error occurred while loading map data: {0}", ex2.Message),
				IsProgressIndeterminate = false,
				Level = NotificationLevel.Danger,
				CloseAfter = 10f
			});
			map = null;
			return false;
		}
		return true;
	}

	public bool Parse()
	{
		if (IsParsed)
		{
			Logger.Warn(T._("Installation at '{0}' has already been parsed.", Path), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Installation.cs", 296);
			return true;
		}
		IsParsing = true;
		OnParsingStarted?.Invoke();
		Logger.Info(T._("Parsing installation at '{0}' (version: {1})", Path, Version), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Installation.cs", 302);
		NotificationHandler.Current.SendNotification(new Notification
		{
			Id = "ETS2LA.Game.Parsing",
			Title = T._("Parsing Map Data"),
			Content = T._("Initializing..."),
			IsProgressIndeterminate = true,
			CloseAfter = 0f
		});
		bool flag = ParseActual();
		if (map == null || assetLoader == null || !flag)
		{
			Logger.Warn(T._("Failed to load map for installation at '{0}'", Path), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Installation.cs", 316);
			IsParsing = false;
			OnDataNotParsed?.Invoke();
			NotificationHandler.Current.CloseNotification("ETS2LA.Game.Parsing");
			return false;
		}
		int count = map.MapItems.Where((KeyValuePair<ulong, MapItem> x) => x.Value is Prefab).ToList().Count;
		int count2 = map.MapItems.Where((KeyValuePair<ulong, MapItem> x) => x.Value is Road).ToList().Count;
		int count3 = map.Nodes.Count;
		if (count == 0 && count2 == 0 && count3 == 0)
		{
			Logger.Warn(T._("No map data found for installation at '{0}'. Is the installation valid?", Path), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Installation.cs", 329);
			IsParsing = false;
			OnDataNotParsed?.Invoke();
			NotificationHandler.Current.CloseNotification("ETS2LA.Game.Parsing");
			return false;
		}
		Logger.Success(T._("Finished parsing installation at '{0}'", Path), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Installation.cs", 336);
		string text = T._n("Found {0} prefab", "Found {0} prefabs", count, count) + ", " + T._n("found {0} road", "found {0} roads", count2, count2) + ", " + T._n("found {0} node", "found {0} nodes", count3, count3) + ".";
		Logger.Success(text, "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Installation.cs", 345);
		IsParsed = true;
		IsParsing = false;
		OnDataParsed?.Invoke();
		NotificationHandler.Current.CloseNotification("ETS2LA.Game.Parsing");
		NotificationHandler.Current.SendNotification(new Notification
		{
			Id = "ETS2LA.Game.Parsing.Complete",
			Title = T._("Map Data Parsed"),
			Content = text,
			Level = NotificationLevel.Success,
			IsProgressIndeterminate = false,
			CloseAfter = 5f
		});
		return true;
	}

	public void ClearParsedData()
	{
		if (IsParsed)
		{
			Logger.Info(T._("Unloading parsed map data for installation at '{0}'", Path), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Installation.cs", 374);
			map = null;
			assetLoader = null;
			IsParsed = false;
			GC.Collect();
			GC.WaitForPendingFinalizers();
			GC.Collect();
		}
	}

	public bool IsSDKInstalled(string version)
	{
		string path = ((Type != GameType.EuroTruckSimulator2) ? System.IO.Path.Combine(ExecutablePath.Replace("amtrucks.exe", ""), "plugins", "ets2la_" + version) : System.IO.Path.Combine(ExecutablePath.Replace("eurotrucks2.exe", ""), "plugins", "ets2la_" + version));
		if (File.Exists(path))
		{
			return true;
		}
		return false;
	}

	public bool InstallSDK(string version)
	{
		InlineArray5<string> buffer = default;
		buffer[0] = AppContext.BaseDirectory;
		buffer[1] = "Assets";
		buffer[2] = "SDKs";
		buffer[3] = version;
		buffer[4] = "Windows";
		string text = System.IO.Path.Combine(buffer);
		string text2 = ((Type != GameType.EuroTruckSimulator2) ? System.IO.Path.Combine(ExecutablePath.Replace("amtrucks.exe", ""), "plugins") : System.IO.Path.Combine(ExecutablePath.Replace("eurotrucks2.exe", ""), "plugins"));
		try
		{
			Directory.CreateDirectory(text2);
			string[] files = Directory.GetFiles(text2, "ets2la_1.*");
			foreach (string text3 in files)
			{
				File.Delete(text3);
				Logger.Info(T._("Deleted old SDK file '{0}'", text3), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Installation.cs", 436);
			}
			files = Directory.GetFiles(text, "*.*", SearchOption.AllDirectories);
			foreach (string text4 in files)
			{
				File.Copy(text4, text4.Replace(text, text2), overwrite: true);
				Logger.Info(T._("Copied '{0}' to '{1}'", text4, text4.Replace(text, text2)), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Installation.cs", 442);
			}
			NotificationHandler.Current.SendNotification(new Notification
			{
				Id = "ETS2LA.Game.SDK.Install",
				Title = T._("SDK Installed"),
				Content = T._("Successfully installed SDK version '{0}' to '{1}'", version, text2),
				IsProgressIndeterminate = false,
				Level = NotificationLevel.Success,
				CloseAfter = 5f
			});
			return true;
		}
		catch (Exception ex)
		{
			NotificationHandler.Current.SendNotification(new Notification
			{
				Id = "ETS2LA.Game.SDK.Install.Error",
				Title = T._("SDK Installation Failed"),
				Content = T._("Failed to install SDK version '{0}' to '{1}': {2}", version, text2, ex.Message),
				IsProgressIndeterminate = false,
				Level = NotificationLevel.Danger,
				CloseAfter = 10f
			});
			Logger.Error(T._("Failed to install SDK from '{0}' to '{1}': {2}", text, text2, ex.Message), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Installation.cs", 469);
			return false;
		}
	}

	public bool UninstallSDK(string version)
	{
		InlineArray5<string> buffer = default;
		buffer[0] = AppContext.BaseDirectory;
		buffer[1] = "Assets";
		buffer[2] = "SDKs";
		buffer[3] = version;
		buffer[4] = "Windows";
		string text = System.IO.Path.Combine(buffer);
		string text2 = ((Type != GameType.EuroTruckSimulator2) ? System.IO.Path.Combine(ExecutablePath.Replace("amtrucks.exe", ""), "plugins") : System.IO.Path.Combine(ExecutablePath.Replace("eurotrucks2.exe", ""), "plugins"));
		try
		{
			Directory.CreateDirectory(text2);
			string[] files = Directory.GetFiles(text, "*.*", SearchOption.AllDirectories);
			foreach (string text3 in files)
			{
				File.Delete(text3.Replace(text, text2));
				Logger.Info(T._("Deleted '{0}'", text3.Replace(text, text2)), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Installation.cs", 502);
			}
			NotificationHandler.Current.SendNotification(new Notification
			{
				Id = "ETS2LA.Game.SDK.Uninstall",
				Title = T._("SDK Uninstalled"),
				Content = T._("Successfully uninstalled SDK version '{0}' from '{1}'", version, text2),
				Level = NotificationLevel.Success,
				IsProgressIndeterminate = false,
				CloseAfter = 5f
			});
			return true;
		}
		catch (Exception ex)
		{
			NotificationHandler.Current.SendNotification(new Notification
			{
				Id = "ETS2LA.Game.SDK.Uninstall.Error",
				Title = T._("SDK Uninstallation Failed"),
				Content = T._("Failed to uninstall SDK version '{0}' from '{1}': {2}", version, text2, ex.Message),
				IsProgressIndeterminate = false,
				Level = NotificationLevel.Danger,
				CloseAfter = 10f
			});
			Logger.Error(T._("Failed to uninstall SDK from '{0}' to '{1}': {2}", text, text2, ex.Message), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Installation.cs", 529);
			return false;
		}
	}
}
