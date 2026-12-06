using System;
using ETS2LA.Settings;

namespace ETS2LA.Networking.Updates;

[Serializable]
public class UpdaterSettings
{
	[NonSerialized]
	private static readonly Lazy<UpdaterSettings> _instance = new Lazy<UpdaterSettings>(() => new UpdaterSettings(loadSettings: true));

	[NonSerialized]
	private SettingsHandler? _settingsHandler;

	public string? SelectedSource { get; set; }

	public bool IsSourceSelectedByUser { get; set; }

	public string SelectedChannel { get; set; } = "release";

	public static UpdaterSettings Current => _instance.Value;

	public UpdaterSettings(bool loadSettings = false)
	{
		if (loadSettings)
		{
			_settingsHandler = new SettingsHandler();
			UpdaterSettings updaterSettings = _settingsHandler.Load<UpdaterSettings>("UpdaterSettings.json");
			if (updaterSettings != null)
			{
				SelectedSource = updaterSettings.SelectedSource;
				IsSourceSelectedByUser = updaterSettings.IsSourceSelectedByUser;
				SelectedChannel = updaterSettings.SelectedChannel;
			}
			_settingsHandler.RegisterListener<UpdaterSettings>("UpdaterSettings.json", OnSettingsChanged);
		}
	}

	public UpdaterSettings()
	{
	}

	public void Save()
	{
		_settingsHandler?.Save("UpdaterSettings.json", this);
	}

	public void OnSettingsChanged(UpdaterSettings newSettings)
	{
		SelectedSource = newSettings.SelectedSource;
		IsSourceSelectedByUser = newSettings.IsSourceSelectedByUser;
		SelectedChannel = newSettings.SelectedChannel;
	}
}
