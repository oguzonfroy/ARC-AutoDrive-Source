using System;
using System.Linq;
using ETS2LA.Translations;

namespace ETS2LA.State;

[Serializable]
public class StateSettings
{
	public Units DisplayUnits;

	public Language DisplayLanguage = Languages.SupportedLanguages.FirstOrDefault((Language l) => l.Code == "en") ?? new Language
	{
		EnglishName = "English",
		NativeName = "English",
		Code = "en"
	};

	public int SpeedControlStepSize = 2;

	public bool SnapTo10s = true;

	public float FallbackSpeed = UnitConversions.ToScientificUnits(UnitType.Speed, 30f, Units.Metric);

	public float NoLimitSpeed;

	public float IndicatorLeadSeconds = 5f;

	public bool WatchRearTraffic = true;

	public bool OvertakeEnabled;

	public bool OvertakeWatchFirst = true;

	public float JunctionSpeed = UnitConversions.ToScientificUnits(UnitType.Speed, 30f, Units.Metric);

	public float DesiredSpeedStaticOffset;

	public float DesiredSpeedPercentageOffset;
}
