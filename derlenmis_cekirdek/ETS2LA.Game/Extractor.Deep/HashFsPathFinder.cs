using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using Extractor.Properties;
using TruckLib;
using TruckLib.HashFs;

namespace Extractor.Deep;

public class HashFsPathFinder
{
	private static readonly string[] RootsToSearchForRelativeTobj = new string[6] { "/material", "/model", "/model2", "/prefab", "/prefab2", "/vehicle" };

	private readonly IHashFsReader reader;

	private readonly IList<string> additionalStartPaths;

	private readonly HashSet<string> visited;

	private readonly HashSet<IEntry> visitedEntries;

	private readonly Dictionary<ulong, IEntry> junkEntries;

	private readonly FilePathFinder fpf;

	private readonly HashSet<string> dirsToSearchForRelativeTobj;

	public HashSet<string> FoundFiles { get; private set; }

	public HashSet<string> FoundDecoyFiles { get; private set; }

	public HashSet<string> ReferencedFiles { get; private set; }

	public HashSet<string> ConsumedSuis { get; init; } = new HashSet<string>();

	public HashFsPathFinder(IHashFsReader reader, IList<string> additionalStartPaths = null, Dictionary<ulong, IEntry> junkEntries = null, AssetLoader multiModWrapper = null)
	{
		this.reader = reader;
		this.additionalStartPaths = additionalStartPaths;
		this.junkEntries = junkEntries ?? new Dictionary<ulong, IEntry>();
		visited = new HashSet<string>();
		visitedEntries = new HashSet<IEntry>();
		FoundFiles = new HashSet<string>();
		dirsToSearchForRelativeTobj = new HashSet<string>();
		ReferencedFiles = new HashSet<string>();
		IFileSystem fileSystem2;
		if (multiModWrapper != null)
		{
			IFileSystem fileSystem = multiModWrapper;
			fileSystem2 = fileSystem;
		}
		else
		{
			IFileSystem fileSystem = reader;
			fileSystem2 = fileSystem;
		}
		IFileSystem fs = fileSystem2;
		fpf = new FilePathFinder(fs, visited, ReferencedFiles, dirsToSearchForRelativeTobj, ConsumedSuis);
	}

	public void Find()
	{
		PotentialPaths potentialPaths = LoadStartPaths();
		if (additionalStartPaths != null)
		{
			potentialPaths.UnionWith(additionalStartPaths);
		}
		ExplorePotentialPaths(potentialPaths);
		PotentialPaths potentialPaths2 = FindPathsInUnvisited();
		ExplorePotentialPaths(potentialPaths2);
		VisitMapSectorPaths("europe");
		VisitMapSectorPaths("usa");
		FoundDecoyFiles = FindDecoyPaths();
	}

	private static PotentialPaths LoadStartPaths()
	{
		using MemoryStream stream = new MemoryStream(Resources.DeepStartPaths);
		using GZipStream gZipStream = new GZipStream(stream, CompressionMode.Decompress);
		using MemoryStream memoryStream = new MemoryStream();
		gZipStream.CopyTo(memoryStream);
		return PathUtils.LinesToHashSet(Encoding.UTF8.GetString(memoryStream.ToArray()));
	}

	private void ExplorePotentialPaths(PotentialPaths potentialPaths)
	{
		do
		{
			potentialPaths = FindPaths(potentialPaths);
			potentialPaths.ExceptWith(visited);
		}
		while (potentialPaths.Count > 0);
	}

	private PotentialPaths FindPathsInUnvisited()
	{
		PotentialPaths potentialPaths = new PotentialPaths();
		foreach (IEntry item2 in reader.Entries.Values.Except(visitedEntries))
		{
			visitedEntries.Add(item2);
			if (junkEntries.ContainsKey(item2.Hash) || item2.IsDirectory || item2 is EntryV2 { TobjMetadata: not null })
			{
				continue;
			}
			byte[] array;
			try
			{
				array = reader.Extract(item2, "")[0];
			}
			catch (InvalidDataException)
			{
				junkEntries.TryAdd(item2.Hash, item2);
				continue;
			}
			catch (Exception)
			{
				continue;
			}
			FileType fileType = FileTypeHelper.Infer(array);
			if (fileType == FileType.Material)
			{
				string text = CityHash.CityHash64(array, (ulong)array.Length).ToString("x16");
				string item = $"/automat/{text.Substring(0, 2)}/{text}.mat";
				potentialPaths.Add(item);
			}
			try
			{
				foreach (string item3 in fpf.FindPathsInFile(array, null, fileType))
				{
					potentialPaths.Add(item3, visited);
				}
			}
			catch (Exception)
			{
			}
		}
		return potentialPaths;
	}

	private HashSet<string> FindDecoyPaths()
	{
		HashSet<string> result = new HashSet<string>();
		foreach (string foundFile in FoundFiles)
		{
			_ = PathUtils.RemoveNonAsciiOrInvalidChars(foundFile) != foundFile;
		}
		return result;
	}

	private PotentialPaths FindPaths(PotentialPaths inputPaths)
	{
		PotentialPaths potentialPaths = new PotentialPaths();
		foreach (string inputPath in inputPaths)
		{
			if (visited.Contains(inputPath))
			{
				continue;
			}
			reader.Traverse(inputPath, (string dir) =>
			{
				bool flag = visited.Add(dir);
				if (flag)
				{
					visitedEntries.Add(reader.GetEntry(dir));
				}
				return flag;
			}, (string file) =>
			{
				try
				{
					HashSet<string> other = FindPathsInFile(file);
					potentialPaths.UnionWith(other);
					ReferencedFiles.UnionWith(other);
				}
				catch (Exception)
				{
				}
			}, (string _) =>
			{
			});
		}
		return potentialPaths;
	}

	private HashSet<string> FindPathsInFile(string filePath)
	{
		visited.Add(filePath);
		if (!reader.FileExists(filePath))
		{
			return new HashSet<string>();
		}
		FoundFiles.Add(filePath);
		IEntry entry = reader.GetEntry(filePath);
		visitedEntries.Add(entry);
		AddDirToDirsToSearchForRelativeTobj(filePath);
		if (entry is EntryV2 { TobjMetadata: not null })
		{
			return new HashSet<string>();
		}
		FileType fileType = FileTypeHelper.PathToFileType(filePath);
		if (FilePathFinder.IgnorableFileTypes.Contains(fileType))
		{
			return new HashSet<string>();
		}
		byte[] fileBuffer = reader.Extract(entry, filePath)[0];
		if (fileType == FileType.Unknown)
		{
			fileType = FileTypeHelper.Infer(fileBuffer);
		}
		return fpf.FindPathsInFile(fileBuffer, filePath, fileType);
	}

	private void VisitMapSectorPaths(string mapName)
	{
		for (int i = -70; i < 71; i++)
		{
			for (int j = -70; j < 71; j++)
			{
				VisitSector(j, i, mapName);
			}
		}
		void VisitSector(int x, int z, string value2)
		{
			string value = $"sec{x:+0000;-0000;+0000}{z:+0000;-0000;+0000}";
			string text = $"/map/{value2}/{value}.base";
			if (visited.Add(text) && reader.TryGetEntry(text, out var entry) == EntryType.File)
			{
				visitedEntries.Add(entry);
				FoundFiles.Add(text);
				string[] array = new string[5] { "aux", "snd", "data", "desc", "layer" };
				foreach (string extension in array)
				{
					string text2 = Path.ChangeExtension(text, extension);
					visited.Add(text2);
					if (reader.TryGetEntry(text2, out var entry2) == EntryType.File)
					{
						visitedEntries.Add(entry2);
						FoundFiles.Add(text2);
					}
				}
			}
		}
	}

	private void AddDirToDirsToSearchForRelativeTobj(string filePath)
	{
		string[] rootsToSearchForRelativeTobj = RootsToSearchForRelativeTobj;
		foreach (string value in rootsToSearchForRelativeTobj)
		{
			if (filePath.StartsWith(value))
			{
				dirsToSearchForRelativeTobj.Add(PathUtils.GetParent(filePath));
			}
		}
	}
}
