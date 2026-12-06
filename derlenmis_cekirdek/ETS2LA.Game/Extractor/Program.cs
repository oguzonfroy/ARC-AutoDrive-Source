using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Extractor.Deep;
using Extractor.Tree;
using Extractor.Zip;
using TruckLib.HashFs;

namespace Extractor;

internal class Program
{
	private const string Version = "2025-12-11";

	private static bool launchedByExplorer;

	private static Options opt;

	public static int Main(string[] args)
	{
		if (OperatingSystem.IsWindows())
		{
			launchedByExplorer = !Debugger.IsAttached && Path.TrimEndingDirectorySeparator(Path.GetDirectoryName(Console.Title)) == Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);
		}
		Console.OutputEncoding = Encoding.UTF8;
		opt = new Options();
		opt.Parse(args);
		if (opt.PrintHelp || args.Length == 0)
		{
			PrintUsage();
			return 0;
		}
		ValidateOptions();
		ExitCode result = Run();
		PauseIfNecessary();
		return (int)result;
	}

	private static void PrintUsage()
	{
		Console.WriteLine("Extractor 2025-12-11\n");
		Console.WriteLine("Usage:\n  extractor path... [options]\n");
		Console.WriteLine("Options:");
		opt.OptionSet.WriteOptionDescriptions(Console.Out);
		PauseIfNecessary();
	}

	private static void ValidateOptions()
	{
		if (opt.InputPaths == null || opt.InputPaths.Count == 0)
		{
			Console.Error.WriteLine("No input paths specified.");
			PauseIfNecessary();
			Environment.Exit(3);
		}
		Dictionary<string, bool> modeSwitches = new Dictionary<string, bool>
		{
			{ "list", opt.ListPaths },
			{ "list-entries", opt.ListEntries },
			{ "raw", opt.UseRawExtractor },
			{ "tree", opt.PrintTree }
		};
		foreach (var (keyValuePair, keyValuePair2) in modeSwitches.SelectMany((KeyValuePair<string, bool> x, int i) => modeSwitches.Skip(i + 1), (KeyValuePair<string, bool> x, KeyValuePair<string, bool> y) => (X: x, Y: y)))
		{
			if (keyValuePair.Value && keyValuePair2.Value)
			{
				Console.Error.WriteLine($"--{keyValuePair.Key} and --{keyValuePair2.Key} cannot be combined.");
				Environment.Exit(6);
			}
		}
	}

	private static ExitCode Run()
	{
		string[] scsPathsFromArgs = GetScsPathsFromArgs();
		if (scsPathsFromArgs.Length == 0)
		{
			Console.Error.WriteLine("No .scs files were found.");
			return ExitCode.NoInput;
		}
		if (opt.UseDeepExtractor && scsPathsFromArgs.Length > 1)
		{
			return DoMultiDeepExtraction(scsPathsFromArgs);
		}
		List<ExtractionResult> list = new List<ExtractionResult>(scsPathsFromArgs.Length);
		string[] array = scsPathsFromArgs;
		foreach (string scsPath in array)
		{
			Extractor extractor;
			try
			{
				extractor = CreateExtractor(scsPath);
			}
			catch (FileNotFoundException)
			{
				list.Add(ExtractionResult.NotFound);
				continue;
			}
			catch (InvalidDataException)
			{
				list.Add(ExtractionResult.FailedToOpen);
				continue;
			}
			catch (Exception)
			{
				list.Add(ExtractionResult.FailedToOpen);
				continue;
			}
			if (opt.ListEntries)
			{
				if (extractor is HashFsExtractor hExt)
				{
					ListEntries(hExt);
					list.Add(ExtractionResult.Success);
				}
				else
				{
					Console.Error.WriteLine("--list-entries can only be used with HashFS archives.");
					list.Add(ExtractionResult.IncompatibleOptions);
				}
				continue;
			}
			if (opt.ListPaths)
			{
				extractor.PrintPaths(opt.ListAll);
				list.Add(ExtractionResult.Success);
				continue;
			}
			if (opt.PrintTree)
			{
				List<global::Extractor.Tree.Directory> directoryTree = extractor.GetDirectoryTree();
				string fileName = Path.GetFileName(extractor.ScsPath);
				TreePrinter.Print(directoryTree, fileName);
				list.Add(ExtractionResult.Success);
				continue;
			}
			try
			{
				extractor.Extract(GetDestination(scsPath));
				list.Add(ExtractionResult.Success);
			}
			catch (RootMissingException)
			{
				ConsoleUtils.PrintRootMissingError();
				list.Add(ExtractionResult.RootMissing);
			}
			catch (RootEmptyException)
			{
				ConsoleUtils.PrintRootEmptyError();
				list.Add(ExtractionResult.RootEmpty);
			}
			extractor.PrintExtractionResult();
		}
		return DetermineExitCode(list);
	}

	private static ExitCode DetermineExitCode(List<ExtractionResult> results)
	{
		if (results.All((ExtractionResult x) => x == ExtractionResult.Success))
		{
			return ExitCode.Success;
		}
		if (results.Any((ExtractionResult x) => x == ExtractionResult.Success))
		{
			return ExitCode.PartialSuccess;
		}
		if (results.All((ExtractionResult x) => x == ExtractionResult.NotFound))
		{
			return ExitCode.NotFound;
		}
		if (results.All((ExtractionResult x) => (uint)(x - 3) <= 1u))
		{
			return ExitCode.NoRoot;
		}
		if (results.All((ExtractionResult x) => x == ExtractionResult.FailedToOpen))
		{
			return ExitCode.FailedToOpen;
		}
		if (results.All((ExtractionResult x) => x == ExtractionResult.IncompatibleOptions))
		{
			return ExitCode.IncompatibleOptions;
		}
		return ExitCode.AllFailed;
	}

	private static string GetDestination(string scsPath)
	{
		if (opt.Separate)
		{
			string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(scsPath);
			return Path.Combine(opt.Destination, fileNameWithoutExtension);
		}
		return opt.Destination;
	}

	private static Extractor CreateExtractor(string scsPath)
	{
		if (!File.Exists(scsPath))
		{
			Console.Error.WriteLine(scsPath + " is not a file or does not exist.");
			throw new FileNotFoundException();
		}
		try
		{
			char[] array;
			using (FileStream input = File.OpenRead(scsPath))
			{
				using BinaryReader binaryReader = new BinaryReader(input, Encoding.ASCII);
				array = binaryReader.ReadChars(4);
			}
			if (array.SequenceEqual(new char[4] { 'S', 'C', 'S', '#' }))
			{
				return CreateHashFsExtractor(scsPath);
			}
			return new ZipExtractor(scsPath, opt);
		}
		catch (InvalidDataException)
		{
			Console.Error.WriteLine("Unable to open " + scsPath + ": Not a HashFS or ZIP archive");
			throw;
		}
		catch (Exception ex2)
		{
			try
			{
				return new ZipExtractor(scsPath, opt);
			}
			catch
			{
				Console.Error.WriteLine("Unable to open " + scsPath + ": " + ex2.Message);
				throw;
			}
		}
	}

	private static Extractor CreateHashFsExtractor(string scsPath)
	{
		if (opt.UseRawExtractor)
		{
			return new HashFsRawExtractor(scsPath, opt);
		}
		if (opt.UseDeepExtractor)
		{
			return new HashFsDeepExtractor(scsPath, opt);
		}
		return new HashFsExtractor(scsPath, opt);
	}

	private static ExitCode DoMultiDeepExtraction(string[] scsPaths)
	{
		List<ExtractionResult> list = new List<ExtractionResult>(scsPaths.Length);
		List<Extractor> list2 = new List<Extractor>(scsPaths.Length);
		foreach (string scsPath in scsPaths)
		{
			try
			{
				Extractor item = CreateExtractor(scsPath);
				list2.Add(item);
			}
			catch (FileNotFoundException)
			{
				list.Add(ExtractionResult.NotFound);
			}
			catch (InvalidDataException)
			{
				list.Add(ExtractionResult.FailedToOpen);
			}
			catch (Exception)
			{
				list.Add(ExtractionResult.FailedToOpen);
			}
		}
		if (list2.Count == 0)
		{
			return DetermineExitCode(list);
		}
		AssetLoader multiModWrapper = new AssetLoader(list2.Select((Extractor x) => x.FileSystem).ToArray());
		HashSet<string> hashSet = new HashSet<string>();
		HashSet<string> hashSet2 = new HashSet<string>();
		foreach (Extractor item2 in list2)
		{
			Console.Error.WriteLine("Searching for paths in " + Path.GetFileName(item2.ScsPath) + " ...");
			if (item2 is HashFsDeepExtractor hashFsDeepExtractor)
			{
				HashFsPathFinder hashFsPathFinder = hashFsDeepExtractor.FindPaths(multiModWrapper);
				hashSet.UnionWith(hashFsPathFinder.FoundFiles);
				hashSet.UnionWith(hashFsPathFinder.ReferencedFiles);
				hashSet2.UnionWith(hashFsPathFinder.ConsumedSuis);
				continue;
			}
			if (item2 is ZipExtractor zipExtractor)
			{
				ZipPathFinder zipPathFinder = new ZipPathFinder(zipExtractor.Reader);
				zipPathFinder.Find(multiModWrapper);
				IEnumerable<string> other = zipPathFinder.ReferencedFiles.Union(zipExtractor.Reader.Entries.Keys.Select((string p) => "/" + p));
				hashSet.UnionWith(other);
				hashSet2.UnionWith(zipPathFinder.ConsumedSuis);
				continue;
			}
			throw new ArgumentException("Unhandled extractor type");
		}
		SiiPathFinder.FindPathsInUnconsumedSuis(hashSet2, hashSet, multiModWrapper);
		foreach (Extractor item3 in list2)
		{
			IEnumerable<string> existing = hashSet.Where(item3.FileSystem.FileExists);
			if (opt.ListPaths)
			{
				ConsoleUtils.PrintPathsMatchingFilters(existing.Order(), opt.StartPaths, opt.Filters);
			}
			else if (opt.PrintTree)
			{
				TreePrinter.Print(opt.StartPaths.Select((string startPath) => PathUtils.PathListToTree(startPath, existing)).ToList(), Path.GetFileName(item3.ScsPath));
			}
			else if (item3 is HashFsDeepExtractor hashFsDeepExtractor2)
			{
				hashFsDeepExtractor2.Extract(existing.ToArray(), GetDestination(item3.ScsPath), ignoreMissing: true);
			}
			else
			{
				item3.Extract(GetDestination(item3.ScsPath));
			}
			list.Add(ExtractionResult.Success);
		}
		if (!opt.ListPaths && !opt.PrintTree)
		{
			foreach (Extractor item4 in list2)
			{
				Console.Write(Path.GetFileName(item4.ScsPath) + ": ");
				item4.PrintExtractionResult();
			}
		}
		return DetermineExitCode(list);
	}

	private static void ListEntries(HashFsExtractor hExt)
	{
		Console.WriteLine($"  {"Offset",-10}  {"Hash",-16}  {"Cmp. Size",-10}  {"Uncmp.Size",-10}");
		foreach (var (_, entry2) in hExt.Reader.Entries)
		{
			Console.WriteLine($"{(entry2.IsDirectory ? "*" : " ")} {entry2.Offset,10}  {entry2.Hash,16:x}  {entry2.CompressedSize,10}  {entry2.Size,10}");
		}
	}

	private static string[] GetScsPathsFromArgs()
	{
		List<string> list;
		if (opt.ExtractAllInDir)
		{
			list = new List<string>();
			foreach (string inputPath in opt.InputPaths)
			{
				if (!System.IO.Directory.Exists(inputPath))
				{
					Console.Error.WriteLine(inputPath + " is not a directory or does not exist.");
				}
				else
				{
					list.AddRange(PathUtils.GetAllScsFiles(inputPath));
				}
			}
		}
		else
		{
			list = opt.InputPaths;
		}
		return list.Distinct().ToArray();
	}

	private static void PauseIfNecessary()
	{
		if (launchedByExplorer)
		{
			Console.WriteLine("Press any key to continue ...");
			Console.Read();
		}
	}
}
