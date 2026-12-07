using Microsoft.Extensions.Configuration;
using Npgsql;

namespace BitsOtoTrade.Infrastructure.Isletim;

/// <summary>
/// Başlangıç ayar doğrulaması (PRJ-0004 T12): hatalı ayarla servis açılmaz; neyin yanlış olduğu Türkçe ve tek seferde söylenir.
/// Ayar değerleri (parola, anahtar) hata metnine yazılmaz.
/// </summary>
public static class BaslangicDenetimi
{
    public enum Bilesen { Api, Worker }

    /// <summary>
    /// Bilinen veri kaynakları: "yapay" (yazılım testi) ve "yahoo" (ücretsiz, ~15 dk gecikmeli; yalnız test ve Demo, T25).
    /// Aracı kurum verisi eklendiğinde buraya eklenir (Q-001, PRJ-0005).
    /// </summary>
    public static readonly IReadOnlyList<string> VeriKaynaklari = ["yapay", "yahoo"];

    private static readonly string[] Pazarlar = ["YildizPazar", "AnaPazar", "AltPazar", "YakinIzlemePazari", "PiyasaOncesiIslemPlatformu"];

    public static IReadOnlyList<string> Hatalar(IConfiguration ayar, Bilesen bilesen, bool gelistirme)
    {
        var h = new List<string>();
        var baglanti = ayar.GetConnectionString("BitsOto");
        if (string.IsNullOrWhiteSpace(baglanti))
        {
            // API geliştirmede veritabanısız açılabilir (yalnız sağlık ucu); Worker ve üretimde API veritabanı ister.
            if (bilesen == Bilesen.Worker || !gelistirme) h.Add("ConnectionStrings:BitsOto tanımlı değil.");
        }
        else
        {
            try
            {
                var b = new NpgsqlConnectionStringBuilder(baglanti);
                // Kırmızı çizgi 4: uygulama tablo sahibi ya da yöneticiyle bağlanmaz (RLS sahibe de zorunlu olsa da en az yetki).
                if (b.Username is "bitsoto_sahip" or "postgres")
                    h.Add($"ConnectionStrings:BitsOto '{b.Username}' kullanıcısıyla bağlanıyor; uygulama yalnız bitsoto_uygulama ile bağlanır.");
                if (string.IsNullOrWhiteSpace(b.Host)) h.Add("ConnectionStrings:BitsOto içinde Host yok.");
            }
            catch (ArgumentException) { h.Add("ConnectionStrings:BitsOto biçimi geçersiz."); }
        }

        var kaynak = ayar["Veri:Kaynak"] ?? "yapay";
        if (!VeriKaynaklari.Contains(kaynak)) h.Add($"Veri:Kaynak '{kaynak}' bilinmiyor (geçerli: {string.Join(", ", VeriKaynaklari)}).");
        if (kaynak == "yahoo")
        {
            Aralik(ayar, "Veri:Yahoo:YoklamaSaniye", 15, 600, h);
            foreach (var p in ayar.GetSection("Veri:Yahoo:Pazarlar").GetChildren())
                if (!Pazarlar.Contains(p.Value, StringComparer.OrdinalIgnoreCase))
                    h.Add($"Veri:Yahoo:Pazarlar:{p.Key} '{p.Value}' geçerli bir pazar değil ({string.Join(", ", Pazarlar)}).");
        }

        // Bağlayıcı kültüre göre "29.10.2026"yı da kabul edebilir; gün/ay karışmasın diye biçim katı denetlenir.
        foreach (var bolum in new[] { "Seans:Tatiller", "Seans:YarimGunler" })
            if (ayar.GetSection(bolum).GetChildren().Any(c => !DateOnly.TryParseExact(c.Value, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out _)))
                h.Add($"{bolum} yalnız yyyy-MM-dd tarihlerden oluşmalı.");

        Aralik(ayar, "Gunluk:SaklamaGun", 1, 3650, h);
        if (bilesen == Bilesen.Api)
        {
            Aralik(ayar, "Guvenlik:GirisSiniri", 1, 1000, h);
            if (!gelistirme && !ayar.GetValue("Guvenlik:IkiAdimZorunlu", true))
                h.Add("Guvenlik:IkiAdimZorunlu yalnız geliştirme ortamında kapatılabilir.");
            if (!gelistirme && !string.IsNullOrEmpty(ayar["Gelistirme:TestKullanicisi:EPosta"]))
                h.Add("Gelistirme:TestKullanicisi yalnız geliştirme ortamında kullanılabilir.");
            if (ayar["Kurulum:Anahtar"] is { Length: > 0 and < 16 })
                h.Add("Kurulum:Anahtar en az 16 karakter olmalı (rastgele üretin; işiniz bitince silin).");
            foreach (var v in ayar.GetSection("Guvenlik:GuvenilenVekiller").Get<string[]>() ?? [])
                if (!System.Net.IPNetwork.TryParse(v.Contains('/') ? v : v + (v.Contains(':') ? "/128" : "/32"), out _))
                    h.Add($"Guvenlik:GuvenilenVekiller '{v}' geçerli bir IP ya da ağ değil (ör. 172.30.70.0/24).");
            foreach (var k in ayar.GetSection("Guvenlik:IzinliKaynaklar").Get<string[]>() ?? [])
                if (!Uri.TryCreate(k, UriKind.Absolute, out var u) || u.Scheme is not ("http" or "https") || u.AbsolutePath != "/")
                    h.Add($"Guvenlik:IzinliKaynaklar '{k}' geçerli bir köken değil (ör. https://ornek.com, yol olmadan).");
        }
        else
        {
            Aralik(ayar, "Bakim:BesDakikalikSaklamaAy", 1, 120, h);
            Aralik(ayar, "Alarm:TekrarDakika", 5, 1440, h);
            Aralik(ayar, "Metrik:OzetDakika", 1, 1440, h);
            if (ayar["Bakim:Saat"] is { } saat && !TimeOnly.TryParse(saat, out _)) h.Add("Bakim:Saat SS:dd biçiminde olmalı.");
            if (!string.IsNullOrEmpty(ayar["Smtp:Sunucu"]))
            {
                Aralik(ayar, "Smtp:Port", 1, 65535, h);
                if (ayar["Smtp:Gonderen"] is { } g && !System.Net.Mail.MailAddress.TryCreate(g, out _)) h.Add("Smtp:Gonderen geçerli bir e-posta adresi değil.");
            }
            if (!string.IsNullOrEmpty(ayar["Bildirim:VapidOzel"]) && ayar["Bildirim:Iletisim"] is { } i && !(i.StartsWith("mailto:", StringComparison.Ordinal) || i.StartsWith("https://", StringComparison.Ordinal)))
                h.Add("Bildirim:Iletisim mailto: ya da https:// ile başlamalı.");
        }
        return h;
    }

    /// <summary>Hata varsa servisi açmaz.</summary>
    public static void Dogrula(IConfiguration ayar, Bilesen bilesen, bool gelistirme)
    {
        var h = Hatalar(ayar, bilesen, gelistirme);
        if (h.Count > 0) throw new InvalidOperationException($"Ayarlar hatalı, {bilesen} başlatılmadı:\n - " + string.Join("\n - ", h));
    }

    private static void Aralik(IConfiguration ayar, string anahtar, int enAz, int enCok, List<string> h)
    {
        if (ayar[anahtar] is not { } metin) return;
        if (!int.TryParse(metin, out var d) || d < enAz || d > enCok) h.Add($"{anahtar} {enAz}–{enCok} arasında tam sayı olmalı.");
    }
}
