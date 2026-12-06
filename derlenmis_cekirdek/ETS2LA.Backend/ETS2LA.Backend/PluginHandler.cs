using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.RegularExpressions;
using System.Threading;
using ETS2LA.Backend.Events;
using ETS2LA.Backend.Plugins;
using ETS2LA.Logging;
using ETS2LA.Notifications;
using ETS2LA.Shared;
using ETS2LA.Translations;

namespace ETS2LA.Backend;

public class PluginHandler
{
	private readonly List<string> _exclusions = new List<string> { "Microsoft.*", "System.*", "SharpDX.*", "ETS2LA.*" };

	public readonly List<IPlugin> LoadedPlugins = new List<IPlugin>();

	public readonly List<ILibraryPlugin> LoadedLibraryPlugins = new List<ILibraryPlugin>();

	private readonly Dictionary<IPlugin, AssemblyLoadContext> _pluginLoadContexts = new Dictionary<IPlugin, AssemblyLoadContext>();

	private readonly Dictionary<AssemblyLoadContext, string> _contextShadowDirectories = new Dictionary<AssemblyLoadContext, string>();

	public Action<IPlugin>? PluginEnabled;

	public Action<IPlugin>? PluginDisabled;

	public bool loading;

	public string PluginRootPath = "";

	private static readonly string ShadowRootPath = Path.Combine(Path.GetTempPath(), "ETS2LA", "PluginShadow");

	public IEnumerable<Assembly> PluginAssemblies => _pluginLoadContexts.Values.SelectMany((AssemblyLoadContext ctx) => ctx.Assemblies).Distinct();

	public PluginHandler()
	{
		CleanupStaleShadowDirectories();
	}

	public string[] DiscoverManualDlls(string path)
	{
		path = Path.Combine(PluginRootPath, path);
		if (!Directory.Exists(path))
		{
			Directory.CreateDirectory(path);
			Logger.Info(T._("Created plugin directory: [gray]{0}[/]", path), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 70);
		}
		try
		{
			return Directory.GetFiles(path, "*.dll").Where((string file) =>
			{
				string fileName = Path.GetFileName(file);
				return !_exclusions.Any((string pattern) => Regex.IsMatch(fileName, "^" + Regex.Escape(pattern).Replace("\\*", ".*") + "$"));
			}).ToArray();
		}
		catch (Exception ex)
		{
			Logger.Error(T._("Failed to discover Dlls: {0}", ex.Message), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 90);
			return Array.Empty<string>();
		}
	}

	public string[] DiscoverManifestDlls(PluginType type)
	{
		switch (type)
		{
		case PluginType.Plugin:
			return InstalledPluginManifest.Current.InstalledPlugins.Where((InstalledPlugin p) =>
			{
				InstalledPlugin installedPlugin = p;
				return installedPlugin.Type == PluginType.Plugin;
			}).Select((InstalledPlugin p) =>
			{
				InstalledPlugin installedPlugin = p;
				return installedPlugin.DllPath;
			}).ToArray();
		case PluginType.Library:
			return InstalledPluginManifest.Current.InstalledPlugins.Where((InstalledPlugin p) =>
			{
				InstalledPlugin installedPlugin = p;
				return installedPlugin.Type == PluginType.Library;
			}).Select((InstalledPlugin p) =>
			{
				InstalledPlugin installedPlugin = p;
				return installedPlugin.DllPath;
			}).ToArray();
		default:
			Logger.Warn(T._("Unknown manifest type: {0}", type), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 110);
			return Array.Empty<string>();
		}
	}

	public void LoadLibraryFile(string filename)
	{
		try
		{
			foreach (Type item in from t in Assembly.LoadFrom(CreateShadowCopy(Path.GetFullPath(filename))).GetTypes()
				where typeof(ILibraryPlugin).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract
				select t)
			{
				ILibraryPlugin libraryPlugin = (ILibraryPlugin)Activator.CreateInstance(item);
				if (LoadedLibraryPlugins.Any((ILibraryPlugin p) => p.Info.Id == libraryPlugin.Info.Id))
				{
					Logger.Warn(T._("Library plugin with ID [gray]{0}[/] is already loaded, skipping duplicate.", libraryPlugin.Info.Id), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 132);
					continue;
				}
				LoadedLibraryPlugins.Add(libraryPlugin);
				Logger.Info(T._("Loaded library plugin: [gray]{0}[/] from [gray]{1}[/].", item.FullName ?? "Unknown", filename), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 137);
			}
		}
		catch (Exception ex)
		{
			Logger.Error(T._("Failed to load library plugin from [gray]{0}[/]: {1}", filename, ex), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 142);
		}
	}

	public void LoadLibraries()
	{
		string[] array = DiscoverManualDlls("Libraries");
		Logger.Info(T._n("Discovered {0} manually installed library", "Discovered {0} manually installed libraries.", array.Length, array.Length), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 149);
		array = array.Concat(DiscoverManifestDlls(PluginType.Library)).ToArray();
		Logger.Info(T._n("Discovered {0} library in total", "Discovered {0} libraries in total.", array.Length, array.Length), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 151);
		string[] array2 = array;
		foreach (string filename in array2)
		{
			LoadLibraryFile(filename);
		}
	}

	public List<IPlugin> LoadPluginFile(string filename)
	{
		List<IPlugin> result = new List<IPlugin>();
		try
		{
			string fullPath = Path.GetFullPath(filename);
			string text = CreateShadowCopy(fullPath);
			string pluginDirectoryPath = Path.GetDirectoryName(fullPath) ?? Directory.GetCurrentDirectory();
			PluginLoadContext pluginLoadContext = new PluginLoadContext(text, pluginDirectoryPath);
			_contextShadowDirectories[pluginLoadContext] = Path.GetDirectoryName(text);
			foreach (Type item in from t in pluginLoadContext.LoadFromAssemblyPath(text).GetTypes()
				where typeof(IPlugin).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract
				select t)
			{
				IPlugin plugin = (IPlugin)Activator.CreateInstance(item);
				if (LoadedPlugins.Any((IPlugin p) => p.Info.Id == plugin.Info.Id))
				{
					Logger.Warn(T._("Plugin with ID [gray]{0}[/] is already loaded, skipping duplicate.", item.FullName ?? "Unknown"), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 185);
					continue;
				}
				plugin.Init();
				LoadedPlugins.Add(plugin);
				_pluginLoadContexts[plugin] = pluginLoadContext;
				Logger.Info(T._("Loaded plugin: [gray]{0}[/] from [gray]{1}[/].", item.FullName ?? "Unknown", filename), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 193);
			}
		}
		catch (Exception ex)
		{
			if (ex is ReflectionTypeLoadException ex2)
			{
				Logger.Error(T._("Failed to load plugin from [gray]{0}[/]: {1}", filename, ex2), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 202);
				Exception[] loaderExceptions = ex2.LoaderExceptions;
				foreach (Exception ex3 in loaderExceptions)
				{
					Logger.Error(T._("LoaderException: {0}", ex3?.ToString() ?? "null"), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 205);
				}
			}
			else if (ex is TargetInvocationException ex4 && ex.InnerException != null)
			{
				Logger.Error(T._("Failed to load plugin from [gray]{0}[/]: {1}", filename, ex4.InnerException), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 210);
				Logger.Error(T._("{0}", ex4.InnerException.ToString()), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 211);
			}
			else
			{
				Logger.Error(T._("Failed to load plugin from [gray]{0}[/]: {1}", filename, ex), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 215);
			}
		}
		return result;
	}

	public void LoadPlugins()
	{
		loading = true;
		string[] array = DiscoverManualDlls("Plugins");
		Logger.Info(T._n("Discovered {0} manually installed plugin.", "Discovered {0} manually installed plugins.", array.Length, array.Length), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 225);
		array = array.Concat(DiscoverManifestDlls(PluginType.Plugin)).ToArray();
		Logger.Info(T._n("Discovered {0} plugins in total.", "Discovered {0} plugins in total.", array.Length, array.Length), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 227);
		string[] array2 = array;
		foreach (string filename in array2)
		{
			Thread.Sleep(100);
			LoadPluginFile(filename);
		}
		NotificationHandler.Current.SendNotification(new Notification
		{
			Id = "Backend.PluginHandler.Loading",
			Title = T._("Finished loading plugins"),
			Content = T._n("Loaded {0} plugin from the Plugins folder.", "Loaded {0} plugins from the Plugins folder.", LoadedPlugins.Count, LoadedPlugins.Count),
			CloseAfter = 3f,
			Level = NotificationLevel.Success
		});
		EnableRememberedPlugins();
		loading = false;
	}

	public void UnloadPlugins()
	{
		loading = true;
		HashSet<AssemblyLoadContext> hashSet = new HashSet<AssemblyLoadContext>();
		foreach (IPlugin loadedPlugin in LoadedPlugins)
		{
			try
			{
				if (loadedPlugin._IsRunning)
				{
					loadedPlugin.OnDisable();
				}
				loadedPlugin.Shutdown();
			}
			catch (Exception ex)
			{
				Logger.Error(T._("Failed to shutdown plugin {0}: {1}", loadedPlugin.GetType().FullName ?? "Unknown", ex.Message), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 266);
			}
			if (_pluginLoadContexts.TryGetValue(loadedPlugin, out var value))
			{
				hashSet.Add(value);
			}
		}
		LoadedPlugins.Clear();
		_pluginLoadContexts.Clear();
		foreach (AssemblyLoadContext item in hashSet)
		{
			try
			{
				item.Unload();
			}
			catch (Exception ex2)
			{
				Logger.Error(T._("Failed to unload plugin load context: {0}", ex2.Message), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 286);
			}
		}
		GC.Collect();
		GC.WaitForPendingFinalizers();
		GC.Collect();
		foreach (AssemblyLoadContext item2 in hashSet)
		{
			CleanupShadowDirectory(item2);
		}
		loading = false;
	}

	private static string CreateShadowCopy(string sourceAssemblyPath)
	{
		string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(sourceAssemblyPath);
		string text = Path.Combine(ShadowRootPath, fileNameWithoutExtension + "_" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(text);
		string text2 = Path.Combine(text, Path.GetFileName(sourceAssemblyPath));
		File.Copy(sourceAssemblyPath, text2, overwrite: true);
		return text2;
	}

	private void CleanupShadowDirectory(AssemblyLoadContext context)
	{
		if (!_contextShadowDirectories.TryGetValue(context, out var value))
		{
			return;
		}
		_contextShadowDirectories.Remove(context);
		try
		{
			if (Directory.Exists(value))
			{
				Directory.Delete(value, recursive: true);
			}
		}
		catch (Exception ex)
		{
			Logger.Debug(T._("Failed to clean plugin shadow directory [gray]{0}[/], it will be removed on the next startup: {1}", value, ex.Message), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 338);
		}
	}

	private static void CleanupStaleShadowDirectories()
	{
		if (!Directory.Exists(ShadowRootPath))
		{
			return;
		}
		string[] directories = Directory.GetDirectories(ShadowRootPath);
		foreach (string text in directories)
		{
			try
			{
				Directory.Delete(text, recursive: true);
			}
			catch (Exception ex)
			{
				Logger.Debug(T._("Skipped stale plugin shadow directory [gray]{0}[/]: {1}", text, ex.Message), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 358);
			}
		}
	}

	private IPlugin? GetPluginById(string pluginId)
	{
		return LoadedPlugins.FirstOrDefault((IPlugin p) => p.Info.Id == pluginId);
	}

	private ILibraryPlugin? GetLibraryPluginById(string pluginId)
	{
		return LoadedLibraryPlugins.FirstOrDefault((ILibraryPlugin p) => p.Info.Id == pluginId);
	}

	private bool EnableLegacyDependencies(IPlugin plugin)
	{
		foreach (string dependency in plugin.Info.Dependencies)
		{
			IPlugin pluginById = GetPluginById(dependency);
			if (pluginById == null && GetLibraryPluginById(dependency) == null)
			{
				NotificationHandler.Current.SendNotification(new Notification
				{
					Id = "Backend.PluginHandler.MissingDependency." + plugin.Info.Id,
					Title = T._("{0}", plugin.Info.Name),
					Content = T._("Missing dependency: {0}", dependency),
					Level = NotificationLevel.Danger
				});
				Logger.Warn(T._("Cannot enable plugin {0} because dependency {1} was not found.", plugin.Info.Name, dependency), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 390);
				return false;
			}
			if (pluginById != null && !pluginById._IsRunning && !EnablePlugin(pluginById))
			{
				NotificationHandler.Current.SendNotification(new Notification
				{
					Id = "Backend.PluginHandler.FailedDependency." + pluginById.Info.Id,
					Title = T._("{0}", plugin.Info.Name),
					Content = T._("Failed to enable dependency: {0}", pluginById.Info.Name),
					Level = NotificationLevel.Danger
				});
				Logger.Warn(T._("Cannot enable plugin {0} because dependency {1} failed to enable.", plugin.Info.Name, pluginById.Info.Name), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 405);
				return false;
			}
		}
		return true;
	}

	private bool EnableDependencies(IPlugin plugin)
	{
		foreach (PluginDependency item in plugin.Info.DependsOn)
		{
			IPlugin pluginById = GetPluginById(item.Id);
			if (pluginById == null && GetLibraryPluginById(item.Id) == null)
			{
				NotificationHandler.Current.SendNotification(new Notification
				{
					Id = "Backend.PluginHandler.MissingDependency." + plugin.Info.Id,
					Title = T._("{0}", plugin.Info.Name),
					Content = T._("Missing dependency: {0}", item.Id),
					Level = NotificationLevel.Danger
				});
				Logger.Warn(T._("Cannot enable plugin {0} because dependency {1} was not found.", plugin.Info.Name, item.Id), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 429);
				return false;
			}
			if (pluginById != null && !pluginById._IsRunning && !EnablePlugin(pluginById))
			{
				NotificationHandler.Current.SendNotification(new Notification
				{
					Id = "Backend.PluginHandler.FailedDependency." + pluginById.Info.Id,
					Title = T._("{0}", plugin.Info.Name),
					Content = T._("Failed to enable dependency: {0}", pluginById.Info.Name),
					Level = NotificationLevel.Danger
				});
				Logger.Warn(T._("Cannot enable plugin {0} because dependency {1} failed to enable.", plugin.Info.Name, pluginById.Info.Name), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 444);
				return false;
			}
		}
		return true;
	}

	public bool EnablePlugin(IPlugin? plugin = null, string? pluginId = null, bool kaydet = true)
	{
		if (ArcLisans.Kilitli)
		{
			return false;
		}
		if (plugin == null)
		{
			plugin = GetPluginById(pluginId);
		}
		if (plugin == null)
		{
			Logger.Warn(T._("Tried to enable {0}, but it was not found among loaded plugins.", pluginId ?? "Unknown"), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 460);
			return false;
		}
		if (plugin._IsRunning)
		{
			return true;
		}
		if (!EnableLegacyDependencies(plugin))
		{
			ArcBildir(plugin, "Gerekli başka bir bileşen bulunamadığı için açılamadı. ETS2 Auto Drive'ı ARC'tan yeniden kurmayı dene.");
			return false;
		}
		if (!EnableDependencies(plugin))
		{
			ArcBildir(plugin, "Gerekli başka bir bileşen bulunamadığı için açılamadı. ETS2 Auto Drive'ı ARC'tan yeniden kurmayı dene.");
			return false;
		}
		try
		{
			plugin.OnEnable();
			if (kaydet)
			{
				PluginStates.Current.Remember(plugin.Info.Id, enabled: true);
			}
			Logger.Info(T._("Enabled plugin: [bold]{0}[/]", plugin.Info.Id), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 485);
			PluginEnabled?.Invoke(plugin);
			NotificationHandler.Current.SendNotification(new Notification
			{
				Id = "Backend.PluginHandler.PluginEnabled." + plugin.Info.Id,
				Title = T._("{0}", plugin.Info.Name),
				Content = T._("The plugin was enabled successfully."),
				Level = NotificationLevel.Success,
				CloseAfter = 3f
			});
			ETS2LA.Backend.Events.Events.Current.Publish("ETS2LA.Backend.Enabled", plugin.Info.Id);
			ETS2LA.Backend.Events.Events.Current.Publish("ETS2LA.Backend.Enabled." + plugin.Info.Id, EventArgs.Empty);
			return true;
		}
		catch (Exception ex)
		{
			if (ex is ReflectionTypeLoadException ex2)
			{
				Logger.Error(T._("Failed enable {0}: {1}", plugin.GetType().FullName ?? "Unknown", ex2), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 505);
				Exception[] loaderExceptions = ex2.LoaderExceptions;
				foreach (Exception ex3 in loaderExceptions)
				{
					Logger.Error(T._("LoaderException: {0}", ex3?.ToString() ?? "null"), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 508);
				}
			}
			else if (ex is TargetInvocationException ex4 && ex.InnerException != null)
			{
				Logger.Error(T._("Failed enable {0}: {1}", plugin.GetType().FullName ?? "Unknown", ex4.InnerException), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 513);
				Logger.Error(T._("Inner Exception: {0}", ex4.InnerException.ToString()), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 514);
			}
			else
			{
				Logger.Error(T._("Failed enable {0}: {1}", plugin.GetType().FullName ?? "Unknown", ex), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 518);
			}
			plugin._IsRunning = false;
			ArcBildir(plugin, "Başlatılırken bir hata oluştu, diğer özellikler çalışmaya devam ediyor. Sorun sürerse ETS2 Auto Drive'ı yeniden başlat.");
			return false;
		}
	}

	private static void ArcBildir(IPlugin plugin, string mesaj)
	{
		NotificationHandler.Current.SendNotification(new Notification
		{
			Id = "ARC.Plugin.Failed." + plugin.Info.Id,
			Title = T.L(plugin.Info.Name) + " açılamadı",
			Content = mesaj,
			Level = NotificationLevel.Danger,
			CloseAfter = 12f
		});
	}

	public void EnableRememberedPlugins()
	{
		foreach (IPlugin item in LoadedPlugins.ToList())
		{
			if (!item.Info.HideEnableDisableButton && PluginStates.Current.ShouldEnable(item.Info.Id))
			{
				try
				{
					EnablePlugin(item);
				}
				catch (Exception ex)
				{
					Logger.Error("ARC: " + item.Info.Id + " otomatik açılamadı: " + ex.Message, "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 550);
				}
			}
		}
	}

	public bool DisablePlugin(IPlugin? plugin = null, string? pluginId = null, bool kaydet = true)
	{
		if (plugin == null)
		{
			plugin = GetPluginById(pluginId);
		}
		if (plugin == null)
		{
			Logger.Warn(T._("Tried to disable {0}, but it was not found among loaded plugins.", pluginId ?? "Unknown"), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 559);
			return false;
		}
		try
		{
			plugin.OnDisable();
			if (kaydet)
			{
				PluginStates.Current.Remember(plugin.Info.Id, enabled: false);
			}
			Logger.Info(T._("Disabled plugin: [bold]{0}[/]", plugin.Info.Name), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 567);
			PluginDisabled?.Invoke(plugin);
			ETS2LA.Backend.Events.Events.Current.Publish("ETS2LA.Backend.Disabled", plugin.Info.Id);
			ETS2LA.Backend.Events.Events.Current.Publish("ETS2LA.Backend.Disabled." + plugin.Info.Id, EventArgs.Empty);
			return true;
		}
		catch (Exception ex)
		{
			Logger.Error(T._("Failed to disable {0}: {1}", plugin.GetType().FullName ?? "Unknown", ex.Message), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\PluginHandler\\Handler.cs", 575);
			return false;
		}
	}
}
