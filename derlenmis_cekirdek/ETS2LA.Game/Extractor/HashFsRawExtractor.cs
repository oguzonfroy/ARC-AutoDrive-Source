using System;
using System.Collections.Generic;
using System.IO;

namespace Extractor;

public class HashFsRawExtractor : HashFsExtractor
{
	public HashFsRawExtractor(string scsPath, Options opt)
		: base(scsPath, opt)
	{
	}

	public override void Extract(string destination)
	{
		string fileName = Path.GetFileName(ScsPath);
		Console.Out.WriteLine("Extracting " + fileName + " ...");
		string text = Path.Combine(destination, fileName);
		if (!opt.DryRun)
		{
			Directory.CreateDirectory(text);
		}
		foreach (var (num2, entry2) in Reader.Entries)
		{
			if (!entry2.IsDirectory)
			{
				string outputPath = Path.Combine(text, num2.ToString("x"));
				ExtractToDisk(entry2, num2.ToString("x"), outputPath);
			}
		}
	}

	public override void PrintExtractionResult()
	{
		Console.WriteLine($"{numExtracted} extracted, {numSkipped} skipped, {numJunk} junk, {numFailed} failed");
	}

	public override void PrintPaths(bool includeAll)
	{
		Console.WriteLine("--list and --raw cannot be combined.");
	}
}
