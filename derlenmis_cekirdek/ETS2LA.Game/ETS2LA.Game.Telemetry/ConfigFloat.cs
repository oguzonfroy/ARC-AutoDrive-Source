namespace ETS2LA.Game.Telemetry;

public class ConfigFloat
{
	public float fuelCapacity;

	public float fuelWarningFactor;

	public float adblueCapacity;

	public float adblueWarningFactor;

	public float airPressureWarning;

	public float airPressureEmergency;

	public float oilPressureWarning;

	public float waterTemperatureWarning;

	public float batteryVoltageWarning;

	public float engineRpmMax;

	public float gearDifferential;

	public float cargoMass;

	public float[] truckWheelRadius = new float[16];

	public float[] gearRatiosForward = new float[24];

	public float[] gearRatiosReverse = new float[8];

	public float unitMass;
}
