using System;

namespace ETS2LA.Controls;

public class ControlRemovedEventArgs : EventArgs
{
	public ControlInstance Control;

	public ControlRemovedEventArgs(ControlInstance control)
	{
		Control = control;
	}
}
