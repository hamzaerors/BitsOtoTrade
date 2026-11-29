namespace BitsOtoTrade.Domain.Piyasa;

/// <summary>Analiz zaman dilimleri (G-02).</summary>
public enum ZamanDilimi
{
    BesDakika,
    BirSaat,
    BirGun,
}

public static class ZamanDilimiUzantilari
{
    /// <summary>Gün içi dilimlerin süresi. Günlük mumun süresi seans gününe bağlıdır, sabit değildir.</summary>
    public static TimeSpan GunIciSure(this ZamanDilimi dilim) => dilim switch
    {
        ZamanDilimi.BesDakika => TimeSpan.FromMinutes(5),
        ZamanDilimi.BirSaat => TimeSpan.FromHours(1),
        ZamanDilimi.BirGun => throw new InvalidOperationException("Günlük mumun sabit bir gün içi süresi yok."),
        _ => throw new ArgumentOutOfRangeException(nameof(dilim), dilim, "Bilinmeyen zaman dilimi"),
    };

    /// <summary>Uyarı kuralındaki üst dilim (5 dk → 1 saat → 1 gün); günlüğün üst dilimi yok.</summary>
    public static ZamanDilimi? UstDilim(this ZamanDilimi dilim) => dilim switch
    {
        ZamanDilimi.BesDakika => ZamanDilimi.BirSaat,
        ZamanDilimi.BirSaat => ZamanDilimi.BirGun,
        _ => null,
    };
}
