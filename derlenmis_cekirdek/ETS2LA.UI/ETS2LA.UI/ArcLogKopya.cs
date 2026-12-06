using System;
using System.Text.RegularExpressions;

namespace ETS2LA.UI;

public static class ArcLogKopya
{
	public const int EnFazla = 150000;

	public static string Hazirla(string log, string kullaniciKlasoru, string kullaniciAdi, DateTime zaman)
	{
		if (log == null)
		{
			log = string.Empty;
		}
		bool flag = log.Length > 150000;
		if (flag)
		{
			log = log.Substring(log.Length - 150000);
			int num = log.IndexOf('\n');
			if (num >= 0)
			{
				log = log.Substring(num + 1);
			}
		}
		if (!string.IsNullOrEmpty(kullaniciKlasoru))
		{
			log = log.Replace(kullaniciKlasoru, "~", StringComparison.OrdinalIgnoreCase);
		}
		log = Regex.Replace(log, "(?i)([A-Z]:[\\\\/]+Users[\\\\/]+)[^\\\\/\\r\\n\"']+", "$1<user>");
		if (kullaniciAdi != null && kullaniciAdi.Length >= 3)
		{
			log = Regex.Replace(log, "(?<![\\w])" + Regex.Escape(kullaniciAdi) + "(?![\\w])", "<user>", RegexOptions.IgnoreCase);
		}
		return $"ARC ETS2 Auto Drive log | {zaman:yyyy-MM-dd HH:mm:ss}{(flag ? " | yalnız son kısım" : "")}\n" + log;
	}
}
