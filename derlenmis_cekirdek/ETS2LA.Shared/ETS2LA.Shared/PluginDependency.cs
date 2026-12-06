using System;

namespace ETS2LA.Shared;

[Serializable]
public class PluginDependency
{
	public string Id { get; set; } = string.Empty;

	public string? Version { get; set; } = string.Empty;
}
