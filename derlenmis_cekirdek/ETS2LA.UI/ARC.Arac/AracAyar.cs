using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ARC.Arac;

public static class AracAyar
{
	private static readonly object kilit = new object();

	private static DateTime sonOkuma = DateTime.MinValue;

	private static DateTime sonProfilOkuma = DateTime.MinValue;

	private static AracModu mod = AracModu.Otomatik;

	private static bool sinyalleSerit = true;

	private static bool sollanincaYavasla = true;

	private static bool hizliSollama;

	private static bool yayindaGizle;

	private static AracProfili[] profiller = AracProfilleri.Yerlesik.Append(AracProfilleri.Genel).ToArray();

	private static readonly JsonSerializerOptions json = new JsonSerializerOptions
	{
		WriteIndented = true,
		PropertyNameCaseInsensitive = true
	};

	public static string Klasor { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ETS2LA");

	public static string AyarYolu => Path.Combine(Klasor, "arc.driveassist.json");

	public static string ProfilYolu => Path.Combine(Klasor, "arc.otobus_profilleri.json");

	public static AracModu Mod
	{
		get
		{
			Yenile();
			return mod;
		}
	}

	public static bool SinyalleSeritDegistir
	{
		get
		{
			Yenile();
			return sinyalleSerit;
		}
	}

	public static bool SollanincaYavasla
	{
		get
		{
			Yenile();
			return sollanincaYavasla;
		}
	}

	public static bool HizliSollama
	{
		get
		{
			Yenile();
			return hizliSollama;
		}
	}

	public static bool YayindaGizle
	{
		get
		{
			Yenile();
			return yayindaGizle;
		}
	}

	public static IReadOnlyList<AracProfili> Profiller
	{
		get
		{
			ProfilleriYenile();
			return profiller;
		}
	}

	public static void Unut()
	{
		lock (kilit)
		{
			sonOkuma = DateTime.MinValue;
			sonProfilOkuma = DateTime.MinValue;
		}
	}

	private static void Yenile()
	{
		lock (kilit)
		{
			if ((DateTime.UtcNow - sonOkuma).TotalSeconds < 1.0)
			{
				return;
			}
			sonOkuma = DateTime.UtcNow;
			try
			{
				using FileStream utf8Json = new FileStream(AyarYolu, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
				using JsonDocument jsonDocument = JsonDocument.Parse((Stream)utf8Json, default(JsonDocumentOptions));
				JsonElement rootElement = jsonDocument.RootElement;
				mod = ((rootElement.TryGetProperty("VehicleMode", out var value) && value.TryGetInt32(out var value2) && value2 >= 0 && value2 <= 2) ? ((AracModu)value2) : AracModu.Otomatik);
				sinyalleSerit = !rootElement.TryGetProperty("SignalLaneChange", out var value3) || value3.ValueKind != JsonValueKind.False;
				sollanincaYavasla = !rootElement.TryGetProperty("YieldWhenOvertaken", out var value4) || value4.ValueKind != JsonValueKind.False;
				hizliSollama = rootElement.TryGetProperty("OvertakeQuick", out var value5) && value5.ValueKind == JsonValueKind.True;
				yayindaGizle = rootElement.TryGetProperty("HideFromStream", out var value6) && value6.ValueKind == JsonValueKind.True;
			}
			catch (FileNotFoundException)
			{
				mod = AracModu.Otomatik;
				sinyalleSerit = true;
				sollanincaYavasla = true;
				hizliSollama = false;
				yayindaGizle = false;
			}
			catch (DirectoryNotFoundException)
			{
				mod = AracModu.Otomatik;
				sinyalleSerit = true;
				sollanincaYavasla = true;
				hizliSollama = false;
				yayindaGizle = false;
			}
			catch
			{
			}
		}
	}

	private static void ProfilleriYenile()
	{
		lock (kilit)
		{
			if ((DateTime.UtcNow - sonProfilOkuma).TotalSeconds < 5.0)
			{
				return;
			}
			sonProfilOkuma = DateTime.UtcNow;
			List<AracProfili> list = AracProfilleri.Yerlesik.Select((AracProfili aracProfili) => aracProfili.Kopya()).Append(AracProfilleri.Genel.Kopya()).ToList();
			try
			{
				if (!File.Exists(ProfilYolu))
				{
					Directory.CreateDirectory(Klasor);
					string text = ProfilYolu + ".yeni";
					File.WriteAllText(text, JsonSerializer.Serialize(list, json), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
					File.Move(text, ProfilYolu, overwrite: true);
				}
				else
				{
					List<AracProfili> list2 = JsonSerializer.Deserialize<List<AracProfili>>(File.ReadAllText(ProfilYolu), json);
					foreach (AracProfili p in list2 ?? new List<AracProfili>())
					{
						if (!string.IsNullOrWhiteSpace(p.Id) && Gecerli(p))
						{
							int num = list.FindIndex((AracProfili x) => x.Id == p.Id);
							if (num >= 0)
							{
								list[num] = p;
							}
							else
							{
								list.Add(p);
							}
						}
					}
				}
			}
			catch
			{
			}
			profiller = list.ToArray();
		}
	}

	public static bool Gecerli(AracProfili p)
	{
		float uzunluk = p.Uzunluk;
		if (uzunluk >= 6f && uzunluk <= 25f)
		{
			uzunluk = p.Genislik;
			if (uzunluk >= 2f && uzunluk <= 3f)
			{
				uzunluk = p.Yukseklik;
				if (uzunluk >= 2.5f && uzunluk <= 4.6f)
				{
					uzunluk = p.Dingil;
					if (uzunluk >= 2.5f && uzunluk <= 10f && p.Dingil < p.Uzunluk)
					{
						uzunluk = p.DonusCapi;
						if (uzunluk >= 10f && uzunluk <= 35f)
						{
							uzunluk = p.OnCikinti;
							if (uzunluk >= 0f && uzunluk <= 5f)
							{
								uzunluk = p.ArkaCikinti;
								if (uzunluk >= 0f && uzunluk <= 6f)
								{
									uzunluk = p.Kutle;
									if (uzunluk >= 3000f)
									{
										return uzunluk <= 40000f;
									}
									return false;
								}
							}
						}
					}
				}
			}
		}
		return false;
	}

	public static AracProfili? Aktif(string? markaId, string? aracId, string? aracAdi, bool dorseVar, IReadOnlyList<Vector3>? tekerlekler, int tekerlekAdedi)
	{
		return Coz(Mod, Profiller, markaId, aracId, aracAdi, dorseVar, tekerlekler, tekerlekAdedi);
	}

	public static AracProfili? Coz(AracModu m, IReadOnlyList<AracProfili> liste, string? markaId, string? aracId, string? aracAdi, bool dorseVar, IReadOnlyList<Vector3>? tekerlekler, int tekerlekAdedi)
	{
		if (m == AracModu.Tir)
		{
			return null;
		}
		AracProfili aracProfili = AracProfilleri.Bul(liste, markaId, aracId, aracAdi, (m == AracModu.Otomatik) & dorseVar);
		if (aracProfili == null)
		{
			if (m != AracModu.Otobus)
			{
				return null;
			}
			aracProfili = liste.FirstOrDefault((AracProfili p) => p.Id == AracProfilleri.Genel.Id) ?? AracProfilleri.Genel;
		}
		return AracProfilleri.OlcumuUygula(aracProfili, AracProfilleri.DingilOlc(tekerlekler, tekerlekAdedi));
	}

	public static void Yaz(string alan, JsonNode deger)
	{
		lock (kilit)
		{
			try
			{
				Directory.CreateDirectory(Klasor);
				JsonObject jsonObject;
				try
				{
					jsonObject = (JsonNode.Parse(File.ReadAllText(AyarYolu)) as JsonObject) ?? new JsonObject();
				}
				catch (FileNotFoundException)
				{
					jsonObject = new JsonObject();
				}
				jsonObject[alan] = deger;
				string text = AyarYolu + ".arac";
				File.WriteAllText(text, jsonObject.ToJsonString(new JsonSerializerOptions
				{
					WriteIndented = true
				}), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
				File.Move(text, AyarYolu, overwrite: true);
			}
			catch
			{
			}
			sonOkuma = DateTime.MinValue;
		}
	}
}
