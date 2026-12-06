using System;
using System.Collections.Generic;

namespace ETS2LA.Controls;

public interface IControlsBackend
{
	private static IControlsBackend? _instance;

	static IControlsBackend Current => _instance ?? throw new Exception("No controls backend registered! Make sure to register one in your plugin's OnLoad method.");

	event EventHandler<ControlChangeEventArgs> ControlValueChanged;

	event EventHandler<ControlAddedEventArgs> ControlAdded;

	event EventHandler<ControlRemovedEventArgs> ControlRemoved;

	void RegisterControl(ControlDefinition definition);

	void On(string controlId, EventHandler<ControlChangeEventArgs> callback);

	void UnregisterListener(string controlId, EventHandler<ControlChangeEventArgs> callback);

	void UnregisterControl(string controlId);

	void UpdateControlBindings(string controlId, string deviceId, string controlKey);

	void UpdateAxisBehavior(string controlId, AxisType behavior);

	List<ControlInstance> GetRegisteredControls();

	InputDeviceInfo? GetInputDeviceInfoById(string deviceId);

	(string, string) WaitForInput(float timeoutSeconds);

	void Shutdown();
}
