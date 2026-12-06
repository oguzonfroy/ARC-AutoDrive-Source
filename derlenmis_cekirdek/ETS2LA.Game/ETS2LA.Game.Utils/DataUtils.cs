using System;
using System.Collections.Generic;
using System.IO;
using Extractor.Zip;
using TruckLib;
using TruckLib.HashFs;

namespace ETS2LA.Game.Utils;

public static class DataUtils
{
	public static bool UnpackMod(string modPath, List<IFileSystem> additionalReaders)
	{
		try
		{
			return UnpackModIc(modPath, additionalReaders);
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static bool UnpackModIc(string modPath, List<IFileSystem> additionalReaders)
	{
		try
		{
			IFileSystem fileSystem = ZipReader.Open(modPath);
			if (fileSystem == null)
			{
				return false;
			}
			additionalReaders.Add(fileSystem);
			return true;
		}
		catch (InvalidDataException)
		{
			try
			{
				IFileSystem fileSystem2 = HashFsReader.Open(modPath);
				if (fileSystem2 == null)
				{
					return false;
				}
				additionalReaders.Add(fileSystem2);
				return true;
			}
			catch
			{
				return false;
			}
		}
	}

	public static List<string> FindModsFromLogs(List<string> logs)
	{
		List<string> list = new List<string>();
		foreach (string log in logs)
		{
			if (log.Contains("mod", StringComparison.OrdinalIgnoreCase) && log.Contains(".scs mounted", StringComparison.OrdinalIgnoreCase))
			{
				string item = log.Split("[fs] device ")[1].Split(" mounted")[0];
				if (!list.Contains(item))
				{
					list.Add(item);
				}
			}
		}
		return list;
	}

	public static List<string> FindModsFromModFolder(string modFolderPath)
	{
		List<string> list = new List<string>();
		if (!Directory.Exists(modFolderPath))
		{
			return list;
		}
		string[] files = Directory.GetFiles(modFolderPath, "*.scs", SearchOption.TopDirectoryOnly);
		foreach (string item in files)
		{
			if (!list.Contains(item))
			{
				list.Add(item);
			}
		}
		return list;
	}

	public static bool IsRunningBasedOnLogs(List<string> logs)
	{
		bool result = false;
		foreach (string log in logs)
		{
			try
			{
				if (log.Split(" : ")[1].Trim().StartsWith("game", StringComparison.OrdinalIgnoreCase))
				{
					result = true;
				}
				if (log.Split(" : ")[1].Trim().StartsWith("exit", StringComparison.OrdinalIgnoreCase))
				{
					result = false;
				}
			}
			catch
			{
			}
		}
		return result;
	}
}
