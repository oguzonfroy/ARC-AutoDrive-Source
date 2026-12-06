using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;

namespace ETS2LA.Settings;

public class SettingsHandler : IDisposable
{
	private class ListenerEntry
	{
		public Type? DataType;

		public Delegate Callback;

		public ListenerEntry(Type? type, Delegate cb)
		{
			DataType = type;
			Callback = cb;
		}
	}

	private readonly string _baseDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ETS2LA");

	private readonly JsonSerializerOptions _jsonOpts = new JsonSerializerOptions
	{
		WriteIndented = true,
		IncludeFields = true
	};

	private readonly List<string> _savingInProgress = new List<string>();

	private readonly Dictionary<string, List<ListenerEntry>> _listeners = new Dictionary<string, List<ListenerEntry>>(StringComparer.OrdinalIgnoreCase);

	private readonly object _sync = new object();

	private readonly FileSystemWatcher _watcher;

	public SettingsHandler()
	{
		Directory.CreateDirectory(_baseDir);
		_watcher = new FileSystemWatcher(_baseDir)
		{
			NotifyFilter = (NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.CreationTime),
			IncludeSubdirectories = false,
			EnableRaisingEvents = true
		};
		_watcher.Changed += OnFsEvent;
		_watcher.Created += OnFsEvent;
		_watcher.Renamed += OnFsRenamed;
		_watcher.Deleted += OnFsEvent;
	}

	private void VerifyJsonPath(string fileName)
	{
		if (!fileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
		{
			throw new ArgumentException("Settings file name must end with .json");
		}
	}

	public bool Save<T>(string fileName, T data)
	{
		VerifyJsonPath(fileName);
		string contents = JsonSerializer.Serialize(data, _jsonOpts);
		Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(_baseDir, fileName)));
		string text = Path.Combine(_baseDir, fileName);
		string text2 = text + ".tmp";
		try
		{
			lock (_sync)
			{
				_savingInProgress.Add(fileName);
			}
			File.WriteAllText(text2, contents, Encoding.UTF8);
			int num = 3;
			while (num-- > 0)
			{
				try
				{
					if (File.Exists(text))
					{
						File.Replace(text2, text, null);
					}
					else
					{
						File.Move(text2, text);
					}
				}
				catch (IOException) when (num > 1)
				{
					Thread.Sleep(50);
					continue;
				}
				break;
			}
			lock (_sync)
			{
				_savingInProgress.Remove(fileName);
			}
		}
		catch (Exception value)
		{
			lock (_sync)
			{
				_savingInProgress.Remove(fileName);
			}
			Console.WriteLine($"Failed to save settings file {fileName}: {value}");
			File.Delete(text2);
			return false;
		}
		HandleFsChange(text, fileName);
		return true;
	}

	public T Load<T>(string fileName)
	{
		VerifyJsonPath(fileName);
		string path = Path.Combine(_baseDir, fileName);
		if (!File.Exists(path))
		{
			T val = Activator.CreateInstance<T>();
			Save(fileName, val);
			return val;
		}
		string json = File.ReadAllText(path, Encoding.UTF8);
		try
		{
			T val2 = JsonSerializer.Deserialize<T>(json, _jsonOpts);
			return (val2 != null) ? val2 : default(T);
		}
		catch (JsonException)
		{
			Console.WriteLine("Failed to deserialize settings file " + fileName + ", returning default instance.");
			return Activator.CreateInstance<T>();
		}
	}

	public void RegisterListener<T>(string fileName, Action<T> callback)
	{
		VerifyJsonPath(fileName);
		lock (_sync)
		{
			if (!_listeners.TryGetValue(fileName, out List<ListenerEntry> value))
			{
				value = new List<ListenerEntry>();
				_listeners[fileName] = value;
			}
			value.Add(new ListenerEntry(typeof(T), callback));
		}
	}

	public void UnregisterListener(string fileName, Action callback)
	{
		lock (_sync)
		{
			if (_listeners.TryGetValue(fileName, out List<ListenerEntry> value))
			{
				value.RemoveAll((ListenerEntry e) => e.DataType == null && e.Callback.Equals(callback));
				if (value.Count == 0)
				{
					_listeners.Remove(fileName);
				}
			}
		}
	}

	public void UnregisterListener<T>(string fileName, Action<T> callback)
	{
		lock (_sync)
		{
			if (_listeners.TryGetValue(fileName, out List<ListenerEntry> value))
			{
				value.RemoveAll((ListenerEntry e) => e.DataType == typeof(T) && e.Callback.Equals(callback));
				if (value.Count == 0)
				{
					_listeners.Remove(fileName);
				}
			}
		}
	}

	private void OnFsEvent(object? sender, FileSystemEventArgs e)
	{
		HandleFsChange(e.FullPath, e.Name);
	}

	private void OnFsRenamed(object? sender, RenamedEventArgs e)
	{
		HandleFsChange(e.FullPath, e.Name);
	}

	private void HandleFsChange(string fullPath, string? name)
	{
		if (name == null)
		{
			return;
		}
		List<ListenerEntry> list;
		lock (_sync)
		{
			if (_savingInProgress.Contains(name))
			{
				return;
			}
			list = (_listeners.TryGetValue(name, out List<ListenerEntry> value) ? new List<ListenerEntry>(value) : null);
		}
		if (list == null)
		{
			return;
		}
		try
		{
			File.GetLastWriteTimeUtc(fullPath);
			using FileStream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
			using StreamReader streamReader = new StreamReader(stream, Encoding.UTF8);
			string text = null;
			text = streamReader.ReadToEnd();
			foreach (ListenerEntry item in list)
			{
				if (item.DataType == null)
				{
					item.Callback.DynamicInvoke();
					continue;
				}
				try
				{
					object obj = JsonSerializer.Deserialize(text, item.DataType, _jsonOpts);
					item.Callback.DynamicInvoke(obj);
				}
				catch
				{
					Console.WriteLine($"Failed to deserialize settings file {name} for listener of type {item.DataType}, skipping callback.");
				}
			}
		}
		catch (Exception value2)
		{
			Console.WriteLine($"Error processing filesystem change for {name}: {value2}");
		}
	}

	public void Dispose()
	{
		_watcher?.Dispose();
	}
}
