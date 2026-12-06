using System;

namespace ETS2LA.Settings.Global;

[Serializable]
public class UserSettings
{
	[NonSerialized]
	private static readonly Lazy<UserSettings> _instance = new Lazy<UserSettings>(() => new UserSettings(loadSettings: true));

	[NonSerialized]
	private SettingsHandler? _settingsHandler;

	public static UserSettings Current => _instance.Value;

	public string UserId { get; set; } = Guid.NewGuid().ToString();

	public bool IsTelemetryEnabled { get; set; } = true;

	public string DisplayLanguage { get; set; } = "en";

	public UserSettings(bool loadSettings = false)
	{
		if (loadSettings)
		{
			_settingsHandler = new SettingsHandler();
			UserSettings userSettings = _settingsHandler.Load<UserSettings>("UserSettings.json");
			if (userSettings != null)
			{
				UserId = userSettings.UserId;
				IsTelemetryEnabled = userSettings.IsTelemetryEnabled;
				DisplayLanguage = userSettings.DisplayLanguage;
			}
			else
			{
				Save();
			}
			_settingsHandler.RegisterListener<UserSettings>("UserSettings.json", OnSettingsChanged);
		}
	}

	public UserSettings()
	{
	}

	public void Save()
	{
		_settingsHandler?.Save("UserSettings.json", this);
	}

	public void OnSettingsChanged(UserSettings newSettings)
	{
		UserId = newSettings.UserId;
		IsTelemetryEnabled = newSettings.IsTelemetryEnabled;
		DisplayLanguage = newSettings.DisplayLanguage;
	}
}
