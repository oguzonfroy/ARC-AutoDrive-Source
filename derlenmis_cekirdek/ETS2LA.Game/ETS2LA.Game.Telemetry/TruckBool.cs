namespace ETS2LA.Game.Telemetry;

public class TruckBool
{
	public bool parkingBrake;

	public bool motorBrake;

	public bool airPressureWarning;

	public bool airPressureEmergency;

	public bool fuelWarning;

	public bool adblueWarning;

	public bool oilPressureWarning;

	public bool waterTemperatureWarning;

	public bool batteryVoltageWarning;

	public bool electricEnabled;

	public bool engineEnabled;

	public bool wipers;

	public bool blinkerLeftActive;

	public bool blinkerRightActive;

	public bool blinkerLeftOn;

	public bool blinkerRightOn;

	public bool lightsParking;

	public bool lightsBeamLow;

	public bool lightsBeamHigh;

	public bool lightsBeacon;

	public bool lightsBrake;

	public bool lightsReverse;

	public bool lightsHazard;

	public bool cruiseControl;

	public bool[] truckWheelOnGround = new bool[16];

	public bool[] shifterToggle = new bool[2];

	public bool differentialLock;

	public bool liftAxle;

	public bool liftAxleIndicator;

	public bool trailerLiftAxle;

	public bool trailerLiftAxleIndicator;
}
