using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Extractor.Deep;
using Extractor.Tree;
using TruckLib;

namespace Extractor.Zip;

public class ZipExtractor : Extractor
{
	private Dictionary<string, string> substitutions;

	private int numExtracted;

	private int numSkipped;

	private int numFailed;

	public ZipReader Reader { get; init; }

	public override IFileSystem FileSystem => Reader;

	public ZipExtractor(string scsPath, Options opt)
		: base(scsPath, opt)
	{
		Reader = ZipReader.Open(scsPath);
		PrintContentSummary();
	}

	public override void Extract(string outputRoot)
	{
		List<CentralDirectoryFileHeader> entriesToExtract = GetEntriesToExtract(Reader, opt.StartPaths, opt.Filters);
		substitutions = DeterminePathSubstitutions(entriesToExtract);
		string fileName = Path.GetFileName(ScsPath);
		foreach (CentralDirectoryFileHeader item in entriesToExtract)
		{
			try
			{
				if (!opt.Quiet)
				{
					ConsoleUtils.PrintExtractionMessage(item.FileName, fileName);
				}
				if (!substitutions.TryGetValue(item.FileName, out string value))
				{
					value = item.FileName;
				}
				ExtractEntry(item, outputRoot, value);
			}
			catch (Exception ex)
			{
				Console.Error.WriteLine("Unable to extract " + PathUtils.ReplaceControlChars(item.FileName) + ":");
				Console.Error.WriteLine(ex.Message);
				numFailed++;
			}
		}
		WriteRenamedSummary(outputRoot);
		WriteModifiedSummary(outputRoot);
	}

	internal static Dictionary<string, string> DeterminePathSubstitutions(List<CentralDirectoryFileHeader> entriesToExtract)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		foreach (CentralDirectoryFileHeader item in entriesToExtract)
		{
			string text = PathUtils.SanitizePath(item.FileName);
			if (text != item.FileName)
			{
				dictionary.Add(item.FileName, text);
				dictionary.Add("/" + item.FileName, "/" + text);
			}
		}
		return dictionary;
	}

	internal static List<CentralDirectoryFileHeader> GetEntriesToExtract(ZipReader zip, IList<string> startPaths, IList<Regex> filters)
	{
		bool flag = !startPaths.SequenceEqual(new _003C_003Ez__ReadOnlySingleElementList<string>("/"));
		if (flag)
		{
			RemoveInitialSlash(startPaths);
		}
		List<CentralDirectoryFileHeader> list = new List<CentralDirectoryFileHeader>();
		foreach (var (_, item) in zip.Entries)
		{
			if (!item.FileName.EndsWith('/') && (!flag || startPaths.Any(item.FileName.StartsWith)) && TextUtils.MatchesFilters(filters, item.FileName))
			{
				list.Add(item);
			}
		}
		return list;
	}

	private void ExtractEntry(CentralDirectoryFileHeader entry, string outputRoot, string fileName)
	{
		string path = Path.Combine(outputRoot, fileName);
		if (File.Exists(path) && !Overwrite)
		{
			numSkipped++;
			return;
		}
		if (fileName != entry.FileName)
		{
			renamedFiles.Add((entry.FileName, fileName));
		}
		using MemoryStream memoryStream = new MemoryStream();
		Reader.GetEntry(entry, memoryStream);
		byte[] buffer = memoryStream.ToArray();
		bool flag = Extractor.PerformSubstitutionIfRequired(entry.FileName, ref buffer, substitutions);
		if (!opt.DryRun)
		{
			string directoryName = Path.GetDirectoryName(path);
			if (directoryName != null)
			{
				System.IO.Directory.CreateDirectory(directoryName);
			}
			File.WriteAllBytes(path, buffer);
		}
		numExtracted++;
		if (flag)
		{
			modifiedFiles.Add(entry.FileName);
		}
	}

	public override void PrintContentSummary()
	{
		Console.Error.WriteLine($"Opened {Path.GetFileName(ScsPath)}: ZIP archive; {Reader.Entries.Count} entries");
	}

	public override void PrintExtractionResult()
	{
		Console.Error.WriteLine($"{numExtracted} extracted ({renamedFiles.Count} renamed, {modifiedFiles.Count} modified), {numSkipped} skipped, {numFailed} failed");
		ConsoleUtils.PrintRenameSummary(renamedFiles.Count, modifiedFiles.Count);
	}

	public override void PrintPaths(bool includeAll)
	{
		if (includeAll)
		{
			Console.Error.WriteLine("Searching for paths ...");
			ZipPathFinder zipPathFinder = new ZipPathFinder(Reader);
			zipPathFinder.Find();
			ConsoleUtils.PrintPathsMatchingFilters(zipPathFinder.ReferencedFiles.Union(Reader.Entries.Keys.Select((string p) => "/" + p)).Order(), opt.StartPaths, opt.Filters);
		}
		else
		{
			ConsoleUtils.PrintPathsMatchingFilters(Reader.Entries.Select((KeyValuePair<string, CentralDirectoryFileHeader> x) => "/" + x.Value.FileName).Order(), opt.StartPaths, opt.Filters);
		}
	}

	public override List<global::Extractor.Tree.Directory> GetDirectoryTree()
	{
		RemoveInitialSlash(opt.StartPaths);
		IEnumerable<string> paths = from e in Reader.Entries
			where e.Value.UncompressedSize != 0
			select e.Value.FileName;
		return opt.StartPaths.Select((string startPath) => PathUtils.PathListToTree(startPath, paths)).ToList();
	}

	private static void RemoveInitialSlash(IList<string> startPaths)
	{
		for (int i = 0; i < startPaths.Count; i++)
		{
			startPaths[i] = PathUtils.RemoveInitialSlash(startPaths[i]);
		}
	}

	public override void Dispose()
	{
		Reader?.Dispose();
		GC.SuppressFinalize(this);
	}
}
