namespace ETS2LA.Game.Telemetry;

public class TruckFloat
{
	public float speed;

	public float engineRpm;

	public float userSteer;

	public float userThrottle;

	public float userBrake;

	public float userClutch;

	public float gameSteer;

	public float gameThrottle;

	public float gameBrake;

	public float gameClutch;

	public float cruiseControlSpeed;

	public float airPressure;

	public float brakeTemperature;

	public float fuel;

	public float fuelAvgConsumption;

	public float fuelRange;

	public float adblue;

	public float oilPressure;

	public float oilTemperature;

	public float waterTemperature;

	public float batteryVoltage;

	public float lightsDashboard;

	public float wearEngine;

	public float wearTransmission;

	public float wearCabin;

	public float wearChassis;

	public float wearWheels;

	public float truckOdometer;

	public float routeDistance;

	public float routeTime;

	public float speedLimit;

	public float[] truckWheelSuspDeflection = new float[16];

	public float[] truckWheelVelocity = new float[16];

	public float[] truckWheelSteering = new float[16];

	public float[] truckWheelRotation = new float[16];

	public float[] truckWheelLift = new float[16];

	public float[] truckWheelLiftOffset = new float[16];
}
