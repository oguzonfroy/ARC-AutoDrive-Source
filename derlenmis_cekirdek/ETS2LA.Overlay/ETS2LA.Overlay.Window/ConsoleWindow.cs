using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ETS2LA.Logging;
using ETS2LA.Translations;
using Hexa.NET.ImGui;

namespace ETS2LA.Overlay.Window;

internal class ConsoleWindow : InternalWindow
{
	private List<Tuple<string, string>> _consoleMessages = new List<Tuple<string, string>>();

	private int _logLength = 10;

	public ConsoleWindow()
	{
		Definition = new WindowDefinition
		{
			Title = T._("Console"),
			Flags = (ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoSavedSettings),
			X = 10,
			Y = 10,
			Alpha = 0.5f
		};
		Render = () =>
		{
			for (int num = _logLength; num > 0; num--)
			{
				Vector4 col = new Vector4(1f, 1f, 1f, 1f);
				string text = _consoleMessages.ElementAtOrDefault(_consoleMessages.Count - num)?.Item1 ?? "";
				string text2 = _consoleMessages.ElementAtOrDefault(_consoleMessages.Count - num)?.Item2 ?? "";
				if (!string.IsNullOrEmpty(text) && !string.IsNullOrEmpty(text2))
				{
					switch (text)
					{
					case "ERR":
						col = new Vector4(1f, 0.5f, 0.5f, 1f);
						break;
					case "WRN":
						col = new Vector4(1f, 1f, 0.5f, 1f);
						break;
					case "INF":
						col = new Vector4(0.5f, 0.5f, 1f, 1f);
						break;
					case "OKK":
						col = new Vector4(0.5f, 1f, 0.5f, 1f);
						break;
					}
					ImGui.TextColored(col, "[" + text + "]");
					ImGui.SameLine();
					ImGui.Text(text2);
				}
			}
		};
		RenderContextMenu = () =>
		{
			if (ImGui.MenuItem(T._("Clear Console")))
			{
				_consoleMessages.Clear();
			}
			if (ImGui.MenuItem(T._("Show More Logs")))
			{
				_logLength += 2;
			}
			if (ImGui.MenuItem(T._("Show Fewer Logs")))
			{
				_logLength = Math.Max(2, _logLength - 2);
			}
		};
		Logger.OnLog += (Tuple<string, string> log) =>
		{
			_consoleMessages.Add(log);
			if (_consoleMessages.Count > 100)
			{
				_consoleMessages.RemoveAt(0);
			}
		};
	}
}
