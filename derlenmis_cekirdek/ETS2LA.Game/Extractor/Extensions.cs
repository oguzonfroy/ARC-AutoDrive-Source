using System;
using TruckLib.HashFs;

namespace Extractor;

internal static class Extensions
{
	public static void Traverse(this IHashFsReader reader, string path, Action<string> onVisitDirectory, Action<string> onVisitFile, Action<string> onVisitNonexistent)
	{
		reader.Traverse(path, (string obj) =>
		{
			onVisitDirectory(obj);
			return true;
		}, onVisitFile, onVisitNonexistent);
	}

	public static void Traverse(this IHashFsReader reader, string path, Func<string, bool> onVisitDirectory, Action<string> onVisitFile, Action<string> onVisitNonexistent)
	{
		switch (reader.EntryExists(path))
		{
		case EntryType.Directory:
		{
			if (!onVisitDirectory(path))
			{
				break;
			}
			DirectoryListing directoryListing = reader.GetDirectoryListing(path);
			foreach (string subdirectory in directoryListing.Subdirectories)
			{
				if (reader.EntryExists(subdirectory) == EntryType.File)
				{
					reader.GetEntry(subdirectory).IsDirectory = true;
				}
				reader.Traverse(subdirectory, onVisitDirectory, onVisitFile, onVisitNonexistent);
			}
			{
				foreach (string file in directoryListing.Files)
				{
					reader.Traverse(file, onVisitDirectory, onVisitFile, onVisitNonexistent);
				}
				break;
			}
		}
		case EntryType.File:
			onVisitFile(path);
			break;
		case EntryType.NotFound:
			onVisitNonexistent(path);
			break;
		}
	}
}
