using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace ARC.Arac;

public static class AracProfilleri
{
	public static readonly AracProfili[] Yerlesik = new AracProfili[4]
	{
		new AracProfili
		{
			Id = "scania_touring",
			Ad = "Scania Touring HD",
			Anahtarlar = new string[1] { "touring" },
			Uzunluk = 12.1f,
			Genislik = 2.55f,
			Yukseklik = 3.8f,
			Dingil = 6.1f,
			OnCikinti = 2.7f,
			ArkaCikinti = 3.3f,
			DonusCapi = 21.2f,
			Kutle = 17500f,
			Tahmini = true,
			Kaynak = "Uzunluk, genişlik, yükseklik Scania veri sayfası; dingil, çıkıntılar, dönüş çapı ve kütle tahmin"
		},
		new AracProfili
		{
			Id = "volvo_9700dd",
			Ad = "Volvo 9700 DD",
			Anahtarlar = new string[3] { "9700", "volvo_dd", "9700dd" },
			Uzunluk = 14.3f,
			Genislik = 2.55f,
			Yukseklik = 4f,
			Dingil = 6.7f,
			OnCikinti = 2.81f,
			ArkaCikinti = 3.43f,
			DonusCapi = 25f,
			Kutle = 24000f,
			Tahmini = true,
			Kaynak = "Genişlik, çıkıntılar, yükseklik Volvo veri sayfası; uzunluk ve dingil verilen aralıktan, dönüş çapı 12,49 m yarıçaptan; kütle tahmin"
		},
		new AracProfili
		{
			Id = "man_lions_coach",
			Ad = "MAN Lion's Coach",
			Anahtarlar = new string[1] { "lion" },
			Uzunluk = 12.1f,
			Genislik = 2.55f,
			Yukseklik = 3.8f,
			Dingil = 6.06f,
			OnCikinti = 2.7f,
			ArkaCikinti = 3.34f,
			DonusCapi = 20.88f,
			Kutle = 18000f,
			Tahmini = true,
			Kaynak = "Uzunluk, dingil, dönüş çapı MAN veri sayfası; yükseklik, çıkıntılar ve kütle tahmin"
		},
		new AracProfili
		{
			Id = "man_lions_coach_l",
			Ad = "MAN Lion's Coach L",
			Anahtarlar = new string[3] { "lions_coach_l", "lion_s_coach_l", "lion_l" },
			Uzunluk = 13.9f,
			Genislik = 2.55f,
			Yukseklik = 3.8f,
			Dingil = 7.3f,
			OnCikinti = 2.7f,
			ArkaCikinti = 3.2f,
			DonusCapi = 22.26f,
			Kutle = 21000f,
			Tahmini = true,
			Kaynak = "Uzunluk, dönüş çapı MAN veri sayfası; etkin dingil 6,60 + 1,47/2; yükseklik, çıkıntılar, kütle tahmin"
		}
	};

	public static readonly AracProfili Genel = new AracProfili
	{
		Id = "genel_otobus",
		Ad = "Otobüs (genel)",
		Anahtarlar = new string[3] { "coach", "bus", "otobus" },
		Uzunluk = 12.5f,
		Genislik = 2.55f,
		Yukseklik = 3.8f,
		Dingil = 6.3f,
		OnCikinti = 2.7f,
		ArkaCikinti = 3.4f,
		DonusCapi = 21.5f,
		Kutle = 18500f,
		Tahmini = true,
		Kaynak = "Tipik 12–13 m koç değerleri (tahmin)"
	};

	public static AracProfili? Bul(IEnumerable<AracProfili> profiller, string? markaId, string? aracId, string? aracAdi, bool dorseVar)
	{
		if (dorseVar)
		{
			return null;
		}
		string text = "|" + string.Join("|", new string[3] { markaId, aracId, aracAdi }.Select((string s) => (s ?? "").ToLowerInvariant().Replace('\'', '_').Replace(' ', '_'))) + "|";
		bool[] array = new bool[2] { false, true };
		foreach (bool flag in array)
		{
			AracProfili aracProfili = null;
			int num2 = 0;
			foreach (AracProfili item in profiller)
			{
				if (item.Id == Genel.Id != flag)
				{
					continue;
				}
				string[] anahtarlar = item.Anahtarlar;
				foreach (string text2 in anahtarlar)
				{
					if (text2.Length > num2 && text.Contains(text2.ToLowerInvariant()))
					{
						aracProfili = item;
						num2 = text2.Length;
					}
				}
			}
			if (aracProfili != null)
			{
				return aracProfili;
			}
		}
		return null;
	}

	public static float? DingilOlc(IReadOnlyList<Vector3>? tekerlekler, int adet)
	{
		if (tekerlekler == null)
		{
			return null;
		}
		List<float> list = new List<float>();
		for (int i = 0; i < Math.Min(adet, tekerlekler.Count); i++)
		{
			float v = tekerlekler[i].Z;
			if (float.IsFinite(v) && !list.Any((float d) => MathF.Abs(d - v) < 0.3f))
			{
				list.Add(v);
			}
		}
		if (list.Count < 2)
		{
			return null;
		}
		list.Sort();
		float num = list[0];
		float num2 = list.Skip(1).Average();
		float num3 = num2 - num;
		if (!(num3 > 2.5f) || !(num3 < 10f))
		{
			return null;
		}
		return num3;
	}

	public static AracProfili OlcumuUygula(AracProfili p, float? olculenDingil)
	{
		if (olculenDingil.HasValue)
		{
			float valueOrDefault = olculenDingil.GetValueOrDefault();
			if (!(MathF.Abs(valueOrDefault - p.Dingil) < 0.05f))
			{
				AracProfili aracProfili = p.Kopya();
				aracProfili.DonusCapi = p.DonusCapi * valueOrDefault / p.Dingil;
				aracProfili.Dingil = valueOrDefault;
				aracProfili.Kaynak = p.Kaynak + $"; dingil oyundan ölçüldü ({valueOrDefault:0.00} m)";
				return aracProfili;
			}
		}
		return p;
	}
}
