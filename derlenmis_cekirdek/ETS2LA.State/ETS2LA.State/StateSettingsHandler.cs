using System;
using ETS2LA.Settings;

namespace ETS2LA.State;

public class StateSettingsHandler
{
	private static readonly Lazy<StateSettingsHandler> _instance = new Lazy<StateSettingsHandler>(() => new StateSettingsHandler());

	private SettingsHandler _settingsHandler;

	private StateSettings _settings;

	public static StateSettingsHandler Current => _instance.Value;

	public event Action<StateSettings> OnSettingsChanged;

	public StateSettingsHandler()
	{
		_settingsHandler = new SettingsHandler();
		_settings = _settingsHandler.Load<StateSettings>("StateSettings.json");
		_settingsHandler.RegisterListener<StateSettings>("StateSettings.json", OnSettingsChangedInternal);
	}

	public void Save()
	{
		_settingsHandler.Save("StateSettings.json", _settings);
	}

	public StateSettings GetSettings()
	{
		return _settings;
	}

	private void OnSettingsChangedInternal(StateSettings stateSettings)
	{
		_settings = stateSettings;
		OnSettingsChanged?.Invoke(_settings);
	}
}
