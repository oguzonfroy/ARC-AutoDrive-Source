using System;

namespace ETS2LA.Controls;

public class ControlChangeEventArgs : EventArgs
{
	public ControlDefinition controlDefinition;

	public object NewValue;

	public ControlChangeEventArgs(object newValue, ControlDefinition controlDefinition)
	{
		NewValue = newValue;
		this.controlDefinition = controlDefinition;
	}
}
