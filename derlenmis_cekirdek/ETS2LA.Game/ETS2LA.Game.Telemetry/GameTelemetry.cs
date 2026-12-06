using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Numerics;
using System.Threading;
using ETS2LA.Backend.Events;
using ETS2LA.Logging;
using ETS2LA.Notifications;
using ETS2LA.Shared;
using ETS2LA.Translations;

namespace ETS2LA.Game.Telemetry;

public class GameTelemetry
{
	private static readonly Lazy<GameTelemetry> _instance = new Lazy<GameTelemetry>(() => new GameTelemetry());

	public string EventString = "ETS2LA.Telemetry.Data";

	private MemoryReader reader;

	private GameTelemetryData? currentData = new GameTelemetryData();

	private bool shutdown;

	private string mmapName = "Local\\SCSTelemetry";

	private string mmapNameLinux = "/dev/shm/SCSTelemetry";

	private int mmapSize = 32768;

	private int stringSize = 64;

	private MemoryMappedFile? mmf;

	private MemoryMappedViewAccessor? accessor;

	private byte[] buffer = Array.Empty<byte>();

	private readonly Stopwatch sinceReconnect = Stopwatch.StartNew();

	private Dictionary<int, string> intToDays = new Dictionary<int, string>
	{
		{ 0, "Monday" },
		{ 1, "Tuesday" },
		{ 2, "Wednesday" },
		{ 3, "Thursday" },
		{ 4, "Friday" },
		{ 5, "Saturday" },
		{ 6, "Sunday" }
	};

	public static GameTelemetry Current => _instance.Value;

	private float UpdateRate { get; set; } = 1f / 60f;

	public bool ReadTrailerData { get; set; }

	private string AbsoluteToReadableTime(int absTime)
	{
		int num = absTime / 1440;
		if (num > 6)
		{
			num %= 7;
		}
		int num2 = absTime / 60;
		if (num2 > 23)
		{
			num2 %= 24;
		}
		int value = absTime % 60;
		return $"{intToDays[num]} {num2:D2}:{value:D2}";
	}

	private string ReadGame(int offset, byte[] data)
	{
		return BitConverter.ToInt32(data, offset) switch
		{
			1 => "ETS2", 
			2 => "ATS", 
			_ => "unknown", 
		};
	}

	public GameTelemetry()
	{
		buffer = new byte[mmapSize];
		reader = new MemoryReader(buffer);
		Thread thread = new Thread(UpdateThread);
		thread.IsBackground = true;
		thread.Start();
	}

	public GameTelemetryData GetCurrentData()
	{
		if (currentData == null)
		{
			currentData = new GameTelemetryData();
		}
		return currentData;
	}

	private void UpdateThread()
	{
		Stopwatch stopwatch = new Stopwatch();
		stopwatch.Start();
		while (!shutdown)
		{
			int num = (int)((double)(UpdateRate * 1000f) - stopwatch.Elapsed.TotalMilliseconds);
			if (num > 0)
			{
				Thread.Sleep(num);
				continue;
			}
			stopwatch.Restart();
			try
			{
				Update();
			}
			catch (Exception ex)
			{
				Logger.Error(ex.ToString(), T._("Error in telemetry update loop."), 123);
			}
		}
		CloseMemory();
	}

	private bool TryOpenMemory()
	{
		if (accessor != null)
		{
			return true;
		}
		try
		{
			mmf = MemoryMappedFile.OpenExisting(mmapName);
			accessor = mmf.CreateViewAccessor(0L, mmapSize, MemoryMappedFileAccess.Read);
			return true;
		}
		catch (FileNotFoundException)
		{
			CloseMemory();
			NotificationHandler.Current.SendNotification(new Notification
			{
				Id = "GameTelemetry.MMFNotFound",
				Title = T._("Game Telemetry"),
				Content = T._("Couldn't connect to the game. Please open ETS2 or ATS and enable the SDK."),
				IsProgressIndeterminate = true,
				Actions = new List<NotificationAction>
				{
					new NotificationAction
					{
						Label = T._("Open SDK Settings"),
						IsPrimary = true,
						Action = () =>
						{
							Events.Current.Publish("ETS2LA.UI.Navigate", "/settings/sdk");
						}
					},
					new NotificationAction
					{
						Label = T._("Start Game"),
						IsPrimary = false,
						Action = () =>
						{
							Events.Current.Publish("ETS2LA.UI.Navigate", "/start");
						}
					}
				}
			});
			Thread.Sleep(1000);
			return false;
		}
		catch (Exception)
		{
			CloseMemory();
			Thread.Sleep(1000);
			return false;
		}
	}

	private void CloseMemory()
	{
		accessor?.Dispose();
		accessor = null;
		mmf?.Dispose();
		mmf = null;
	}

	private void ReadTrailer(int offset, byte[] data, int count, GameTelemetryData telemetryData)
	{
		for (int i = 0; i < count; i++)
		{
			TrailerInfo trailerInfo = telemetryData.trailers[i];
			reader.ReadBool(offset, trailerInfo.conBool.wheelSteerable.AsSpan(0, 16));
			offset += 16;
			reader.ReadBool(offset, trailerInfo.conBool.wheelSimulated.AsSpan(0, 16));
			offset += 16;
			reader.ReadBool(offset, trailerInfo.conBool.wheelPowered.AsSpan(0, 16));
			offset += 16;
			reader.ReadBool(offset, trailerInfo.conBool.wheelLiftable.AsSpan(0, 16));
			offset += 16;
			reader.ReadBool(offset, trailerInfo.comBool.wheelOnGround.AsSpan(0, 16));
			offset += 16;
			trailerInfo.comBool.attached = reader.ReadBool(offset);
			offset++;
			offset += 3;
			reader.ReadInt(offset, trailerInfo.comUI.wheelSubstance.AsSpan(0, 16));
			offset += 64;
			trailerInfo.comUI.wheelCount = reader.ReadInt(offset);
			offset += 4;
			trailerInfo.comFloat.cargoDamage = reader.ReadFloat(offset);
			offset += 4;
			trailerInfo.comFloat.wearChassis = reader.ReadFloat(offset);
			offset += 4;
			trailerInfo.comFloat.wearWheels = reader.ReadFloat(offset);
			offset += 4;
			trailerInfo.comFloat.wearBody = reader.ReadFloat(offset);
			offset += 4;
			reader.ReadFloat(offset, trailerInfo.comFloat.wheelSuspensionDeflection.AsSpan(0, 16));
			offset += 64;
			reader.ReadFloat(offset, trailerInfo.comFloat.wheelVelocity.AsSpan(0, 16));
			offset += 64;
			reader.ReadFloat(offset, trailerInfo.comFloat.wheelSteering.AsSpan(0, 16));
			offset += 64;
			reader.ReadFloat(offset, trailerInfo.comFloat.wheelRotation.AsSpan(0, 16));
			offset += 64;
			reader.ReadFloat(offset, trailerInfo.comFloat.wheelLift.AsSpan(0, 16));
			offset += 64;
			reader.ReadFloat(offset, trailerInfo.comFloat.wheelLiftOffset.AsSpan(0, 16));
			offset += 64;
			reader.ReadFloat(offset, trailerInfo.comFloat.wheelRadius.AsSpan(0, 16));
			offset += 64;
			trailerInfo.comVector.linearVelocity = new Vector3(reader.ReadFloat(offset), reader.ReadFloat(offset + 4), reader.ReadFloat(offset + 8));
			offset += 12;
			trailerInfo.comVector.angularVelocity = new Vector3(reader.ReadFloat(offset), reader.ReadFloat(offset + 4), reader.ReadFloat(offset + 8));
			offset += 12;
			trailerInfo.comVector.linearAcceleration = new Vector3(reader.ReadFloat(offset), reader.ReadFloat(offset + 4), reader.ReadFloat(offset + 8));
			offset += 12;
			trailerInfo.comVector.angularAcceleration = new Vector3(reader.ReadFloat(offset), reader.ReadFloat(offset + 4), reader.ReadFloat(offset + 8));
			offset += 12;
			trailerInfo.comVector.hookPosition = new Vector3(reader.ReadFloat(offset), reader.ReadFloat(offset + 4), reader.ReadFloat(offset + 8));
			offset += 12;
			for (int j = 0; j < 16; j++)
			{
				trailerInfo.comVector.wheelPositions[j] = new Vector3(reader.ReadFloat(offset + j * 4), reader.ReadFloat(offset + 64 + j * 4), reader.ReadFloat(offset + 128 + j * 4));
			}
			offset += 192;
			offset += 4;
			trailerInfo.comDouble.worldPosition = new Vector3Double(reader.ReadDouble(offset), reader.ReadDouble(offset + 8), reader.ReadDouble(offset + 16)).ToVector3();
			offset += 24;
			trailerInfo.comDouble.worldRotation = new Vector3Double(reader.ReadDouble(offset), reader.ReadDouble(offset + 8), reader.ReadDouble(offset + 16)).ToVector3();
			offset += 24;
			trailerInfo.conString.id = reader.ReadChar(offset, stringSize);
			offset += stringSize;
			trailerInfo.conString.cargoAccessoryId = reader.ReadChar(offset, stringSize);
			offset += stringSize;
			trailerInfo.conString.bodyType = reader.ReadChar(offset, stringSize);
			offset += stringSize;
			trailerInfo.conString.brandId = reader.ReadChar(offset, stringSize);
			offset += stringSize;
			trailerInfo.conString.brand = reader.ReadChar(offset, stringSize);
			offset += stringSize;
			trailerInfo.conString.name = reader.ReadChar(offset, stringSize);
			offset += stringSize;
			trailerInfo.conString.chainType = reader.ReadChar(offset, stringSize);
			offset += stringSize;
			trailerInfo.conString.licensePlate = reader.ReadChar(offset, stringSize);
			offset += stringSize;
			trailerInfo.conString.licensePlateCountry = reader.ReadChar(offset, stringSize);
			offset += stringSize;
			trailerInfo.conString.licensePlateCountryId = reader.ReadChar(offset, stringSize);
			offset += stringSize;
		}
	}

	private void Update()
	{
		if (currentData == null)
		{
			currentData = new GameTelemetryData();
		}
		if (!TryOpenMemory())
		{
			currentData.sdkActive = false;
			return;
		}
		try
		{
			accessor.ReadArray(0L, buffer, 0, mmapSize);
		}
		catch (Exception)
		{
			CloseMemory();
			return;
		}
		NotificationHandler.Current.CloseNotification("GameTelemetry.MMFNotFound");
		int num = 0;
		currentData.sdkActive = reader.ReadBool(num);
		num++;
		num += 3;
		currentData.paused = reader.ReadBool(num);
		num++;
		num += 3;
		currentData.time = reader.ReadLongLong(num);
		num += 8;
		currentData.simulatedTime = reader.ReadLongLong(num);
		num += 8;
		currentData.renderTime = reader.ReadLongLong(num);
		num += 8;
		currentData.multiplayerTimeOffset = reader.ReadInt(num);
		num += 8;
		currentData.scsValues.telemetryPluginRevision = reader.ReadInt(num);
		num += 4;
		currentData.scsValues.versionMajor = reader.ReadInt(num);
		num += 4;
		currentData.scsValues.versionMinor = reader.ReadInt(num);
		num += 4;
		currentData.scsValues.game = ReadGame(num, buffer);
		num += 4;
		currentData.scsValues.telemetryVersionGameMajor = reader.ReadInt(num);
		num += 4;
		currentData.scsValues.telemetryVersionGameMinor = reader.ReadInt(num);
		num += 4;
		int num2 = reader.ReadInt(num);
		num += 4;
		if (num2 != currentData.commonUI.timeAbsolute || string.IsNullOrEmpty(currentData.commonUI.timeReadable))
		{
			currentData.commonUI.timeAbsolute = num2;
			currentData.commonUI.timeReadable = AbsoluteToReadableTime(num2);
		}
		currentData.configUI.gears = reader.ReadInt(num);
		num += 4;
		currentData.configUI.gearsReverse = reader.ReadInt(num);
		num += 4;
		currentData.configUI.retarderStepCount = reader.ReadInt(num);
		num += 4;
		currentData.configUI.truckWheelCount = reader.ReadInt(num);
		num += 4;
		currentData.configUI.selectorCount = reader.ReadInt(num);
		num += 4;
		currentData.configUI.timeAbsDelivery = reader.ReadInt(num);
		num += 4;
		currentData.configUI.maxTrailerCount = reader.ReadInt(num);
		num += 4;
		currentData.configUI.unitCount = reader.ReadInt(num);
		num += 4;
		currentData.configUI.plannedDistanceKm = reader.ReadInt(num);
		num += 4;
		currentData.truckUI.shifterSlot = reader.ReadInt(num);
		num += 4;
		currentData.truckUI.retarderBrake = reader.ReadInt(num);
		num += 4;
		currentData.truckUI.lightsAuxFront = reader.ReadInt(num);
		num += 4;
		currentData.truckUI.lightsAuxRoof = reader.ReadInt(num);
		num += 4;
		reader.ReadInt(num, currentData.truckUI.truckWheelSubstance.AsSpan(0, 16));
		num += 64;
		reader.ReadInt(num, currentData.truckUI.hshifterPosition.AsSpan(0, 32));
		num += 128;
		reader.ReadInt(num, currentData.truckUI.hshifterBitmask.AsSpan(0, 32));
		num += 128;
		currentData.gameplayUI.jobDeliveredDeliveryTime = reader.ReadInt(num);
		num += 4;
		currentData.gameplayUI.jobFinishedTime = reader.ReadInt(num);
		num += 4;
		currentData.gameplayUI.jobStartingTime = reader.ReadInt(num);
		num += 4;
		num += 48;
		currentData.commonInt.restStop = reader.ReadInt(num);
		num += 4;
		currentData.truckInt.gear = reader.ReadInt(num);
		num += 4;
		currentData.truckInt.gearDashboard = reader.ReadInt(num);
		num += 4;
		reader.ReadInt(num, currentData.truckInt.hshifterResultingGear.AsSpan(0, 32));
		num += 128;
		num += 56;
		num += 4;
		currentData.commonFloat.scale = reader.ReadFloat(num);
		num += 4;
		currentData.configFloat.fuelCapacity = reader.ReadFloat(num);
		num += 4;
		currentData.configFloat.fuelWarningFactor = reader.ReadFloat(num);
		num += 4;
		currentData.configFloat.adblueCapacity = reader.ReadFloat(num);
		num += 4;
		currentData.configFloat.adblueWarningFactor = reader.ReadFloat(num);
		num += 4;
		currentData.configFloat.airPressureWarning = reader.ReadFloat(num);
		num += 4;
		currentData.configFloat.airPressureEmergency = reader.ReadFloat(num);
		num += 4;
		currentData.configFloat.oilPressureWarning = reader.ReadFloat(num);
		num += 4;
		currentData.configFloat.waterTemperatureWarning = reader.ReadFloat(num);
		num += 4;
		currentData.configFloat.batteryVoltageWarning = reader.ReadFloat(num);
		num += 4;
		currentData.configFloat.engineRpmMax = reader.ReadFloat(num);
		num += 4;
		currentData.configFloat.gearDifferential = reader.ReadFloat(num);
		num += 4;
		currentData.configFloat.cargoMass = reader.ReadFloat(num);
		num += 4;
		reader.ReadFloat(num, currentData.configFloat.truckWheelRadius.AsSpan(0, 16));
		num += 64;
		reader.ReadFloat(num, currentData.configFloat.gearRatiosForward.AsSpan(0, 24));
		num += 96;
		reader.ReadFloat(num, currentData.configFloat.gearRatiosReverse.AsSpan(0, 8));
		num += 32;
		currentData.configFloat.unitMass = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.speed = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.engineRpm = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.userSteer = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.userThrottle = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.userBrake = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.userClutch = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.gameSteer = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.gameThrottle = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.gameBrake = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.gameClutch = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.cruiseControlSpeed = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.airPressure = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.brakeTemperature = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.fuel = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.fuelAvgConsumption = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.fuelRange = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.adblue = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.oilPressure = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.oilTemperature = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.waterTemperature = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.batteryVoltage = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.lightsDashboard = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.wearEngine = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.wearTransmission = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.wearCabin = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.wearChassis = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.wearWheels = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.truckOdometer = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.routeDistance = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.routeTime = reader.ReadFloat(num);
		num += 4;
		currentData.truckFloat.speedLimit = reader.ReadFloat(num);
		num += 4;
		reader.ReadFloat(num, currentData.truckFloat.truckWheelSuspDeflection.AsSpan(0, 16));
		num += 64;
		reader.ReadFloat(num, currentData.truckFloat.truckWheelVelocity.AsSpan(0, 16));
		num += 64;
		reader.ReadFloat(num, currentData.truckFloat.truckWheelSteering.AsSpan(0, 16));
		num += 64;
		reader.ReadFloat(num, currentData.truckFloat.truckWheelRotation.AsSpan(0, 16));
		num += 64;
		reader.ReadFloat(num, currentData.truckFloat.truckWheelLift.AsSpan(0, 16));
		num += 64;
		reader.ReadFloat(num, currentData.truckFloat.truckWheelLiftOffset.AsSpan(0, 16));
		num += 64;
		currentData.gameplayFloat.jobDeliveredCargoDamage = reader.ReadFloat(num);
		num += 4;
		currentData.gameplayFloat.jobDeliveredDistanceKm = reader.ReadFloat(num);
		num += 4;
		currentData.gameplayFloat.refuelAmount = reader.ReadFloat(num);
		num += 4;
		currentData.jobFloat.cargoDamage = reader.ReadFloat(num);
		num += 4;
		num += 28;
		reader.ReadBool(num, currentData.configBool.truckWheelSteerable.AsSpan(0, 16));
		num += 16;
		reader.ReadBool(num, currentData.configBool.truckWheelSimulated.AsSpan(0, 16));
		num += 16;
		reader.ReadBool(num, currentData.configBool.truckWheelPowered.AsSpan(0, 16));
		num += 16;
		reader.ReadBool(num, currentData.configBool.truckWheelLiftable.AsSpan(0, 16));
		num += 16;
		currentData.configBool.isCargoLoaded = reader.ReadBool(num);
		num++;
		currentData.configBool.specialJob = reader.ReadBool(num);
		num++;
		currentData.truckBool.parkingBrake = reader.ReadBool(num);
		num++;
		currentData.truckBool.motorBrake = reader.ReadBool(num);
		num++;
		currentData.truckBool.airPressureWarning = reader.ReadBool(num);
		num++;
		currentData.truckBool.airPressureEmergency = reader.ReadBool(num);
		num++;
		currentData.truckBool.fuelWarning = reader.ReadBool(num);
		num++;
		currentData.truckBool.adblueWarning = reader.ReadBool(num);
		num++;
		currentData.truckBool.oilPressureWarning = reader.ReadBool(num);
		num++;
		currentData.truckBool.waterTemperatureWarning = reader.ReadBool(num);
		num++;
		currentData.truckBool.batteryVoltageWarning = reader.ReadBool(num);
		num++;
		currentData.truckBool.electricEnabled = reader.ReadBool(num);
		num++;
		currentData.truckBool.engineEnabled = reader.ReadBool(num);
		num++;
		currentData.truckBool.wipers = reader.ReadBool(num);
		num++;
		currentData.truckBool.blinkerLeftActive = reader.ReadBool(num);
		num++;
		currentData.truckBool.blinkerRightActive = reader.ReadBool(num);
		num++;
		currentData.truckBool.blinkerLeftOn = reader.ReadBool(num);
		num++;
		currentData.truckBool.blinkerRightOn = reader.ReadBool(num);
		num++;
		currentData.truckBool.lightsParking = reader.ReadBool(num);
		num++;
		currentData.truckBool.lightsBeamLow = reader.ReadBool(num);
		num++;
		currentData.truckBool.lightsBeamHigh = reader.ReadBool(num);
		num++;
		currentData.truckBool.lightsBeacon = reader.ReadBool(num);
		num++;
		currentData.truckBool.lightsBrake = reader.ReadBool(num);
		num++;
		currentData.truckBool.lightsReverse = reader.ReadBool(num);
		num++;
		currentData.truckBool.lightsHazard = reader.ReadBool(num);
		num++;
		currentData.truckBool.cruiseControl = reader.ReadBool(num);
		num++;
		reader.ReadBool(num, currentData.truckBool.truckWheelOnGround.AsSpan(0, 16));
		num += 16;
		reader.ReadBool(num, currentData.truckBool.shifterToggle.AsSpan(0, 2));
		num += 2;
		currentData.truckBool.differentialLock = reader.ReadBool(num);
		num++;
		currentData.truckBool.liftAxle = reader.ReadBool(num);
		num++;
		currentData.truckBool.liftAxleIndicator = reader.ReadBool(num);
		num++;
		currentData.truckBool.trailerLiftAxle = reader.ReadBool(num);
		num++;
		currentData.truckBool.trailerLiftAxleIndicator = reader.ReadBool(num);
		num++;
		currentData.gameplayBool.jobDeliveredAutoparkUsed = reader.ReadBool(num);
		num++;
		currentData.gameplayBool.jobDeliveredAutoloadUsed = reader.ReadBool(num);
		num++;
		num += 25;
		currentData.configVector.cabinPosition = new Vector3(reader.ReadFloat(num), reader.ReadFloat(num + 4), reader.ReadFloat(num + 8));
		num += 12;
		currentData.configVector.headPosition = new Vector3(reader.ReadFloat(num), reader.ReadFloat(num + 4), reader.ReadFloat(num + 8));
		num += 12;
		currentData.configVector.truckHookPosition = new Vector3(reader.ReadFloat(num), reader.ReadFloat(num + 4), reader.ReadFloat(num + 8));
		num += 12;
		for (int i = 0; i < 16; i++)
		{
			currentData.configVector.truckWheelPositions[i] = new Vector3(reader.ReadFloat(num + i * 4), reader.ReadFloat(num + 64 + i * 4), reader.ReadFloat(num + 128 + i * 4));
		}
		num += 192;
		currentData.truckVector.linearVelocityAcceleration = new Vector3(reader.ReadFloat(num), reader.ReadFloat(num + 4), reader.ReadFloat(num + 8));
		num += 12;
		currentData.truckVector.angularVelocityAcceleration = new Vector3(reader.ReadFloat(num), reader.ReadFloat(num + 4), reader.ReadFloat(num + 8));
		num += 12;
		currentData.truckVector.acceleration = new Vector3(reader.ReadFloat(num), reader.ReadFloat(num + 4), reader.ReadFloat(num + 8));
		num += 12;
		currentData.truckVector.angularRotationAcceleration = new Vector3(reader.ReadFloat(num), reader.ReadFloat(num + 4), reader.ReadFloat(num + 8));
		num += 12;
		currentData.truckVector.cabinAngularVelocity = new Vector3(reader.ReadFloat(num), reader.ReadFloat(num + 4), reader.ReadFloat(num + 8));
		num += 12;
		currentData.truckVector.cabinAngularAcceleration = new Vector3(reader.ReadFloat(num), reader.ReadFloat(num + 4), reader.ReadFloat(num + 8));
		num += 12;
		num += 60;
		currentData.headPlacement.cabinOffset = new Vector3(reader.ReadFloat(num), reader.ReadFloat(num + 4), reader.ReadFloat(num + 8));
		num += 12;
		currentData.headPlacement.cabinOffsetRotation = new Vector3(reader.ReadFloat(num), reader.ReadFloat(num + 4), reader.ReadFloat(num + 8));
		num += 12;
		currentData.headPlacement.headOffset = new Vector3(reader.ReadFloat(num), reader.ReadFloat(num + 4), reader.ReadFloat(num + 8));
		num += 12;
		currentData.headPlacement.headOffsetRotation = new Vector3(reader.ReadFloat(num), reader.ReadFloat(num + 4), reader.ReadFloat(num + 8));
		num += 12;
		num += 152;
		currentData.truckPlacement.coordinate = new Vector3Double(reader.ReadDouble(num), reader.ReadDouble(num + 8), reader.ReadDouble(num + 16));
		num += 24;
		currentData.truckPlacement.rotation = new Vector3Double(reader.ReadDouble(num), reader.ReadDouble(num + 8), reader.ReadDouble(num + 16));
		num += 24;
		num += 52;
		ConfigString configString = currentData.configString;
		configString.truckBrandId = reader.ReadChar(num, stringSize, configString.truckBrandId);
		num += stringSize;
		configString.truckBrand = reader.ReadChar(num, stringSize, configString.truckBrand);
		num += stringSize;
		configString.truckId = reader.ReadChar(num, stringSize, configString.truckId);
		num += stringSize;
		configString.truckName = reader.ReadChar(num, stringSize, configString.truckName);
		num += stringSize;
		configString.cargoId = reader.ReadChar(num, stringSize, configString.cargoId);
		num += stringSize;
		configString.cargo = reader.ReadChar(num, stringSize, configString.cargo);
		num += stringSize;
		configString.cityDstId = reader.ReadChar(num, stringSize, configString.cityDstId);
		num += stringSize;
		configString.cityDst = reader.ReadChar(num, stringSize, configString.cityDst);
		num += stringSize;
		configString.compDstId = reader.ReadChar(num, stringSize, configString.compDstId);
		num += stringSize;
		configString.compDst = reader.ReadChar(num, stringSize, configString.compDst);
		num += stringSize;
		configString.citySrcId = reader.ReadChar(num, stringSize, configString.citySrcId);
		num += stringSize;
		configString.citySrc = reader.ReadChar(num, stringSize, configString.citySrc);
		num += stringSize;
		configString.compSrcId = reader.ReadChar(num, stringSize, configString.compSrcId);
		num += stringSize;
		configString.compSrc = reader.ReadChar(num, stringSize, configString.compSrc);
		num += stringSize;
		configString.shifterType = reader.ReadChar(num, 16, configString.shifterType);
		num += 16;
		configString.truckLicensePlate = reader.ReadChar(num, stringSize, configString.truckLicensePlate);
		num += stringSize;
		configString.truckLicensePlateCountryId = reader.ReadChar(num, stringSize, configString.truckLicensePlateCountryId);
		num += stringSize;
		configString.truckLicensePlateCountry = reader.ReadChar(num, stringSize, configString.truckLicensePlateCountry);
		num += stringSize;
		configString.jobMarket = reader.ReadChar(num, 32, configString.jobMarket);
		num += 32;
		GameplayString gameplayString = currentData.gameplayString;
		gameplayString.fineOffence = reader.ReadChar(num, 32, gameplayString.fineOffence);
		num += 32;
		gameplayString.ferrySourceName = reader.ReadChar(num, stringSize, gameplayString.ferrySourceName);
		num += stringSize;
		gameplayString.ferryTargetName = reader.ReadChar(num, stringSize, gameplayString.ferryTargetName);
		num += stringSize;
		gameplayString.ferrySourceId = reader.ReadChar(num, stringSize, gameplayString.ferrySourceId);
		num += stringSize;
		gameplayString.ferryTargetId = reader.ReadChar(num, stringSize, gameplayString.ferryTargetId);
		num += stringSize;
		gameplayString.trainSourceName = reader.ReadChar(num, stringSize, gameplayString.trainSourceName);
		num += stringSize;
		gameplayString.trainTargetName = reader.ReadChar(num, stringSize, gameplayString.trainTargetName);
		num += stringSize;
		gameplayString.trainSourceId = reader.ReadChar(num, stringSize, gameplayString.trainSourceId);
		num += stringSize;
		gameplayString.trainTargetId = reader.ReadChar(num, stringSize, gameplayString.trainTargetId);
		num += stringSize;
		num += 20;
		currentData.configLongLong.jobIncome = reader.ReadLongLong(num);
		num += 8;
		num += 192;
		currentData.gameplayLongLong.jobCancelledPenalty = reader.ReadLongLong(num);
		num += 8;
		currentData.gameplayLongLong.jobDeliveredRevenue = reader.ReadLongLong(num);
		num += 8;
		currentData.gameplayLongLong.fineAmount = reader.ReadLongLong(num);
		num += 8;
		currentData.gameplayLongLong.tollgatePayAmount = reader.ReadLongLong(num);
		num += 8;
		currentData.gameplayLongLong.ferryPayAmount = reader.ReadLongLong(num);
		num += 8;
		currentData.gameplayLongLong.trainPayAmount = reader.ReadLongLong(num);
		num += 8;
		num += 52;
		currentData.specialBool.onJob = reader.ReadBool(num);
		num++;
		currentData.specialBool.jobFinished = reader.ReadBool(num);
		num++;
		currentData.specialBool.jobCancelled = reader.ReadBool(num);
		num++;
		currentData.specialBool.jobDelivered = reader.ReadBool(num);
		num++;
		currentData.specialBool.fined = reader.ReadBool(num);
		num++;
		currentData.specialBool.tollgate = reader.ReadBool(num);
		num++;
		currentData.specialBool.ferry = reader.ReadBool(num);
		num++;
		currentData.specialBool.train = reader.ReadBool(num);
		num++;
		currentData.specialBool.refuel = reader.ReadBool(num);
		num++;
		currentData.specialBool.refuelPaid = reader.ReadBool(num);
		num++;
		num += 90;
		num += 25 * stringSize;
		if (ReadTrailerData)
		{
			ReadTrailer(num, buffer, 5, currentData);
		}
		Events.Current.Publish(EventString, currentData);
		TelemetryEvents.Current.UpdateEvents(currentData);
		if (sinceReconnect.Elapsed.TotalSeconds > 1.0)
		{
			CloseMemory();
			sinceReconnect.Restart();
		}
	}

	public void Shutdown()
	{
		shutdown = true;
	}
}
