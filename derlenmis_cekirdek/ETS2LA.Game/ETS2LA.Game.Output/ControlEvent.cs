namespace ETS2LA.Game.Output;

public class ControlEvent
{
	public required ControlChannelDefinition ChannelDefinition;

	public ControlProperties Properties = new ControlProperties();

	public ControlVariables Variables = new ControlVariables();
}
