using System.Collections.Generic;
using System.IO;

namespace Extractor.Deep;

public class PotentialPaths : HashSet<string>
{
	public PotentialPaths()
	{
	}

	public PotentialPaths(IEnumerable<string> collection)
		: base(collection)
	{
	}

	public void Add(string str, HashSet<string> visited)
	{
		if ((visited == null || !visited.Contains(str)) && PathUtils.ResemblesPath(str))
		{
			PathUtils.EnsureHasInitialSlash(ref str);
			if (Add(str))
			{
				AddPathVariants(str, visited);
			}
		}
	}

	private void AddPathVariants(string path, HashSet<string> visited)
	{
		switch (Path.GetExtension(path))
		{
		case ".pmd":
			Add(Path.ChangeExtension(path, ".pmg"), visited);
			Add(Path.ChangeExtension(path, ".pmc"), visited);
			Add(Path.ChangeExtension(path, ".pma"), visited);
			Add(Path.ChangeExtension(path, ".ppd"), visited);
			break;
		case ".pmg":
			Add(Path.ChangeExtension(path, ".pmd"), visited);
			Add(Path.ChangeExtension(path, ".pmc"), visited);
			Add(Path.ChangeExtension(path, ".pma"), visited);
			Add(Path.ChangeExtension(path, ".ppd"), visited);
			break;
		case ".bank":
			Add(Path.ChangeExtension(path, ".bank.guids"), visited);
			break;
		case ".mat":
			Add(Path.ChangeExtension(path, ".tobj"), visited);
			Add(Path.ChangeExtension(path, ".dds"), visited);
			break;
		case ".tobj":
			Add(Path.ChangeExtension(path, ".mat"), visited);
			Add(Path.ChangeExtension(path, ".dds"), visited);
			break;
		case ".dds":
			Add(Path.ChangeExtension(path, ".mat"), visited);
			Add(Path.ChangeExtension(path, ".tobj"), visited);
			break;
		}
	}
}
