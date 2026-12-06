using System;
using System.Collections.Generic;

namespace ETS2LA.Settings.Global;

[Serializable]
public class AssistanceSettings
{
	[NonSerialized]
	private static readonly Lazy<AssistanceSettings> _instance = new Lazy<AssistanceSettings>(() => new AssistanceSettings(loadSettings: true));

	[NonSerialized]
	private SettingsHandler? _settingsHandler;

	public static AssistanceSettings Current => _instance.Value;

	public bool SeparateCruiseAndSteering { get; set; }

	public bool PauseWhenUnstable { get; set; } = true;

	public AccelerationResponseOption AccelerationResponse { get; set; } = AccelerationResponseOption.Normal;

	public SteeringSensitivityOption SteeringSensitivity { get; set; } = SteeringSensitivityOption.Normal;

	public FollowingDistanceOption FollowingDistance { get; set; } = FollowingDistanceOption.Normal;

	public SetSpeedBehaviour SetSpeedBehaviourOption { get; set; }

	public SpeedLimitWarning SpeedLimitWarningOption { get; set; } = SpeedLimitWarning.Visual;

	public CollisionAvoidance CollisionAvoidanceOption { get; set; } = CollisionAvoidance.Early;

	public float MaximumSpeed { get; set; }

	public List<TrafficRule> EnabledTrafficRules { get; set; } = new List<TrafficRule>
	{
		TrafficRule.TrafficLights,
		TrafficRule.Gates,
		TrafficRule.Speedlimits
	};

	[Obsolete("Use EnabledTrafficRules instead.")]
	public bool IgnoreTrafficRules
	{
		get
		{
			if (!EnabledTrafficRules.Contains(TrafficRule.TrafficLights))
			{
				return !EnabledTrafficRules.Contains(TrafficRule.Speedlimits);
			}
			return false;
		}
	}

	public AssistanceSettings(bool loadSettings = false)
	{
		if (loadSettings)
		{
			_settingsHandler = new SettingsHandler();
			AssistanceSettings assistanceSettings = _settingsHandler.Load<AssistanceSettings>("AssistanceSettings.json");
			if (assistanceSettings != null)
			{
				SeparateCruiseAndSteering = assistanceSettings.SeparateCruiseAndSteering;
				PauseWhenUnstable = assistanceSettings.PauseWhenUnstable;
				AccelerationResponse = assistanceSettings.AccelerationResponse;
				SteeringSensitivity = assistanceSettings.SteeringSensitivity;
				FollowingDistance = assistanceSettings.FollowingDistance;
				SetSpeedBehaviourOption = assistanceSettings.SetSpeedBehaviourOption;
				SpeedLimitWarningOption = assistanceSettings.SpeedLimitWarningOption;
				CollisionAvoidanceOption = assistanceSettings.CollisionAvoidanceOption;
				MaximumSpeed = assistanceSettings.MaximumSpeed;
				EnabledTrafficRules = assistanceSettings.EnabledTrafficRules;
			}
			_settingsHandler.RegisterListener<AssistanceSettings>("AssistanceSettings.json", OnSettingsChanged);
		}
	}

	public AssistanceSettings()
	{
	}

	public void Save()
	{
		_settingsHandler?.Save("AssistanceSettings.json", this);
	}

	public void OnSettingsChanged(AssistanceSettings newSettings)
	{
		SeparateCruiseAndSteering = newSettings.SeparateCruiseAndSteering;
		PauseWhenUnstable = newSettings.PauseWhenUnstable;
		AccelerationResponse = newSettings.AccelerationResponse;
		SteeringSensitivity = newSettings.SteeringSensitivity;
		FollowingDistance = newSettings.FollowingDistance;
		SetSpeedBehaviourOption = newSettings.SetSpeedBehaviourOption;
		SpeedLimitWarningOption = newSettings.SpeedLimitWarningOption;
		CollisionAvoidanceOption = newSettings.CollisionAvoidanceOption;
		MaximumSpeed = newSettings.MaximumSpeed;
		EnabledTrafficRules = newSettings.EnabledTrafficRules;
	}
}
