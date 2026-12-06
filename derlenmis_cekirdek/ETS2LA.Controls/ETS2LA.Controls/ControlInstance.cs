using System;
using System.IO;
using System.Runtime.Serialization;
using ETS2LA.Settings;

namespace ETS2LA.Controls;

[Serializable]
public class ControlInstance : ISerializable
{
	public string DeviceId = "";

	public object ControlId = "";

	public required ControlDefinition Definition;

	public AxisType AxisBehavior;

	private object? _lastValue;

	private event EventHandler<ControlChangeEventArgs>? OnChange;

	public void GetObjectData(SerializationInfo info, StreamingContext context)
	{
		info.AddValue("DeviceId", DeviceId);
		info.AddValue("ControlId", ControlId);
	}

	public bool IsBound()
	{
		if (!string.IsNullOrEmpty(DeviceId))
		{
			return !string.IsNullOrEmpty(ControlId.ToString());
		}
		return false;
	}

	public void SaveToFile(SettingsHandler settingsHandler, string rootPath)
	{
		string fileName = Path.Combine(rootPath, Definition.Id + ".json");
		settingsHandler.Save(fileName, this);
	}

	public void LoadFromFile(SettingsHandler settingsHandler, string rootPath)
	{
		string fileName = Path.Combine(rootPath, Definition.Id + ".json");
		ControlInstance controlInstance = settingsHandler.Load<ControlInstance>(fileName);
		DeviceId = controlInstance.DeviceId;
		ControlId = controlInstance.ControlId;
		AxisBehavior = controlInstance.AxisBehavior;
	}

	public void RegisterCallback(EventHandler<ControlChangeEventArgs> callback)
	{
		if (OnChange == null || !OnChange.GetInvocationList().Contains(callback, null))
		{
			OnChange += callback;
		}
	}

	public void UnregisterCallback(EventHandler<ControlChangeEventArgs> callback)
	{
		if (OnChange != null && OnChange.GetInvocationList().Contains(callback, null))
		{
			OnChange -= callback;
		}
	}

	public void UpdateState(object newValue)
	{
		if (Definition.Type == ControlType.Boolean)
		{
			bool flag = ((!(newValue.GetType() == typeof(float))) ? ((bool)newValue) : ((float)newValue >= 0.6f));
			if (_lastValue == null || !_lastValue.Equals(flag))
			{
				OnChange?.Invoke(this, new ControlChangeEventArgs(flag, Definition));
				_lastValue = flag;
			}
		}
		else
		{
			float num;
			if (newValue.GetType() == typeof(bool))
			{
				num = (((bool)newValue) ? 1f : 0f);
			}
			else
			{
				num = (float)newValue;
			}
			if (_lastValue == null || !_lastValue.Equals(num))
			{
				OnChange?.Invoke(this, new ControlChangeEventArgs(num, Definition));
				_lastValue = num;
			}
		}
	}
}
