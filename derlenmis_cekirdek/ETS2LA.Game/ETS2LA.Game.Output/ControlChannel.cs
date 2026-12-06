using System.Diagnostics;

namespace ETS2LA.Game.Output;

public class ControlChannel
{
	public required ControlChannelDefinition Definition;

	public required ControlProperties Properties;

	public required ControlVariables Variables;

	public Stopwatch LastUpdate = Stopwatch.StartNew();

	public bool BoolsProcessed;
}
