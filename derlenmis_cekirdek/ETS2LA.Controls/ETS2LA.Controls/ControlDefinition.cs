namespace ETS2LA.Controls;

public class ControlDefinition
{
	public required string Id;

	public required string Name;

	public required string Description;

	public string DefaultKeybind = "";

	public ControlType Type { get; set; } = ControlType.Boolean;
}
