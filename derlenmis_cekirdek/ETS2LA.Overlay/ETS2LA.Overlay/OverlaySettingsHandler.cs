using System;
using ETS2LA.Settings;

namespace ETS2LA.Overlay;

public class OverlaySettingsHandler
{
	private static readonly Lazy<OverlaySettingsHandler> _instance = new Lazy<OverlaySettingsHandler>(() => new OverlaySettingsHandler());

	private SettingsHandler _settingsHandler;

	private OverlaySettings _settings;

	public static OverlaySettingsHandler Current => _instance.Value;

	public event Action<OverlaySettings>? OnSettingsUpdated;

	public OverlaySettingsHandler()
	{
		_settingsHandler = new SettingsHandler();
		_settings = _settingsHandler.Load<OverlaySettings>("OverlaySettings.json");
		_settingsHandler.RegisterListener<OverlaySettings>("OverlaySettings.json", OnSettingsChanged);
	}

	public void Save()
	{
		_settingsHandler.Save("OverlaySettings.json", _settings);
	}

	public OverlaySettings GetSettings()
	{
		return _settings;
	}

	private void OnSettingsChanged(OverlaySettings overlaySettings)
	{
		_settings = overlaySettings;
		OnSettingsUpdated?.Invoke(_settings);
	}
}
