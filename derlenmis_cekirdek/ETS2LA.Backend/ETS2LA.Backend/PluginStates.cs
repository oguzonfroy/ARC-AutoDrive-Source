using System;
using System.Collections.Generic;
using ETS2LA.Settings;

namespace ETS2LA.Backend;

[Serializable]
public class PluginStates
{
	[NonSerialized]
	private static readonly Lazy<PluginStates> _instance = new Lazy<PluginStates>(() => Load());

	public static readonly string[] DefaultEnabled = new string[5] { "tumppi066.pathfinding", "tumppi066.laneassist", "tumppi066.adaptivecruisecontrol", "arc.discord", "tumppi066.visualizationsockets" };

	public static readonly string[] Retired = new string[1] { "airskye1.discordrichpresencep" };

	public Dictionary<string, bool> Enabled = new Dictionary<string, bool>();

	[NonSerialized]
	private SettingsHandler? _settingsHandler;

	[NonSerialized]
	private readonly object _lock = new object();

	public static PluginStates Current => _instance.Value;

	private static PluginStates Load()
	{
		SettingsHandler settingsHandler = new SettingsHandler();
		PluginStates pluginStates = settingsHandler.Load<PluginStates>("ArcPluginStates.json") ?? new PluginStates();
		PluginStates pluginStates2 = pluginStates;
		if (pluginStates2.Enabled == null)
		{
			pluginStates2.Enabled = new Dictionary<string, bool>();
		}
		pluginStates._settingsHandler = settingsHandler;
		return pluginStates;
	}

	public bool ShouldEnable(string pluginId)
	{
		if (Retired.Contains(pluginId))
		{
			return false;
		}
		lock (_lock)
		{
			bool value;
			return Enabled.TryGetValue(pluginId, out value) ? value : DefaultEnabled.Contains(pluginId);
		}
	}

	public void Remember(string pluginId, bool enabled)
	{
		lock (_lock)
		{
			if (!Enabled.TryGetValue(pluginId, out var value) || value != enabled)
			{
				Enabled[pluginId] = enabled;
				_settingsHandler?.Save("ArcPluginStates.json", this);
			}
		}
	}
}
