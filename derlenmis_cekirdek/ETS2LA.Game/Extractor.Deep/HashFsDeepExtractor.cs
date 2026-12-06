using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Extractor.Tree;
using TruckLib.HashFs;

namespace Extractor.Deep;

public class HashFsDeepExtractor : HashFsExtractor
{
	private const string DumpDirectory = "_unknown";

	private const string DecoyDirectory = "_decoy";

	private int numDumped;

	private HashFsPathFinder finder;

	private bool hasSearchedForPaths;

	public HashFsDeepExtractor(string scsPath, Options opt)
		: base(scsPath, opt)
	{
		IdentifyJunkEntries();
	}

	public override void Extract(string outputRoot)
	{
		Console.Error.WriteLine("Searching for paths ...");
		FindPaths();
		Extract(finder.FoundFiles.Order().ToArray(), outputRoot, ignoreMissing: false);
	}

	public void Extract(IList<string> foundFiles, string outputRoot, bool ignoreMissing)
	{
		bool startPathsSet = !opt.StartPaths.SequenceEqual(new _003C_003Ez__ReadOnlySingleElementList<string>("/"));
		substitutions = HashFsExtractor.DeterminePathSubstitutions(foundFiles);
		string[] pathsToExtract = foundFiles.Where((string p) => (!startPathsSet || opt.StartPaths.Any(p.StartsWith)) && TextUtils.MatchesFilters(opt.Filters, p)).Order().ToArray();
		ExtractFiles(pathsToExtract, outputRoot, ignoreMissing);
		string[] array = finder.FoundDecoyFiles.Where((string p) => (!startPathsSet || opt.StartPaths.Any(p.StartsWith)) && TextUtils.MatchesFilters(opt.Filters, p)).Order().ToArray();
		string outputRoot2 = Path.Combine(outputRoot, "_decoy");
		string[] array2 = array;
		foreach (string archivePath in array2)
		{
			ExtractFile(archivePath, outputRoot2);
		}
		if (!startPathsSet)
		{
			IList<Regex> filters = opt.Filters;
			if (filters == null || filters.Count <= 0)
			{
				DumpUnrecovered(outputRoot, foundFiles.Concat(array));
			}
		}
		WriteRenamedSummary(outputRoot);
		WriteModifiedSummary(outputRoot);
	}

	public (HashSet<string> FoundFiles, HashSet<string> ReferencedFiles) FindPaths()
	{
		if (!hasSearchedForPaths)
		{
			finder = new HashFsPathFinder(Reader, opt.AdditionalStartPaths, junkEntries);
			finder.Find();
			hasSearchedForPaths = true;
		}
		return (FoundFiles: finder.FoundFiles, ReferencedFiles: finder.ReferencedFiles);
	}

	public HashFsPathFinder FindPaths(AssetLoader multiModWrapper)
	{
		finder = new HashFsPathFinder(Reader, opt.AdditionalStartPaths, junkEntries, multiModWrapper);
		finder.Find();
		hasSearchedForPaths = true;
		return finder;
	}

	private void DumpUnrecovered(string destination, IEnumerable<string> foundFiles)
	{
		IEnumerable<IEntry> enumerable = Reader.Entries.Values.Where((IEntry e) => !e.IsDirectory).Except(foundFiles.Select((string f) => (Reader.EntryExists(f) != EntryType.NotFound) ? Reader.GetEntry(f) : null));
		new HashSet<ulong>();
		string path = Path.Combine(destination, "_unknown");
		foreach (IEntry item in enumerable)
		{
			if (!junkEntries.ContainsKey(item.Hash) && !maybeJunkEntries.ContainsKey(item.Hash))
			{
				string text = FileTypeHelper.FileTypeToExtension(FileTypeHelper.Infer(Reader.Extract(item, "")[0]));
				string text2 = item.Hash.ToString("x16") + text;
				string text3 = Path.Combine(path, text2);
				Console.WriteLine("Dumping " + text2 + " ...");
				if (!Overwrite && File.Exists(text3))
				{
					numSkipped++;
					continue;
				}
				ExtractToDisk(item, "/_unknown/" + text2, text3);
				numDumped++;
			}
		}
	}

	public override void PrintPaths(bool includeAll)
	{
		HashFsPathFinder hashFsPathFinder = new HashFsPathFinder(Reader);
		hashFsPathFinder.Find();
		IEnumerable<string> source;
		if (!includeAll)
		{
			IEnumerable<string> foundFiles = hashFsPathFinder.FoundFiles;
			source = foundFiles;
		}
		else
		{
			source = hashFsPathFinder.FoundFiles.Union(hashFsPathFinder.ReferencedFiles);
		}
		ConsoleUtils.PrintPathsMatchingFilters(source.Order(), opt.StartPaths, opt.Filters);
	}

	public override void PrintExtractionResult()
	{
		Console.WriteLine($"{numExtracted} extracted ({renamedFiles.Count} renamed, {modifiedFiles.Count} modified, {numDumped} dumped), {numSkipped} skipped, {numJunk} junk, {numFailed} failed");
		ConsoleUtils.PrintRenameSummary(renamedFiles.Count, modifiedFiles.Count);
	}

	public override List<global::Extractor.Tree.Directory> GetDirectoryTree()
	{
		HashFsPathFinder finder = new HashFsPathFinder(Reader);
		finder.Find();
		return opt.StartPaths.Select((string startPath) => PathUtils.PathListToTree(startPath, finder.FoundFiles)).ToList();
	}
}
