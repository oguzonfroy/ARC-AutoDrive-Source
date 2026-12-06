namespace ETS2LA.Game.Telemetry;

public class TrailerInfo
{
	public ConBool conBool;

	public ComBool comBool;

	public ComUI comUI;

	public ComFloat comFloat;

	public ComVector comVector;

	public ComDouble comDouble;

	public ConString conString;

	public TrailerInfo()
	{
		conBool = new ConBool();
		comBool = new ComBool();
		comUI = new ComUI();
		comFloat = new ComFloat();
		comVector = new ComVector();
		comDouble = new ComDouble();
		conString = new ConString();
	}
}
