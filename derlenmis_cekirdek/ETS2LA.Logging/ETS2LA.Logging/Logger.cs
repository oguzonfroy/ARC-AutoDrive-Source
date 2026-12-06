using System;
using System.IO;
using System.Runtime.CompilerServices;
using Spectre.Console;

namespace ETS2LA.Logging;

public static class Logger
{
	public static string lastLine;

	public static int repeatCount;

	private static bool hasConsole;

	private static readonly object logLock;

	public static IAnsiConsole Console { get; }

	public static event Action<Tuple<string, string>>? OnLog;

	static Logger()
	{
		lastLine = "";
		repeatCount = 0;
		hasConsole = false;
		logLock = new object();
		Console = AnsiConsole.Console;
		try
		{
			Console.Write("Console initialized");
			hasConsole = true;
		}
		catch
		{
		}
		_ = LogFileWriter.Current;
	}

	public static string GetTimestamp()
	{
		string text = DateTime.Now.ToString("HH:mm:ss");
		return "[grey]" + text + "[/]";
	}

	private static string GetSourceInfo(string filePath, int lineNumber)
	{
		string fileName = Path.GetFileName(Path.GetDirectoryName(filePath) ?? "");
		string fileName2 = Path.GetFileName(filePath);
		return $"[underline grey]{fileName}/{fileName2}:{lineNumber}[/]";
	}

	public static void PrintRepeating(string message)
	{
		if (hasConsole)
		{
			bool flag = !System.Console.IsOutputRedirected;
			if (repeatCount == 0 || !flag)
			{
				Console.MarkupLine(GetTimestamp() + " [grey][[^^^]][/]");
			}
			else
			{
				Console.Cursor.MoveUp(1);
				Console.Write("\r");
				Console.MarkupLine($"{GetTimestamp()} [grey][[^^^]] x{repeatCount + 1}[/]");
			}
			repeatCount++;
		}
	}

	private static void WriteLogLine(string level, string message, string color, string filePath, int lineNumber, Exception ex = null)
	{
		string text;
		try
		{
			text = Markup.Remove(message);
		}
		catch
		{
			text = message;
		}
		OnLog?.Invoke(Tuple.Create(level, text));
		if (hasConsole)
		{
			string sourceInfo = GetSourceInfo(filePath, lineNumber);
			string timestamp = GetTimestamp();
			string value = $"[{color}][[{level}]][/]";
			Table table = ExpandableExtensions.Expand(HasTableBorderExtensions.Border(new Table().HideHeaders().HideRowSeparators(), TableBorder.None));
			table.AddColumn(ColumnExtensions.NoWrap(new TableColumn("")));
			table.AddColumn(AlignableExtensions.Alignment(ColumnExtensions.NoWrap(new TableColumn("")), Justify.Right));
			try
			{
				table.AddRow(new Markup($"{timestamp} {value} {message}"), new Markup(sourceInfo));
			}
			catch (Exception value2)
			{
				Console.WriteLine($"{timestamp} [{level}] {text} ({sourceInfo})");
				Console.WriteLine($"Error while writing log line: {value2}");
				return;
			}
			Console.Write(table);
			if (ex != null)
			{
				Console.WriteLine(ex.ToString());
			}
		}
	}

	public static void Debug(string message, [CallerFilePath] string filePath = "", [CallerLineNumber] int lineNumber = 0)
	{
		lock (logLock)
		{
			if (message == lastLine)
			{
				PrintRepeating(message);
				return;
			}
			WriteLogLine("DBG", message, "grey", filePath, lineNumber);
			lastLine = message;
			repeatCount = 0;
		}
	}

	public static void Info(string message, [CallerFilePath] string filePath = "", [CallerLineNumber] int lineNumber = 0)
	{
		lock (logLock)
		{
			if (message == lastLine)
			{
				PrintRepeating(message);
				return;
			}
			WriteLogLine("INF", message, "blue", filePath, lineNumber);
			lastLine = message;
			repeatCount = 0;
		}
	}

	public static void Warn(string message, [CallerFilePath] string filePath = "", [CallerLineNumber] int lineNumber = 0)
	{
		lock (logLock)
		{
			if (message == lastLine)
			{
				PrintRepeating(message);
				return;
			}
			WriteLogLine("WRN", message, "yellow", filePath, lineNumber);
			lastLine = message;
			repeatCount = 0;
		}
	}

	public static void Error(string message, [CallerFilePath] string filePath = "", [CallerLineNumber] int lineNumber = 0)
	{
		lock (logLock)
		{
			if (message == lastLine)
			{
				PrintRepeating(message);
				return;
			}
			WriteLogLine("ERR", message, "red", filePath, lineNumber);
			lastLine = message;
			repeatCount = 0;
		}
	}

	public static void Fatal(Exception ex, string message, [CallerFilePath] string filePath = "", [CallerLineNumber] int lineNumber = 0)
	{
		lock (logLock)
		{
			if (message == lastLine)
			{
				PrintRepeating(message);
				return;
			}
			WriteLogLine("FTL", message, "bold red", filePath, lineNumber, ex);
			lastLine = message;
			repeatCount = 0;
		}
	}

	public static void Success(string message, [CallerFilePath] string filePath = "", [CallerLineNumber] int lineNumber = 0)
	{
		lock (logLock)
		{
			if (message == lastLine)
			{
				PrintRepeating(message);
				return;
			}
			WriteLogLine("OKK", message, "bold green", filePath, lineNumber);
			lastLine = message;
			repeatCount = 0;
		}
	}
}
