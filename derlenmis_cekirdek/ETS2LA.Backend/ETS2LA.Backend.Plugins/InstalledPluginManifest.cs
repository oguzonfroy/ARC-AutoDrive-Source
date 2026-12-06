using System;
using System.Collections.Generic;
using System.IO;
using ETS2LA.Logging;
using ETS2LA.Settings;
using ETS2LA.Translations;

namespace ETS2LA.Backend.Plugins;

[Serializable]
public class InstalledPluginManifest
{
	[NonSerialized]
	private static readonly Lazy<InstalledPluginManifest> _instance = new Lazy<InstalledPluginManifest>(() => new InstalledPluginManifest(loadSettings: true));

	[NonSerialized]
	private SettingsHandler? _settingsHandler;

	public static InstalledPluginManifest Current => _instance.Value;

	public List<InstalledPlugin> InstalledPlugins { get; set; } = new List<InstalledPlugin>();

	public InstalledPluginManifest(bool loadSettings = false)
	{
		if (!loadSettings)
		{
			return;
		}
		_settingsHandler = new SettingsHandler();
		InstalledPluginManifest installedPluginManifest = _settingsHandler.Load<InstalledPluginManifest>("InstalledPluginManifest.json");
		if (installedPluginManifest != null)
		{
			InstalledPlugins = installedPluginManifest.InstalledPlugins;
			int num = 0;
			while (num < InstalledPlugins.Count)
			{
				InstalledPlugin installedPlugin = InstalledPlugins[num];
				if (!File.Exists(installedPlugin.DllPath))
				{
					InstalledPlugins.RemoveAt(num);
					Logger.Warn(T._("Plugin '{0}' is missing its DLL at '{1}' and has been removed.", installedPlugin.Id ?? "Unknown", installedPlugin.DllPath ?? "Unknown"), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Settings.cs", 57);
				}
				else
				{
					num++;
				}
			}
		}
		_settingsHandler.RegisterListener<InstalledPluginManifest>("InstalledPluginManifest.json", OnSettingsChanged);
	}

	public InstalledPluginManifest()
	{
	}

	public void Save()
	{
		_settingsHandler?.Save("InstalledPluginManifest.json", this);
	}

	public void OnSettingsChanged(InstalledPluginManifest newSettings)
	{
		InstalledPlugins = newSettings.InstalledPlugins;
	}
}
