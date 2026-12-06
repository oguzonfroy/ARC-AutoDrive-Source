using System;
using System.Collections.Generic;
using ETS2LA.Controls.Windows;

namespace ETS2LA.Controls;

public class ControlsBackend : IControlsBackend
{
	private static ControlsBackend? _instance;

	private readonly IControlsBackend _backend;

	public static ControlsBackend Current => _instance ?? (_instance = new ControlsBackend());

	public event EventHandler<ControlChangeEventArgs>? ControlValueChanged;

	public event EventHandler<ControlAddedEventArgs>? ControlAdded;

	public event EventHandler<ControlRemovedEventArgs>? ControlRemoved;

	public ControlsBackend()
	{
		if (OperatingSystem.IsWindows())
		{
			_backend = SharpDXControlsBackend.Current;
		}
		_backend.ControlValueChanged += (object? s, ControlChangeEventArgs e) =>
		{
			ControlValueChanged?.Invoke(this, e);
		};
		_backend.ControlAdded += (object? s, ControlAddedEventArgs e) =>
		{
			ControlAdded?.Invoke(this, e);
		};
		_backend.ControlRemoved += (object? s, ControlRemovedEventArgs e) =>
		{
			ControlRemoved?.Invoke(this, e);
		};
	}

	public void RegisterControl(ControlDefinition definition)
	{
		_backend.RegisterControl(definition);
	}

	public void On(string controlId, EventHandler<ControlChangeEventArgs> callback)
	{
		_backend.On(controlId, callback);
	}

	public void UnregisterListener(string controlId, EventHandler<ControlChangeEventArgs> callback)
	{
		_backend.UnregisterListener(controlId, callback);
	}

	public void UnregisterControl(string controlId)
	{
		_backend.UnregisterControl(controlId);
	}

	public void UpdateControlBindings(string controlId, string deviceId, string controlKey)
	{
		_backend.UpdateControlBindings(controlId, deviceId, controlKey);
	}

	public void UpdateAxisBehavior(string controlId, AxisType behavior)
	{
		_backend.UpdateAxisBehavior(controlId, behavior);
	}

	public List<ControlInstance> GetRegisteredControls()
	{
		return _backend.GetRegisteredControls();
	}

	public InputDeviceInfo? GetInputDeviceInfoById(string deviceId)
	{
		return _backend.GetInputDeviceInfoById(deviceId);
	}

	public (string, string) WaitForInput(float timeoutSeconds)
	{
		return _backend.WaitForInput(timeoutSeconds);
	}

	public void Shutdown()
	{
		_backend.Shutdown();
	}
}
