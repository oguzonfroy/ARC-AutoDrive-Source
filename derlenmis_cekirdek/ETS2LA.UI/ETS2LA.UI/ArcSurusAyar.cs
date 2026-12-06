using System;
using System.IO;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using ETS2LA.Backend.Events;

namespace ETS2LA.UI;

public static class ArcSurusAyar
{
	public const string Uyari = "Bu özellik yardımcı bir araçtır ve tırın işaretli konumda her zaman tam olarak durmasını GARANTİ ETMEZ. Trafik, rota değişikliği, oyun verisindeki gecikme veya yol yapısı nedeniyle tır erken durabilir, geç durabilir ya da hedefi geçebilir. Bu özelliği kullanırken oluşabilecek kaza, hasar, ceza, teslimat kaybı ve TruckersMP dahil her türlü hesap yaptırımı tamamen kullanıcının sorumluluğundadır; ARC Studio sorumlu tutulamaz. Sürüş boyunca kontrol sende kalır, gerektiğinde hemen müdahale etmelisin.";

	private static readonly object Kilit = new object();

	private static bool dinleniyor;

	private static string Yol => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ETS2LA", "arc.driveassist.json");

	public static float Hassasiyet
	{
		get
		{
			try
			{
				return Math.Clamp(Oku()["SteeringGain"]?.GetValue<float>() ?? 1f, 0.4f, 2.5f);
			}
			catch
			{
				return 1f;
			}
		}
		set
		{
			Yaz((JsonObject o) =>
			{
				o["SteeringGain"] = Math.Clamp(value, 0.4f, 2.5f);
			});
		}
	}

	public static int DireksiyonModu
	{
		get
		{
			try
			{
				return Math.Clamp(Oku()["Wheel"]?.GetValue<int>() ?? 0, 0, 2);
			}
			catch
			{
				return 0;
			}
		}
		set
		{
			Yaz((JsonObject o) =>
			{
				o["Wheel"] = Math.Clamp(value, 0, 2);
			});
		}
	}

	public static bool HedefteDur
	{
		get
		{
			try
			{
				return Oku()["StopAtMarker"]?.GetValue<bool>() ?? false;
			}
			catch
			{
				return false;
			}
		}
		set
		{
			Yaz((JsonObject o) =>
			{
				o["StopAtMarker"] = value;
			});
		}
	}

	public static float Pay
	{
		get
		{
			try
			{
				return Math.Clamp(Oku()["StopMargin"]?.GetValue<float>() ?? 6f, 2f, 40f);
			}
			catch
			{
				return 6f;
			}
		}
		set
		{
			Yaz((JsonObject o) =>
			{
				o["StopMargin"] = Math.Clamp(value, 2f, 40f);
			});
		}
	}

	public static string Durum { get; private set; } = "Sürüş başlayınca devreye girer";

	public static bool MudahaleDireksiyon
	{
		get
		{
			try
			{
				return Oku()["TakeoverWheel"]?.GetValue<bool>() ?? true;
			}
			catch
			{
				return true;
			}
		}
		set
		{
			Yaz((JsonObject o) =>
			{
				o["TakeoverWheel"] = value;
			});
		}
	}

	public static bool MudahalePedal
	{
		get
		{
			try
			{
				return Oku()["TakeoverPedal"]?.GetValue<bool>() ?? true;
			}
			catch
			{
				return true;
			}
		}
		set
		{
			Yaz((JsonObject o) =>
			{
				o["TakeoverPedal"] = value;
			});
		}
	}

	public static float MudahaleEsik
	{
		get
		{
			try
			{
				return Math.Clamp(Oku()["TakeoverPercent"]?.GetValue<float>() ?? 8f, 2f, 40f);
			}
			catch
			{
				return 8f;
			}
		}
		set
		{
			Yaz((JsonObject o) =>
			{
				o["TakeoverPercent"] = Math.Clamp(value, 2f, 40f);
			});
		}
	}

	public static bool TelefonAcilsin
	{
		get
		{
			try
			{
				return Oku()["PhoneOn"]?.GetValue<bool>() ?? true;
			}
			catch
			{
				return true;
			}
		}
		set
		{
			Yaz((JsonObject o) =>
			{
				o["PhoneOn"] = value;
			});
		}
	}

	public static string DireksiyonAdi { get; private set; } = "";

	public static string ServisDurumu { get; private set; } = "";

	public static bool OtoYakit
	{
		get
		{
			return OkuBool("AutoFuel", vars: false);
		}
		set
		{
			Yaz((JsonObject o) =>
			{
				o["AutoFuel"] = value;
			});
		}
	}

	public static bool OtoMola
	{
		get
		{
			return OkuBool("AutoRest", vars: false);
		}
		set
		{
			Yaz((JsonObject o) =>
			{
				o["AutoRest"] = value;
			});
		}
	}

	public static float YakitYuzde
	{
		get
		{
			return OkuSayi("FuelPercent", 15f, 5f, 50f);
		}
		set
		{
			Yaz((JsonObject o) =>
			{
				o["FuelPercent"] = Math.Clamp(value, 5f, 50f);
			});
		}
	}

	public static float MolaDakika
	{
		get
		{
			return OkuSayi("RestMinutes", 60f, 30f, 240f);
		}
		set
		{
			Yaz((JsonObject o) =>
			{
				o["RestMinutes"] = (int)Math.Clamp(value, 30f, 240f);
			});
		}
	}

	public static bool DurumCubugu
	{
		get
		{
			return OkuBool("StatusBar", vars: false);
		}
		set
		{
			Yaz((JsonObject o) =>
			{
				o["StatusBar"] = value;
			});
		}
	}

	public static int DurumCubuguKenar
	{
		get
		{
			return (int)OkuSayi("StatusBarEdge", 0f, 0f, 3f);
		}
		set
		{
			Yaz((JsonObject o) =>
			{
				o["StatusBarEdge"] = Math.Clamp(value, 0, 3);
			});
		}
	}

	private static T Al<T>(string ad, T varsayilan)
	{
		try
		{
			JsonNode jsonNode = Oku()[ad];
			return (jsonNode == null) ? varsayilan : jsonNode.GetValue<T>();
		}
		catch
		{
			return varsayilan;
		}
	}

	private static JsonObject Oku()
	{
		return OkuKesin() ?? new JsonObject();
	}

	private static JsonObject? OkuKesin()
	{
		for (int i = 0; i < 3; i++)
		{
			try
			{
				if (!File.Exists(Yol))
				{
					return new JsonObject();
				}
				using FileStream stream = new FileStream(Yol, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
				using StreamReader streamReader = new StreamReader(stream, Encoding.UTF8);
				return JsonNode.Parse(streamReader.ReadToEnd()) as JsonObject;
			}
			catch (FileNotFoundException)
			{
				return new JsonObject();
			}
			catch (Exception)
			{
				Thread.Sleep(20);
			}
		}
		return null;
	}

	private static void Yaz(Action<JsonObject> degistir)
	{
		lock (Kilit)
		{
			JsonObject jsonObject = OkuKesin();
			if (jsonObject == null)
			{
				return;
			}
			try
			{
				degistir(jsonObject);
				string text = Yol + ".ui";
				File.WriteAllText(text, jsonObject.ToJsonString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
				int num = 0;
				while (true)
				{
					try
					{
						File.Move(text, Yol, overwrite: true);
						break;
					}
					catch (IOException) when (num < 3)
					{
						Thread.Sleep(20);
					}
					num++;
				}
			}
			catch
			{
			}
		}
	}

	private static bool OkuBool(string ad, bool vars)
	{
		try
		{
			return Oku()[ad]?.GetValue<bool>() ?? vars;
		}
		catch
		{
			return vars;
		}
	}

	private static float OkuSayi(string ad, float vars, float en, float cok)
	{
		try
		{
			return Math.Clamp(Oku()[ad]?.GetValue<float>() ?? vars, en, cok);
		}
		catch
		{
			return vars;
		}
	}

	public static void DurumDinle()
	{
		if (!dinleniyor)
		{
			dinleniyor = true;
			Events.Current.Subscribe("ARC.DriveAssist.ServiceStatus", (string d) =>
			{
				ServisDurumu = d;
			});
			Events.Current.Subscribe("ARC.DriveAssist.Status", (string d) =>
			{
				Durum = d;
			});
			Events.Current.Subscribe("ARC.DriveAssist.Wheel", (string d) =>
			{
				DireksiyonAdi = d;
			});
		}
	}

	public static void HedefteDurKabul()
	{
		Yaz((JsonObject o) =>
		{
			o["StopAccepted"] = true;
			o["StopAtMarker"] = true;
		});
	}
}
