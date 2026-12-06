using System.Collections.Generic;
using System.IO;
using Microsoft.Win32;

namespace ETS2LA.Game.Steam;

internal class SteamHandler
{
	public const string EuroTruckSimulator2AppId = "227300";

	public const string AmericanTruckSimulatorAppId = "270880";

	public static string GetLibraryVdfPath()
	{
		return Path.Combine((Registry.GetValue("HKEY_CURRENT_USER\\SOFTWARE\\Valve\\Steam", "SteamPath", null) as string) ?? "C:\\Program Files (x86)\\Steam", "steamapps", "libraryfolders.vdf");
	}

	public static List<SteamLibrary> GetLibraries()
	{
		string libraryVdfPath = GetLibraryVdfPath();
		List<SteamLibrary> list = new List<SteamLibrary>();
		if (!File.Exists(libraryVdfPath))
		{
			return list;
		}
		string[] array = File.ReadAllLines(libraryVdfPath);
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (text.StartsWith("\"path\""))
			{
				list.Add(new SteamLibrary
				{
					Path = text.Split('"')[3]
				});
			}
		}
		return list;
	}

	public static Dictionary<string, string> FindGamesInLibraries(List<string> appIds)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		foreach (SteamLibrary library in GetLibraries())
		{
			string text = Path.Combine(library.Path, "steamapps");
			foreach (string appId in appIds)
			{
				if (dictionary.ContainsKey(appId))
				{
					continue;
				}
				string installDir = GetInstallDir(text, appId);
				if (installDir != null)
				{
					string text2 = Path.Combine(text, "common", installDir);
					if (Directory.Exists(text2))
					{
						dictionary[appId] = text2;
					}
				}
			}
		}
		return dictionary;
	}

	private static string? GetInstallDir(string steamAppsPath, string appId)
	{
		string path = Path.Combine(steamAppsPath, "appmanifest_" + appId + ".acf");
		if (!File.Exists(path))
		{
			return null;
		}
		string[] array = File.ReadAllLines(path);
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (text.StartsWith("\"installdir\""))
			{
				return text.Split('"')[3];
			}
		}
		return null;
	}
}
