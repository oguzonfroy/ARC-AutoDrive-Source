using System;
using System.Collections.Generic;
using System.IO;
using Extractor.Tree;
using TruckLib;
using TruckLib.Sii;

namespace Extractor;

public abstract class Extractor : IDisposable
{
	protected List<(string ArchivePath, string SanitizedPath)> renamedFiles = new List<(string, string)>();

	protected List<string> modifiedFiles = new List<string>();

	protected Options opt;

	public abstract IFileSystem FileSystem { get; }

	public bool Overwrite { get; set; } = true;

	public string ScsPath { get; init; }

	public Extractor(string scsPath, Options opt)
	{
		ScsPath = scsPath;
		Overwrite = !opt.SkipIfExists;
		this.opt = opt;
	}

	public abstract void Extract(string destination);

	public abstract List<global::Extractor.Tree.Directory> GetDirectoryTree();

	public abstract void PrintPaths(bool includeAll);

	public abstract void PrintContentSummary();

	public abstract void PrintExtractionResult();

	public abstract void Dispose();

	protected static bool PerformSubstitutionIfRequired(string archivePath, ref byte[] buffer, Dictionary<string, string> substitutions)
	{
		bool result = false;
		string text = Path.GetExtension(archivePath).ToLowerInvariant();
		if (substitutions != null && substitutions.Count > 0)
		{
			switch (text)
			{
			case ".sii":
			case ".sui":
			case ".mat":
				(result, buffer) = PathSubstitution.SubstitutePathsInTextFormats(buffer, substitutions, text);
				break;
			case ".tobj":
				(result, buffer) = PathSubstitution.SubstitutePathsInTobj(buffer, substitutions);
				break;
			}
		}
		else if (text == ".sii" || text == ".sui")
		{
			buffer = SiiFile.Decode(buffer);
		}
		return result;
	}

	protected void WriteRenamedSummary(string outputRoot)
	{
		if (renamedFiles.Count == 0 || opt.DryRun)
		{
			return;
		}
		using StreamWriter streamWriter = new StreamWriter(PathUtils.IncrementPathIfExists(Path.Combine(outputRoot, "_renamed.txt")));
		foreach (var (text, text2) in renamedFiles)
		{
			streamWriter.WriteLine(text + "\t" + text2);
		}
	}

	protected void WriteModifiedSummary(string outputRoot)
	{
		if (modifiedFiles.Count == 0 || opt.DryRun)
		{
			return;
		}
		using StreamWriter streamWriter = new StreamWriter(PathUtils.IncrementPathIfExists(Path.Combine(outputRoot, "_modified.txt")));
		foreach (string modifiedFile in modifiedFiles)
		{
			streamWriter.WriteLine(modifiedFile);
		}
	}
}
