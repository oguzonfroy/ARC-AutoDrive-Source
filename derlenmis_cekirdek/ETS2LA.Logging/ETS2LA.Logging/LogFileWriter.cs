using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace ETS2LA.Logging;

public class LogFileWriter
{
	private static readonly Lazy<LogFileWriter> _instance = new Lazy<LogFileWriter>(() => new LogFileWriter());

	private static readonly object fileLock = new object();

	private DateTime lastWriteTime = DateTime.MinValue;

	private static string logFilePath = "ets2la.log";

	private List<string> logsToWrite = new List<string>();

	public static LogFileWriter Current => _instance.Value;

	public LogFileWriter()
	{
		if (File.Exists(logFilePath))
		{
			File.Delete(logFilePath);
			File.WriteAllText(logFilePath, "");
		}
		else
		{
			File.WriteAllText(logFilePath, "");
		}
		Logger.OnLog += (Tuple<string, string> logTuple) =>
		{
			string item = logTuple.Item1 + " " + logTuple.Item2;
			lock (fileLock)
			{
				logsToWrite.Add(item);
			}
		};
		Task.Factory.StartNew(Writer, TaskCreationOptions.LongRunning);
	}

	private void Writer()
	{
		while (true)
		{
			Thread.Sleep(5000);
			Save();
		}
	}

	public string ReadRecent()
	{
		lock (fileLock)
		{
			Save();
			using FileStream stream = new FileStream(logFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
			using StreamReader streamReader = new StreamReader(stream);
			return streamReader.ReadToEnd();
		}
	}

	public void Save()
	{
		lock (fileLock)
		{
			try
			{
				if (logsToWrite.Count > 0)
				{
					File.AppendAllLines(logFilePath, logsToWrite);
					logsToWrite.Clear();
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine("Failed to write log to file: " + ex.Message);
			}
		}
	}
}
