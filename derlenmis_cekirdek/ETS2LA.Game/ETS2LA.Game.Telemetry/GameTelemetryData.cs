namespace ETS2LA.Game.Telemetry;

public class GameTelemetryData
{
	public bool sdkActive;

	public bool paused;

	public ulong time;

	public ulong simulatedTime;

	public ulong renderTime;

	public long multiplayerTimeOffset;

	public SCSValues scsValues;

	public CommonUI commonUI;

	public ConfigUI configUI;

	public TruckUI truckUI;

	public GameplayUI gameplayUI;

	public CommonInt commonInt;

	public TruckInt truckInt;

	public CommonFloat commonFloat;

	public ConfigFloat configFloat;

	public TruckFloat truckFloat;

	public GameplayFloat gameplayFloat;

	public JobFloat jobFloat;

	public ConfigBool configBool;

	public TruckBool truckBool;

	public GameplayBool gameplayBool;

	public ConfigVector configVector;

	public TruckVector truckVector;

	public HeadPlacement headPlacement;

	public TruckPlacement truckPlacement;

	public ConfigString configString;

	public GameplayString gameplayString;

	public ConfigLongLong configLongLong;

	public GameplayLongLong gameplayLongLong;

	public SpecialBool specialBool;

	public TrailerInfo[] trailers;

	public GameTelemetryData()
	{
		scsValues = new SCSValues();
		commonUI = new CommonUI();
		configUI = new ConfigUI();
		truckUI = new TruckUI();
		gameplayUI = new GameplayUI();
		commonInt = new CommonInt();
		truckInt = new TruckInt();
		commonFloat = new CommonFloat();
		configFloat = new ConfigFloat();
		truckFloat = new TruckFloat();
		gameplayFloat = new GameplayFloat();
		jobFloat = new JobFloat();
		configBool = new ConfigBool();
		truckBool = new TruckBool();
		gameplayBool = new GameplayBool();
		configVector = new ConfigVector();
		truckVector = new TruckVector();
		headPlacement = new HeadPlacement();
		truckPlacement = new TruckPlacement();
		configString = new ConfigString();
		gameplayString = new GameplayString();
		configLongLong = new ConfigLongLong();
		gameplayLongLong = new GameplayLongLong();
		specialBool = new SpecialBool();
		trailers = new TrailerInfo[5];
		for (int i = 0; i < trailers.Length; i++)
		{
			trailers[i] = new TrailerInfo
			{
				conBool = new ConBool(),
				comBool = new ComBool(),
				comUI = new ComUI(),
				comFloat = new ComFloat(),
				comVector = new ComVector(),
				comDouble = new ComDouble(),
				conString = new ConString()
			};
		}
	}
}
