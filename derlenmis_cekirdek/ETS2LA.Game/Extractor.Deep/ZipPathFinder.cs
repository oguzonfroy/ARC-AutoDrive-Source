using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Extractor.Zip;
using TruckLib;
using TruckLib.HashFs;

namespace Extractor.Deep;

internal class ZipPathFinder
{
	private readonly ZipReader reader;

	public HashSet<string> ReferencedFiles { get; init; } = new HashSet<string>();

	public HashSet<string> ConsumedSuis { get; init; } = new HashSet<string>();

	public ZipPathFinder(ZipReader reader)
	{
		this.reader = reader;
	}

	public void Find(AssetLoader multiModWrapper = null)
	{
		IFileSystem fs;
		if (multiModWrapper != null)
		{
			IFileSystem fileSystem = multiModWrapper;
			fs = fileSystem;
		}
		else
		{
			IFileSystem fileSystem = reader;
			fs = fileSystem;
		}
		FilePathFinder filePathFinder = new FilePathFinder(fs, new HashSet<string>(), ReferencedFiles, new HashSet<string>(), ConsumedSuis);
		foreach (var (_, entry) in reader.Entries)
		{
			if (entry.FileName.EndsWith('/'))
			{
				continue;
			}
			FileType fileType = FileTypeHelper.PathToFileType(entry.FileName);
			if (FilePathFinder.IgnorableFileTypes.Contains(fileType))
			{
				continue;
			}
			try
			{
				using MemoryStream memoryStream = new MemoryStream();
				reader.GetEntry(entry, memoryStream);
				byte[] fileBuffer = memoryStream.ToArray();
				string filePath = "/" + entry.FileName;
				PotentialPaths other = filePathFinder.FindPathsInFile(fileBuffer, filePath, fileType);
				ReferencedFiles.UnionWith(other);
			}
			catch (Exception)
			{
				Debugger.Break();
			}
		}
	}
}
