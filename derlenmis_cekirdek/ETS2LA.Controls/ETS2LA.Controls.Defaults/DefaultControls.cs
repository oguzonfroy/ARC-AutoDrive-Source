using ETS2LA.Translations;

namespace ETS2LA.Controls.Defaults;

public static class DefaultControls
{
	public static ControlDefinition Increase { get; } = new ControlDefinition
	{
		Id = "ETS2LA.Controls.Increase",
		Name = T._("Increase/RES"),
		Description = T._("Increases the current target speed by one step. If assists are disabled, this key acts like RES. Meaning it will resume the last set target speed. If a last target speed was not set, this key acts like SET."),
		DefaultKeybind = "PageUp",
		Type = ControlType.Boolean
	};

	public static ControlDefinition Decrease { get; } = new ControlDefinition
	{
		Id = "ETS2LA.Controls.Decrease",
		Name = T._("Decrease/SET"),
		Description = T._("Decreases the current target speed by one step. If speed control and lane assist are off, this key acts like SET. Meaning it will set the current speed to speedlimit."),
		DefaultKeybind = "PageDown",
		Type = ControlType.Boolean
	};

	public static ControlDefinition Cancel { get; } = new ControlDefinition
	{
		Id = "ETS2LA.Controls.Cancel",
		Name = T._("Cancel/MODE"),
		Description = T._("Will disable ETS2LA's assists when pressed. If assists are already disabled, this key will switch between driving modes."),
		DefaultKeybind = "End",
		Type = ControlType.Boolean
	};

	public static ControlDefinition Next { get; } = new ControlDefinition
	{
		Id = "ETS2LA.Controls.Next",
		Name = T._("Next/OK"),
		Description = T._("This key is used to select in UI menus. It also acts as the approval key for any notifications."),
		DefaultKeybind = "Home",
		Type = ControlType.Boolean
	};
}
