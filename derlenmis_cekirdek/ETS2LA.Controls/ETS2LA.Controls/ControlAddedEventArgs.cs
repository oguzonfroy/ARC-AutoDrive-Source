using System;

namespace ETS2LA.Controls;

public class ControlAddedEventArgs : EventArgs
{
	public ControlInstance Control;

	public ControlAddedEventArgs(ControlInstance control)
	{
		Control = control;
	}
}
