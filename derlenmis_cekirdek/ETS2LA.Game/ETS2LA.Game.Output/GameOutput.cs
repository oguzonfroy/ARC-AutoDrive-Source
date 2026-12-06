using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using ETS2LA.Backend.Events;
using ETS2LA.Logging;
using ETS2LA.Translations;

namespace ETS2LA.Game.Output;

public class GameOutput
{
	private static readonly Lazy<GameOutput> _instance = new Lazy<GameOutput>(() => new GameOutput());

	public string EventString = "ETS2LA.Game.Output.ControlEvent";

	public Dictionary<string, ControlChannel> Channels = new Dictionary<string, ControlChannel>();

	private Dictionary<string, List<Tuple<float, float>>> curFrameFloats = new Dictionary<string, List<Tuple<float, float>>>();

	private float TickRate = 1f / 60f;

	private Stopwatch SinceTriedMemoryAccess = new Stopwatch();

	private bool IsReset;

	private string legacyMapName = "Local\\SCSControls";

	private string legacyMapNameLinux = "/dev/shm/SCS/SCSControls";

	private int legacyMapSize;

	private Dictionary<string, int> legacyShmOffsets = new Dictionary<string, int>();

	private MemoryMappedFile? legacyMmf;

	private MemoryMappedViewAccessor? legacyAccessor;

	private string modernMapName = "Local\\ETS2LAPluginInput";

	private string modernMapNameLinux = "/dev/shm/ETS2LAPluginInput";

	private int modernMapSize = 26;

	private MemoryMappedFile? modernMmf;

	private MemoryMappedViewAccessor? modernAccessor;

	public static GameOutput Current => _instance.Value;

	private bool MemoryAccessAvailable
	{
		get
		{
			if (legacyAccessor != null)
			{
				return modernAccessor != null;
			}
			return false;
		}
	}

	public GameOutput()
	{
		int num = 1;
		int num2 = 4;
		int num3 = 0;
		FieldInfo[] fields = typeof(ControlVariables).GetFields();
		foreach (FieldInfo fieldInfo in fields)
		{
			legacyShmOffsets[fieldInfo.Name] = num3;
			if (fieldInfo.FieldType == typeof(bool?))
			{
				num3 += num;
			}
			else if (fieldInfo.FieldType == typeof(float?))
			{
				num3 += num2;
			}
		}
		legacyMapSize = num3;
		SinceTriedMemoryAccess.Start();
		TryOpenMemory();
		Events.Current.Subscribe<ControlEvent>(EventString, OnControlEvent);
		Task.Factory.StartNew(Tick, TaskCreationOptions.LongRunning);
	}

	private void TryOpenMemory()
	{
		if (!MemoryAccessAvailable && !((float)SinceTriedMemoryAccess.Elapsed.TotalSeconds < 5f))
		{
			try
			{
				legacyMmf = MemoryMappedFile.OpenExisting(legacyMapName);
				modernMmf = MemoryMappedFile.OpenExisting(modernMapName);
				legacyAccessor = legacyMmf.CreateViewAccessor(0L, legacyMapSize, MemoryMappedFileAccess.Write);
				modernAccessor = modernMmf.CreateViewAccessor(0L, modernMapSize, MemoryMappedFileAccess.ReadWrite);
			}
			catch
			{
				legacyAccessor = null;
				modernAccessor = null;
			}
			Logger.Debug(MemoryAccessAvailable ? T._("Successfully opened memory for output.") : T._("Memory not available for output, please ensure the game is running and reinstall the SDK if necessary."), "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Output\\Output.cs", 102);
			SinceTriedMemoryAccess.Restart();
		}
	}

	public void OnControlEvent(ControlEvent controlEvent)
	{
		string id = controlEvent.ChannelDefinition.Id;
		if (!Channels.ContainsKey(id))
		{
			Channels[id] = new ControlChannel
			{
				Definition = controlEvent.ChannelDefinition,
				Properties = controlEvent.Properties,
				Variables = controlEvent.Variables
			};
		}
		else if (controlEvent.Variables == null || controlEvent.Properties == null)
		{
			Channels.Remove(id);
		}
		else
		{
			Channels[id].Properties = controlEvent.Properties;
			Channels[id].Variables = controlEvent.Variables;
			Channels[id].LastUpdate.Restart();
			Channels[id].BoolsProcessed = false;
		}
	}

	private void ResetOutputs()
	{
		if (!MemoryAccessAvailable || IsReset)
		{
			return;
		}
		if (legacyAccessor != null)
		{
			FieldInfo[] fields = typeof(ControlVariables).GetFields();
			foreach (FieldInfo fieldInfo in fields)
			{
				if (fieldInfo.FieldType == typeof(float?))
				{
					WriteFloat(legacyAccessor, legacyShmOffsets[fieldInfo.Name], 0f);
				}
				else if (fieldInfo.FieldType == typeof(bool?))
				{
					WriteBool(legacyAccessor, legacyShmOffsets[fieldInfo.Name], value: false);
				}
			}
			legacyAccessor.Flush();
		}
		if (modernAccessor != null)
		{
			WriteFloat(modernAccessor, 0, 0f);
			WriteBool(modernAccessor, 4, value: false);
			WriteDouble(modernAccessor, 5, 0.0);
			WriteFloat(modernAccessor, 13, 0f);
			WriteBool(modernAccessor, 17, value: false);
			WriteDouble(modernAccessor, 18, 0.0);
			modernAccessor.Flush();
		}
		IsReset = true;
		Logger.Debug("Reset outputs to default values.", "C:\\Users\\dev\\arc-harita\\yedek\\ad_1025\\game\\Output\\Output.cs", 168);
	}

	private void ToggleBool(MemoryMappedViewAccessor accessor, int offset)
	{
		WriteBool(accessor, offset, value: true);
		Thread.Sleep(50);
		WriteBool(accessor, offset, value: false);
	}

	private void WriteBool(MemoryMappedViewAccessor accessor, int offset, bool value)
	{
		accessor.Write(offset, value);
	}

	private void WriteFloat(MemoryMappedViewAccessor accessor, int offset, float value)
	{
		accessor.Write(offset, value);
	}

	private void WriteDouble(MemoryMappedViewAccessor accessor, int offset, double value)
	{
		accessor.Write(offset, value);
	}

	private void ProcessChannel(ControlChannel channel)
	{
		ControlBooleanType booleanType = channel.Properties.BooleanType;
		float weight = channel.Properties.Weight;
		FieldInfo[] fields = typeof(ControlVariables).GetFields();
		foreach (FieldInfo prop in fields)
		{
			object value = prop.GetValue(channel.Variables);
			if (value == null)
			{
				continue;
			}
			if (prop.FieldType == typeof(bool?) && !channel.BoolsProcessed)
			{
				bool flag = (bool)value;
				if (flag && booleanType == ControlBooleanType.TrueToToggle)
				{
					Task.Run(() =>
					{
						ToggleBool(legacyAccessor, legacyShmOffsets[prop.Name]);
					});
				}
				else
				{
					WriteBool(legacyAccessor, legacyShmOffsets[prop.Name], flag);
				}
			}
			if (prop.FieldType == typeof(float?))
			{
				float item = (float)value;
				string text = prop.Name;
				if (text == "aforward" || text == "abackward")
				{
					text = "acceleration";
				}
				if (!curFrameFloats.ContainsKey(text))
				{
					curFrameFloats[text] = new List<Tuple<float, float>>();
				}
				curFrameFloats[text].Add(new Tuple<float, float>(weight, item));
			}
		}
		channel.BoolsProcessed = true;
	}

	public void Tick()
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		while (true)
		{
			double num = (double)TickRate - stopwatch.Elapsed.TotalSeconds;
			if (num > 0.0 && num < (double)TickRate && num * 1000.0 > 0.5)
			{
				Thread.Sleep((int)(num * 1000.0));
				continue;
			}
			if (!MemoryAccessAvailable || legacyAccessor == null || modernAccessor == null)
			{
				TryOpenMemory();
				stopwatch.Restart();
				continue;
			}
			if (Channels.Count == 0)
			{
				if (!IsReset)
				{
					ResetOutputs();
				}
				stopwatch.Restart();
				continue;
			}
			IsReset = false;
			try
			{
				foreach (ControlChannel value4 in Channels.Values)
				{
					if (value4.Properties != null && value4.Variables != null)
					{
						if (value4.LastUpdate.Elapsed.TotalSeconds > (double)value4.Definition.Timeout)
						{
							Channels.Remove(value4.Definition.Id);
						}
						else
						{
							ProcessChannel(value4);
						}
					}
				}
			}
			catch
			{
			}
			double value = (double)DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0;
			foreach (KeyValuePair<string, List<Tuple<float, float>>> curFrameFloat in curFrameFloats)
			{
				string key = curFrameFloat.Key;
				List<Tuple<float, float>> value2 = curFrameFloat.Value;
				float num2 = value2.Sum((Tuple<float, float> v) => v.Item1);
				float value3 = value2.Sum((Tuple<float, float> v) => v.Item1 * v.Item2) / num2;
				value3 = Math.Clamp(value3, -1f, 1f);
				if (key == "steering")
				{
					WriteFloat(modernAccessor, 0, value3);
					WriteBool(modernAccessor, 4, value3 != 0f);
					WriteDouble(modernAccessor, 5, value);
				}
				else if (key == "acceleration")
				{
					if (GameSettings.Current.EnableModernOutputForPedals)
					{
						WriteFloat(modernAccessor, 13, value3);
						WriteBool(modernAccessor, 17, value3 != 0f);
						WriteDouble(modernAccessor, 18, value);
					}
					else if (value3 > 0f)
					{
						WriteFloat(legacyAccessor, legacyShmOffsets["aforward"], value3);
						WriteFloat(legacyAccessor, legacyShmOffsets["abackward"], 0f);
					}
					else
					{
						WriteFloat(legacyAccessor, legacyShmOffsets["abackward"], 0f - value3);
						WriteFloat(legacyAccessor, legacyShmOffsets["aforward"], 0f);
					}
				}
				else
				{
					WriteFloat(legacyAccessor, legacyShmOffsets[key], value3);
				}
			}
			modernAccessor.Flush();
			legacyAccessor.Flush();
			curFrameFloats.Clear();
			stopwatch.Restart();
		}
	}
}
