using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ETS2LA.Controls.Defaults;
using ETS2LA.Logging;
using ETS2LA.Settings;
using ETS2LA.Translations;
using SharpDX.DirectInput;

namespace ETS2LA.Controls.Windows;

public class SharpDXControlsBackend : IControlsBackend
{
	private static readonly Lazy<SharpDXControlsBackend> _instance = new Lazy<SharpDXControlsBackend>(() => new SharpDXControlsBackend());

	private SettingsHandler _settingsHandler = new SettingsHandler();

	private string _settingsPath = "Controls/";

	private bool pauseListener;

	private const int AxisMoveThreshold = 16384;

	private const int PovHatDiff = 9000;

	public List<Joystick> _connectedJoysticks = new List<Joystick>();

	public Dictionary<Joystick, List<JoystickUpdate>> _previousStates = new Dictionary<Joystick, List<JoystickUpdate>>();

	private DirectInput _directInput = new DirectInput();

	private Keyboard _keyboard;

	private readonly HashSet<string> _heldModifiers = new HashSet<string>();

	public static SharpDXControlsBackend Current => _instance.Value;

	private List<ControlInstance> RegisteredControls { get; } = new List<ControlInstance>();

	public event EventHandler<ControlChangeEventArgs>? ControlValueChanged;

	public event EventHandler<ControlAddedEventArgs>? ControlAdded;

	public event EventHandler<ControlRemovedEventArgs>? ControlRemoved;

	private static string? ModifierName(string key)
	{
		switch (key)
		{
		case "LeftControl":
		case "RightControl":
			return "Control";
		case "LeftShift":
		case "RightShift":
			return "Shift";
		case "LeftAlt":
		case "RightAlt":
			return "Alt";
		default:
			return null;
		}
	}

	private string ComboName(string key)
	{
		List<string> list = new List<string>();
		string[] array = new string[3] { "Control", "Shift", "Alt" };
		foreach (string item in array)
		{
			if (_heldModifiers.Contains(item))
			{
				list.Add(item);
			}
		}
		list.Add(key);
		return string.Join("+", list);
	}

	internal static bool KeyboardBindingMatches(string binding, string key, IReadOnlySet<string> heldModifiers)
	{
		if (!binding.Contains('+'))
		{
			return binding == key;
		}
		string[] array = binding.Split('+');
		if (array[^1] != key)
		{
			return false;
		}
		for (int i = 0; i < array.Length - 1; i++)
		{
			if (!heldModifiers.Contains(array[i]))
			{
				return false;
			}
		}
		return true;
	}

	public SharpDXControlsBackend()
	{
		_keyboard = new Keyboard(_directInput);
		_keyboard.Properties.BufferSize = 16;
		_keyboard.Acquire();
		RefreshConnectedJoysticks();
		Task.Factory.StartNew(ControlListener, TaskCreationOptions.LongRunning);
		RegisterControl(DefaultControls.Increase);
		RegisterControl(DefaultControls.Decrease);
		RegisterControl(DefaultControls.Cancel);
		RegisterControl(DefaultControls.Next);
	}

	private void RefreshConnectedJoysticks()
	{
		HashSet<Guid> hashSet = (from device in _directInput.GetDevices(DeviceClass.GameControl, DeviceEnumerationFlags.AttachedOnly)
			select device.InstanceGuid).ToHashSet();
		Dictionary<Guid, Joystick> dictionary = new Dictionary<Guid, Joystick>();
		foreach (Joystick connectedJoystick in _connectedJoysticks)
		{
			try
			{
				dictionary[connectedJoystick.Information.InstanceGuid] = connectedJoystick;
			}
			catch
			{
			}
		}
		HashSet<Guid> hashSet2 = dictionary.Keys.ToHashSet();
		if (hashSet.SetEquals(hashSet2))
		{
			return;
		}
		List<Joystick> list = new List<Joystick>();
		foreach (var (guid2, joystick2) in dictionary)
		{
			if (hashSet.Contains(guid2))
			{
				list.Add(joystick2);
				continue;
			}
			Logger.Info(T._("Disconnected joystick: [gray italic]({0})[/]", guid2), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Controls\\Windows\\SharpDXControlsBackend.cs", 125);
			try
			{
				joystick2.Unacquire();
			}
			catch
			{
			}
		}
		foreach (Guid item in hashSet)
		{
			if (!hashSet2.Contains(item))
			{
				try
				{
					Joystick joystick3 = new Joystick(_directInput, item);
					joystick3.Properties.BufferSize = 16;
					joystick3.Acquire();
					list.Add(joystick3);
					Logger.Info(T._("Connected joystick: [bold]{0}[/] [gray italic]({1})[/]", joystick3.Information.InstanceName, item), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Controls\\Windows\\SharpDXControlsBackend.cs", 141);
				}
				catch (Exception ex)
				{
					Logger.Warn(T._("Failed to acquire joystick [gray italic]({0})[/]: {1}", item, ex.Message), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Controls\\Windows\\SharpDXControlsBackend.cs", 145);
				}
			}
		}
		_connectedJoysticks = list;
	}

	public void RegisterControl(ControlDefinition definition)
	{
		ControlInstance controlInstance = new ControlInstance
		{
			Definition = definition,
			DeviceId = "",
			ControlId = ""
		};
		controlInstance.LoadFromFile(_settingsHandler, _settingsPath);
		if (!controlInstance.IsBound() && definition.DefaultKeybind != "")
		{
			controlInstance.DeviceId = "Keyboard";
			controlInstance.ControlId = definition.DefaultKeybind;
			controlInstance.SaveToFile(_settingsHandler, _settingsPath);
		}
		RegisteredControls.Add(controlInstance);
		ControlAdded?.Invoke(this, new ControlAddedEventArgs(controlInstance));
		Logger.Info(T._("Registered control: {0} [gray italic]({1})[/]", definition.Name, definition.Id), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Controls\\Windows\\SharpDXControlsBackend.cs", 170);
	}

	public void On(string controlId, EventHandler<ControlChangeEventArgs> callback)
	{
		ControlInstance controlInstance = RegisteredControls.FirstOrDefault((ControlInstance c) => c.Definition.Id.Equals(controlId, StringComparison.OrdinalIgnoreCase));
		if (controlInstance == null)
		{
			Logger.Warn(T._("Control with ID '{0}' not found for event subscription.", controlId), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Controls\\Windows\\SharpDXControlsBackend.cs", 178);
		}
		else
		{
			controlInstance.RegisterCallback(callback);
		}
	}

	public void UnregisterListener(string controlId, EventHandler<ControlChangeEventArgs> callback)
	{
		ControlInstance controlInstance = RegisteredControls.FirstOrDefault((ControlInstance c) => c.Definition.Id.Equals(controlId, StringComparison.OrdinalIgnoreCase));
		if (controlInstance == null)
		{
			Logger.Warn(T._("Control with ID '{0}' not found for event unsubscription.", controlId), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Controls\\Windows\\SharpDXControlsBackend.cs", 189);
		}
		else
		{
			ControlRemoved?.Invoke(this, new ControlRemovedEventArgs(controlInstance));
			controlInstance.UnregisterCallback(callback);
		}
	}

	public void UnregisterControl(string controlId)
	{
		ControlInstance controlInstance = RegisteredControls.FirstOrDefault((ControlInstance c) => c.Definition.Id.Equals(controlId, StringComparison.OrdinalIgnoreCase));
		if (controlInstance != null)
		{
			controlInstance.SaveToFile(_settingsHandler, _settingsPath);
			RegisteredControls.Remove(controlInstance);
			Logger.Info(T._("Unregistered control: {0} ({1})", controlInstance.Definition.Name, controlInstance.Definition.Id), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Controls\\Windows\\SharpDXControlsBackend.cs", 203);
		}
		else
		{
			Logger.Warn(T._("Control with ID '{0}' not found for unregistration.", controlId), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Controls\\Windows\\SharpDXControlsBackend.cs", 207);
		}
	}

	public void UpdateControlBindings(string controlId, string deviceId, string controlKey)
	{
		ControlInstance controlInstance = RegisteredControls.FirstOrDefault((ControlInstance c) => c.Definition.Id.Equals(controlId, StringComparison.OrdinalIgnoreCase));
		if (controlInstance != null)
		{
			controlInstance.DeviceId = deviceId;
			controlInstance.ControlId = controlKey;
			controlInstance.SaveToFile(_settingsHandler, _settingsPath);
			Logger.Info(T._("Updated bindings for control: {0} ({1}) to Device: {2}, Control: {3}", controlInstance.Definition.Name, controlInstance.Definition.Id, deviceId, controlKey), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Controls\\Windows\\SharpDXControlsBackend.cs", 219);
		}
		else
		{
			Logger.Warn(T._("Control with ID '{0}' not found for updating bindings.", controlId), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Controls\\Windows\\SharpDXControlsBackend.cs", 223);
		}
	}

	public void UpdateAxisBehavior(string controlId, AxisType behavior)
	{
		ControlInstance controlInstance = RegisteredControls.FirstOrDefault((ControlInstance c) => c.Definition.Id.Equals(controlId, StringComparison.OrdinalIgnoreCase));
		if (controlInstance != null)
		{
			controlInstance.AxisBehavior = behavior;
			controlInstance.SaveToFile(_settingsHandler, _settingsPath);
			Logger.Info(T._("Updated axis behavior for control: {0} ({1}) to {2}", controlInstance.Definition.Name, controlInstance.Definition.Id, behavior), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Controls\\Windows\\SharpDXControlsBackend.cs", 234);
		}
		else
		{
			Logger.Warn(T._("Control with ID '{0}' not found for updating axis behavior.", controlId), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Controls\\Windows\\SharpDXControlsBackend.cs", 238);
		}
	}

	public List<ControlInstance> GetRegisteredControls()
	{
		return RegisteredControls;
	}

	public InputDeviceInfo? GetInputDeviceInfoById(string deviceId)
	{
		Joystick joystick = _connectedJoysticks.FirstOrDefault((Joystick j) => j.Information.InstanceGuid.ToString() == deviceId);
		if (joystick != null)
		{
			return new InputDeviceInfo
			{
				Id = deviceId,
				Name = joystick.Information.InstanceName,
				Type = DeviceType.Gamepad
			};
		}
		if (deviceId == "Keyboard")
		{
			return new InputDeviceInfo
			{
				Id = deviceId,
				Name = "Keyboard",
				Type = DeviceType.Keyboard
			};
		}
		return null;
	}

	public void Shutdown()
	{
		foreach (ControlInstance registeredControl in RegisteredControls)
		{
			registeredControl.SaveToFile(_settingsHandler, _settingsPath);
		}
		RegisteredControls.Clear();
		Logger.Info(T._("Controls Backend shutdown complete, all controls saved."), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Controls\\Windows\\SharpDXControlsBackend.cs", 279);
	}

	private string GetIdFromOffset(JoystickOffset offset)
	{
		if (offset >= JoystickOffset.Buttons0 && offset <= JoystickOffset.Buttons127)
		{
			return "Button " + (int)(offset - 48);
		}
		return offset switch
		{
			JoystickOffset.X => "Axis X", 
			JoystickOffset.Y => "Axis Y", 
			JoystickOffset.Z => "Axis Z", 
			JoystickOffset.RotationX => "Axis RotationX", 
			JoystickOffset.RotationY => "Axis RotationY", 
			JoystickOffset.RotationZ => "Axis RotationZ", 
			JoystickOffset.Sliders0 => "Axis Slider1", 
			JoystickOffset.Sliders1 => "Axis Slider2", 
			JoystickOffset.PointOfViewControllers0 => "Hat 1", 
			JoystickOffset.PointOfViewControllers1 => "Hat 2", 
			JoystickOffset.PointOfViewControllers2 => "Hat 3", 
			JoystickOffset.PointOfViewControllers3 => "Hat 4", 
			_ => "Axis " + offset, 
		};
	}

	private float NormalizeAxisValue(float rawValue, AxisType axisType)
	{
		return axisType switch
		{
			AxisType.Normal => rawValue, 
			AxisType.Centered => (rawValue - 0.5f) * 2f, 
			AxisType.Inverted => 1f - rawValue, 
			AxisType.SplitNeg => Math.Clamp((0.5f - rawValue) * 2f, 0f, 1f), 
			AxisType.SplitPos => Math.Clamp((rawValue - 0.5f) * 2f, 0f, 1f), 
			_ => rawValue, 
		};
	}

	private HatPosition DecodePovHatSwitch(int value)
	{
		if (value == -1)
		{
			return HatPosition.None;
		}
		if (value < 9000)
		{
			return HatPosition.Up;
		}
		if (value < 18000)
		{
			return HatPosition.Right;
		}
		if (value < 27000)
		{
			return HatPosition.Down;
		}
		return HatPosition.Left;
	}

	private HatPosition DecodeHatIdToValue(string hatId)
	{
		if (hatId.Contains("Up"))
		{
			return HatPosition.Up;
		}
		if (hatId.Contains("Right"))
		{
			return HatPosition.Right;
		}
		if (hatId.Contains("Down"))
		{
			return HatPosition.Down;
		}
		if (hatId.Contains("Left"))
		{
			return HatPosition.Left;
		}
		return HatPosition.None;
	}

	private void ControlListener()
	{
		DateTime dateTime = DateTime.MinValue;
		while (true)
		{
			if (pauseListener)
			{
				Thread.Sleep(100);
				continue;
			}
			if ((DateTime.Now - dateTime).TotalSeconds >= 30.0)
			{
				try
				{
					RefreshConnectedJoysticks();
				}
				catch (Exception ex)
				{
					Logger.Warn(T._("Failed to refresh joysticks: {0}", ex.Message), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Controls\\Windows\\SharpDXControlsBackend.cs", 354);
				}
				dateTime = DateTime.Now;
			}
			KeyboardUpdate[] bufferedData = _keyboard.GetBufferedData();
			for (int i = 0; i < bufferedData.Length; i++)
			{
				KeyboardUpdate keyboardUpdate = bufferedData[i];
				string controlId = keyboardUpdate.Key.ToString();
				bool down = keyboardUpdate.Value != 0;
				string text = ModifierName(controlId);
				if (text != null)
				{
					if (down)
					{
						_heldModifiers.Add(text);
					}
					else
					{
						_heldModifiers.Remove(text);
					}
				}
				foreach (ControlInstance item in RegisteredControls.Where((ControlInstance c) => c.DeviceId == "Keyboard" && ((!down) ? ((c.ControlId.ToString() ?? "").Split('+')[^1] == controlId) : KeyboardBindingMatches(c.ControlId.ToString() ?? "", controlId, _heldModifiers))).ToList())
				{
					bool flag = keyboardUpdate.Value != 0;
					item.UpdateState(flag);
					ControlValueChanged?.Invoke(this, new ControlChangeEventArgs(flag, item.Definition));
				}
			}
			foreach (Joystick joystick in _connectedJoysticks)
			{
				JoystickUpdate[] bufferedData2;
				try
				{
					joystick.Poll();
					bufferedData2 = joystick.GetBufferedData();
				}
				catch
				{
					continue;
				}
				JoystickUpdate[] array = bufferedData2;
				for (int i = 0; i < array.Length; i++)
				{
					JoystickUpdate update = array[i];
					string controlId2 = GetIdFromOffset(update.Offset);
					if (string.IsNullOrEmpty(controlId2))
					{
						continue;
					}
					if (!_previousStates.ContainsKey(joystick))
					{
						_previousStates[joystick] = new List<JoystickUpdate>();
					}
					if (_previousStates[joystick].Any((JoystickUpdate u) => u.Offset == update.Offset))
					{
						_previousStates[joystick].RemoveAll((JoystickUpdate u) => u.Offset == update.Offset);
					}
					_previousStates[joystick].Add(update);
					IEnumerable<ControlInstance> enumerable = RegisteredControls.Where((ControlInstance c) => c.DeviceId == joystick.Information.InstanceGuid.ToString() && (c.ControlId.ToString()?.StartsWith(controlId2) ?? false));
					try
					{
						foreach (ControlInstance item2 in enumerable)
						{
							if (update.Offset >= JoystickOffset.Buttons0 && update.Offset <= JoystickOffset.Buttons127)
							{
								item2.UpdateState(update.Value == 128);
								ControlValueChanged?.Invoke(this, new ControlChangeEventArgs(update.Value == 128, item2.Definition));
							}
							else if (update.Offset >= JoystickOffset.PointOfViewControllers0 && update.Offset <= JoystickOffset.PointOfViewControllers3)
							{
								HatPosition hatPosition = DecodePovHatSwitch(update.Value);
								item2.UpdateState(hatPosition == DecodeHatIdToValue(item2.ControlId.ToString()));
								ControlValueChanged?.Invoke(this, new ControlChangeEventArgs(hatPosition == DecodeHatIdToValue(item2.ControlId.ToString()), item2.Definition));
							}
							else
							{
								float num = NormalizeAxisValue((float)update.Value / 65535f, item2.AxisBehavior);
								item2.UpdateState(num);
								ControlValueChanged?.Invoke(this, new ControlChangeEventArgs(num, item2.Definition));
							}
						}
					}
					catch
					{
					}
				}
			}
			Thread.Sleep(10);
		}
	}

	public (string, string) WaitForInput(float timeoutSeconds)
	{
		DateTime now = DateTime.Now;
		pauseListener = true;
		while ((DateTime.Now - now).TotalSeconds < (double)timeoutSeconds)
		{
			string text = null;
			KeyboardUpdate[] bufferedData = _keyboard.GetBufferedData();
			for (int i = 0; i < bufferedData.Length; i++)
			{
				KeyboardUpdate keyboardUpdate = bufferedData[i];
				string text2 = keyboardUpdate.Key.ToString();
				bool flag = keyboardUpdate.Value != 0;
				string text3 = ModifierName(text2);
				if (text3 != null)
				{
					if (flag)
					{
						_heldModifiers.Add(text3);
						text = text2;
						continue;
					}
					_heldModifiers.Remove(text3);
					if (text == text2 && _heldModifiers.Count == 0)
					{
						pauseListener = false;
						return ("Keyboard", text2);
					}
				}
				else if (flag)
				{
					pauseListener = false;
					return ("Keyboard", ComboName(text2));
				}
			}
			foreach (Joystick connectedJoystick in _connectedJoysticks)
			{
				JoystickUpdate[] bufferedData2;
				try
				{
					connectedJoystick.Poll();
					bufferedData2 = connectedJoystick.GetBufferedData();
				}
				catch
				{
					continue;
				}
				JoystickUpdate[] array = bufferedData2;
				for (int i = 0; i < array.Length; i++)
				{
					JoystickUpdate update = array[i];
					string idFromOffset = GetIdFromOffset(update.Offset);
					if (update.Offset >= JoystickOffset.Buttons0 && update.Offset <= JoystickOffset.Buttons127)
					{
						pauseListener = false;
						return (connectedJoystick.Information.InstanceGuid.ToString(), idFromOffset);
					}
					if (update.Offset >= JoystickOffset.PointOfViewControllers0 && update.Offset <= JoystickOffset.PointOfViewControllers3)
					{
						pauseListener = false;
						return (connectedJoystick.Information.InstanceGuid.ToString(), idFromOffset + " " + DecodePovHatSwitch(update.Value));
					}
					if (!_previousStates.ContainsKey(connectedJoystick))
					{
						_previousStates[connectedJoystick] = new List<JoystickUpdate>();
					}
					int num = _previousStates[connectedJoystick].FindIndex((JoystickUpdate u) => u.Offset == update.Offset);
					if (num < 0)
					{
						_previousStates[connectedJoystick].Add(update);
					}
					else if (Math.Abs(_previousStates[connectedJoystick][num].Value - update.Value) >= 16384)
					{
						pauseListener = false;
						return (connectedJoystick.Information.InstanceGuid.ToString(), idFromOffset);
					}
				}
			}
			Thread.Sleep(20);
		}
		pauseListener = false;
		return ("", "");
	}
}
