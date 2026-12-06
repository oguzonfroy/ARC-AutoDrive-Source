using System;
using System.Collections.Generic;
using ETS2LA.Shared;

namespace ETS2LA.Backend.Plugins;

[Serializable]
public struct InstalledPlugin
{
	public string Id { get; set; }

	public string Version { get; set; }

	public string DllPath { get; set; }

	public List<PluginDependency> Dependencies { get; set; }

	public PluginType Type { get; set; }
}
