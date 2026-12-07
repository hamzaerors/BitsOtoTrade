namespace BitsOtoTrade.Ui.Servisler;

/// <summary>API strateji kodlarının ekran adları (PRJ-0004 T27).</summary>
public static class StratejiAdlari
{
    public static string Ufuk(string? kod) => kod switch { "haftalik" => "Haftalık trend", "aylik" => "Aylık trend", _ => "Gün içi" };
    public static string Profil(string? kod) => kod == "klasik" ? "Klasik" : "Geliştirilmiş";
    public static string Ozet(string? ufuk, string? profil) => $"{Profil(profil)} · {Ufuk(ufuk)}";

    /// <summary>Seçimin kısa açıklaması (formun altında).</summary>
    public static string Aciklama(string? ufuk, string? profil) =>
        (profil == "klasik"
            ? "Klasik: her SAT uyarısında pozisyon kapanır, ek filtre yok. "
            : "Geliştirilmiş: alım yalnız günün ortalama fiyatı (VWAP) üstünde; SAT uyarısı tek başına çıkış yaptırmaz; 2R kârda yarısı satılır, kalan 3 ATR iz süren stopla izlenir; gün %0,5 kâra ulaşınca yeni alım yapılmaz, kâr yarısına düşerse gün kapanır. ")
        + (ufuk switch
        {
            "haftalik" => "Haftalık: alım yalnız haftalık trend yukarıyken (kapanmış haftalık mumlar, EMA 10/30).",
            "aylik" => "Aylık: alım yalnız aylık trend yukarıyken (kapanmış aylık mumlar, EMA 6/12).",
            _ => "Gün içi: 5 dk sinyal, 1 saat ve günlük trend SAT yönünde değilse alım.",
        })
        + " Risk kuralları (R-01–R-15) her seçimde aynıdır; pozisyonlar gün içinde kapanır.";
}
