using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ETS2LA.Logging;
using ETS2LA.Translations;
using Velopack;
using Velopack.Sources;

namespace ETS2LA.Networking.Updates;

public class Updater
{
	private const string FallbackSource = "GitHub";

	private const string DistributionSourceFile = "Assets/DistributionSource.txt";

	private static readonly Lazy<Updater> _instance = new Lazy<Updater>(() => new Updater());

	public UpdateManager UpdateManager;

	private UpdaterSettings settings = new UpdaterSettings();

	private UpdateInfo? latestUpdateInfo;

	private string latestUpdateInfoChannel;

	public static Updater Current => _instance.Value;

	public static string[] AvailableChannels => new string[2] { "release", "nightly" };

	public List<UpdaterSource> AvailableSources => new List<UpdaterSource>
	{
		new UpdaterSource(new GithubSource("https://github.com/ETS2LA/Euro-Truck-Simulator-2-Lane-Assist", null, prerelease: true), "GitHub"),
		new UpdaterSource(new SimpleWebSource("https://cnb.cool/ETS2LA-CN/Euro-Truck-Simulator-2-Lane-Assist/-/releases/latest/download/"), "CNB")
	};

	public Updater()
	{
		settings = UpdaterSettings.Current;
		UpdateManager = CreateUpdateManager(GetSelectedSource().source);
	}

	public UpdateInfo? CheckForUpdates()
	{
		if (latestUpdateInfo != null && latestUpdateInfoChannel == settings.SelectedChannel)
		{
			Logger.Info(T._("Update check skipped, using already cached result."), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Networking\\Updates\\Handler.cs", 54);
			return latestUpdateInfo;
		}
		try
		{
			UpdateInfo updateInfo = UpdateManager.CheckForUpdates();
			if (updateInfo != null)
			{
				Logger.Info(T._("Update available: {0}", updateInfo.TargetFullRelease.Version), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Networking\\Updates\\Handler.cs", 61);
			}
			else
			{
				Logger.Info(T._("No updates available."), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Networking\\Updates\\Handler.cs", 62);
			}
			latestUpdateInfo = updateInfo;
			return updateInfo;
		}
		catch (Exception ex)
		{
			Logger.Error(T._("Error while checking for updates: {0}", ex.Message), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Networking\\Updates\\Handler.cs", 68);
			return null;
		}
	}

	public void DownloadUpdates(UpdateInfo updateInfo, Action<int>? progressCallback = null)
	{
		try
		{
			UpdateManager.DownloadUpdates(updateInfo, progressCallback);
		}
		catch (Exception ex)
		{
			Logger.Error(T._("Error while downloading update: {0}", ex.Message), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Networking\\Updates\\Handler.cs", 81);
		}
	}

	public bool ApplyUpdatesAndRestart(UpdateInfo updateInfo)
	{
		try
		{
			UpdateManager.ApplyUpdatesAndRestart(updateInfo);
			return true;
		}
		catch (Exception ex)
		{
			Logger.Error(T._("Error while applying update: {0}", ex.Message), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Networking\\Updates\\Handler.cs", 94);
		}
		return false;
	}

	public void ChangeSource(string sourceName)
	{
		UpdaterSource updaterSource = AvailableSources.FirstOrDefault((UpdaterSource s) => s.sourceName == sourceName);
		if (updaterSource == null)
		{
			Logger.Error(T._("Tried to change update source to '{0}', but it was not found among available sources.", sourceName), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Networking\\Updates\\Handler.cs", 104);
			return;
		}
		settings.SelectedSource = sourceName;
		settings.IsSourceSelectedByUser = true;
		settings.Save();
		UpdateManager = CreateUpdateManager(updaterSource.source);
		latestUpdateInfo = null;
		Logger.Info(T._("Changed update source to '{0}'.", sourceName), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Networking\\Updates\\Handler.cs", 114);
	}

	public string GetSelectedChannelName()
	{
		return "win-" + settings.SelectedChannel;
	}

	public UpdaterSource GetSelectedSource()
	{
		string selectedSource = ((settings.IsSourceSelectedByUser && !string.IsNullOrWhiteSpace(settings.SelectedSource)) ? settings.SelectedSource : GetBundledDefaultSourceName());
		UpdaterSource updaterSource = AvailableSources.FirstOrDefault((UpdaterSource s) => s.sourceName == selectedSource);
		if (updaterSource == null)
		{
			Logger.Warn(T._("Selected update source '{0}' not found, defaulting to first available source.", selectedSource), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Networking\\Updates\\Handler.cs", 135);
			updaterSource = AvailableSources[0];
			settings.SelectedSource = updaterSource.sourceName;
			Logger.Warn("> '" + updaterSource.sourceName + "'.", "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Networking\\Updates\\Handler.cs", 138);
		}
		return updaterSource;
	}

	private UpdateManager CreateUpdateManager(IUpdateSource source)
	{
		UpdateOptions updateOptions = new UpdateOptions();
		updateOptions.AllowVersionDowngrade = true;
		updateOptions.ExplicitChannel = GetSelectedChannelName();
		return new UpdateManager(source, updateOptions);
	}

	private string GetBundledDefaultSourceName()
	{
		string path = Path.Combine(AppContext.BaseDirectory, "Assets/DistributionSource.txt");
		if (!File.Exists(path))
		{
			settings.SelectedSource = "GitHub";
			return "GitHub";
		}
		try
		{
			string text = File.ReadAllText(path).Trim();
			settings.SelectedSource = (string.IsNullOrWhiteSpace(text) ? "GitHub" : text);
			return settings.SelectedSource;
		}
		catch (Exception ex)
		{
			Logger.Warn(T._("Failed to read bundled update source marker: {0}", ex.Message), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Networking\\Updates\\Handler.cs", 169);
			settings.SelectedSource = "GitHub";
			return "GitHub";
		}
	}
}
