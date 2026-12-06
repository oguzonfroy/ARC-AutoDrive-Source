using System;

namespace ARC.Arac;

public sealed class AracProfili
{
	public string Id { get; set; } = "";

	public string Ad { get; set; } = "";

	public string[] Anahtarlar { get; set; } = Array.Empty<string>();

	public float Uzunluk { get; set; } = 12.5f;

	public float Genislik { get; set; } = 2.55f;

	public float Yukseklik { get; set; } = 3.8f;

	public float Dingil { get; set; } = 6.2f;

	public float OnCikinti { get; set; } = 2.7f;

	public float ArkaCikinti { get; set; } = 3.3f;

	public float DonusCapi { get; set; } = 21.5f;

	public float Kutle { get; set; } = 18000f;

	public bool Tahmini { get; set; } = true;

	public string Kaynak { get; set; } = "";

	public AracProfili Kopya()
	{
		return (AracProfili)MemberwiseClone();
	}
}
