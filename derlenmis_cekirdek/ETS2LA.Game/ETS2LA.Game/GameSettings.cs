using System;
using System.Collections.Generic;
using ETS2LA.Settings;

namespace ETS2LA.Game;

[Serializable]
public class GameSettings
{
	[NonSerialized]
	private static readonly Lazy<GameSettings> _instance = new Lazy<GameSettings>(() => new GameSettings(loadSettings: true));

	[NonSerialized]
	private SettingsHandler? _settingsHandler;

	public List<string> ManualGamePaths { get; set; } = new List<string>();

	public bool EnableModernOutputForPedals { get; set; }

	public List<string> IgnoredMods { get; set; } = new List<string>();

	public static GameSettings Current => _instance.Value;

	public GameSettings(bool loadSettings = false)
	{
		if (loadSettings)
		{
			_settingsHandler = new SettingsHandler();
			GameSettings gameSettings = _settingsHandler.Load<GameSettings>("GameSettings.json");
			if (gameSettings != null)
			{
				ManualGamePaths = gameSettings.ManualGamePaths;
				EnableModernOutputForPedals = gameSettings.EnableModernOutputForPedals;
				IgnoredMods = gameSettings.IgnoredMods;
			}
		}
	}

	public GameSettings()
	{
	}

	public void Save()
	{
		_settingsHandler?.Save("GameSettings.json", this);
	}
}
