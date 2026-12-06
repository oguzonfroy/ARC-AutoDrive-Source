using System;
using System.Linq;

namespace ETS2LA.UI;

/// <summary>
///  Gösterge'deki "Fren ve sinyal ışığı" anahtarı: oyundaki eklentinin (arclight.dll) ayar dosyasındaki
///  <c>tepki</c> satırı. Açıkken frende kabin kırmızı, sinyalde o tarafı turuncu yanıp söner.
///  Bu dosya saf metin işidir (testte derlenir); dosyaya yazma <c>ArcKabinTepki.Dosya.cs</c>'tedir.
/// </summary>
public static partial class ArcKabinTepki
{
	/// <summary>Genel bölümdeki (ilk <c>[isik]</c>'tan önce) satırlar, yorumsuz.</summary>
	private static string[] Genel(string metin) =>
		(metin ?? "").Split('\n').Select(s => s.Split('#')[0].Trim())
			.TakeWhile(s => !s.StartsWith("[", StringComparison.Ordinal)).ToArray();

	private static bool TepkiSatiri(string s) => s.Split((char[])null, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() == "tepki";

	public static bool Acik(string metin) =>
		Genel(metin).Where(TepkiSatiri).Select(s => s.Split((char[])null, StringSplitOptions.RemoveEmptyEntries)).LastOrDefault() is { Length: >= 2 } w
		&& w[1] != "0";

	/// <summary>Eski <c>tepki</c> satırlarını kaldırıp yenisini en başa koyar; diğer satırlara dokunmaz.</summary>
	public static string Yaz(string metin, bool acik) => SatirYaz(metin, "tepki", acik ? "1" : "0");

	/// <summary>Frendeki kırmızı ve sinyaldeki turuncu ışığın parlaklık satırları (arclight: 0..3, 1 eski güç).</summary>
	public const string FrenAnahtari = "tepki_fren", SinyalAnahtari = "tepki_sinyal";

	/// <summary>Genel bölümdeki <paramref name="anahtar"/> satırının sayısı (0..3 sınırlı); yoksa ya da bozuksa 1.</summary>
	public static float Guc(string metin, string anahtar)
	{
		var w = Genel(metin).Select(s => s.Split((char[])null, StringSplitOptions.RemoveEmptyEntries))
			.LastOrDefault(w => w.Length >= 2 && w[0] == anahtar);
		return w != null && float.TryParse(w[1].Replace(',', '.'), System.Globalization.NumberStyles.Float,
			System.Globalization.CultureInfo.InvariantCulture, out var v) && float.IsFinite(v) ? Math.Clamp(v, 0f, 3f) : 1f;
	}

	public static string GucYaz(string metin, string anahtar, float deger) =>
		SatirYaz(metin, anahtar, Math.Clamp(deger, 0f, 3f).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));

	/// <summary>Genel bölümdeki eski <paramref name="anahtar"/> satırlarını kaldırıp yenisini en başa koyar.</summary>
	private static string SatirYaz(string metin, string anahtar, string deger)
	{
		var satirlar = (metin ?? "").Split('\n').ToList();
		var genelSonu = satirlar.FindIndex(s => s.Trim().StartsWith("[", StringComparison.Ordinal));
		if (genelSonu < 0) genelSonu = satirlar.Count;
		for (var i = genelSonu - 1; i >= 0; i--)
			if (satirlar[i].Split('#')[0].Trim().Split((char[])null, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() == anahtar) satirlar.RemoveAt(i);
		satirlar.Insert(0, anahtar + " " + deger);
		return string.Join("\n", satirlar);
	}
}
