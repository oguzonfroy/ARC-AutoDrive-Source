using System;
using System.Collections.Generic;
using System.Linq;
using ETS2LA.Networking.Settings;

namespace ETS2LA.Networking.Plugins;

[Serializable]
public class NetworkPlugin
{
	public string Id { get; set; } = string.Empty;

	public string Author { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string Description { get; set; } = string.Empty;

	public string WebsiteUrl { get; set; } = string.Empty;

	public List<NetworkPluginVersion> Versions { get; set; } = new List<NetworkPluginVersion>();

	public List<NetworkPluginTags> Tags { get; set; } = new List<NetworkPluginTags>();

	public NetworkPluginVersion? GetLatestCompatibleVersion(string appVersion, OperatingSystem os)
	{
		return (from v in Versions
			where IsCompatible(Version.Parse(appVersion), v.AppVersion)
			where v.SupportedOperatingSystems.Contains(os)
			orderby (!Version.TryParse(v.Version, out Version result)) ? new Version(0, 0, 0) : result descending
			select v).ToList().FirstOrDefault();
	}

	private bool IsCompatible(Version currentVersion, PluginVersionSupport support)
	{
		if (!string.IsNullOrEmpty(support.LowerBound) && Version.TryParse(support.LowerBound.StartsWith(">=") ? support.LowerBound.Substring(2) : support.LowerBound, out Version result) && currentVersion < result)
		{
			return false;
		}
		if (!string.IsNullOrEmpty(support.UpperBound) && Version.TryParse(support.UpperBound.StartsWith("<=") ? support.UpperBound.Substring(2) : support.UpperBound, out Version result2) && currentVersion > result2)
		{
			return false;
		}
		return true;
	}

	public bool IsCompatible(NetworkPluginVersion version, string appVersion, OperatingSystem os)
	{
		if (IsCompatible(Version.Parse(appVersion), version.AppVersion) && version.SupportedOperatingSystems.Contains(os))
		{
			return version.SupportedRegions.Contains((NetworkingSettings.Current?.CurrentApiServer?.Name == "China") ? Region.MainlandChina : Region.Global);
		}
		return false;
	}
}
