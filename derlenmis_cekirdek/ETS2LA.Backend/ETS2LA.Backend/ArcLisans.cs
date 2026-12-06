using System;

namespace ETS2LA.Backend;

public static class ArcLisans
{
	private static volatile bool _kilitli;

	public static bool Kilitli => _kilitli;

	public static string? Sebep { get; private set; }

	public static string Mesaj
	{
		get
		{
			string sebep = Sebep;
			if (!(sebep == "invalid"))
			{
				if (sebep == "offline")
				{
					return "Lisans sunucusuna uzun süredir ulaşılamıyor. İnternet bağlantını kontrol et; bağlantı gelince kilit kendiliğinden açılır.";
				}
				return "Lisans süreniz doldu, devam etmek için lisansınızı yenileyin.";
			}
			return "Lisansınız bu bilgisayarda artık geçerli değil. Devam etmek için lisansınızı yenileyin.";
		}
	}

	public static event Action? Degisti;

	public static void Ayarla(bool kilitli, string? sebep)
	{
		if (_kilitli != kilitli || !(Sebep == sebep))
		{
			Sebep = sebep;
			_kilitli = kilitli;
			Degisti?.Invoke();
		}
	}

	public static string? Karar(long simdi, long? bitis, string? sunucuSebebi, long sonDogrulama, long cevrimdisiMs)
	{
		if (bitis.HasValue)
		{
			long valueOrDefault = bitis.GetValueOrDefault();
			if (simdi >= valueOrDefault)
			{
				return sunucuSebebi ?? "expired";
			}
		}
		if (simdi - sonDogrulama <= cevrimdisiMs)
		{
			return null;
		}
		return "offline";
	}
}
