using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using ETS2LA.Backend;
using ETS2LA.Backend.Events;
using ETS2LA.Backend.Plugins;
using ETS2LA.Logging;
using ETS2LA.Networking.Settings;
using ETS2LA.Notifications;
using ETS2LA.Shared;
using ETS2LA.Telemetry;
using ETS2LA.Translations;

namespace ETS2LA.Networking.Plugins;

public class PluginApiClient
{
	private const string CurrentApiVersion = "v2";

	private JsonSerializerOptions jsonOptions = new JsonSerializerOptions
	{
		PropertyNameCaseInsensitive = true,
		Converters = { (JsonConverter)new JsonStringEnumConverter() }
	};

	public List<NetworkPlugin> AvailablePlugins { get; private set; } = new List<NetworkPlugin>();

	public PluginApiClient()
	{
		Events.Current.Subscribe("ETS2LA.Plugins.Installed", async (string pluginId) =>
		{
			AppAnalytics.LogEvent("plugin.installed", new Dictionary<string, string> { { "plugin.id", pluginId } });
		});
		Events.Current.Subscribe("ETS2LA.Plugins.Uninstalled", async (string pluginId) =>
		{
			AppAnalytics.LogEvent("plugin.uninstalled", new Dictionary<string, string> { { "plugin.id", pluginId } });
		});
	}

	private void Log(string message, NotificationLevel level = NotificationLevel.Information)
	{
		switch (level)
		{
		case NotificationLevel.Information:
			Logger.Info(message, "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Networking\\Plugins\\client.cs", 58);
			break;
		case NotificationLevel.Warning:
			Logger.Warn(message, "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Networking\\Plugins\\client.cs", 61);
			break;
		case NotificationLevel.Danger:
			Logger.Error(message, "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Networking\\Plugins\\client.cs", 64);
			break;
		case NotificationLevel.Success:
			Logger.Success(message, "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Networking\\Plugins\\client.cs", 67);
			break;
		default:
			Logger.Info(message, "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Networking\\Plugins\\client.cs", 70);
			break;
		}
		NotificationHandler.Current.SendNotification(new Notification
		{
			Id = Guid.NewGuid().ToString(),
			Title = "Eklenti Yükleyici",
			Content = Regex.Replace(message, "\\s*\\([\\w-]+\\.[\\w.-]+,\\s*[\\d.]+\\)", ""),
			Level = level
		});
	}

	public async Task FetchAvailablePluginsAsync()
	{
		HttpResponseMessage response = null;
		try
		{
			ApiServer? apiServer = NetworkingSettings.Current.CurrentApiServer;
			if (!apiServer.HasValue)
			{
				throw new InvalidOperationException("CurrentApiServer is not set.");
			}
			using HttpClient httpClient = new HttpClient();
			response = await httpClient.GetAsync(apiServer.Value.BaseUrl + "/plugins?version=v2");
			response.EnsureSuccessStatusCode();
			AvailablePlugins = JsonSerializer.Deserialize<List<NetworkPlugin>>(await response.Content.ReadAsStringAsync(), jsonOptions) ?? new List<NetworkPlugin>();
			Log(T._n("Fetched {0} plugin from {1}", "Fetched {0} plugins from {1}", AvailablePlugins.Count, AvailablePlugins.Count, apiServer.Value.BaseUrl));
		}
		catch (Exception ex)
		{
			Log(T._("Failed to fetch available plugins. Please check your internet connection.") + " " + ex.Message, NotificationLevel.Danger);
			if (response != null)
			{
				Logger.Warn("Content: " + await response.Content.ReadAsStringAsync(), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Networking\\Plugins\\client.cs", 109);
			}
		}
	}

	public NetworkPluginVersion? GetPluginUpdate(string pluginId)
	{
		NetworkPlugin networkPlugin = AvailablePlugins.FirstOrDefault((NetworkPlugin p) => p.Id == pluginId);
		if (networkPlugin == null)
		{
			Log(T._("Plugin with ID {0} not found in available plugins.", pluginId), NotificationLevel.Warning);
			return null;
		}
		InstalledPlugin? installedPlugin = InstalledPluginManifest.Current.InstalledPlugins.FirstOrDefault((InstalledPlugin p) => p.Id == pluginId);
		if (!installedPlugin.HasValue || string.IsNullOrEmpty(installedPlugin.Value.Version))
		{
			return null;
		}
		string appVersion = Assembly.GetEntryAssembly()?.GetName().Version?.ToString(3) ?? "0.0.0";
		OperatingSystem os = ((Environment.OSVersion.Platform == PlatformID.Unix) ? OperatingSystem.Linux : OperatingSystem.Windows);
		NetworkPluginVersion latestCompatibleVersion = networkPlugin.GetLatestCompatibleVersion(appVersion, os);
		if (latestCompatibleVersion == null || string.IsNullOrEmpty(latestCompatibleVersion.Version))
		{
			Log(T._("No valid versions found for plugin with ID {0}.", pluginId), NotificationLevel.Warning);
			return null;
		}
		if (!(new Version(latestCompatibleVersion.Version) > new Version(installedPlugin.Value.Version)))
		{
			return null;
		}
		return latestCompatibleVersion;
	}

	public bool InstallPlugin(string pluginId, string? version = null)
	{
		NetworkPlugin networkPlugin = AvailablePlugins.FirstOrDefault((NetworkPlugin p) => p.Id == pluginId);
		if (networkPlugin == null)
		{
			Log(T._("Plugin with ID {0} not found.", pluginId), NotificationLevel.Warning);
			return false;
		}
		string appVersion = Assembly.GetEntryAssembly()?.GetName().Version?.ToString(3) ?? "0.0.0";
		OperatingSystem os = ((Environment.OSVersion.Platform == PlatformID.Unix) ? OperatingSystem.Linux : OperatingSystem.Windows);
		NetworkPluginVersion networkPluginVersion;
		if (string.IsNullOrEmpty(version))
		{
			NetworkPluginVersion latestCompatibleVersion = networkPlugin.GetLatestCompatibleVersion(appVersion, os);
			if (latestCompatibleVersion == null)
			{
				Log(T._("No valid versions found for plugin with ID {0}.", pluginId), NotificationLevel.Warning);
				return false;
			}
			networkPluginVersion = latestCompatibleVersion;
		}
		else
		{
			if (networkPlugin.Versions == null || networkPlugin.Versions.Count == 0)
			{
				Log(T._("No versions available for plugin with ID {0}.", pluginId), NotificationLevel.Warning);
				return false;
			}
			networkPluginVersion = networkPlugin.Versions.FirstOrDefault((NetworkPluginVersion v) => v.Version == version);
			if (networkPluginVersion == null)
			{
				Log(T._("Version {0} not found for plugin with ID {1}.", version, pluginId), NotificationLevel.Warning);
				return false;
			}
			if (!networkPlugin.IsCompatible(networkPluginVersion, appVersion, os))
			{
				Log(T._("Version {0} of plugin with ID {1} is not compatible with the current application version or operating system.", version, pluginId), NotificationLevel.Warning);
				return false;
			}
		}
		Region region = ((NetworkingSettings.Current.CurrentApiServer?.Name == "China") ? Region.MainlandChina : Region.Global);
		string text = networkPluginVersion.DownloadUrl.FirstOrDefault((KeyValuePair<Region, string> d) => d.Key == Region.Global).Value;
		if (region == Region.MainlandChina)
		{
			text = text.Replace("ets2la.com", "ets2la.cn");
		}
		if (string.IsNullOrEmpty(text))
		{
			Log(T._("No download URL found for plugin with ID {0} in region {1}.", pluginId, region), NotificationLevel.Warning);
			return false;
		}
		if (networkPluginVersion.Dependencies.Count > 0)
		{
			bool flag = true;
			foreach (PluginDependency dependency in networkPluginVersion.Dependencies)
			{
				if (!InstalledPluginManifest.Current.InstalledPlugins.Any((InstalledPlugin p) => p.Id == dependency.Id) && !InstallPlugin(dependency.Id, string.IsNullOrEmpty(dependency.Version) ? null : dependency.Version))
				{
					Log(T._("Failed to install dependency {0} for plugin {1}.", dependency.Id, pluginId), NotificationLevel.Warning);
					flag = false;
				}
			}
			if (!flag)
			{
				Log(T._("Not all dependencies for plugin {0} are installed.", pluginId), NotificationLevel.Warning);
				return false;
			}
		}
		string tempFileName = Path.GetTempFileName();
		using (HttpClient httpClient = new HttpClient())
		{
			Task<HttpResponseMessage> async = httpClient.GetAsync(text);
			async.Wait();
			HttpResponseMessage result = async.Result;
			if (!result.IsSuccessStatusCode)
			{
				Log(T._("Failed to download plugin with ID {0} from {1}. Status code: {2}", pluginId, text, result.StatusCode), NotificationLevel.Warning);
				return false;
			}
			using FileStream stream = new FileStream(tempFileName, FileMode.Create, FileAccess.Write, FileShare.None);
			result.Content.CopyToAsync(stream).Wait();
		}
		string path = PluginBackend.Current.PluginHandler?.PluginRootPath ?? string.Empty;
		string text2 = (networkPlugin.Tags.Contains(NetworkPluginTags.Plugin) ? "Plugin" : "Library");
		string path2 = ((text2 == "Plugin") ? "Plugins" : "Libraries");
		string text3 = Path.Combine(path, path2, networkPlugin.Id);
		Directory.CreateDirectory(text3);
		ZipFile.ExtractToDirectory(tempFileName, text3, overwriteFiles: true);
		File.Delete(tempFileName);
		InstalledPluginManifest.Current.InstalledPlugins.Add(new InstalledPlugin
		{
			Id = networkPlugin.Id,
			Version = networkPluginVersion.Version,
			Dependencies = networkPluginVersion.Dependencies,
			DllPath = Path.Combine(text3, networkPluginVersion.DllPath),
			Type = ((!(text2 == "Plugin")) ? PluginType.Library : PluginType.Plugin)
		});
		InstalledPluginManifest.Current.Save();
		Events.Current.Publish("ETS2LA.Plugins.Installed", pluginId);
		Events.Current.Publish("ETS2LA.Plugins.Installed." + pluginId, EventArgs.Empty);
		Log(T._("Successfully installed plugin {0} ({1}, {2})", networkPlugin.Name, networkPlugin.Id, networkPluginVersion.Version), NotificationLevel.Success);
		return true;
	}

	public bool UpdatePlugin(string pluginId)
	{
		if (GetPluginUpdate(pluginId) == null)
		{
			Log(T._("No update available for plugin with ID {0}.", pluginId));
			return false;
		}
		if (!UninstallPlugin(pluginId, overrideDependencyCheck: true))
		{
			Log(T._("Failed to uninstall current version of plugin with ID {0}.", pluginId), NotificationLevel.Warning);
			return false;
		}
		if (!InstallPlugin(pluginId))
		{
			Log(T._("Failed to install latest version of plugin with ID {0}.", pluginId), NotificationLevel.Warning);
			return false;
		}
		Events.Current.Publish("ETS2LA.Plugins.Updated", pluginId);
		Events.Current.Publish("ETS2LA.Plugins.Updated." + pluginId, EventArgs.Empty);
		Log(T._("Successfully updated plugin with ID {0}.", pluginId), NotificationLevel.Success);
		return true;
	}

	public bool UninstallPlugin(string pluginId, bool overrideDependencyCheck = false)
	{
		InstalledPlugin? installedPlugin = InstalledPluginManifest.Current.InstalledPlugins.FirstOrDefault((InstalledPlugin p) => p.Id == pluginId);
		if (!installedPlugin.HasValue)
		{
			Log(T._("Installed plugin with ID {0} not found.", pluginId), NotificationLevel.Warning);
			return false;
		}
		if (!overrideDependencyCheck)
		{
			List<InstalledPlugin> source = InstalledPluginManifest.Current.InstalledPlugins.Where((InstalledPlugin p) => p.Dependencies.Any((PluginDependency d) => d.Id == pluginId)).ToList();
			if (source.Any())
			{
				string text = string.Join(", ", source.Select((InstalledPlugin p) => p.Id));
				Log(T._("Cannot uninstall plugin with ID {0} because the following installed plugins depend on it: {1}", pluginId, text), NotificationLevel.Warning);
				return false;
			}
		}
		string text2 = Path.Combine(PluginBackend.Current.PluginHandler?.PluginRootPath ?? string.Empty, (installedPlugin.Value.Type == PluginType.Plugin) ? "Plugins" : "Libraries", installedPlugin.Value.Id);
		if (Directory.Exists(text2))
		{
			Directory.Delete(text2, recursive: true);
			InstalledPluginManifest.Current.InstalledPlugins.Remove(installedPlugin.Value);
			InstalledPluginManifest.Current.Save();
			Events.Current.Publish("ETS2LA.Plugins.Uninstalled", pluginId);
			Events.Current.Publish("ETS2LA.Plugins.Uninstalled." + pluginId, EventArgs.Empty);
			Log(T._("Successfully uninstalled plugin with ID {0}.", pluginId), NotificationLevel.Success);
			return true;
		}
		Log(T._("Apparent plugin directory {0} does not exist.", text2), NotificationLevel.Warning);
		return false;
	}
}
