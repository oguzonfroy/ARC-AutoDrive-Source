using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ETS2LA.Logging;
using ETS2LA.UI.Shared.Components;
using ETS2LA.UI.Shared.Layouts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;

namespace ETS2LA.UI.Pages.Settings;

[Layout(typeof(SettingsLayout))]
[Route("/settings/logs")]
public class ArcGunluk : ComponentBase, IDisposable
{
	private record struct Satir(string Seviye, string Mesaj);

	private static readonly List<Satir> satirlar = new List<Satir>();

	private static readonly object kilit = new object();

	private static bool abone;

	private int GosterilecekSatir = 200;

	private bool AyarlarAcik;

	private bool Duraklat;

	private static readonly Regex marka = new Regex("ets2la", RegexOptions.IgnoreCase);

	private static string DosyaYolu => Path.GetFullPath("ets2la.log");

	private static event Action? Yeni;

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "flex flex-col w-full p-5 px-8");
		__builder.AddMarkupContent(2, "<p class=\"description\">Bu sayfa yeni günlük satırları geldikçe kendiliğinden güncellenir. Ayarları açmak için <span @onclick=\"() => AyarlarAcik = true\" class=\"text-text-l cursor-pointer hover:underline\">buraya</span> bas.</p>\r\n    ");
		__builder.AddMarkupContent(3, "<p class=\"description text-text-l hover:underline cursor-pointer\" @onclick=\"DosyayiAc\">Günlük dosyasını aç</p>\r\n    ");
		__builder.OpenComponent<SectionTitle>(4);
		__builder.AddComponentParameter(5, "Title", "Günlük");
		__builder.AddComponentParameter(6, "Class", "mt-3");
		__builder.CloseComponent();
		__builder.AddMarkupContent(7, "\r\n    ");
		__builder.OpenElement(8, "div");
		__builder.AddAttribute(9, "style", "display:flex;flex-direction:column-reverse;overflow-y:auto;max-height:calc(100vh - 220px)");
		__builder.OpenElement(10, "div");
		foreach (Satir item in Gorunen())
		{
			__builder.OpenElement(11, "div");
			__builder.AddAttribute(12, "class", "flex flex-row gap-2 description");
			__builder.AddAttribute(13, "style", "font-family:'JetBrains Mono',Consolas,monospace;font-size:12px");
			__builder.OpenElement(14, "span");
			__builder.AddAttribute(15, "class", "font-semibold min-w-8 " + Renk(item.Seviye));
			__builder.AddContent(16, item.Seviye);
			__builder.CloseElement();
			__builder.AddMarkupContent(17, "\r\n                    ");
			__builder.OpenElement(18, "span");
			__builder.AddAttribute(19, "style", "white-space:pre-wrap;word-break:break-word");
			__builder.AddContent(20, Arc(item.Mesaj));
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(21, "\r\n\r\n    ");
		__builder.OpenComponent<Dialog>(22);
		__builder.AddComponentParameter(23, "Open", RuntimeHelpers.TypeCheck(AyarlarAcik));
		__builder.AddComponentParameter(24, "OpenChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (bool v) =>
		{
			AyarlarAcik = v;
		})));
		__builder.AddAttribute(25, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.OpenElement(26, "div");
			renderTreeBuilder.AddAttribute(27, "class", "flex flex-col gap-4");
			renderTreeBuilder.OpenComponent<Switch>(28);
			renderTreeBuilder.AddComponentParameter(29, "Title", "Akışı duraklat");
			renderTreeBuilder.AddComponentParameter(30, "Description", "Açıkken yeni satırlar ekrana gelmez; günlüğü rahatça okursun.");
			renderTreeBuilder.AddComponentParameter(31, "Value", RuntimeHelpers.TypeCheck(Duraklat));
			renderTreeBuilder.AddComponentParameter(32, "ValueChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (bool v) =>
			{
				Duraklat = v;
				if (!v)
				{
					StateHasChanged();
				}
			})));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(33, "\r\n            ");
			renderTreeBuilder.OpenComponent<Input>(34);
			renderTreeBuilder.AddComponentParameter(35, "Title", "Satır sayısı");
			renderTreeBuilder.AddComponentParameter(36, "Description", "Gösterilecek son satır sayısı. Hepsini görmek için 0 yaz.");
			renderTreeBuilder.AddComponentParameter(37, "Value", RuntimeHelpers.TypeCheck(GosterilecekSatir.ToString()));
			renderTreeBuilder.AddComponentParameter(38, "ValueChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string v) =>
			{
				if (int.TryParse(v, out var result) && result >= 0)
				{
					GosterilecekSatir = result;
				}
			})));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(39, "\r\n            ");
			renderTreeBuilder.AddMarkupContent(40, "<p class=\"description mt-2\">Kapatmak için pencerenin dışına bas.</p>");
			renderTreeBuilder.CloseElement();
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
	}

	protected override void OnInitialized()
	{
		lock (kilit)
		{
			if (!abone)
			{
				abone = true;
				try
				{
					string[] array = LogFileWriter.Current.ReadRecent().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
					foreach (string satir in array)
					{
						satirlar.Add(Coz(satir));
					}
				}
				catch
				{
				}
				Logger.OnLog += (Tuple<string, string> kayit) =>
				{
					lock (kilit)
					{
						satirlar.Add(new Satir(kayit.Item1, kayit.Item2));
						if (satirlar.Count > 5000)
						{
							satirlar.RemoveRange(0, satirlar.Count - 5000);
						}
					}
					Yeni?.Invoke();
				};
			}
		}
		Yeni += Yenile;
	}

	private void Yenile()
	{
		if (!Duraklat)
		{
			InvokeAsync((Action)StateHasChanged);
		}
	}

	public void Dispose()
	{
		Yeni -= Yenile;
	}

	private static string Arc(string m)
	{
		return marka.Replace(m, (Match x) => (!(x.Value == "ets2la")) ? "ARC" : "arc");
	}

	private static Satir Coz(string satir)
	{
		string[] array = satir.Split(' ', 2);
		if (array.Length >= 2)
		{
			return new Satir(array[0], array[1]);
		}
		return new Satir("", satir);
	}

	private List<Satir> Gorunen()
	{
		lock (kilit)
		{
			return (GosterilecekSatir <= 0) ? satirlar.ToList() : satirlar.Skip(Math.Max(0, satirlar.Count - GosterilecekSatir)).ToList();
		}
	}

	private static string Renk(string seviye)
	{
		switch (seviye)
		{
		case "ERR":
		case "ERROR":
		case "CRT":
			return "text-red-400";
		case "WRN":
		case "WARN":
			return "text-amber-300";
		case "DBG":
			return "text-text-xs";
		default:
			return "text-text-l";
		}
	}

	private void DosyayiAc()
	{
		try
		{
			if (File.Exists(DosyaYolu))
			{
				Process.Start(new ProcessStartInfo
				{
					FileName = DosyaYolu,
					UseShellExecute = true
				});
			}
		}
		catch
		{
		}
	}
}
