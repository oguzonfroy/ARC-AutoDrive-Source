using System;
using System.Threading;
using ETS2LA.Audio;
using ETS2LA.Controls;
using ETS2LA.Logging;
using ETS2LA.Translations;
using Spectre.Console;

namespace ETS2LA.Backend;

public class PluginBackend
{
	private static readonly Lazy<PluginBackend> _instance = new Lazy<PluginBackend>(() => new PluginBackend());

	public PluginHandler? PluginHandler;

	public Action OnBackendLoaded;

	public bool IsLoaded;

	public static PluginBackend Current => _instance.Value;

	public void Start()
	{
		Logger.Console.Status().Start(T._("Starting ETS2LA..."), (StatusContext ctx) =>
		{
			PluginHandler = new PluginHandler();
			PluginHandler.LoadLibraries();
			PluginHandler.LoadPlugins();
			Thread.Sleep(1000);
			Logger.Success(T._("ETS2LA is running."), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\Program.cs", 47);
			OnBackendLoaded?.Invoke();
			IsLoaded = true;
		});
	}

	public void Shutdown()
	{
		if (PluginHandler != null)
		{
			PluginHandler.UnloadPlugins();
		}
		ControlsBackend.Current.Shutdown();
		AudioHandler.Current.Shutdown();
		Logger.Info(T._("Backend shutdown complete."), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\Program.cs", 61);
	}
}
