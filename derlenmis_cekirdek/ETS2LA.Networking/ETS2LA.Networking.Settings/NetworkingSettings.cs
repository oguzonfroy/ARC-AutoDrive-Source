using System;
using ETS2LA.Networking.Users;
using ETS2LA.Settings;

namespace ETS2LA.Networking.Settings;

[Serializable]
public class NetworkingSettings
{
	[NonSerialized]
	private static readonly Lazy<NetworkingSettings> _instance = new Lazy<NetworkingSettings>(() => new NetworkingSettings(loadSettings: true));

	[NonSerialized]
	private SettingsHandler? _settingsHandler;

	public static NetworkingSettings Current => _instance.Value;

	public User CurrentUser { get; set; } = new User();

	public ApiServer? CurrentApiServer { get; set; }

	public NetworkingSettings(bool loadSettings = false)
	{
		if (loadSettings)
		{
			_settingsHandler = new SettingsHandler();
			NetworkingSettings networkingSettings = _settingsHandler.Load<NetworkingSettings>("NetworkingSettings.json");
			if (networkingSettings != null)
			{
				CurrentUser = networkingSettings.CurrentUser ?? new User();
				CurrentApiServer = networkingSettings.CurrentApiServer;
			}
			if (CurrentUser.Id == Guid.Empty)
			{
				CurrentUser.Id = Guid.NewGuid();
				Save();
			}
			_settingsHandler.RegisterListener<NetworkingSettings>("NetworkingSettings.json", OnSettingsChanged);
		}
	}

	public NetworkingSettings()
	{
	}

	public void Save()
	{
		_settingsHandler?.Save("NetworkingSettings.json", this);
	}

	public void OnSettingsChanged(NetworkingSettings newSettings)
	{
		CurrentUser = newSettings.CurrentUser;
		CurrentApiServer = newSettings.CurrentApiServer;
	}
}
