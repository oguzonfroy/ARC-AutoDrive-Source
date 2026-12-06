// ARC: araç modu (TIR / OTOBÜS) ayarları, araç profilleri ve telemetriden algılama. Sürüş hesabı içermez:
// arayüz (ETS2LA.UI) yalnız bu dosyayı alır; eklentiler bunu ve ArcArac.cs'i <Compile Include> ile ayrı ayrı alır.
// Oyuna bağımlı değildir (yalnız System.*); testler arc_driveassist_test içinde.
#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ARC.Arac;

/// <summary>arc.driveassist.json "VehicleMode": 0 otomatik algıla, 1 her zaman tır, 2 her zaman otobüs.</summary>
public enum AracModu { Otomatik = 0, Tir = 1, Otobus = 2 }

/// <summary>
///  Bir otobüsün fiziksel ölçüleri. Uzunluklar metre, kütle kg, dönüş çapı duvardan duvara metre.
///  <see cref="Tahmini"/> true ise değerlerin bir kısmı üreticinin yayımladığı veriden değil tahminden gelir ve
///  <c>%APPDATA%\ETS2LA\arc.otobus_profilleri.json</c> dosyasından düzeltilebilir.
/// </summary>
public sealed class AracProfili
{
    public string Id { get; set; } = "";
    public string Ad { get; set; } = "";
    /// <summary>Oyunun telemetrideki araç kimliği / adında aranan küçük harfli parçalar.</summary>
    public string[] Anahtarlar { get; set; } = Array.Empty<string>();
    public float Uzunluk { get; set; } = 12.5f;
    public float Genislik { get; set; } = 2.55f;
    public float Yukseklik { get; set; } = 3.8f;
    /// <summary>Ön dingilden arka dingil grubunun ortasına (etkin dingil mesafesi).</summary>
    public float Dingil { get; set; } = 6.2f;
    public float OnCikinti { get; set; } = 2.7f;
    public float ArkaCikinti { get; set; } = 3.3f;
    public float DonusCapi { get; set; } = 21.5f;
    public float Kutle { get; set; } = 18000f;
    public bool Tahmini { get; set; } = true;
    /// <summary>Hangi değerlerin doğrulandığını / tahmin edildiğini anlatan kısa not (yalnız bilgi için).</summary>
    public string Kaynak { get; set; } = "";

    public AracProfili Kopya() => (AracProfili)MemberwiseClone();
}

/// <summary>Bilinen otobüsler, kullanıcı profilleri ve telemetriden algılama.</summary>
public static class AracProfilleri
{
    /// <summary>
    ///  Coaches DLC (12 Kasım 2026) otobüsleri. Doğrulanan değerler üretici veri sayfalarından:
    ///  Volvo 9700 DD: uzunluk 13,0–14,8 m, genişlik 2,55 m, dingil 5,36–7,16 m, ön çıkıntı 2,81 m, arka 3,43 m, yükseklik 4,0 m,
    ///  dış ön köşe dönüş yarıçapı 10,04 / 11,89 / 12,49 m (yapılandırmaya göre). MAN Lion's Coach 12,1 m: dingil 6,06 m,
    ///  dönüş çapı 20,88 m; Lion's Coach L 13,9 m: dingil 6,60 m (+1,47 m arka), dönüş çapı 22,26 m. Scania Touring HD:
    ///  uzunluk 12,1 / 13,3 / 13,7 m, genişlik 2,55 m, yükseklik 3,80 m; dingil ve dönüş çapı yayımlanmamış (tahmin).
    ///  Oyundaki sürümün uzunluğu ve kütlesi bilinmiyor; oyun verisinden ölçülen dingil mesafesi profili düzeltir.
    /// </summary>
    public static readonly AracProfili[] Yerlesik =
    {
        new() { Id = "scania_touring", Ad = "Scania Touring HD", Anahtarlar = new[] { "touring" },
            Uzunluk = 12.1f, Genislik = 2.55f, Yukseklik = 3.8f, Dingil = 6.1f, OnCikinti = 2.7f, ArkaCikinti = 3.3f,
            DonusCapi = 21.2f, Kutle = 17500f, Tahmini = true,
            Kaynak = "Uzunluk, genişlik, yükseklik Scania veri sayfası; dingil, çıkıntılar, dönüş çapı ve kütle tahmin" },
        new() { Id = "volvo_9700dd", Ad = "Volvo 9700 DD", Anahtarlar = new[] { "9700", "volvo_dd", "9700dd" },
            Uzunluk = 14.3f, Genislik = 2.55f, Yukseklik = 4.0f, Dingil = 6.7f, OnCikinti = 2.81f, ArkaCikinti = 3.43f,
            DonusCapi = 25.0f, Kutle = 24000f, Tahmini = true,
            Kaynak = "Genişlik, çıkıntılar, yükseklik Volvo veri sayfası; uzunluk ve dingil verilen aralıktan, dönüş çapı 12,49 m yarıçaptan; kütle tahmin" },
        new() { Id = "man_lions_coach", Ad = "MAN Lion's Coach", Anahtarlar = new[] { "lion" },
            Uzunluk = 12.1f, Genislik = 2.55f, Yukseklik = 3.8f, Dingil = 6.06f, OnCikinti = 2.7f, ArkaCikinti = 3.34f,
            DonusCapi = 20.88f, Kutle = 18000f, Tahmini = true,
            Kaynak = "Uzunluk, dingil, dönüş çapı MAN veri sayfası; yükseklik, çıkıntılar ve kütle tahmin" },
        new() { Id = "man_lions_coach_l", Ad = "MAN Lion's Coach L", Anahtarlar = new[] { "lions_coach_l", "lion_s_coach_l", "lion_l" },
            Uzunluk = 13.9f, Genislik = 2.55f, Yukseklik = 3.8f, Dingil = 7.3f, OnCikinti = 2.7f, ArkaCikinti = 3.2f,
            DonusCapi = 22.26f, Kutle = 21000f, Tahmini = true,
            Kaynak = "Uzunluk, dönüş çapı MAN veri sayfası; etkin dingil 6,60 + 1,47/2; yükseklik, çıkıntılar, kütle tahmin" },
    };

    /// <summary>Tanınmayan otobüs (ya da elle seçilen OTOBÜS modu) için 12,5 m'lik genel koç.</summary>
    public static readonly AracProfili Genel = new()
    {
        Id = "genel_otobus", Ad = "Otobüs (genel)", Anahtarlar = new[] { "coach", "bus", "otobus" },
        Uzunluk = 12.5f, Genislik = 2.55f, Yukseklik = 3.8f, Dingil = 6.3f, OnCikinti = 2.7f, ArkaCikinti = 3.4f,
        DonusCapi = 21.5f, Kutle = 18500f, Tahmini = true, Kaynak = "Tipik 12–13 m koç değerleri (tahmin)",
    };

    /// <summary>
    ///  Telemetriden aracın otobüs olup olmadığını ve hangi profile uyduğunu bulur. Önce kimlik ve adda bilinen anahtarlar,
    ///  sonra genel otobüs sözcükleri aranır. Dorse takılıysa tır sayılır. Bulunamazsa null (tır).
    /// </summary>
    public static AracProfili? Bul(IEnumerable<AracProfili> profiller, string? markaId, string? aracId, string? aracAdi, bool dorseVar)
    {
        if (dorseVar) return null;
        // Alanlar "|" ile ayrılır ki bir alanın sonu ile ötekinin başı birleşip yanlış anahtar oluşturmasın.
        string metin = "|" + string.Join("|", new[] { markaId, aracId, aracAdi }.Select(s => (s ?? "").ToLowerInvariant().Replace('\'', '_').Replace(' ', '_'))) + "|";
        // Önce belirli otobüsler, bulunamazsa genel otobüs sözcükleri. Aynı turda en uzun anahtar kazanır ("lions_coach_l" > "lion").
        foreach (bool genel in new[] { false, true })
        {
            AracProfili? en = null;
            int enUzun = 0;
            foreach (var p in profiller)
            {
                if ((p.Id == Genel.Id) != genel) continue;
                foreach (var a in p.Anahtarlar)
                {
                    if (a.Length > enUzun && metin.Contains(a.ToLowerInvariant()))
                    {
                        en = p;
                        enUzun = a.Length;
                    }
                }
            }
            if (en != null) return en;
        }
        return null;
    }

    /// <summary>
    ///  Oyunun verdiği tekerlek konumlarından (araç ekseninde, Z arkaya doğru) etkin dingil mesafesini ölçer: ön dingil ile
    ///  geri kalan dingillerin ortası arası. Ölçülemezse null.
    /// </summary>
    public static float? DingilOlc(IReadOnlyList<Vector3>? tekerlekler, int adet)
    {
        if (tekerlekler == null) return null;
        var z = new List<float>();
        for (int i = 0; i < Math.Min(adet, tekerlekler.Count); i++)
        {
            float v = tekerlekler[i].Z;
            if (!float.IsFinite(v)) continue;
            if (!z.Any(d => MathF.Abs(d - v) < 0.3f)) z.Add(v);
        }
        if (z.Count < 2) return null;
        z.Sort();
        float on = z[0];
        float arka = z.Skip(1).Average();
        float l = arka - on;
        return l is > 2.5f and < 10f ? l : null;
    }

    /// <summary>Ölçülen dingil mesafesini profile uygular (oyundaki gerçek ölçü tahminden önceliklidir).</summary>
    public static AracProfili OlcumuUygula(AracProfili p, float? olculenDingil)
    {
        if (olculenDingil is not float l || MathF.Abs(l - p.Dingil) < 0.05f) return p;
        var k = p.Kopya();
        // Dönüş çapı aynı direksiyon açısında dingil mesafesiyle orantılı büyür.
        k.DonusCapi = p.DonusCapi * l / p.Dingil;
        k.Dingil = l;
        k.Kaynak = p.Kaynak + $"; dingil oyundan ölçüldü ({l:0.00} m)";
        return k;
    }
}

/// <summary>
///  arc.driveassist.json'daki araç modu ve sinyalle şerit değiştirme anahtarı, arc.otobus_profilleri.json'daki profiller.
///  Eklentiler saniyede bir okur (dosya yoksa varsayılan: otomatik algılama, sinyalle şerit değişimi açık).
/// </summary>
public static class AracAyar
{
    static readonly object kilit = new();
    static DateTime sonOkuma = DateTime.MinValue, sonProfilOkuma = DateTime.MinValue;
    static AracModu mod = AracModu.Otomatik;
    static bool sinyalleSerit = true, sollanincaYavasla = true, hizliSollama, yayindaGizle;
    static AracProfili[] profiller = AracProfilleri.Yerlesik.Append(AracProfilleri.Genel).ToArray();

    /// <summary>Test ve araçlar için klasör değiştirilebilir.</summary>
    public static string Klasor { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ETS2LA");

    public static string AyarYolu => Path.Combine(Klasor, "arc.driveassist.json");
    public static string ProfilYolu => Path.Combine(Klasor, "arc.otobus_profilleri.json");

    public static AracModu Mod { get { Yenile(); return mod; } }

    /// <summary>Kullanıcı sinyal kolunu çevirince Auto Drive o yöne şerit değiştirsin mi (Gösterge'deki anahtar).</summary>
    public static bool SinyalleSeritDegistir { get { Yenile(); return sinyalleSerit; } }

    /// <summary>Solundan ya da sağından biri sollarken kısa süre yavaşlansın mı ("YieldWhenOvertaken", varsayılan açık).</summary>
    public static bool SollanincaYavasla { get { Yenile(); return sollanincaYavasla; } }

    /// <summary>Sollama 2. seçenek ("OvertakeQuick", varsayılan kapalı): yavaş aracın arkasında 2 sn kalınca uzaklığa bakmadan sollanır.</summary>
    public static bool HizliSollama { get { Yenile(); return hizliSollama; } }

    /// <summary>
    ///  Yayında gizle ("HideFromStream", varsayılan kapalı): şerit oyunun karesine değil üstteki overlay penceresine çizilir ve o
    ///  pencere ekran yakalamadan dışlanır. Oyunun karesine çizilen şey OBS'in kanca sırasına göre yayına girebiliyordu.
    /// </summary>
    public static bool YayindaGizle { get { Yenile(); return yayindaGizle; } }

    public static IReadOnlyList<AracProfili> Profiller { get { ProfilleriYenile(); return profiller; } }

    /// <summary>Önbelleği bırakır (arayüz yazdıktan hemen sonra yeni değeri okusun).</summary>
    public static void Unut()
    {
        lock (kilit) { sonOkuma = DateTime.MinValue; sonProfilOkuma = DateTime.MinValue; }
    }

    static void Yenile()
    {
        lock (kilit)
        {
            if ((DateTime.UtcNow - sonOkuma).TotalSeconds < 1.0) return;
            sonOkuma = DateTime.UtcNow;
            try
            {
                using var fs = new FileStream(AyarYolu, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                using var d = JsonDocument.Parse(fs);
                var k = d.RootElement;
                mod = k.TryGetProperty("VehicleMode", out var m) && m.TryGetInt32(out int mi) && mi is >= 0 and <= 2 ? (AracModu)mi : AracModu.Otomatik;
                sinyalleSerit = !k.TryGetProperty("SignalLaneChange", out var s) || s.ValueKind != JsonValueKind.False;
                sollanincaYavasla = !k.TryGetProperty("YieldWhenOvertaken", out var y) || y.ValueKind != JsonValueKind.False;
                hizliSollama = k.TryGetProperty("OvertakeQuick", out var h) && h.ValueKind == JsonValueKind.True;
                yayindaGizle = k.TryGetProperty("HideFromStream", out var g) && g.ValueKind == JsonValueKind.True;
            }
            catch (FileNotFoundException) { mod = AracModu.Otomatik; sinyalleSerit = true; sollanincaYavasla = true; hizliSollama = false; yayindaGizle = false; }
            catch (DirectoryNotFoundException) { mod = AracModu.Otomatik; sinyalleSerit = true; sollanincaYavasla = true; hizliSollama = false; yayindaGizle = false; }
            catch { /* yazılırken okunduysa son değer kalır */ }
        }
    }

    static readonly JsonSerializerOptions json = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };

    /// <summary>
    ///  Kullanıcı profilleri: dosyadaki aynı Id yerleşik profili ezer, yeni Id eklenir. Dosya yoksa yerleşiklerle yazılır ki
    ///  kullanıcı tahmini değerleri görüp düzeltebilsin. Bozuk dosyada yerleşikler kullanılır, dosyaya dokunulmaz.
    /// </summary>
    static void ProfilleriYenile()
    {
        lock (kilit)
        {
            if ((DateTime.UtcNow - sonProfilOkuma).TotalSeconds < 5.0) return;
            sonProfilOkuma = DateTime.UtcNow;
            var liste = AracProfilleri.Yerlesik.Select(p => p.Kopya()).Append(AracProfilleri.Genel.Kopya()).ToList();
            try
            {
                if (!File.Exists(ProfilYolu))
                {
                    Directory.CreateDirectory(Klasor);
                    string gecici = ProfilYolu + ".yeni";
                    File.WriteAllText(gecici, JsonSerializer.Serialize(liste, json), new UTF8Encoding(false));
                    File.Move(gecici, ProfilYolu, true);
                }
                else
                {
                    var dosya = JsonSerializer.Deserialize<List<AracProfili>>(File.ReadAllText(ProfilYolu), json);
                    foreach (var p in dosya ?? new List<AracProfili>())
                    {
                        if (string.IsNullOrWhiteSpace(p.Id) || !Gecerli(p)) continue;
                        int i = liste.FindIndex(x => x.Id == p.Id);
                        if (i >= 0) liste[i] = p; else liste.Add(p);
                    }
                }
            }
            catch { }
            profiller = liste.ToArray();
        }
    }

    /// <summary>Elle düzenlenen profilde saçma değerleri eler (0 dingil, 50 m otobüs gibi).</summary>
    public static bool Gecerli(AracProfili p) =>
        p.Uzunluk is >= 6f and <= 25f && p.Genislik is >= 2f and <= 3f && p.Yukseklik is >= 2.5f and <= 4.6f
        && p.Dingil is >= 2.5f and <= 10f && p.Dingil < p.Uzunluk && p.DonusCapi is >= 10f and <= 35f
        && p.OnCikinti is >= 0f and <= 5f && p.ArkaCikinti is >= 0f and <= 6f && p.Kutle is >= 3000f and <= 40000f;

    /// <summary>
    ///  Etkin araç profili: null ise tır algoritması çalışır. OTOBÜS seçiliyse araç tanınmasa da genel otobüs profili döner.
    /// </summary>
    public static AracProfili? Aktif(string? markaId, string? aracId, string? aracAdi, bool dorseVar, IReadOnlyList<Vector3>? tekerlekler, int tekerlekAdedi)
        => Coz(Mod, Profiller, markaId, aracId, aracAdi, dorseVar, tekerlekler, tekerlekAdedi);

    /// <summary>Dosyadan bağımsız karar (testlenebilir).</summary>
    public static AracProfili? Coz(AracModu m, IReadOnlyList<AracProfili> liste, string? markaId, string? aracId, string? aracAdi,
        bool dorseVar, IReadOnlyList<Vector3>? tekerlekler, int tekerlekAdedi)
    {
        if (m == AracModu.Tir) return null;
        var bulunan = AracProfilleri.Bul(liste, markaId, aracId, aracAdi, m == AracModu.Otomatik && dorseVar);
        if (bulunan == null)
        {
            if (m != AracModu.Otobus) return null;
            bulunan = liste.FirstOrDefault(p => p.Id == AracProfilleri.Genel.Id) ?? AracProfilleri.Genel;
        }
        return AracProfilleri.OlcumuUygula(bulunan, AracProfilleri.DingilOlc(tekerlekler, tekerlekAdedi));
    }

    /// <summary>arc.driveassist.json'a tek alan yazar (diğer alanlar korunur). Arayüz kullanır.</summary>
    public static void Yaz(string alan, JsonNode deger)
    {
        lock (kilit)
        {
            try
            {
                Directory.CreateDirectory(Klasor);
                JsonObject o;
                try { o = JsonNode.Parse(File.ReadAllText(AyarYolu)) as JsonObject ?? new JsonObject(); }
                catch (FileNotFoundException) { o = new JsonObject(); }
                o[alan] = deger;
                string gecici = AyarYolu + ".arac";
                File.WriteAllText(gecici, o.ToJsonString(new JsonSerializerOptions { WriteIndented = true }), new UTF8Encoding(false));
                File.Move(gecici, AyarYolu, true);
            }
            catch { }
            sonOkuma = DateTime.MinValue;
        }
    }
}
