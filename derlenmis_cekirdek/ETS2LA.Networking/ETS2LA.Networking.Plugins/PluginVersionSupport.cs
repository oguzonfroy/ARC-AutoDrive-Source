using System;

namespace ETS2LA.Networking.Plugins;

[Serializable]
public class PluginVersionSupport
{
	public string? UpperBound { get; set; } = string.Empty;

	public string? LowerBound { get; set; } = string.Empty;
}
