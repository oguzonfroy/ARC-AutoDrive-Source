using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ETS2LA.Game.Output;
using ETS2LA.Game.SDK;
using ETS2LA.Game.Steam;
using ETS2LA.Logging;
using ETS2LA.Translations;
using TruckLib.HashFs;

namespace ETS2LA.Game;

public class GameHandler
{
	private static readonly Lazy<GameHandler> _instance = new Lazy<GameHandler>(() => new GameHandler());

	public static GameHandler Current => _instance.Value;

	public List<Installation> Installations { get; private set; } = new List<Installation>();

	public GameHandler()
	{
		PopulateInstallations();
		_ = CameraProvider.Current;
		_ = NavigationProvider.Current;
		_ = SemaphoreProvider.Current;
		_ = TrafficProvider.Current;
		_ = ParkedVehiclesProvider.Current;
		_ = GameOutput.Current;
	}

	private void PopulateInstallations()
	{
		Dictionary<string, string> dictionary = SteamHandler.FindGamesInLibraries(new List<string> { "227300", "270880" });
		Logger.Info(T._n("Found {0} game installation.", "Found {0} game installations.", dictionary.Count, dictionary.Count), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Program.cs", 57);
		foreach (var (text3, gamePath) in dictionary)
		{
			GameType type = ((!(text3 == "227300")) ? GameType.AmericanTruckSimulator : GameType.EuroTruckSimulator2);
			CreateInstallation(type, gamePath, isManual: false);
		}
		foreach (string manualGamePath in GameSettings.Current.ManualGamePaths)
		{
			GameType? gameType = DetectGameType(manualGamePath);
			if (!gameType.HasValue)
			{
				Logger.Warn(T._("Manually added game at '{0}' no longer contains a game executable, skipping.", manualGamePath), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Program.cs", 72);
			}
			else
			{
				CreateInstallation(gameType.Value, manualGamePath, isManual: true);
			}
		}
	}

	private static string GetExecutablePath(string gamePath, GameType type)
	{
		return Path.Combine(gamePath, "bin", "win_x64", (type == GameType.EuroTruckSimulator2) ? "eurotrucks2.exe" : "amtrucks.exe");
	}

	public static GameType? DetectGameType(string gamePath)
	{
		if (File.Exists(GetExecutablePath(gamePath, GameType.EuroTruckSimulator2)))
		{
			return GameType.EuroTruckSimulator2;
		}
		if (File.Exists(GetExecutablePath(gamePath, GameType.AmericanTruckSimulator)))
		{
			return GameType.AmericanTruckSimulator;
		}
		return null;
	}

	private Installation CreateInstallation(GameType type, string gamePath, bool isManual)
	{
		Installation installation = Installations.FirstOrDefault((Installation i) => Path.GetFullPath(i.Path) == Path.GetFullPath(gamePath));
		if (installation != null)
		{
			return installation;
		}
		string executablePath = GetExecutablePath(gamePath, type);
		string text = ((type == GameType.EuroTruckSimulator2) ? "Euro Truck Simulator 2" : "American Truck Simulator");
		string documentsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Personal), text);
		string text2 = "Unknown";
		try
		{
			FileVersionInfo versionInfo = FileVersionInfo.GetVersionInfo(executablePath);
			text2 = ((versionInfo.FileVersion != null) ? (versionInfo.FileVersion.Split(".")[0] + "." + versionInfo.FileVersion.Split(".")[1]) : text2);
		}
		catch (FileNotFoundException ex)
		{
			Logger.Warn(T._("Executable not found at '{0}': {1}", executablePath, ex.Message), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Program.cs", 139);
		}
		if (text2 == "Unknown")
		{
			text2 = GetVersionFromGameFiles(gamePath) ?? GetVersionFromLogs(documentsPath) ?? text2;
		}
		Logger.Info(T._("Found {0} (version: {1}) at '{2}'", text, text2, gamePath), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Program.cs", 149);
		Installation installation2 = new Installation
		{
			Type = type,
			Path = gamePath,
			DocumentsPath = documentsPath,
			ExecutablePath = executablePath,
			Version = text2,
			IsManuallyAdded = isManual
		};
		Installations = new List<Installation>(Installations) { installation2 };
		return installation2;
	}

	public Installation? AddManualInstallation(string gamePath)
	{
		gamePath = Path.TrimEndingDirectorySeparator(gamePath);
		GameType? gameType = DetectGameType(gamePath);
		if (!gameType.HasValue)
		{
			Logger.Warn(T._("No game executable found in '{0}', not adding it as an installation.", gamePath), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Program.cs", 174);
			return null;
		}
		Installation installation = CreateInstallation(gameType.Value, gamePath, isManual: true);
		if (installation.IsManuallyAdded && !GameSettings.Current.ManualGamePaths.Contains(gamePath))
		{
			GameSettings.Current.ManualGamePaths.Add(gamePath);
			GameSettings.Current.Save();
		}
		return installation;
	}

	public void RemoveManualInstallation(Installation installation)
	{
		if (installation.IsManuallyAdded)
		{
			Logger.Info(T._("Removing manually added installation at '{0}'", installation.Path), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Program.cs", 195);
			Installations = Installations.Where((Installation i) => i != installation).ToList();
			GameSettings.Current.ManualGamePaths.RemoveAll((string p) => Path.GetFullPath(p) == Path.GetFullPath(installation.Path));
			GameSettings.Current.Save();
		}
	}

	private static string? GetVersionFromGameFiles(string gamePath)
	{
		string text = Path.Combine(gamePath, "version.scs");
		if (!File.Exists(text))
		{
			return null;
		}
		try
		{
			using IHashFsReader hashFsReader = HashFsReader.Open(text);
			if (hashFsReader.EntryExists("/version.sii") != EntryType.File)
			{
				return null;
			}
			Match match = Regex.Match(Encoding.UTF8.GetString(hashFsReader.Extract("/version.sii")[0]), "version:\\s*\"(\\d+\\.\\d+)");
			return match.Success ? match.Groups[1].Value : null;
		}
		catch (Exception ex)
		{
			Logger.Warn(T._("Failed to read version from '{0}': {1}", text, ex.Message), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Program.cs", 222);
			return null;
		}
	}

	private static string? GetVersionFromLogs(string documentsPath)
	{
		string text = Path.Combine(documentsPath, "game.log.txt");
		if (!File.Exists(text))
		{
			return null;
		}
		try
		{
			using FileStream stream = new FileStream(text, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
			using StreamReader streamReader = new StreamReader(stream);
			int num = 0;
			string input;
			while ((input = streamReader.ReadLine()) != null && num++ < 2000)
			{
				Match match = Regex.Match(input, "init ver\\.(\\d+\\.\\d+)");
				if (match.Success)
				{
					return match.Groups[1].Value;
				}
			}
		}
		catch (IOException ex)
		{
			Logger.Warn(T._("Failed to read version from '{0}': {1}", text, ex.Message), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Program.cs", 252);
		}
		return null;
	}
}
