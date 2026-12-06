using System.Collections.Generic;

namespace Extractor.Tree;

public class Directory
{
	public string Path { get; set; }

	public Dictionary<string, Directory> Subdirectories { get; set; } = new Dictionary<string, Directory>();

	public List<string> Files { get; set; } = new List<string>();
}
