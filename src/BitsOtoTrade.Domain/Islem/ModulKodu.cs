using System.Globalization;

namespace BitsOtoTrade.Domain.Islem;

/// <summary>
/// Modül seçiminin kısa metin biçimi (T33): veritabanı, API ve ekran aynı kodu kullanır. Örnek:
/// <c>rejim;adx=20;goreceli;hacim=2;fren=3;maliyet=0.25;onay=2</c>. Yazılmayan modül kapalıdır; boş metin hepsi kapalı demektir.
/// </summary>
public static class ModulKodu
{
    public const int EnCokUzunluk = 120;

    public static string Yaz(ModulAyarlari m)
    {
        static string S(decimal d) => d.ToString("0.##", CultureInfo.InvariantCulture);
        return string.Join(';', new[]
        {
            m.RejimFiltresi ? "rejim" : null,
            m.TrendGucu ? $"adx={S(m.EnAzAdx)}" : null,
            m.GoreceliGuc ? "goreceli" : null,
            m.OlaganDisiHacim ? $"hacim={S(m.HacimKati)}" : null,
            m.ZararFreni ? string.Create(CultureInfo.InvariantCulture, $"fren={m.EnCokArdisikZarar}") : null,
            m.MaliyetFiltresi ? $"maliyet={S(m.EnCokMaliyetR)}" : null,
            m.Koordinasyon == KoordinasyonKurali.Oylama && m.AcikVar ? string.Create(CultureInfo.InvariantCulture, $"onay={m.EnAzOnay}") : null,
        }.OfType<string>());
    }

    /// <summary>Metni çözer; geçersizse ayar null ve açıklama dolu.</summary>
    public static (ModulAyarlari? Ayar, string? Hata) Coz(string? metin)
    {
        var m = ModulAyarlari.Kapali;
        if (metin?.Length > EnCokUzunluk) return (null, "Modül seçimi çok uzun.");
        var gorulen = new HashSet<string>();
        foreach (var parca in (metin ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var esit = parca.IndexOf('=');
            var ad = esit < 0 ? parca : parca[..esit];
            var degerMetni = esit < 0 ? null : parca[(esit + 1)..];
            decimal deger = 0;
            if (degerMetni is not null && !decimal.TryParse(degerMetni, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out deger))
                return (null, $"Modül değeri okunamadı: {ad}.");
            if (!gorulen.Add(ad)) return (null, $"Modül iki kez yazılmış: {ad}.");
            var tam = deger == decimal.Truncate(deger) && deger <= 100 ? (int)deger : -1;
            ModulAyarlari? yeni = (ad, degerMetni is not null) switch
            {
                ("rejim", false) => m with { RejimFiltresi = true },
                ("goreceli", false) => m with { GoreceliGuc = true },
                ("adx", true) => m with { TrendGucu = true, EnAzAdx = deger },
                ("hacim", true) => m with { OlaganDisiHacim = true, HacimKati = deger },
                ("fren", true) => m with { ZararFreni = true, EnCokArdisikZarar = tam },
                ("maliyet", true) => m with { MaliyetFiltresi = true, EnCokMaliyetR = deger },
                ("onay", true) => m with { Koordinasyon = KoordinasyonKurali.Oylama, EnAzOnay = tam },
                _ => null,
            };
            if (yeni is null) return (null, $"Bilinmeyen modül: {ad}.");
            m = yeni;
        }
        if (m.Koordinasyon == KoordinasyonKurali.Oylama && m.OySayisi == 0) return (null, "Oylama için oy veren en az bir modül açık olmalı.");
        return m.Dogrula() is { } hata ? (null, hata) : (m, null);
    }
}
