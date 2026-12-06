using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ETS2LA.Game;
using ETS2LA.Game.Utils;
using ETS2LA.UI.Shared.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;

namespace ETS2LA.UI.Pages.Settings;

public class ArcModHaric : ComponentBase
{
	private List<string> mevcut = new List<string>();

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<SectionTitle>(0);
		__builder.AddComponentParameter(1, "Class", "mt-8");
		__builder.AddComponentParameter(2, "Title", "Hariç tutulan modlar");
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\r\n");
		__builder.AddMarkupContent(4, "<p class=\"description mb-3\">Harita okunurken atlanacak modları seç. Sorun çıkaran bir mod varsa burada kapatabilirsin; değişiklik bir sonraki harita yüklemesinde geçerli olur.</p>");
		if (mevcut.Count == 0)
		{
			__builder.AddMarkupContent(5, "<p class=\"description\">Mod bulunamadı.</p>");
			return;
		}
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "flex flex-col gap-2");
		foreach (string item in mevcut)
		{
			string m = item;
			__builder.OpenComponent<Switch>(8);
			__builder.AddComponentParameter(9, "Title", RuntimeHelpers.TypeCheck(Ad(m)));
			__builder.AddComponentParameter(10, "Description", RuntimeHelpers.TypeCheck(m));
			__builder.AddComponentParameter(11, "Value", RuntimeHelpers.TypeCheck(HaricMi(m)));
			__builder.AddComponentParameter(12, "ValueChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (bool v) =>
			{
				Degistir(m, v);
			})));
			__builder.CloseComponent();
		}
		__builder.CloseElement();
	}

	protected override void OnInitialized()
	{
		try
		{
			List<string> list = new List<string>();
			foreach (Installation installation in GameHandler.Current.Installations)
			{
				list.AddRange(DataUtils.FindModsFromModFolder(Path.Combine(installation.DocumentsPath, "mod")));
				list.AddRange(DataUtils.FindModsFromLogs(installation.GetLogFileContents()));
			}
			list.AddRange(GameSettings.Current.IgnoredMods);
			mevcut = list.Select((string m) => m.Replace('\\', '/')).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(Ad, StringComparer.OrdinalIgnoreCase)
				.ToList();
		}
		catch
		{
		}
	}

	private static string Ad(string yol)
	{
		return yol.Split('/').Last();
	}

	private bool HaricMi(string mod)
	{
		return GameSettings.Current.IgnoredMods.Any((string m) => string.Equals(m.Replace('\\', '/'), mod, StringComparison.OrdinalIgnoreCase));
	}

	private void Degistir(string mod, bool haric)
	{
		GameSettings current = GameSettings.Current;
		current.IgnoredMods.RemoveAll((string m) => string.Equals(m.Replace('\\', '/'), mod, StringComparison.OrdinalIgnoreCase));
		if (haric)
		{
			current.IgnoredMods.Add(mod);
		}
		current.Save();
	}
}
