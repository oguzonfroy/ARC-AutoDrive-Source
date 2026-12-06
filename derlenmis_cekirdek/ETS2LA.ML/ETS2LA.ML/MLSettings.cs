using System;
using ETS2LA.Settings;

namespace ETS2LA.ML;

[Serializable]
public class MLSettings
{
	[NonSerialized]
	private static readonly Lazy<MLSettings> _instance = new Lazy<MLSettings>(() => new MLSettings(loadSettings: true));

	[NonSerialized]
	private SettingsHandler? _settingsHandler;

	public static MLSettings Current => _instance.Value;

	public bool RenderVisionCameras { get; set; }

	public MLSettings(bool loadSettings = false)
	{
		if (loadSettings)
		{
			_settingsHandler = new SettingsHandler();
			MLSettings mLSettings = _settingsHandler.Load<MLSettings>("MLSettings.json");
			if (mLSettings != null)
			{
				RenderVisionCameras = mLSettings.RenderVisionCameras;
			}
		}
	}

	public MLSettings()
	{
	}

	public void Save()
	{
		_settingsHandler?.Save("MLSettings.json", this);
	}
}
