using System;
using System.Collections.Generic;
using ETS2LA.Shared;

namespace ETS2LA.Networking.Plugins;

[Serializable]
public class NetworkPluginVersion
{
	public string Version { get; set; } = string.Empty;

	public PluginVersionSupport AppVersion { get; set; } = new PluginVersionSupport();

	public string Changelog { get; set; } = string.Empty;

	public string DllPath { get; set; } = string.Empty;

	public List<PluginDependency> Dependencies { get; set; } = new List<PluginDependency>();

	public List<OperatingSystem> SupportedOperatingSystems { get; set; } = new List<OperatingSystem>();

	public List<Region> SupportedRegions { get; set; } = new List<Region>();

	public Dictionary<Region, string> DownloadUrl { get; set; } = new Dictionary<Region, string>();
}
