using System;
using System.Collections.Generic;
using System.Linq;

namespace Extractor.Tree;

internal static class TreePrinter
{
	public static void Print(List<Directory> roots, string scsName)
	{
		PrintWithColor(scsName, ConsoleColor.White);
		foreach (Directory root in roots)
		{
			if (root != null)
			{
				int num = root.Path.Count((char c) => c == '/');
				if (root.Path != "/")
				{
					WriteIndent(num);
					PrintDirectoryPath(root.Path);
					num++;
				}
				Print(root, num);
			}
		}
	}

	public static void Print(Directory root, int indent = 0)
	{
		root.Path.Split("/", StringSplitOptions.RemoveEmptyEntries);
		KeyValuePair<string, Directory>[] array = root.Subdirectories.OrderBy((KeyValuePair<string, Directory> s) => s.Key).ToArray();
		for (int num = 0; num < array.Length; num++)
		{
			var (_, directory2) = array[num];
			WriteIndent(indent);
			PrintDirectoryPath(directory2.Path);
			Print(directory2, indent + 1);
		}
		string[] array2 = root.Files.Order().ToArray();
		for (int num2 = 0; num2 < array2.Length; num2++)
		{
			string path = array2[num2];
			WriteIndent(indent, num2 == root.Files.Count - 1);
			PrintFilePath(path);
		}
	}

	private static void PrintFilePath(string path)
	{
		Console.WriteLine(PathUtils.ReplaceControlChars(path.Substring(path.LastIndexOf('/') + 1)));
	}

	private static void PrintDirectoryPath(string path)
	{
		PathUtils.RemoveTrailingSlash(ref path);
		PrintDirectoryName(path.Substring(path.LastIndexOf('/') + 1));
	}

	private static void PrintDirectoryName(string name)
	{
		PrintWithColor("[" + PathUtils.ReplaceControlChars(name) + "]", ConsoleColor.Yellow);
	}

	private static void PrintWithColor(string str, ConsoleColor color)
	{
		ConsoleColor foregroundColor = Console.ForegroundColor;
		Console.ForegroundColor = color;
		Console.WriteLine(str);
		Console.ForegroundColor = foregroundColor;
	}

	private static void WriteIndent(int level, bool isLastLine = false)
	{
		for (int i = 0; i < level; i++)
		{
			if (i == level - 1)
			{
				if (isLastLine)
				{
					Console.Write(" └╴");
				}
				else
				{
					Console.Write(" ├╴");
				}
			}
			else
			{
				Console.Write(" │ ");
			}
		}
	}
}
