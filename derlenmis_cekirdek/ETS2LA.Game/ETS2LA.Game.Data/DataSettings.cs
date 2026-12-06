using System;
using ETS2LA.Settings;

namespace ETS2LA.Game.Data;

[Serializable]
public class DataSettings
{
	[NonSerialized]
	private static readonly Lazy<DataSettings> _instance = new Lazy<DataSettings>(() => new DataSettings(loadSettings: true));

	[NonSerialized]
	private SettingsHandler? _settingsHandler;

	public DataFidelity DataFidelity { get; set; } = DataFidelity.Medium;

	public CurveQuality CurveQuality { get; set; } = CurveQuality.MatchGame;

	public bool ForceBaseMapName { get; set; }

	public bool ForceMapLoad { get; set; }

	public static DataSettings Current => _instance.Value;

	public DataSettings(bool loadSettings = false)
	{
		if (loadSettings)
		{
			_settingsHandler = new SettingsHandler();
			DataSettings dataSettings = _settingsHandler.Load<DataSettings>("DataSettings.json");
			if (dataSettings != null)
			{
				DataFidelity = dataSettings.DataFidelity;
				CurveQuality = dataSettings.CurveQuality;
				ForceBaseMapName = dataSettings.ForceBaseMapName;
				ForceMapLoad = dataSettings.ForceMapLoad;
			}
			_settingsHandler.RegisterListener<DataSettings>("DataSettings.json", OnSettingsChanged);
		}
	}

	public DataSettings()
	{
	}

	public void Save()
	{
		_settingsHandler?.Save("DataSettings.json", this);
	}

	public void OnSettingsChanged(DataSettings newSettings)
	{
		DataFidelity = newSettings.DataFidelity;
		CurveQuality = newSettings.CurveQuality;
		ForceBaseMapName = newSettings.ForceBaseMapName;
		ForceMapLoad = newSettings.ForceMapLoad;
	}
}
