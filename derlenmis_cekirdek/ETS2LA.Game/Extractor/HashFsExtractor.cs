using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Extractor.Tree;
using TruckLib;
using TruckLib.HashFs;

namespace Extractor;

public class HashFsExtractor : Extractor
{
	protected Dictionary<ulong, IEntry> junkEntries = new Dictionary<ulong, IEntry>();

	protected Dictionary<ulong, IEntry> maybeJunkEntries = new Dictionary<ulong, IEntry>();

	private bool hasIdentifiedJunk;

	protected Dictionary<string, string> substitutions;

	protected int numExtracted;

	protected int numSkipped;

	protected int numFailed;

	protected int numNotFound;

	protected int numJunk;

	public IHashFsReader Reader { get; private set; }

	public override IFileSystem FileSystem => Reader;

	public bool PrintNotFoundMessage { get; set; } = true;

	public HashFsExtractor(string scsPath, Options opt)
		: base(scsPath, opt)
	{
		PrintNotFoundMessage = !opt.ExtractAllInDir;
		Reader = HashFsReader.Open(scsPath, opt.ForceEntryTableAtEnd);
		PrintContentSummary();
		if (opt.Salt.HasValue)
		{
			Reader.Salt = opt.Salt.Value;
		}
		else
		{
			FixSaltIfNecessary();
		}
		IdentifyJunkEntries();
	}

	public override void Extract(string outputRoot)
	{
		if (opt.StartPaths.Count == 1 && opt.StartPaths[0] == "/")
		{
			AssertRootNotMissingOrEmpty();
		}
		List<string> pathsToExtract = GetPathsToExtract(Reader, opt.StartPaths, opt.Filters, (string nonexistent) =>
		{
			if (PrintNotFoundMessage)
			{
				Console.Error.WriteLine("Path " + PathUtils.ReplaceControlChars(nonexistent) + " was not found");
				numNotFound++;
			}
		});
		substitutions = DeterminePathSubstitutions(pathsToExtract);
		ExtractFiles(pathsToExtract, outputRoot);
		WriteRenamedSummary(outputRoot);
		WriteModifiedSummary(outputRoot);
	}

	private void AssertRootNotMissingOrEmpty()
	{
		if (Reader.EntryExists("/") == EntryType.Directory)
		{
			DirectoryListing directoryListing = Reader.GetDirectoryListing("/");
			if (directoryListing.Subdirectories.Count == 0 && directoryListing.Files.Count == 0)
			{
				throw new RootEmptyException();
			}
			return;
		}
		throw new RootMissingException();
	}

	protected void ExtractFiles(IList<string> pathsToExtract, string outputRoot, bool ignoreMissing = false)
	{
		foreach (string item in pathsToExtract)
		{
			ExtractFile(item, outputRoot, ignoreMissing);
		}
	}

	internal static Dictionary<string, string> DeterminePathSubstitutions(IList<string> pathsToExtract)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		foreach (string item in pathsToExtract)
		{
			string text = PathUtils.SanitizePath(item);
			if (text != item)
			{
				dictionary.Add(item, text);
			}
		}
		return dictionary;
	}

	internal static List<string> GetPathsToExtract(IHashFsReader reader, IList<string> startPaths, IList<Regex> filters, Action<string> onVisitNonexistent)
	{
		List<string> pathsToExtract = new List<string>();
		foreach (string startPath in startPaths)
		{
			reader.Traverse(startPath, (string _) =>
			{
			}, (string file) =>
			{
				if (file != "/" && TextUtils.MatchesFilters(filters, file))
				{
					pathsToExtract.Add(file);
				}
			}, onVisitNonexistent);
		}
		return pathsToExtract;
	}

	protected void ExtractFile(string archivePath, string outputRoot, bool ignoreMissing = false)
	{
		if (!Reader.FileExists(archivePath))
		{
			if (!ignoreMissing)
			{
				throw new FileNotFoundException();
			}
			return;
		}
		if (!substitutions.TryGetValue(archivePath, out string value))
		{
			value = archivePath;
		}
		string text = Path.Combine(outputRoot, PathUtils.RemoveInitialSlash(value));
		if (archivePath != value)
		{
			renamedFiles.Add((archivePath, value));
		}
		if (!opt.Quiet)
		{
			string fileName = Path.GetFileName(ScsPath);
			ConsoleUtils.PrintExtractionMessage(archivePath, fileName);
		}
		if (!Overwrite && File.Exists(text))
		{
			numSkipped++;
		}
		else
		{
			ExtractToDisk(archivePath, text);
		}
	}

	protected void ExtractToDisk(string archivePath, string outputPath)
	{
		Reader.TryGetEntry(archivePath, out var entry);
		ExtractToDisk(entry, archivePath, outputPath);
	}

	protected void ExtractToDisk(IEntry entry, string archivePath, string outputPath)
	{
		try
		{
			byte[][] array = Reader.Extract(entry, archivePath);
			bool flag = Extractor.PerformSubstitutionIfRequired(archivePath, ref array[0], substitutions);
			if (!opt.DryRun)
			{
				System.IO.Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
				File.WriteAllBytes(outputPath, array[0]);
			}
			if (!opt.DryRun && entry is EntryV2 { TobjMetadata: not null })
			{
				string path = Path.ChangeExtension(outputPath, "dds");
				if (Overwrite || !File.Exists(path))
				{
					try
					{
						File.WriteAllBytes(path, array[1]);
					}
					catch (IOException ex)
					{
						PrintExtractionFailure(Path.ChangeExtension(archivePath, "dds"), ex.Message);
					}
				}
			}
			numExtracted++;
			if (flag)
			{
				modifiedFiles.Add(archivePath);
			}
		}
		catch (InvalidDataException ex2)
		{
			PrintExtractionFailure(archivePath, ex2.Message);
		}
		catch (AggregateException ex3)
		{
			PrintExtractionFailure(archivePath, ex3.ToString());
		}
		catch (IOException ex4)
		{
			PrintExtractionFailure(archivePath, ex4.Message);
		}
		catch (Exception ex5)
		{
			PrintExtractionFailure(archivePath, ex5.ToString());
		}
	}

	protected void IdentifyJunkEntries()
	{
		if (hasIdentifiedJunk)
		{
			return;
		}
		Dictionary<ulong, IEntry> dictionary = new Dictionary<ulong, IEntry>();
		Dictionary<ulong, List<IEntry>> dictionary2 = new Dictionary<ulong, List<IEntry>>();
		ulong key;
		foreach (KeyValuePair<ulong, IEntry> entry2 in Reader.Entries)
		{
			entry2.Deconstruct(out key, out var value);
			IEntry entry = value;
			if (!dictionary.TryAdd(entry.Offset, entry))
			{
				if (!dictionary2.TryGetValue(entry.Offset, out var value2))
				{
					int num = 1;
					List<IEntry> list = new List<IEntry>(num);
					CollectionsMarshal.SetCount(list, num);
					CollectionsMarshal.AsSpan(list)[0] = dictionary[entry.Offset];
					value2 = list;
					dictionary2.Add(entry.Offset, value2);
				}
				value2.Add(entry);
			}
		}
		if (dictionary2.Count > 0)
		{
			List<ulong> list2 = Reader.Entries.Select((KeyValuePair<ulong, IEntry> x) => x.Value.Offset).Distinct().Order()
				.ToList();
			foreach (KeyValuePair<ulong, List<IEntry>> item in dictionary2)
			{
				item.Deconstruct(out key, out var value3);
				ulong num2 = key;
				List<IEntry> list3 = value3;
				int num3 = list2.BinarySearch(num2);
				ulong num4 = ((num3 == list2.Count - 1) ? ((ulong)Reader.BaseReader.BaseStream.Length) : list2[num3 + 1]);
				Reader.BaseReader.BaseStream.Position = (long)num2;
				bool flag = Reader.BaseReader.ReadByte() == 120;
				long num5 = -1L;
				if (flag)
				{
					try
					{
						Reader.BaseReader.BaseStream.Position = (long)num2;
						using MemoryStream stream = new MemoryStream(Reader.BaseReader.ReadBytes((int)(num4 - num2)));
						using ZLibStream zLibStream = new ZLibStream(stream, CompressionMode.Decompress);
						using MemoryStream memoryStream = new MemoryStream();
						zLibStream.CopyTo(memoryStream);
						num5 = memoryStream.Length;
						_ = Reader.BaseReader.BaseStream.Position;
					}
					catch
					{
						flag = false;
					}
				}
				foreach (IEntry item2 in list3)
				{
					if (item2.IsCompressed != flag)
					{
						MarkAsConfirmedJunk(item2);
					}
					else if (num4 - item2.Offset < item2.CompressedSize)
					{
						MarkAsConfirmedJunk(item2);
					}
					else if (num4 - item2.Offset - item2.CompressedSize > 32)
					{
						MarkAsConfirmedJunk(item2);
					}
					else if (item2.IsCompressed)
					{
						if (item2.Size == num5)
						{
							MarkAsMaybeJunk(item2);
						}
						else
						{
							MarkAsConfirmedJunk(item2);
						}
					}
					else
					{
						MarkAsMaybeJunk(item2);
					}
				}
			}
		}
		hasIdentifiedJunk = true;
		void MarkAsConfirmedJunk(IEntry entry2)
		{
			junkEntries.Add(entry2.Hash, entry2);
			numJunk++;
		}
		void MarkAsMaybeJunk(IEntry entry2)
		{
			maybeJunkEntries.Add(entry2.Hash, entry2);
			numJunk++;
		}
	}

	protected void FixSaltIfNecessary()
	{
		if (Reader.TryGetEntry("manifest.sii", out var _) == EntryType.NotFound)
		{
			return;
		}
		try
		{
			Reader.Extract("manifest.sii");
		}
		catch
		{
			Console.Error.WriteLine("Salt may be incorrect; attempting to fix ...");
			for (int i = 0; i < 65535; i++)
			{
				Reader.Salt = (ushort)i;
				if (Reader.EntryExists("manifest.sii") == EntryType.File)
				{
					try
					{
						Reader.Extract("manifest.sii");
						Console.Error.WriteLine($"Salt set to {i}");
						return;
					}
					catch
					{
					}
				}
			}
			Console.Error.WriteLine("Unable to find true salt");
		}
	}

	public override void PrintContentSummary()
	{
		int num = Enumerable.Count(Reader.Entries, (KeyValuePair<ulong, IEntry> x) => x.Value.IsDirectory);
		Console.Error.WriteLine($"Opened {Path.GetFileName(ScsPath)}: HashFS v{Reader.Version} archive; {Reader.Entries.Count} entries ({Reader.Entries.Count - num} files, {num} directory listings)");
	}

	public override void PrintExtractionResult()
	{
		Console.Error.WriteLine($"{numExtracted} extracted ({renamedFiles.Count} renamed, {modifiedFiles.Count} modified), {numSkipped} skipped, {numNotFound} not found, {numJunk} junk, {numFailed} failed");
		ConsoleUtils.PrintRenameSummary(renamedFiles.Count, modifiedFiles.Count);
	}

	private void PrintExtractionFailure(string archivePath, string errorMessage)
	{
		Console.Error.WriteLine("Unable to extract " + PathUtils.ReplaceControlChars(archivePath) + ":");
		Console.Error.WriteLine(errorMessage);
		numFailed++;
	}

	public override void PrintPaths(bool includeAll)
	{
		foreach (string startPath in opt.StartPaths)
		{
			Reader.Traverse(startPath, (string dir) =>
			{
				if (TextUtils.MatchesFilters(opt.Filters, dir))
				{
					Console.WriteLine(PathUtils.ReplaceControlChars(dir));
				}
			}, (string file) =>
			{
				if (TextUtils.MatchesFilters(opt.Filters, file))
				{
					Console.WriteLine(PathUtils.ReplaceControlChars(file));
				}
			}, (string nonexistent) =>
			{
				if (nonexistent == "/")
				{
					ConsoleUtils.PrintRootMissingError();
				}
				else if (PrintNotFoundMessage)
				{
					Console.Error.WriteLine("Path " + PathUtils.ReplaceControlChars(nonexistent) + " was not found");
				}
			});
		}
	}

	public override List<global::Extractor.Tree.Directory> GetDirectoryTree()
	{
		return opt.StartPaths.Select(GetDirectoryTree).ToList();
	}

	private global::Extractor.Tree.Directory GetDirectoryTree(string root)
	{
		if (Reader.EntryExists(root) == EntryType.NotFound)
		{
			return null;
		}
		global::Extractor.Tree.Directory directory = new global::Extractor.Tree.Directory();
		directory.Path = root;
		Reader.GetEntry(root).IsDirectory = true;
		DirectoryListing directoryListing = Reader.GetDirectoryListing(root);
		foreach (string subdirectory in directoryListing.Subdirectories)
		{
			EntryType entryType = Reader.EntryExists(subdirectory);
			if (entryType == EntryType.File)
			{
				Reader.GetEntry(root).IsDirectory = true;
			}
			else if (entryType == EntryType.NotFound)
			{
				continue;
			}
			directory.Subdirectories.Add(Path.GetFileName(subdirectory), GetDirectoryTree(subdirectory));
		}
		foreach (string file in directoryListing.Files)
		{
			directory.Files.Add(file);
		}
		return directory;
	}

	public override void Dispose()
	{
		Reader.Dispose();
		GC.SuppressFinalize(this);
	}
}
