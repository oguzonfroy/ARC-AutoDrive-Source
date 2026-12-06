namespace ETS2LA.Game.Telemetry;

public class ComFloat
{
	public float cargoDamage;

	public float wearChassis;

	public float wearWheels;

	public float wearBody;

	public float[] wheelSuspensionDeflection = new float[16];

	public float[] wheelVelocity = new float[16];

	public float[] wheelSteering = new float[16];

	public float[] wheelRotation = new float[16];

	public float[] wheelLift = new float[16];

	public float[] wheelLiftOffset = new float[16];

	public float[] wheelRadius = new float[16];
}
