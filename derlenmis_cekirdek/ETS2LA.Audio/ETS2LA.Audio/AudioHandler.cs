using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ETS2LA.Logging;
using ETS2LA.Settings;
using ETS2LA.Translations;
using SoundFlow.Abstracts.Devices;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Components;
using SoundFlow.Enums;
using SoundFlow.Interfaces;
using SoundFlow.Providers;
using SoundFlow.Structs;

namespace ETS2LA.Audio;

public class AudioHandler
{
	private static readonly Lazy<AudioHandler> _instance = new Lazy<AudioHandler>(() => new AudioHandler());

	private readonly ConcurrentQueue<AudioJob> _queue = new ConcurrentQueue<AudioJob>();

	private CancellationTokenSource? _currentCts;

	private bool _isRunning = true;

	private SettingsHandler _settingsHandler;

	private AudioSettings _settings;

	private MiniAudioEngine engine;

	private AudioFormat format = AudioFormat.DvdHq;

	private AudioPlaybackDevice? outputDevice;

	public static AudioHandler Current => _instance.Value;

	private AudioHandler()
	{
		engine = new MiniAudioEngine();
		engine.UpdateAudioDevicesInfo();
		DeviceInfo value = engine.PlaybackDevices.FirstOrDefault((DeviceInfo d) => d.IsDefault);
		outputDevice = engine.InitializePlaybackDevice(value, format);
		_settingsHandler = new SettingsHandler();
		_settings = _settingsHandler.Load<AudioSettings>("AudioSettings.json");
		_settingsHandler.RegisterListener<AudioSettings>("AudioSettings.json", OnSettingsChanged);
		Task.Run((Func<Task?>)ProcessAudioQueue);
	}

	public void SetVolume(float volume)
	{
		_settings.Volume = volume;
	}

	public float GetVolume()
	{
		return _settings.Volume;
	}

	public int GetQueueLength()
	{
		return _queue.Count;
	}

	public void Play(DefaultAudio audio, int loopCount = 1, Func<bool>? loopCondition = null, bool overrideCurrent = false)
	{
		string text = audio switch
		{
			DefaultAudio.Engage => "Assets/Sounds/engage.wav", 
			DefaultAudio.Disengage => "Assets/Sounds/disengage.wav", 
			DefaultAudio.Refuse => "Assets/Sounds/refuse.wav", 
			DefaultAudio.PreAlert => "Assets/Sounds/pre_alert.wav", 
			DefaultAudio.Warning => "Assets/Sounds/warning.wav", 
			DefaultAudio.Critical => "Assets/Sounds/critical.wav", 
			DefaultAudio.SoftWarning => "Assets/Sounds/soft_warning.wav", 
			DefaultAudio.SoftCritical => "Assets/Sounds/soft_critical.wav", 
			_ => throw new ArgumentOutOfRangeException("audio", audio, null), 
		};
		text = AppContext.BaseDirectory + text;
		if (overrideCurrent)
		{
			AudioJob result;
			while (_queue.TryDequeue(out result))
			{
			}
			_currentCts?.Cancel();
		}
		_queue.Enqueue(new AudioJob(AudioJobType.File, text, null, loopCondition, loopCount));
	}

	private bool CatchLegacyPaths(string filepath, int loopCount = 1)
	{
		if (filepath.EndsWith("engage.mp3", StringComparison.OrdinalIgnoreCase))
		{
			Play(DefaultAudio.Engage, loopCount);
			return true;
		}
		if (filepath.EndsWith("disengage.mp3", StringComparison.OrdinalIgnoreCase))
		{
			Play(DefaultAudio.Disengage, loopCount);
			return true;
		}
		return false;
	}

	public void Queue(string filepath, bool overrideCurrent = false, int loopCount = 1)
	{
		if (!File.Exists(filepath))
		{
			Logger.Warn(T._("File not found: {0}", filepath), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Audio\\AudioHandler.cs", 150);
			return;
		}
		if (overrideCurrent)
		{
			AudioJob result;
			while (_queue.TryDequeue(out result))
			{
			}
			_currentCts?.Cancel();
		}
		if (CatchLegacyPaths(filepath, loopCount))
		{
			Logger.Warn(T._("Legacy audio path detected: {0}", filepath), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Audio\\AudioHandler.cs", 163);
		}
		else
		{
			_queue.Enqueue(new AudioJob(AudioJobType.File, filepath, null, null, loopCount));
		}
	}

	public void Queue(string filepath, Func<bool> loopCondition)
	{
		_queue.Enqueue(new AudioJob(AudioJobType.File, filepath, null, loopCondition, 1));
	}

	public void Queue(RawDataProvider data, Func<bool> loopCondition)
	{
		_queue.Enqueue(new AudioJob(AudioJobType.Generated, "", data, loopCondition, 1));
	}

	private async Task ProcessAudioQueue()
	{
		while (_isRunning)
		{
			if (!_queue.TryDequeue(out var job))
			{
				await Task.Delay(50);
				continue;
			}
			_currentCts = new CancellationTokenSource();
			try
			{
				if (job.LoopCondition != null)
				{
					while (job.LoopCondition() && !_currentCts.Token.IsCancellationRequested)
					{
						await PlaySound(job, _currentCts.Token);
					}
				}
				else
				{
					for (int i = 0; i < job.LoopCount; i++)
					{
						if (_currentCts.Token.IsCancellationRequested)
						{
							break;
						}
						await PlaySound(job, _currentCts.Token);
					}
				}
			}
			catch (OperationCanceledException)
			{
				Logger.Info(T._("Audio playback canceled"), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Audio\\AudioHandler.cs", 222);
			}
			catch (Exception ex2)
			{
				Logger.Error(T._("Error playing audio file {0}: {1}", job.Filename ?? "(Raw Data)", ex2.Message), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Audio\\AudioHandler.cs", 226);
			}
			finally
			{
				_currentCts.Dispose();
				_currentCts = null;
			}
			job = null;
		}
	}

	private async Task PlaySound(AudioJob job, CancellationToken token)
	{
		if (token.IsCancellationRequested)
		{
			return;
		}
		if (outputDevice == null)
		{
			Logger.Error(T._("No audio output device available"), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Audio\\AudioHandler.cs", 241);
			return;
		}
		ISoundDataProvider dataProvider;
		if (job.Type == AudioJobType.File && !string.IsNullOrEmpty(job.Filename) && File.Exists(job.Filename))
		{
			using FileStream stream = File.OpenRead(job.Filename);
			dataProvider = new AssetDataProvider(engine, format, stream);
		}
		else
		{
			if (job.Type != AudioJobType.Generated || job.Data == null)
			{
				Logger.Error(T._("Invalid audio job: {0}, does the file exist?", job.Filename ?? "(Raw Data)"), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Audio\\AudioHandler.cs", 259);
				return;
			}
			Logger.Info("Playing generated audio job", "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Audio\\AudioHandler.cs", 253);
			Logger.Info($"Generated audio job length: {job.Data.Length} samples", "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Audio\\AudioHandler.cs", 254);
			dataProvider = job.Data;
		}
		using SoundPlayer player = new SoundPlayer(engine, format, dataProvider);
		outputDevice.MasterMixer.AddComponent(player);
		try
		{
			outputDevice.Start();
			player.Volume = _settings.Volume;
			player.Play();
			while (!token.IsCancellationRequested && player.State == PlaybackState.Playing)
			{
				await Task.Delay(100, token);
			}
		}
		finally
		{
			outputDevice.Stop();
			outputDevice.MasterMixer.RemoveComponent(player);
		}
	}

	private void OnSettingsChanged(AudioSettings audioSettings)
	{
		_settings = audioSettings;
	}

	public void Shutdown()
	{
		_isRunning = false;
		_currentCts?.Cancel();
		_settingsHandler.Save("AudioSettings.json", _settings);
	}
}
