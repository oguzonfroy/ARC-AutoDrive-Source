using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Extensions.FileSystemGlobbing;
using Mono.Options;

namespace Extractor;

public class Options
{
	public OptionSet OptionSet { get; init; }

	public IList<string> AdditionalStartPaths { get; set; }

	public string Destination { get; set; } = "./extracted";

	public bool DryRun { get; set; }

	public bool ExtractAllInDir { get; set; }

	public IList<Regex> Filters { get; set; }

	public bool ForceEntryTableAtEnd { get; set; }

	public List<string> InputPaths { get; set; }

	public bool ListAll { get; set; }

	public bool ListEntries { get; set; }

	public bool ListPaths { get; set; }

	public bool PrintHelp { get; set; }

	public bool PrintTree { get; set; }

	public bool Quiet { get; set; }

	public ushort? Salt { get; set; }

	public bool Separate { get; set; }

	public bool SkipIfExists { get; set; }

	public IList<string> StartPaths { get; set; }

	public bool UseDeepExtractor { get; set; }

	public bool UseRawExtractor { get; set; }

	public Options()
	{
		int num = 1;
		List<string> list = new List<string>(num);
		CollectionsMarshal.SetCount(list, num);
		CollectionsMarshal.AsSpan(list)[0] = "/";
		StartPaths = list;
		base._002Ector();
		OptionSet optionSet = new OptionSet();
		optionSet.Add("additional=", "[HashFS] When using --deep, specifies additional start paths to search. Expects a text file containing paths to extract, separated by line breaks.", (string x) =>
		{
			AdditionalStartPaths = LoadPathsFromFile(x);
		});
		optionSet.Add("a|all", "Extract all .scs archives in the specified directory.", (string x) =>
		{
			ExtractAllInDir = true;
		});
		optionSet.Add("D|deep", "[HashFS] Scans contained files for paths before extracting. Use this option to extract archives without a top level directory listing.", (string x) =>
		{
			UseDeepExtractor = true;
		});
		optionSet.Add("d=|dest=", "The output directory.\nDefault: " + Destination, (string x) =>
		{
			Destination = x;
		});
		optionSet.Add("dry-run", "Don't write anything to disk.", (string x) =>
		{
			DryRun = true;
		});
		optionSet.Add("f=|filter=", "Limits extraction to files whose paths match one or more of the specified filter patterns. See the readme for details.", (string x) =>
		{
			Filters = ParseFilters(x);
		});
		optionSet.Add("list", "Lists paths contained in the archive.", (string x) =>
		{
			ListPaths = true;
		});
		optionSet.Add("list-all", "Lists all paths referenced by files within the archive, even if they are not contained in it. Implicitly activates --deep.", (string x) =>
		{
			ListPaths = true;
			ListAll = true;
			UseDeepExtractor = true;
		});
		optionSet.Add("list-entries", "[HashFS] Lists entries contained in the archive.", (string x) =>
		{
			ListEntries = true;
		});
		optionSet.Add("p=|partial=", "Limits extraction to the comma-separated list of files and/or directories specified, e.g.:\n-p=/locale\n-p=/def,/map\n-p=/def/world/road.sii", (string x) =>
		{
			StartPaths = x.Split(",");
		});
		optionSet.Add("P=|paths=", "Same as --partial, but expects a text file containing paths to extract, separated by line breaks.", (string x) =>
		{
			StartPaths = LoadPathsFromFile(x);
		});
		optionSet.Add("q|quiet", "Don't print paths of extracted files.", (string x) =>
		{
			Quiet = true;
		});
		optionSet.Add("r|raw", "[HashFS] Dumps the contained files with their hashed filenames rather than traversing the archive's directory tree.", (string x) =>
		{
			UseRawExtractor = true;
		});
		optionSet.Add("salt=", "[HashFS] Overrides the salt specified in the archive header with the given one.", (string x) =>
		{
			Salt = ushort.Parse(x);
		});
		optionSet.Add("S|separate", "When extracting multiple archives, extract each archive to a separate directory.", (string x) =>
		{
			Separate = true;
		});
		optionSet.Add("s|skip-existing", "Don't overwrite existing files.", (string x) =>
		{
			SkipIfExists = true;
		});
		optionSet.Add("table-at-end", "[HashFS v1] Ignores what the archive header says and reads the entry table from the end of the file.", (string x) =>
		{
			ForceEntryTableAtEnd = true;
		});
		optionSet.Add("tree", "Prints the archive's directory tree.", (string x) =>
		{
			PrintTree = true;
		});
		optionSet.Add("?|h|help", "Prints this message and exits.", (string x) =>
		{
			PrintHelp = true;
		});
		OptionSet = optionSet;
	}

	public void Parse(string[] args)
	{
		List<string> inputPaths = OptionSet.Parse(args);
		ProcessInputPaths(inputPaths);
	}

	private void ProcessInputPaths(List<string> inputPaths)
	{
		if (inputPaths.Count == 0 && ExtractAllInDir)
		{
			int num = 1;
			List<string> list = new List<string>(num);
			CollectionsMarshal.SetCount(list, num);
			CollectionsMarshal.AsSpan(list)[0] = ".";
			InputPaths = list;
		}
		else if (OperatingSystem.IsWindows() && inputPaths.Any((string p) => p.Contains('*')))
		{
			Matcher matcher = new Matcher();
			matcher.AddIncludePatterns(inputPaths);
			InputPaths = matcher.GetResultsInFullPath(Environment.CurrentDirectory).ToList();
		}
		else
		{
			InputPaths = inputPaths;
		}
	}

	private static List<Regex> ParseFilters(string arg)
	{
		string[] array = arg.Split(",", StringSplitOptions.RemoveEmptyEntries);
		if (array.Length == 0)
		{
			return null;
		}
		List<Regex> list = new List<Regex>(array.Length);
		string[] array2 = array;
		foreach (string text in array2)
		{
			Regex regex;
			if (!IsRegexPattern(text))
			{
				regex = TextUtils.WildcardStringToRegex(text);
			}
			else
			{
				string text2 = text;
				regex = new Regex(text2.Substring(2, text2.Length - 1 - 2));
			}
			Regex item = regex;
			list.Add(item);
		}
		return list;
		static bool IsRegexPattern(string pattern)
		{
			if (pattern.Length >= 3 && pattern.StartsWith("r/"))
			{
				return pattern.EndsWith('/');
			}
			return false;
		}
	}

	private static List<string> LoadPathsFromFile(string file)
	{
		if (!File.Exists(file))
		{
			Console.Error.WriteLine("File " + file + " does not exist.");
			Environment.Exit(5);
		}
		List<string> list = new List<string>();
		using StreamReader streamReader = new StreamReader(file);
		while (!streamReader.EndOfStream)
		{
			string path = streamReader.ReadLine();
			if (!string.IsNullOrEmpty(path))
			{
				PathUtils.EnsureHasInitialSlash(ref path);
				list.Add(path);
			}
		}
		return list;
	}
}
