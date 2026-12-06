using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Extractor;

internal class ConsoleUtils
{
	public static void PrintRenameSummary(int renamed, int modified)
	{
		if (renamed > 0)
		{
			Console.WriteLine($"WARN: {renamed} {((renamed == 1) ? "file" : "files")} had to be renamed and {modified} file{((renamed == 1) ? " was" : "s were")} modified accordingly.");
		}
	}

	public static void PrintExtractionMessage(string path, string scsName)
	{
		Console.WriteLine("Extracting " + PathUtils.ReplaceControlChars(PathUtils.Combine(scsName, path)) + " ...");
	}

	public static void PrintRootMissingError()
	{
		Console.Error.WriteLine("Top level directory is missing; use --deep to scan contents for paths before extraction or --partial to extract known paths");
	}

	public static void PrintRootEmptyError()
	{
		Console.Error.WriteLine("Top level directory is empty; use --deep to scan contents for paths before extraction or --partial to extract known paths");
	}

	public static void PrintPathsMatchingFilters(IEnumerable<string> paths, IList<string> startPaths, IList<Regex> filters)
	{
		bool flag = !startPaths.SequenceEqual(new _003C_003Ez__ReadOnlySingleElementList<string>("/"));
		foreach (string path in paths)
		{
			if ((!flag || startPaths.Any(path.StartsWith)) && TextUtils.MatchesFilters(filters, path))
			{
				Console.WriteLine(PathUtils.ReplaceControlChars(path));
			}
		}
	}
}
