using System;
using System.Collections.Generic;

namespace ETS2LA.Shared;

public class PluginInformation
{
	public required string Id { get; set; }

	public required string Name { get; set; }

	public required string Description { get; set; }

	public required string Version { get; set; }

	[Obsolete("Use AppVersionSupport instead. This property will be removed in a future version.")]
	public string SupportedETS2LA { get; set; } = "*";

	public PluginVersionSupport AppVersionSupport { get; set; } = new PluginVersionSupport();

	public string Icon { get; set; } = "";

	[Obsolete("Use DependsOn instead. This property will be removed in a future version.")]
	public List<string> Dependencies { get; set; } = new List<string>();

	public List<PluginDependency> DependsOn { get; set; } = new List<PluginDependency>();

	public string AuthorName { get; set; } = "";

	public string AuthorWebsite { get; set; } = "";

	public string AuthorIcon { get; set; } = "";

	public string PluginPageButtonName { get; set; } = "Adjustments";

	public bool HideEnableDisableButton { get; set; }

	public string[] Tags { get; set; } = Array.Empty<string>();
}
