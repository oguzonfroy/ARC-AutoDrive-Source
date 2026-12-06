using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using ETS2LA.Logging;

namespace ETS2LA.UI;

public static class ArcKabinTepki
{
	public const string FrenAnahtari = "tepki_fren";

	public const string SinyalAnahtari = "tepki_sinyal";

	private static readonly object Kilit = new object();

	private static string Dosya => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Personal), "ARC Studio", "kabin_isigi.cfg");

	public static bool Durum
	{
		get
		{
			try
			{
				return File.Exists(Dosya) && Acik(File.ReadAllText(Dosya));
			}
			catch
			{
				return false;
			}
		}
	}

	public static float FrenGucu
	{
		get
		{
			return Oku("tepki_fren");
		}
		set
		{
			Guncelle((string eski) => GucYaz(eski, "tepki_fren", value));
		}
	}

	public static float SinyalGucu
	{
		get
		{
			return Oku("tepki_sinyal");
		}
		set
		{
			Guncelle((string eski) => GucYaz(eski, "tepki_sinyal", value));
		}
	}

	private static string[] Genel(string metin)
	{
		return (from s in (metin ?? "").Split('\n')
			select s.Split('#')[0].Trim()).TakeWhile((string s) => !s.StartsWith("[", StringComparison.Ordinal)).ToArray();
	}

	private static bool TepkiSatiri(string s)
	{
		return s.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() == "tepki";
	}

	public static bool Acik(string metin)
	{
		string[] array = (from s in Genel(metin).Where(TepkiSatiri)
			select s.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).LastOrDefault();
		if (array != null && array.Length >= 2)
		{
			return array[1] != "0";
		}
		return false;
	}

	public static string Yaz(string metin, bool acik)
	{
		return SatirYaz(metin, "tepki", acik ? "1" : "0");
	}

	public static float Guc(string metin, string anahtar)
	{
		string[] array = (from s in Genel(metin)
			select s.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).LastOrDefault((string[] w) => w.Length >= 2 && w[0] == anahtar);
		if (array == null || !float.TryParse(array[1].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var result) || !float.IsFinite(result))
		{
			return 1f;
		}
		return Math.Clamp(result, 0f, 3f);
	}

	public static string GucYaz(string metin, string anahtar, float deger)
	{
		return SatirYaz(metin, anahtar, Math.Clamp(deger, 0f, 3f).ToString("0.##", CultureInfo.InvariantCulture));
	}

	private static string SatirYaz(string metin, string anahtar, string deger)
	{
		List<string> list = (metin ?? "").Split('\n').ToList();
		int num = list.FindIndex((string s) => s.Trim().StartsWith("[", StringComparison.Ordinal));
		if (num < 0)
		{
			num = list.Count;
		}
		for (int num2 = num - 1; num2 >= 0; num2--)
		{
			if (list[num2].Split('#')[0].Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() == anahtar)
			{
				list.RemoveAt(num2);
			}
		}
		list.Insert(0, anahtar + " " + deger);
		return string.Join("\n", list);
	}

	public static void Degistir()
	{
		Guncelle((string eski) => Yaz(eski, !Acik(eski)));
	}

	private static float Oku(string anahtar)
	{
		try
		{
			return File.Exists(Dosya) ? Guc(File.ReadAllText(Dosya), anahtar) : 1f;
		}
		catch
		{
			return 1f;
		}
	}

	private static void Guncelle(Func<string, string> degistir)
	{
		lock (Kilit)
		{
			try
			{
				string dosya = Dosya;
				Directory.CreateDirectory(Path.GetDirectoryName(dosya));
				string arg = (File.Exists(dosya) ? File.ReadAllText(dosya) : "");
				string text = dosya + ".yeni";
				File.WriteAllText(text, degistir(arg), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
				File.Move(text, dosya, overwrite: true);
			}
			catch (Exception ex)
			{
				Logger.Warn("ARC fren ve sinyal ışığı ayarı yazılamadı: " + ex.Message, "C:\\Users\\dev\\arc-harita\\yeni\\ui_kaynak\\ETS2LA.UI\\ArcKabinTepki.Dosya.cs", 62);
			}
		}
	}
}
