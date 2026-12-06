using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace Extractor;

public static class TextUtils
{
	public static List<Range> FindQuotedPaths(string text)
	{
		List<Range> list = new List<Range>();
		int num = -1;
		bool flag = false;
		int i;
		for (i = 0; i < text.Length; i++)
		{
			char c = text[i];
			if (num >= 0)
			{
				if ((c == '"' && !LookBack('\\')) || c == '\r' || c == '\n')
				{
					if (flag)
					{
						list.Add((num + 1)..i);
						flag = false;
					}
					num = -1;
				}
				else if (c == '.' || c == '/')
				{
					flag = true;
				}
				continue;
			}
			if (c == '"' && !LookBack('\\'))
			{
				num = i;
				continue;
			}
			switch (c)
			{
			case '#':
				SkipUntil('\n');
				break;
			case '/':
				if (Peek('/'))
				{
					SkipUntil('\n');
				}
				else if (Peek('*'))
				{
					SkipUntilStr("*/");
				}
				break;
			}
		}
		return list;
		bool Equals(string s)
		{
			for (int j = 0; j < s.Length; j++)
			{
				if (s[j] != text[i + j])
				{
					return false;
				}
			}
			return true;
		}
		bool LookBack(char c2)
		{
			if (i > 0)
			{
				return text[i - 1] == c2;
			}
			return false;
		}
		bool Peek(char c2)
		{
			if (i < text.Length - 1)
			{
				return text[i + 1] == c2;
			}
			return false;
		}
		void SkipUntil(char c2)
		{
			for (; i < text.Length - 1 && text[i] != c2; i++)
			{
			}
		}
		void SkipUntilStr(string s)
		{
			for (; i < text.Length - 1; i++)
			{
				if (Equals(s))
				{
					i += s.Length - 1;
					break;
				}
			}
		}
	}

	public static (string Text, bool Modified) ReplaceStrings(string text, List<Range> ranges, Dictionary<string, string> substitutions)
	{
		StringBuilder stringBuilder = new StringBuilder();
		ReadOnlySpan<char> readOnlySpan = text;
		bool item = false;
		int num = 0;
		foreach (Range range2 in ranges)
		{
			int num2 = num;
			stringBuilder.Append(readOnlySpan.Slice(num2, range2.Start.GetOffset(readOnlySpan.Length) - num2));
			Range range = range2;
			if (substitutions.TryGetValue(readOnlySpan[range.Start..range.End].ToString(), out string value))
			{
				stringBuilder.Append(value);
				num = range2.End.Value;
				item = true;
			}
			else
			{
				num = range2.Start.Value;
			}
		}
		stringBuilder.Append(readOnlySpan.Slice(num));
		return (Text: stringBuilder.ToString(), Modified: item);
	}

	public static (string Text, bool Modified) ReplaceRenamedPaths(string text, Dictionary<string, string> substitutions)
	{
		bool item = false;
		List<Range> list = FindQuotedPaths(text);
		if (list.Count > 0)
		{
			(text, item) = ReplaceStrings(text, list, substitutions);
		}
		return (Text: text, Modified: item);
	}

	public static Regex WildcardStringToRegex(string input)
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append('^');
		foreach (char c in input)
		{
			switch (c)
			{
			case '?':
				stringBuilder.Append('.');
				break;
			case '*':
				stringBuilder.Append(".*");
				break;
			case '$':
			case '(':
			case ')':
			case '+':
			case '.':
			case '[':
			case '\\':
			case ']':
			case '^':
			case '{':
			case '|':
			case '}':
				stringBuilder.Append('\\');
				stringBuilder.Append(c);
				break;
			default:
				stringBuilder.Append(c);
				break;
			}
		}
		stringBuilder.Append('$');
		return new Regex(stringBuilder.ToString());
	}

	public static bool MatchesFilters(IList<Regex> filters, string str)
	{
		if (filters == null)
		{
			return true;
		}
		foreach (Regex filter in filters)
		{
			if (filter.IsMatch(str))
			{
				return true;
			}
		}
		return false;
	}
}
