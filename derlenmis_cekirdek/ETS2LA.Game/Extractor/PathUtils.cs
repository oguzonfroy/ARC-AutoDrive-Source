using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Extractor.Deep;
using Extractor.Tree;

namespace Extractor;

public static class PathUtils
{
	private static readonly char[] ProblematicControlChars = new char[7] { '\a', '\b', '\t', '\n', '\r', '\u001b', '\u200b' };

	public static readonly char[] ProblematicUnicodeChars = new char[30]
	{
		'\u00a0', '\u00ad', '\u034f', '\u061c', '\u180e', '\u2000', '\u2001', '\u2002', '\u2003', '\u2004',
		'\u2005', '\u2006', '\u2007', '\u2008', '\u2009', '\u200a', '\u200b', '\u200c', '\u200d', '\u202f',
		'\u205f', '\u2060', '\u2061', '\u2062', '\u2063', '\u2064', '\u2065', '⠀', '\u3000', '\ufeff'
	};

	public static readonly char[] InvalidPathChars = Path.GetInvalidFileNameChars().Except(new _003C_003Ez__ReadOnlyArray<char>(new char[2] { '/', '\\' })).Concat(ProblematicUnicodeChars)
		.Order()
		.ToArray();

	private static readonly FrozenSet<string> ReservedNames = new HashSet<string>
	{
		"con", "prn", "aux", "nul", "com1", "com2", "com3", "com4", "com5", "com6",
		"com7", "com8", "com9", "com¹", "com²", "com³", "lpt1", "lpt2", "lpt3", "lpt4",
		"lpt5", "lpt6", "lpt7", "lpt8", "lpt9", "lpt¹", "lpt²", "lpt³"
	}.ToFrozenSet();

	private static readonly bool IsWindows = OperatingSystem.IsWindows();

	public static string SanitizePath(string path, char[] invalidPathChars = null, bool? isWindows = null)
	{
		path = ReplaceCharsUnambiguously(path, invalidPathChars ?? InvalidPathChars);
		bool valueOrDefault = isWindows == true;
		if (!isWindows.HasValue)
		{
			valueOrDefault = IsWindows;
			isWindows = valueOrDefault;
		}
		string[] array = path.Split('/');
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i] == "..")
			{
				array[i] = "__";
			}
			else if (isWindows.Value && ReservedNames.Contains(Path.GetFileNameWithoutExtension(array[i]).ToLowerInvariant()))
			{
				array[i] = AppendBeforeExtension(array[i], "_");
			}
		}
		path = string.Join('/', array);
		return path;
	}

	public static string ReplaceControlChars(string input)
	{
		return ReplaceChars(input, ProblematicControlChars, '\ufffd');
	}

	public static string ReplaceChars(string input, char[] toReplace, char replacement)
	{
		StringBuilder stringBuilder = new StringBuilder();
		foreach (char value in input)
		{
			if (Array.IndexOf(toReplace, value) > -1)
			{
				stringBuilder.Append(replacement);
			}
			else
			{
				stringBuilder.Append(value);
			}
		}
		return stringBuilder.ToString();
	}

	public static string ReplaceCharsUnambiguously(string input, char[] toReplace)
	{
		StringBuilder stringBuilder = new StringBuilder();
		foreach (char value in input)
		{
			if (Array.BinarySearch(toReplace, value) > -1)
			{
				StringBuilder stringBuilder2 = stringBuilder;
				StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(1, 1, stringBuilder2);
				handler.AppendLiteral("x");
				handler.AppendFormatted((int)value, "X2");
				stringBuilder2.Append(ref handler);
			}
			else
			{
				stringBuilder.Append(value);
			}
		}
		return stringBuilder.ToString();
	}

	public static string RemoveInitialSlash(string path)
	{
		if (path.StartsWith('/') && path != "/")
		{
			path = path.Substring(1);
		}
		return path;
	}

	public static void RemoveInitialSlash(ref string path)
	{
		if (path.StartsWith('/') && path != "/")
		{
			path = path.Substring(1);
		}
	}

	public static string RemoveTrailingSlash(string path)
	{
		if (path.EndsWith('/') && path != "/")
		{
			string text = path;
			path = text.Substring(0, text.Length - 1);
		}
		return path;
	}

	public static void RemoveTrailingSlash(ref string path)
	{
		if (path.EndsWith('/') && path != "/")
		{
			string text = path;
			path = text.Substring(0, text.Length - 1);
		}
	}

	public static void EnsureHasInitialSlash(ref string path)
	{
		if (!path.StartsWith('/'))
		{
			path = "/" + path;
		}
	}

	public static string RemoveNonAsciiOrInvalidChars(string input)
	{
		StringBuilder stringBuilder = new StringBuilder();
		foreach (char c in input)
		{
			if (!char.IsControl(c) && (char.IsAscii(c) || char.IsLetter(c)) && Array.IndexOf(InvalidPathChars, c) <= -1)
			{
				stringBuilder.Append(c);
			}
		}
		return stringBuilder.ToString();
	}

	public static string GetParent(string filePath)
	{
		if (string.IsNullOrWhiteSpace(filePath))
		{
			return "";
		}
		RemoveTrailingSlash(ref filePath);
		return filePath.LastIndexOf('/') switch
		{
			-1 => "", 
			0 => "/", 
			_ => filePath.Substring(0, filePath.LastIndexOf('/')), 
		};
	}

	public static string Combine(string scsName, string archivePath)
	{
		if (archivePath.StartsWith('/'))
		{
			return scsName + archivePath;
		}
		return scsName + "/" + archivePath;
	}

	public static bool ResemblesPath(string str)
	{
		if (string.IsNullOrEmpty(str))
		{
			return false;
		}
		bool result = false;
		foreach (char c in str)
		{
			if (c == '/' || c == '.')
			{
				result = true;
			}
		}
		return result;
	}

	public static PotentialPaths LinesToHashSet(string input)
	{
		PotentialPaths potentialPaths = new PotentialPaths();
		int num = 0;
		for (int i = 0; i < input.Length; i++)
		{
			char c = input[i];
			if (c == '\n' || (c == '\r' && i + 1 < input.Length && input[i + 1] == '\n'))
			{
				potentialPaths.Add(input.AsSpan(num, i - num).ToString());
				if (c == '\r')
				{
					i++;
				}
				num = i + 1;
			}
		}
		if (num < input.Length)
		{
			potentialPaths.Add(input.AsSpan(num).ToString());
		}
		return potentialPaths;
	}

	public static global::Extractor.Tree.Directory PathListToTree(string root, IEnumerable<string> paths)
	{
		global::Extractor.Tree.Directory directory = new global::Extractor.Tree.Directory
		{
			Path = "/"
		};
		foreach (string path in paths)
		{
			if (root != "/" && !path.StartsWith(root))
			{
				continue;
			}
			string[] array = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
			global::Extractor.Tree.Directory directory2 = directory;
			for (int i = 0; i < array.Length - 1; i++)
			{
				if (directory2.Subdirectories.TryGetValue(array[i], out global::Extractor.Tree.Directory value))
				{
					directory2 = value;
					continue;
				}
				global::Extractor.Tree.Directory directory3 = new global::Extractor.Tree.Directory();
				directory3.Path = "/" + string.Join('/', array[0..(i + 1)]);
				directory2.Subdirectories.Add(array[i], directory3);
				directory2 = directory3;
			}
			if (!path.EndsWith('/'))
			{
				directory2.Files.Add(path);
			}
		}
		return directory;
	}

	public static IEnumerable<string> GetAllScsFiles(string directory)
	{
		return System.IO.Directory.EnumerateFiles(directory, "*.scs");
	}

	public static string IncrementPathIfExists(string path)
	{
		if (!File.Exists(path))
		{
			return path;
		}
		for (int i = 2; i < 9999; i++)
		{
			string text = AppendBeforeExtension(path, i.ToString());
			if (!File.Exists(text))
			{
				return text;
			}
		}
		throw new IOException("bruh.");
	}

	public static string AppendBeforeExtension(string path, string addition)
	{
		int num = path.LastIndexOf('.');
		if (num == -1)
		{
			return path + addition;
		}
		return path.Substring(0, num) + addition + path.Substring(num);
	}
}
