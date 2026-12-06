using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ETS2LA.Audio;
using ETS2LA.Backend.Events;
using ETS2LA.Controls;
using ETS2LA.Controls.Defaults;
using ETS2LA.Game;
using ETS2LA.Game.Data;
using ETS2LA.Game.PmdFiles;
using ETS2LA.Game.PpdFiles;
using ETS2LA.Game.SiiFiles;
using ETS2LA.Game.Telemetry;
using ETS2LA.Logging;
using ETS2LA.Notifications;
using ETS2LA.Settings.Global;
using ETS2LA.Shared;
using ETS2LA.Translations;

namespace ETS2LA.State;

public class ApplicationState
{
	private static readonly Lazy<ApplicationState> _instance = new Lazy<ApplicationState>(() => new ApplicationState());

	private volatile bool shutdown;

	public Dictionary<DrivingMode, string> DrivingModeTranslation = new Dictionary<DrivingMode, string>
	{
		{
			DrivingMode.AdaptiveCruiseControlOnly,
			T._("Adaptive Cruise Control Only")
		},
		{
			DrivingMode.FullSelfDriving,
			T._("Full Self-Driving")
		},
		{
			DrivingMode.LaneAssistOnly,
			T._("Lane Assist Only")
		}
	};

	private float _desiredSpeed;

	private float _yieldCap;

	private long _yieldUntil;

	private float _appliedNoLimitSpeed;

	private long _noLimitSince;

	private readonly object _yieldLock = new object();

	private long _yieldCapUntil;

	public volatile ServiceGoal? Service;

	public volatile ServiceSearch? ServiceSearchRequest;

	public Dictionary<Units, string> DisplayUnitsTranslation = new Dictionary<Units, string>
	{
		{
			Units.Metric,
			T._("Metric")
		},
		{
			Units.Imperial,
			T._("Imperial")
		},
		{
			Units.Scientific,
			T._("Scientific")
		}
	};

	private GameTelemetryData latestTelemetryData = new GameTelemetryData();

	private AssistanceSettings assistanceSettings;

	private StateSettings stateSettings;

	private float lastSpeedLimit;

	private bool _lastLimitWasNoLimit;

	private CancellationTokenSource? increaseHeldToken;

	private CancellationTokenSource? decreaseHeldToken;

	private Task? parsingTask;

	public static ApplicationState Current => _instance.Value;

	public DrivingMode DrivingMode { get; set; } = DrivingMode.FullSelfDriving;

	public bool EnableAssists { get; set; }

	public float DesiredSpeed
	{
		get
		{
			if (Environment.TickCount64 >= Interlocked.Read(in _yieldUntil))
			{
				return _desiredSpeed;
			}
			return SpeedRules.Yield(_desiredSpeed, _yieldCap);
		}
		set
		{
			_desiredSpeed = value;
		}
	}

	public Units DisplayUnits { get; set; }

	public bool IsGameRunning { get; set; }

	public GameType? RunningGameType { get; set; }

	public string? RunningGameVersion { get; set; }

	public Installation? RunningGame { get; set; }

	public ApplicationState()
	{
		Events.Current.Subscribe<GameTelemetryData>(GameTelemetry.Current.EventString, HandleTelemetryUpdate);
		Events.Current.Subscribe<float>("TelemetryEvents.SpeedLimitChanged", HandleSpeedLimitChanged);
		ControlsBackend.Current.On(DefaultControls.Cancel.Id, HandleCancel);
		ControlsBackend.Current.On(DefaultControls.Increase.Id, HandleIncrease);
		ControlsBackend.Current.On(DefaultControls.Decrease.Id, HandleDecrease);
		assistanceSettings = AssistanceSettings.Current;
		StateSettingsHandler.Current.OnSettingsChanged += HandleSettingsChanged;
		HandleSettingsChanged(StateSettingsHandler.Current.GetSettings());
	}

	private void HandleSettingsChanged(StateSettings newStateSettings)
	{
		stateSettings = newStateSettings;
		DisplayUnits = newStateSettings.DisplayUnits;
	}

	private void HandleTelemetryUpdate(GameTelemetryData data)
	{
		latestTelemetryData = data;
		ApplyNoLimitSpeed(data.truckFloat.speedLimit, data.truckFloat.speed);
		_desiredSpeed = SpeedRules.Cap(_desiredSpeed, AssistanceSettings.Current.MaximumSpeed);
		if (data.sdkActive)
		{
			IsGameRunning = true;
			RunningGameType = ((!(data.scsValues.game == "ETS2")) ? GameType.AmericanTruckSimulator : GameType.EuroTruckSimulator2);
			RunningGameVersion = data.scsValues.versionMajor + "." + data.scsValues.versionMinor;
			if (RunningGame != null && RunningGame.Type != RunningGameType)
			{
				Logger.Info(T._("Detected a switch to {0}, waiting for its game data to be parsed.", RunningGameType), "C:\\Users\\dev\\arc-harita\\autodrive_kaynak\\ETS2LA.State\\Program.cs", 75);
				Installation? runningGame = RunningGame;
				RunningGame = null;
				Task.Run((Action)runningGame.ClearParsedData);
			}
			if (RunningGame == null && (parsingTask == null || parsingTask.IsCompleted))
			{
				parsingTask = WaitForParseSuccessful();
			}
		}
		else
		{
			IsGameRunning = false;
		}
	}

	public void Shutdown()
	{
		shutdown = true;
	}

	public void YieldSpeed(float cap)
	{
		lock (_yieldLock)
		{
			long tickCount = Environment.TickCount64;
			if (tickCount >= _yieldCapUntil || cap <= _yieldCap)
			{
				_yieldCap = cap;
				_yieldCapUntil = tickCount + 500;
			}
			Interlocked.Exchange(ref _yieldUntil, tickCount + 500);
		}
	}

	private void RoundToNearestUnit()
	{
		switch (DisplayUnits)
		{
		case Units.Metric:
			_desiredSpeed = (float)(Math.Round((double)_desiredSpeed * 3.6) / 3.6);
			break;
		case Units.Imperial:
			_desiredSpeed = (float)(Math.Round((double)_desiredSpeed * 2.237) / 2.237);
			break;
		case Units.Scientific:
			_desiredSpeed = (float)Math.Round(_desiredSpeed);
			break;
		}
	}

	private void ApplyLimits()
	{
		float maximumSpeed = AssistanceSettings.Current.MaximumSpeed;
		if (_desiredSpeed > maximumSpeed && maximumSpeed > 0f)
		{
			_desiredSpeed = maximumSpeed;
			AudioHandler.Current.Play(DefaultAudio.Refuse, 1, null, overrideCurrent: true);
		}
		else if (_desiredSpeed < 0f)
		{
			_desiredSpeed = 0f;
			AudioHandler.Current.Play(DefaultAudio.Refuse, 1, null, overrideCurrent: true);
		}
	}

	private float SnapTo10s(float increase)
	{
		if (!stateSettings.SnapTo10s)
		{
			return _desiredSpeed + increase;
		}
		float num = UnitConversions.FromScientificUnits(UnitType.Speed, _desiredSpeed, DisplayUnits);
		float num2 = num + UnitConversions.FromScientificUnits(UnitType.Speed, increase, DisplayUnits);
		float num3 = (float)(Math.Floor((num + 0.1f) / 10f) * 10.0);
		float num4 = (float)(Math.Floor((num2 + 0.1f) / 10f) * 10.0);
		if (num3 != num4 && num4 > num3)
		{
			return UnitConversions.ToScientificUnits(UnitType.Speed, num4, DisplayUnits);
		}
		return _desiredSpeed + increase;
	}

	private float ApplyOffsets(float speedlimit)
	{
		speedlimit += speedlimit * stateSettings.DesiredSpeedPercentageOffset / 100f;
		speedlimit += stateSettings.DesiredSpeedStaticOffset;
		return speedlimit;
	}

	private float NoLimitTarget()
	{
		return SpeedRules.NoLimitTarget(StateSettingsHandler.Current.GetSettings().NoLimitSpeed, AssistanceSettings.Current.MaximumSpeed);
	}

	private float EngageSpeed()
	{
		bool flag = !AssistanceSettings.Current.EnabledTrafficRules.Contains(TrafficRule.Speedlimits);
		float num = (flag ? 0f : latestTelemetryData.truckFloat.speedLimit);
		return SpeedRules.Engage((num > 0f) ? ApplyOffsets(num) : 0f, latestTelemetryData.truckFloat.speed, stateSettings.FallbackSpeed, NoLimitTarget(), flag);
	}

	private void ApplyNoLimitSpeed(float speedLimit, float truckSpeed)
	{
		bool flag = !AssistanceSettings.Current.EnabledTrafficRules.Contains(TrafficRule.Speedlimits);
		if (!(_desiredSpeed > 0f) || !((speedLimit <= 0f) | flag))
		{
			_noLimitSince = 0L;
			_appliedNoLimitSpeed = 0f;
			return;
		}
		long tickCount = Environment.TickCount64;
		if (_noLimitSince == 0L)
		{
			_noLimitSince = tickCount;
		}
		float num = NoLimitTarget();
		if (_appliedNoLimitSpeed != num && SpeedRules.NoLimitReady(flag, tickCount - _noLimitSince, truckSpeed))
		{
			_appliedNoLimitSpeed = num;
			lastSpeedLimit = num;
			_lastLimitWasNoLimit = true;
			_desiredSpeed = num;
		}
	}

	private void HandleSpeedLimitChanged(float newSpeedLimit)
	{
		if (AssistanceSettings.Current.EnabledTrafficRules.Contains(TrafficRule.Speedlimits) && _desiredSpeed != 0f && !(newSpeedLimit <= 0f))
		{
			newSpeedLimit = ApplyOffsets(newSpeedLimit);
			_desiredSpeed = SpeedRules.OnNewLimit(newSpeedLimit, _desiredSpeed, lastSpeedLimit, _lastLimitWasNoLimit, AssistanceSettings.Current.MaximumSpeed);
			lastSpeedLimit = newSpeedLimit;
			_lastLimitWasNoLimit = false;
			RoundToNearestUnit();
			ApplyLimits();
			NotificationHandler.Current.SendNotification(new Notification
			{
				Id = "ApplicationState.SpeedLimitChanged",
				Title = T._("Speed limit changed"),
				Content = T._("New limit {0} {1}", (int)Math.Round(UnitConversions.FromScientificUnits(UnitType.Speed, newSpeedLimit, DisplayUnits), 0), UnitConversions.GetUnitAbbreviation(UnitType.Speed, DisplayUnits))
			});
		}
	}

	private void HandleCancel(object sender, ControlChangeEventArgs e)
	{
		if ((bool)e.NewValue)
		{
			return;
		}
		if (EnableAssists)
		{
			AudioHandler.Current.Play(DefaultAudio.Disengage, 1, null, overrideCurrent: true);
			EnableAssists = false;
			NotificationHandler.Current.CloseNotification("ApplicationState.DesiredSpeedChanged");
			NotificationHandler.Current.SendNotification(new Notification
			{
				Id = "ApplicationState.AssistStatus",
				Title = T._("Assists Disabled"),
				Content = T._("All driving assists have been disabled."),
				CloseAfter = 2f
			});
			return;
		}
		DrivingMode++;
		if (DrivingMode > DrivingMode.LaneAssistOnly)
		{
			DrivingMode = DrivingMode.AdaptiveCruiseControlOnly;
		}
		NotificationHandler.Current.SendNotification(new Notification
		{
			Id = "ApplicationState.DrivingModeChanged",
			Title = DrivingModeTranslation[DrivingMode],
			Content = T._("Driving mode changed, press Cancel/MODE again to cycle through the modes.")
		});
		switch (DrivingMode)
		{
		case DrivingMode.AdaptiveCruiseControlOnly:
			AudioHandler.Current.Play(DefaultAudio.PreAlert, 1, null, overrideCurrent: true);
			break;
		case DrivingMode.FullSelfDriving:
			AudioHandler.Current.Play(DefaultAudio.SoftWarning, 1, null, overrideCurrent: true);
			break;
		case DrivingMode.LaneAssistOnly:
			AudioHandler.Current.Play(DefaultAudio.PreAlert, 1, null, overrideCurrent: true);
			break;
		}
	}

	private void KeybindHeldLoop(CancellationToken token, float mult)
	{
		bool flag = true;
		while (!token.IsCancellationRequested)
		{
			switch (DisplayUnits)
			{
			case Units.Metric:
			{
				float num2 = UnitConversions.ToScientificUnits(UnitType.Speed, stateSettings.SpeedControlStepSize, Units.Metric);
				_desiredSpeed = SnapTo10s(num2 * mult);
				break;
			}
			case Units.Imperial:
			{
				float num = UnitConversions.ToScientificUnits(UnitType.Speed, stateSettings.SpeedControlStepSize, Units.Imperial);
				_desiredSpeed = SnapTo10s(num * mult);
				break;
			}
			case Units.Scientific:
				_desiredSpeed += (float)stateSettings.SpeedControlStepSize * mult;
				break;
			}
			RoundToNearestUnit();
			ApplyLimits();
			NotificationHandler.Current.SendNotification(new Notification
			{
				Id = "ApplicationState.DesiredSpeedChanged",
				Title = Math.Round(UnitConversions.FromScientificUnits(UnitType.Speed, _desiredSpeed, DisplayUnits), 0) + " " + UnitConversions.GetUnitAbbreviation(UnitType.Speed, DisplayUnits),
				Content = T._("Target speed changed. Current speedlimit: {0} {1}. Offsets are carried over on speedlimit change.", (int)Math.Round(UnitConversions.FromScientificUnits(UnitType.Speed, lastSpeedLimit, DisplayUnits), 0), UnitConversions.GetUnitAbbreviation(UnitType.Speed, DisplayUnits)),
				CloseAfter = 2f
			});
			if (flag)
			{
				flag = false;
				Thread.Sleep(500);
			}
			else
			{
				Thread.Sleep(200);
			}
		}
	}

	private void HandleIncrease(object sender, ControlChangeEventArgs e)
	{
		if ((bool)e.NewValue)
		{
			increaseHeldToken = new CancellationTokenSource();
			CancellationToken token = increaseHeldToken.Token;
			Task.Run(() =>
			{
				KeybindHeldLoop(token, 1f);
			});
		}
		else
		{
			increaseHeldToken?.Cancel();
			increaseHeldToken?.Dispose();
			increaseHeldToken = null;
		}
		if (!EnableAssists)
		{
			if (latestTelemetryData.truckFloat.speed > _desiredSpeed + 1.388889f)
			{
				_desiredSpeed = latestTelemetryData.truckFloat.speed;
			}
			if (_desiredSpeed == 0f)
			{
				_desiredSpeed = EngageSpeed();
			}
			EnableAssists = true;
			AudioHandler.Current.Play(DefaultAudio.Engage, 1, null, overrideCurrent: true);
			NotificationHandler.Current.SendNotification(new Notification
			{
				Id = "ApplicationState.AssistStatus",
				Title = T._("Assists Enabled"),
				Content = T._("All driving assists have been enabled."),
				CloseAfter = 2f
			});
		}
	}

	private void HandleDecrease(object sender, ControlChangeEventArgs e)
	{
		if ((bool)e.NewValue)
		{
			decreaseHeldToken = new CancellationTokenSource();
			CancellationToken token = decreaseHeldToken.Token;
			Task.Run(() =>
			{
				KeybindHeldLoop(token, -1f);
			});
		}
		else
		{
			decreaseHeldToken?.Cancel();
			decreaseHeldToken?.Dispose();
			decreaseHeldToken = null;
		}
		Set();
	}

	public void SetAssistsEnabled(bool enabled)
	{
		if (enabled != EnableAssists)
		{
			if (enabled)
			{
				Set();
			}
			else
			{
				HandleCancel(this, new ControlChangeEventArgs(false, DefaultControls.Cancel));
			}
		}
	}

	private void Set()
	{
		if (!EnableAssists)
		{
			if (assistanceSettings.SetSpeedBehaviourOption == SetSpeedBehaviour.CurrentSpeed)
			{
				_desiredSpeed = latestTelemetryData.truckFloat.speed;
			}
			else if (assistanceSettings.SetSpeedBehaviourOption == SetSpeedBehaviour.SpeedLimit)
			{
				_desiredSpeed = EngageSpeed();
			}
			EnableAssists = true;
			AudioHandler.Current.Play(DefaultAudio.Engage, 1, null, overrideCurrent: true);
			NotificationHandler.Current.SendNotification(new Notification
			{
				Id = "ApplicationState.AssistStatus",
				Title = T._("Assists Enabled"),
				Content = T._("All driving assists have been enabled."),
				CloseAfter = 2f
			});
		}
	}

	private async Task WaitForParseSuccessful()
	{
		while (!shutdown)
		{
			foreach (Installation install in GameHandler.Current.Installations)
			{
				if (RunningGame != null)
				{
					break;
				}
				if (install.Type == RunningGameType)
				{
					Vector3Double coordinate = latestTelemetryData.truckPlacement.coordinate;
					bool forceBefore = DataSettings.Current.ForceMapLoad;
					if (coordinate.X != 0.0 || coordinate.Z != 0.0)
					{
						DataSettings.Current.ForceMapLoad = true;
					}
					bool flag = await Task.Run(() => install.Parse());
					DataSettings.Current.ForceMapLoad = forceBefore;
					if (flag && install.Type == RunningGameType)
					{
						RunningGame = install;
						SiiFileHandler.Current.SetFileSystem(RunningGame.GetFileSystem());
						PpdFileHandler.Current.SetFileSystem(RunningGame.GetFileSystem());
						PmdFileHandler.Current.SetFileSystem(RunningGame.GetFileSystem());
					}
					else if (flag)
					{
						install.ClearParsedData();
					}
				}
			}
			if (RunningGame != null && RunningGame.Type == RunningGameType)
			{
				break;
			}
			await Task.Delay(5000);
		}
	}
}
