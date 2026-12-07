namespace BitsOtoTrade.Domain.Islem;

/// <summary>
/// Alımın yön filtresi hangi vadeye bakar (PRJ-0004 T27). Pozisyon her durumda gün içinde açılıp kapanır (gece pozisyon yok);
/// ufuk yalnız hangi trende karşı alım yapılmayacağını belirler.
/// </summary>
public enum AnalizUfku
{
    /// <summary>Günün mumları ve formasyonları: 5 dk sinyal, 1 saat ve günlük trend SAT yönünde değilse alım.</summary>
    GunIci,

    /// <summary>Gün içine ek olarak haftalık trend yukarı olmalı (kapanmış haftalık mumlar).</summary>
    Haftalik,

    /// <summary>Gün içine ek olarak aylık trend yukarı olmalı (kapanmış aylık mumlar).</summary>
    Aylik,
}

/// <summary>Açık pozisyonda ters (SAT) 5 dakikalık sinyal gelince ne yapılır.</summary>
public enum TersSinyalCikisi
{
    /// <summary>Her SAT uyarısında pozisyon kapanır (T27 öncesi davranış).</summary>
    Her,

    /// <summary>Yalnız güçlü SAT uyarısında (puan ≥ güçlü eşiği) ya da kapanış gün içi ortalama fiyatın (VWAP) altındaysa.</summary>
    GucluYaDaVwapAlti,

    /// <summary>SAT uyarısı çıkış yaptırmaz; stop, iz süren stop, hedef ve gün sonu çalışır.</summary>
    Kapali,
}

/// <summary>
/// Strateji (sinyal ve çıkış) ayarları, PRJ-0004 T27. Risk kurallarından (R-01–R-15, <see cref="RiskAyarlari"/>) ayrıdır ve
/// onları GEVŞETMEZ: buradaki her seçenek ya alımı ek bir koşula bağlar ya da çıkışı/stopu yalnız sıkılaştırır.
/// <see cref="Klasik"/> T27 öncesi davranıştır; <see cref="Varsayilan"/> gerçek veriyle yapılan karşılaştırmadan sonra seçilen ayardır.
/// </summary>
public sealed record StratejiAyarlari
{
    public AnalizUfku Ufuk { get; init; } = AnalizUfku.GunIci;

    /// <summary>Alım için en düşük uyarı puanı (uyarı eşiği 60; bunun altına inilemez).</summary>
    public decimal EnAzAlimPuani { get; init; } = 60m;

    /// <summary>Alım yalnız kapanış günün ortalama fiyatının (VWAP) üstündeyse.</summary>
    public bool VwapFiltresi { get; init; }

    public TersSinyalCikisi TersSinyal { get; init; } = TersSinyalCikisi.Her;

    /// <summary>
    /// Kâr bu kadar R olunca pozisyonun yarısı satılır (R = giriş − ilk stop); null ise kapalı. Kalan yarı stop/iz süren stop ve gün sonuyla çıkar.
    /// </summary>
    public decimal? HedefR { get; init; }

    /// <summary>
    /// İz süren stop: kâr 1R'yi geçtikten sonra stop, girişten bu yana en yüksek kapanış − bu kat × ATR (5 dk) seviyesine çekilir;
    /// yalnız yukarı. null ise kapalı (yalnız R-10 başaşa çekme).
    /// </summary>
    public decimal? IzSurenStopAtr { get; init; }

    /// <summary>
    /// Günlük hedef: gün içi kâr (gün başına göre) bu orana ulaşınca yeni alım yapılmaz; kâr hedefin yarısına geri düşerse
    /// açık pozisyonlar satılır ve gün kârla kapanır. null ise kapalı. R-05 (%3 koruma) ayrıca çalışır.
    /// </summary>
    public decimal? GunlukHedef { get; init; }

    /// <summary>Bu saatten (İstanbul) sonra yeni alım yapılmaz; null ise yalnız seans kuralı (son alım saati).</summary>
    public TimeOnly? SonAlimSaati { get; init; }

    /// <summary>T27 öncesi davranış: her SAT uyarısında çıkış, ek filtre yok.</summary>
    public static StratejiAyarlari Klasik { get; } = new();

    /// <summary>Gerçek veriyle karşılaştırmadan sonra seçilen ayar (PRJ-0004 T27, rapor: ai-tools/projects/PRJ-0004-profesyonellesme/T27-kar-marji-analizi.md).</summary>
    public static StratejiAyarlari Varsayilan { get; } = new()
    {
        EnAzAlimPuani = 60m,
        VwapFiltresi = true,
        TersSinyal = TersSinyalCikisi.Kapali,
        HedefR = 2m,
        IzSurenStopAtr = 3m,
        GunlukHedef = 0.005m,
    };

    /// <summary>Ayarların tutarlılığı; geçersizse açıklama.</summary>
    public string? Dogrula()
    {
        if (EnAzAlimPuani is < 60m or > 100m) return "En az alım puanı 60–100 arasında olmalı.";
        if (HedefR is { } h && (h < 1m || h > 10m)) return "Hedef 1R–10R arasında olmalı.";
        if (IzSurenStopAtr is { } k && (k < 0.5m || k > 10m)) return "İz süren stop 0,5–10 ATR arasında olmalı.";
        if (GunlukHedef is { } g && (g <= 0m || g > 0.10m)) return "Günlük hedef %0–%10 arasında olmalı.";
        return null;
    }
}

/// <summary>Strateji profili: T27 sonrası geliştirilmiş ayar ya da T27 öncesi klasik davranış (karşılaştırma için).</summary>
public enum StratejiProfili : short
{
    Gelismis = 0,
    Klasik = 1,
}

/// <summary>Kullanıcının seçtiği analiz ufku ve strateji profili (Demo oturumu ve ekrandan geri test, T27).</summary>
public sealed record StratejiSecimi(AnalizUfku Ufuk = AnalizUfku.GunIci, StratejiProfili Profil = StratejiProfili.Gelismis)
{
    public static StratejiSecimi Varsayilan { get; } = new();

    public StratejiAyarlari Ayarlar => (Profil == StratejiProfili.Klasik ? StratejiAyarlari.Klasik : StratejiAyarlari.Varsayilan) with { Ufuk = Ufuk };

    public static string UfukKodu(AnalizUfku u) => u switch { AnalizUfku.Haftalik => "haftalik", AnalizUfku.Aylik => "aylik", _ => "gunici" };
    public static string ProfilKodu(StratejiProfili p) => p == StratejiProfili.Klasik ? "klasik" : "gelismis";

    /// <summary>API kodlarından seçim ("gunici|haftalik|aylik", "gelismis|klasik"); boş değer varsayılandır, tanınmayan değerde null.</summary>
    public static StratejiSecimi? Coz(string? ufuk, string? profil)
    {
        AnalizUfku? u = ufuk switch { null or "" or "gunici" => AnalizUfku.GunIci, "haftalik" => AnalizUfku.Haftalik, "aylik" => AnalizUfku.Aylik, _ => null };
        StratejiProfili? p = profil switch { null or "" or "gelismis" => StratejiProfili.Gelismis, "klasik" => StratejiProfili.Klasik, _ => null };
        return u is { } uu && p is { } pp ? new StratejiSecimi(uu, pp) : null;
    }
}
